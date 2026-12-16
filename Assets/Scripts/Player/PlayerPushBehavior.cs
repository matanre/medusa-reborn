using UnityEngine;
using Assets.Scripts.Interactables;

namespace Assets.Scripts.Player
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerAnimationController))]
    public class PlayerPushBehavior : MonoBehaviour
    {
        [Header("Push Detection")]
        [SerializeField] private Transform pushContactPoint;
        [SerializeField] private float pushDetectionDistance = 0.15f;
        [SerializeField] private LayerMask pushableLayers;

        public bool canPush = true;
        //[SerializeField, Min(0.01f)] private float pushDistance = 1f;
        [SerializeField] private LayerMask obstacleLayers = ~0;
        [SerializeField, Min(0.001f)] private float clearance = 0.02f;
        public bool IsPushing { get; private set; }

        private CharacterController _controller;
        private PlayerAnimationController _animation;
        private PushableObject _block;
        private Vector3 _direction, _blockStart, _playerStart, _inputDirection;
        private float _pushDistance;
        private bool _allowPush;
        private bool _continuousMoved;
        private float _cycleStart, _wait;
        private bool _animationStarted;
        private bool _pushStartEventFired;
        private float _debugTimer;

        private const float DEBUG_SPAM_THRESHOLD = 0.5f;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animation = GetComponent<PlayerAnimationController>();
        }

        void Update()
        {
            _debugTimer += Time.deltaTime;
        }

        //public void BeginMovement(Vector3 direction, bool allowed)
        //{
        //    _inputDirection = direction;
        //    _allowPush = allowed && canPush && isActiveAndEnabled;
        //}

        public void TickPush(Vector3 input, bool repeatAllowed)
        {
            if (!IsPushing) return;

            if (_block == null)
            {
                Finish();
                return;
            }

            if (_block.Mode == PushMode.Continuous)
            {
                TickContinuousPush(input, repeatAllowed);
                return;
            }

            if (!TryGetPushProgress(out float fraction)) return;

            if (!TryMovePushStep(fraction))
            {
                Finish();
                return;
            }

            if (fraction < 1f) return;

            CompletePushStep(input, repeatAllowed);
        }

        //private void OnControllerColliderHit(ControllerColliderHit hit)
        //{
        //    bool debug = false;
        //    if (Mathf.Abs(hit.normal.y) <= 0.5f && DebugTimePassed())
        //    {
        //        debug = true;
        //        Debug.Log($"{name} Hit: {hit.collider.name}, Normal: {hit.normal}");
        //    }

        //    var block = hit.collider.GetComponentInParent<PushableObject>();
        //    if (block != null && DebugTimePassed())
        //    {
        //        debug = true;
        //        Debug.Log(
        //            $"AllowPush: {_allowPush}, " +
        //            $"IsPushing: {IsPushing}, " +
        //            $"InputDirection: {_inputDirection}, " +
        //            $"CanPush: {canPush}, " +
        //            $"Layer: {LayerMask.LayerToName(block.gameObject.layer)}"
        //        );
        //    }

        //    if (debug)
        //    {
        //        _debugTimer = 0;
        //        debug = false;
        //    }

        //    // double-verify push is allowed
        //    if (!_allowPush || IsPushing || _inputDirection.sqrMagnitude < 0.01f) return;
        //    if (block == null || (pushableLayers.value & (1 << block.gameObject.layer)) == 0) return;

        //    // This prevents Medusa from pushing a block by standing or landing on top of it.
        //    if (Mathf.Abs(hit.normal.y) > 0.5f) return;

        //    // Direction snapping - Left(+X) // Right(-X) // Fwd(+Z) // Back(-Z)
        //    Vector3 direction = Mathf.Abs(_inputDirection.x) >= Mathf.Abs(_inputDirection.z)
        //        ? Vector3.right * Mathf.Sign(_inputDirection.x)
        //        : Vector3.forward * Mathf.Sign(_inputDirection.z);

        //    // The first checks that Medusa is pushing into the block's surface.
        //    // The second checks that the player's input is sufficiently aligned with the chosen grid direction.
        //    // A dot product of 1 means perfect alignment, 0 means perpendicular, and -1 means opposite directions.
        //    // This prevents accidental sideways pushes and pushes initiated by excessively diagonal movement.
        //    if (Vector3.Dot(direction, -hit.normal) < 0.85f ||
        //        Vector3.Dot(direction, _inputDirection.normalized) < 0.9f) return;

        //    // Defer actual movement until the next Update, outside the collision callback.
        //    if (!Reserve(block, direction)) return;

        //    _animationStarted = false;
        //    _wait = 0f;
        //    IsPushing = true;
        //}

        public void BeginMovement(Vector3 direction, bool allowed)
        {
            _inputDirection = direction;
            _allowPush = allowed && canPush && isActiveAndEnabled;

            DetectPushContact();
        }

        private void DetectPushContact()
        {
            if (!_allowPush || IsPushing || pushContactPoint == null)
                return;

            if (_inputDirection.sqrMagnitude < 0.01f)
                return;

            Vector3 direction =
                Mathf.Abs(_inputDirection.x) >= Mathf.Abs(_inputDirection.z)
                    ? Vector3.right * Mathf.Sign(_inputDirection.x)
                    : Vector3.forward * Mathf.Sign(_inputDirection.z);

            if (Vector3.Dot(direction, _inputDirection.normalized) < 0.9f)
                return;

            if (Vector3.Dot(transform.forward, direction) < 0.95f)
                return;

            Collider[] hits = Physics.OverlapSphere(
                pushContactPoint.position,
                pushDetectionDistance,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            foreach (Collider hit in hits)
            {
                var block = hit.GetComponentInParent<PushableObject>();

                if (block == null)
                    continue;

                if ((pushableLayers.value & (1 << block.gameObject.layer)) == 0)
                    continue;

                if (Vector3.Dot(direction,
                    hit.bounds.center - transform.position) <= 0f)
                    continue;

                if (!Reserve(block, direction))
                    continue;

                _animationStarted = false;
                _wait = 0f;
                IsPushing = true;

                return;
            }
        }

        private bool Reserve(PushableObject block, Vector3 direction)
        {
            // A discrete step needs room for its full animation-driven distance.
            // Continuous movement checks clearance incrementally every frame.
            if (block.Mode == PushMode.Discrete &&
                !PlayerPathClear(block, direction, block.PushDistance))
            {
                Debug.LogWarning("PUSH FAILED: Player path obstructed");
                return false;
            }

            if (!block.TryReserve(this, direction, transform, obstacleLayers))
            {
                Debug.LogWarning("PUSH FAILED: Block reservation rejected");
                return false;
            }

            Debug.Log("PUSH RESERVATION SUCCESSFUL");

            _pushDistance = block.PushDistance;
            _block = block;
            _direction = direction;
            _blockStart = block.Position;
            _playerStart = transform.position;

            _pushStartEventFired = false;
            _continuousMoved = false;

            return true;
        }

        private bool PlayerPathClear(PushableObject block, Vector3 direction, float distance)
        {
            float radius = Mathf.Max(0.001f, _controller.radius - clearance);
            float segment = Mathf.Max(0f, _controller.height * 0.5f - _controller.radius);
            Vector3 center = transform.TransformPoint(_controller.center);
            foreach (var hit in Physics.CapsuleCastAll(center - Vector3.up * segment,
                         center + Vector3.up * segment, radius, direction, distance,
                         obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<PushableObject>() == block) continue;

                Debug.LogWarning($"PLAYER PATH BLOCKED: {hit.collider.name} | " +
                                $"Distance: {hit.distance:F3}", hit.collider);

                return false;
            }
            return true;
        }

        private void TickContinuousPush(Vector3 input, bool repeatAllowed)
        {
            if (!repeatAllowed || !canPush ||
                input.sqrMagnitude < 0.01f ||
                Vector3.Dot(input.normalized, _direction) <= 0.9f)
            {
                Finish();
                return;
            }

            // Face the push direction once, then move at a constant world-space speed.
            if (!_animationStarted)
            {
                transform.rotation = Quaternion.LookRotation(_direction);
                _animationStarted = true;
            }

            float distance = _block.PushSpeed * Time.deltaTime;
            if (distance <= 0f)
                return;

            // Stop before moving into an obstacle. This check is intentionally
            // incremental, so a wall does not prevent starting a continuous push.
            if (!_block.CanMoveDistance(_direction, distance, transform, obstacleLayers))
            {
                Finish();
                return;
            }

            Vector3 previousBlock = _block.Position;
            Vector3 previousPlayer = transform.position;
            Vector3 displacement = _direction * distance;

            _block.SetPosition(this, previousBlock + displacement);
            _controller.Move(displacement);

            // CharacterController may be stopped or deflected by a collision.
            if (Vector3.Distance(transform.position, previousPlayer + displacement) > 0.025f)
            {
                _controller.Move(previousPlayer - transform.position);
                _block.SetPosition(this, previousBlock);
                Finish();
                return;
            }

            if (!_pushStartEventFired)
            {
                _pushStartEventFired = true;
                _continuousMoved = true;
                _block.NotifyPushStarted();
            }
            else
            {
                _continuousMoved = true;
            }
        }

        private bool TryGetPushProgress(out float fraction)
        {
            fraction = 0f;

            if (!_animationStarted)
            {
                transform.rotation = Quaternion.LookRotation(_direction);
            }

            if (!_animation.TryGetPushProgress(out float progress))
            {
                _wait += Time.deltaTime;

                if (_animationStarted || _wait > 2f)
                    Finish();

                return false;
            }

            if (!_animationStarted)
            {
                //AlignPushContact();

                _playerStart = transform.position;

                _animationStarted = true;
                _cycleStart = 0f;
            }

            fraction = Mathf.Clamp01(progress - _cycleStart);

            return true;
        }

        private bool TryMovePushStep(float fraction)
        {
            Vector3 displacement = _direction * (_pushDistance * fraction);
            Vector3 previousBlock = _block.Position;
            Vector3 previousPlayer = transform.position;

            _block.SetPosition(this, _blockStart + displacement);

            Vector3 target = _playerStart + displacement;
            _controller.Move(target - transform.position);

            if (Vector3.Distance(transform.position, target) <= 0.025f)
            {
                // Fire once per successful push step.
                if (!_pushStartEventFired && fraction > 0f)
                {
                    _pushStartEventFired = true;
                    _block.NotifyPushStarted();
                }

                return true;
            }

            // Unexpected obstruction: roll back this frame and abort.
            _controller.Move(previousPlayer - transform.position);
            _block.SetPosition(this, previousBlock);

            return false;
        }

        private void CompletePushStep(Vector3 input, bool repeatAllowed)
        {
            var block = _block;
            block.Release(this);
            block.NotifyPushCompleted();

            // A listener may have disabled or destroyed an object.
            if (!isActiveAndEnabled || !IsPushing ||
                block == null || !block.isActiveAndEnabled)
            {
                Finish();
                return;
            }

            if (TryContinuePushing(input, repeatAllowed)) return;

            Finish();
        }

        private bool TryContinuePushing(Vector3 input, bool repeatAllowed)
        {
            if (!repeatAllowed || !canPush) return false;
            if (Vector3.Dot(input.normalized, _direction) <= 0.9f) return false;
            if (!Reserve(_block, _direction)) return false;

            _cycleStart += 1f;
            return true;
        }

        private void Finish()
        {
            IsPushing = false;
            _allowPush = false;
            _animationStarted = false;

            PushableObject block = _block;
            bool completeContinuousSession =
                block != null &&
                block.Mode == PushMode.Continuous &&
                _continuousMoved;

            if (block != null)
                block.Release(this);

            _block = null;
            _continuousMoved = false;

            // Continuous pushing is one session: notify completion once when
            // the player releases, loses permission, or reaches an obstruction.
            if (completeContinuousSession && block != null && block.isActiveAndEnabled)
                block.NotifyPushCompleted();
        }

        private void OnDisable() => Finish();

        private bool DebugTimePassed()
        {
            return _debugTimer >= DEBUG_SPAM_THRESHOLD;
        }

        private void OnDrawGizmosSelected()
        {
            if (pushContactPoint == null)
                return;

            Gizmos.color = Color.magenta;

            Gizmos.DrawWireSphere(
                pushContactPoint.position,
                pushDetectionDistance
            );
        }
    }
}