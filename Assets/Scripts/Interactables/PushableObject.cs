using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Interactables
{
    public enum PushMode
    {
        Discrete,
        Continuous
    }
    public enum PushableState { Idle, Pushing, Falling }
    public enum PushDirectionRestriction
    {
        None,
        XAxisOnly,
        ZAxisOnly,
        RightOnly,
        LeftOnly,
        ForwardOnly,
        BackwardOnly
    }

    [RequireComponent(typeof(Rigidbody))]
    public class PushableObject : MonoBehaviour
    {
        #region Private Members

        private Rigidbody _body;
        private List<BoxCollider> _boxes;
        private Object _owner;
        private RigidbodyConstraints _originalConstraints;
        private float _settledTime;
        private Vector3 _lastPushDirection;
        private bool _isPushLocked;
        private bool _isPermanentlyLocked;

        private float _nextPushTime;

        #endregion

        #region Inspector-Set Members


        [SerializeField] private PushMode pushMode = PushMode.Discrete;

        [Header("Colliders")]
        [SerializeField] private BoxCollider[] _boxColliders;

        [Header("Movement")]
        [SerializeField, Min(0.01f)]
        private float pushDistance = 0.5f;
        [SerializeField, Min(0.01f)]
        private float pushSpeed = 1.0f;
        [SerializeField] private PushDirectionRestriction directionRestriction;
        [SerializeField, Min(0.001f)] private float clearance = 0.02f;


        [Header("Push Cooldown")]
        [SerializeField, Min(0f)]
        private float pushCooldown = 0f;

        [Header("Falling")]
        [SerializeField] private LayerMask groundLayers;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.08f;
        [SerializeField, Min(0.01f)] private float settleSpeed = 0.05f;
        [SerializeField, Min(0.02f)] private float settleDuration = 0.15f;
        [SerializeField, Range(0f, 0.67f)] private float supportInset = 0.15f;
        [SerializeField, Min(0f)]
        private float fallForwardSpeed = 1.5f;
        [SerializeField, Min(0f)]
        private float fallAngularSpeed = 0.8f;

        [Header("Events")]
        [SerializeField] private UnityEvent<Vector3> onPushStarted = new();
        [SerializeField] private UnityEvent<Vector3> onPushCompleted = new();
        [SerializeField] private UnityEvent onFallStarted = new();
        [SerializeField] private UnityEvent onLanded = new();

        #endregion


        #region Debug Members

        [Header("Debug")]
        [SerializeField] private bool showPushGizmos = true;
        private bool _hasDebugCast;
        private bool _debugCastBlocked;
        private Vector3 _debugCenter;
        private Vector3 _debugHalfExtents;
        private Vector3 _debugDirection;
        private Quaternion _debugRotation;
        private float _debugDistance;

        #endregion

        #region Public Properties

        public PushMode Mode => pushMode;
        public float PushDistance => pushDistance;
        public float PushSpeed => pushSpeed;
        private PushableState _state;
        public PushableState State
        {
            get { return _state; }
            private set
            {
                _state = value;
                Debug.Log($"[{name}] {_state.ToString()}", this);
            }
        }
        public bool IsFalling => State == PushableState.Falling;
        public Vector3 Position => _body.position;

        public List<BoxCollider> PushColliders => _boxes;

        public bool IsPushLocked => _isPushLocked || _isPermanentlyLocked;

        public void Lock() => _isPushLocked = true;
        public void Unlock() => _isPushLocked = false;
        public void LockPermanently() => _isPermanentlyLocked = true;

        public bool IsOnCooldown => Time.time < _nextPushTime;


        #endregion

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _originalConstraints = _body.constraints;
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.None;
            State = PushableState.Idle;

            if (_boxColliders == null || _boxColliders.Length == 0)
            {
                _boxes = GetComponentsInChildren<BoxCollider>(true).Where(box => box.CompareTag("Pushable")).ToList();
            }
            else
            {
                _boxes = _boxColliders.ToList();
            }
            
            if (_boxes == null)
            {
                Debug.LogError("Pushable requires at least one BoxCollider with tag = \"Pushable\".", this);
                enabled = false;
            }
        }

        void FixedUpdate()
        {
            if ((State == PushableState.Idle || State == PushableState.Pushing) && !HasGroundSupport())
                BeginFalling();
            else if (State == PushableState.Falling)
                CheckIfSettled();
        }

        #region Public Methods

        public bool TryReserve(Object owner, Vector3 direction, Transform player, LayerMask obstacleLayers)
        {
            if (IsPushLocked)
                return false;

            if (IsOnCooldown)
                return false;

            if (!isActiveAndEnabled || owner == null || _owner != null ||
                State != PushableState.Idle) return false;

            if (!IsDirectionAllowed(direction))
                return false;

            if (!HasGroundSupport())
            {
                BeginFalling();
                return false;
            }
            // Discrete pushes reserve the entire step up front.
            // Continuous pushes validate only the distance they are about to move.
            if (Mode == PushMode.Discrete &&
                !IsPathClear(direction, PushDistance, player, obstacleLayers))
                return false;

            _owner = owner;
            State = PushableState.Pushing;
            _lastPushDirection = direction.normalized;

            Debug.Log($"{name}: last push direction = {_lastPushDirection}");

            return true;
        }

        public void SetPosition(Object owner, Vector3 position)
        {
            if (_owner != owner || State != PushableState.Pushing) return;
            _body.position = position;
            Physics.SyncTransforms();
        }

        public void Release(Object owner)
        {
            if (_owner != owner || State != PushableState.Pushing) return;
            _owner = null;
            State = PushableState.Idle;
            // Support is evaluated before another push can be reserved.
            // FixedUpdate also handles aborted pushes and idle objects.
        }

        internal bool CanMoveDistance(Vector3 direction, float distance,
            Transform player, LayerMask obstacleLayers)
        {
            return IsPathClear(direction, distance, player, obstacleLayers);
        }

        public void ResetAndSettle()
        {
            _owner = null;
            _settledTime = 0f;
            _lastPushDirection = Vector3.zero;
            _nextPushTime = 0f;

            _body.constraints = _originalConstraints;
            _body.isKinematic = true;
            _body.useGravity = false;

            State = PushableState.Idle;
        }

        #endregion

        #region Internal Methods

        internal void NotifyPushStarted()
        {
            onPushStarted.Invoke(_lastPushDirection);
        }

        internal void NotifyPushCompleted()
        {
            _nextPushTime = Time.time + pushCooldown;

            onPushCompleted.Invoke(_lastPushDirection);

            if (isActiveAndEnabled && State == PushableState.Idle && !HasGroundSupport())
                BeginFalling();
        }

        #endregion

        #region Private Methods

        private bool IsDirectionAllowed(Vector3 direction)
        {
            return directionRestriction switch
            {
                PushDirectionRestriction.None => true,

                PushDirectionRestriction.XAxisOnly =>
                    Mathf.Abs(direction.x) > 0.5f,

                PushDirectionRestriction.ZAxisOnly =>
                    Mathf.Abs(direction.z) > 0.5f,

                PushDirectionRestriction.RightOnly =>
                    direction.x > 0.5f,

                PushDirectionRestriction.LeftOnly =>
                    direction.x < -0.5f,

                PushDirectionRestriction.ForwardOnly =>
                    direction.z > 0.5f,

                PushDirectionRestriction.BackwardOnly =>
                    direction.z < -0.5f,

                _ => false
            };
        }

        private bool HasGroundSupport()
        {
            Bounds bounds = _boxes[0].bounds;

            float inset = supportInset;
            const float probeHeight = 0.02f;

            Vector3 half = new Vector3(Mathf.Max(0.001f, bounds.extents.x - bounds.size.x * supportInset),
                probeHeight * 0.5f, Mathf.Max(0.001f, bounds.extents.z - bounds.size.z * supportInset));

            Vector3 origin = new Vector3(
                bounds.center.x,
                bounds.min.y + probeHeight,
                bounds.center.z
            );

            foreach (RaycastHit hit in Physics.BoxCastAll(
                origin,
                half,
                Vector3.down,
                Quaternion.identity,
                probeHeight + groundCheckDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore))
            {
                // Ignore our own colliders.
                if (hit.collider.attachedRigidbody == _body)
                    continue;

                // Only accept supporting surfaces.
                if (hit.normal.y >= 0.5f)
                    return true;
            }


            return false;
        }

        private bool IsPathClear(Vector3 direction, float distance,
          Transform player, LayerMask obstacleLayers)
        {
            foreach (BoxCollider box in _boxes)
            {
                if (box == null || !box.enabled ||
                    !box.gameObject.activeInHierarchy || box.isTrigger)
                    continue;

                if (!IsBoxPathClear(box, direction, distance,
                        player, obstacleLayers))
                    return false;
            }

            return true;
        }

        private bool IsBoxPathClear(BoxCollider box, Vector3 direction, float distance, 
                                    Transform player, LayerMask obstacleLayers)
        {
            Vector3 scale = box.transform.lossyScale;

            Vector3 half = Vector3.Scale(box.size * 0.5f,
                new Vector3(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z)));

            half = Vector3.Max(
                half - Vector3.one * clearance,
                Vector3.one * 0.001f);

            Vector3 center = box.transform.TransformPoint(box.center);
            Quaternion rotation = box.transform.rotation;

            CacheDebugCast(center, half, direction, rotation, distance);

            foreach (RaycastHit hit in Physics.BoxCastAll(
                center, half, direction, rotation, distance,
                obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.attachedRigidbody == _body ||
                    hit.transform.IsChildOf(player))
                    continue;

                Debug.LogWarning(
                    $"BLOCK PATH BLOCKED: {hit.collider.name} | " +
                    $"Casting Box: {box.name} | " +
                    $"Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)} | " +
                    $"Distance: {hit.distance:F3} | " +
                    $"Requested: {distance:F3}",
                    hit.collider);

                _debugCastBlocked = true;

                return false;
            }

            foreach (Collider hit in Physics.OverlapBox(
                center + direction * distance, half,
                rotation, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.attachedRigidbody == _body ||
                    hit.transform.IsChildOf(player))
                    continue;

                Debug.LogWarning(
                    $"BLOCK DESTINATION BLOCKED: {hit.name} | " +
                    $"Casting Box: {box.name}", hit);

                _debugCastBlocked = true;

                return false;
            }

            return true;
        }

        private void BeginFalling()
        {
            if (State != PushableState.Idle) return;

            State = PushableState.Falling;
            _settledTime = 0f;

            _body.constraints = RigidbodyConstraints.None;
            _body.isKinematic = false;
            _body.useGravity = true;

            // Forward momentum.
            _body.linearVelocity =
                _lastPushDirection * fallForwardSpeed;

            // Tip towards the direction of the push.
            Vector3 rotationAxis =
                Vector3.Cross(Vector3.up, _lastPushDirection);

            _body.angularVelocity =
                rotationAxis * fallAngularSpeed;

            onFallStarted.Invoke();
        }

        private void CheckIfSettled()
        {
            if (!HasGroundSupport() || _body.linearVelocity.sqrMagnitude > settleSpeed * settleSpeed)
            {
                _settledTime = 0f;
                return;
            }
            _settledTime += Time.fixedDeltaTime;
            if (_settledTime < settleDuration) return;

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.useGravity = false;
            _body.isKinematic = true;
            _body.constraints = _originalConstraints;
            State = PushableState.Idle;
            onLanded.Invoke();
        }

        #endregion

        #region Debug Methods

        private void CacheDebugCast(Vector3 center,
                                    Vector3 half,
                                    Vector3 direction,
                                    Quaternion rotation,
                                    float distance)
        {
            _hasDebugCast = true;
            _debugCastBlocked = false;

            _debugCenter = center;
            _debugHalfExtents = half;
            _debugDirection = direction;
            _debugRotation = rotation;
            _debugDistance = distance;
        }

        private void OnDrawGizmos()
        {
            if (!showPushGizmos || !_hasDebugCast)
                return;

            Vector3 endCenter =
                _debugCenter + _debugDirection * _debugDistance;

            // Starting box
            DrawDebugBox(_debugCenter, Color.green);

            // Destination box
            DrawDebugBox(
                endCenter,
                _debugCastBlocked ? Color.red : Color.green
            );

            // Cast direction
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(_debugCenter, endCenter);

            // Connect all eight corners of the boxes.
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = _debugRotation * new Vector3(
                            _debugHalfExtents.x * x,
                            _debugHalfExtents.y * y,
                            _debugHalfExtents.z * z
                        );

                        Gizmos.DrawLine(
                            _debugCenter + corner,
                            endCenter + corner
                        );
                    }
                }
            }
        }

        private void DrawDebugBox(Vector3 center, Color color)
        {
            Matrix4x4 previousMatrix = Gizmos.matrix;

            Gizmos.color = color;

            Gizmos.matrix = Matrix4x4.TRS(
                center,
                _debugRotation,
                Vector3.one
            );

            Gizmos.DrawWireCube(
                Vector3.zero,
                _debugHalfExtents * 2f
            );

            Gizmos.matrix = previousMatrix;
        }

        #endregion
    }
}