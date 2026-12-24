using Assets.Scripts.Enemies;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Player
{
    public enum PetrifyStrategy { Raycast, Cone };

    public class GazeBehavior : MonoBehaviour
    {
        [Header("Gaze Settings")]
        [SerializeField] private PetrifyStrategy petrifyStrategy;
        [SerializeField] private MeshCollider gazeConeCollider;
        [SerializeField] private Transform gazeOrigin;
        [SerializeField] private float gazeRange = 8f;
        [SerializeField] private float gazeDuration = 1f;
        [SerializeField] private float cooldown = 2f;
        [SerializeField, Range(1f, 20f)] private float petrifyDuration = 10f;
        [SerializeField] private LayerMask enemyLayer;

        [Header("Events")]
        [SerializeField] private UnityEvent onGazeStarted = new();
        [SerializeField] private UnityEvent<Petrifyable> onPetrifyEffect = new();
        [SerializeField] private UnityEvent onGazeCompleted = new();


        public Petrifyable PetrifiedObject { get; private set; }

        public bool IsActivated { get; private set; }
     
        public bool OnCooldown => Time.time - _lastGazeTime < cooldown;
        public bool CanDoGaze => !IsActivated && !OnCooldown;
        private float _lastGazeTime = float.NegativeInfinity;
        private bool _isGazeEffectActive = false;
        private float _gazeTimer;

        private void Update()
        {
            if (!_isGazeEffectActive)
                return;

            _gazeTimer += Time.deltaTime;

            if (_gazeTimer >= gazeDuration)
            {
                NotifyGazeCompleted();
            }
        }

        // Called by PlayerController when the player requests a gaze
        public bool TryActivate()
        {
            if (!CanDoGaze)
                return false;

            _lastGazeTime = Time.time;

            IsActivated = true;
            onGazeStarted.Invoke();

            return true;
        }


        // Called by the Gaze animation event
        public void DoGaze()
        {
            Debug.Log(
                $"DoGaze: IsActivated={IsActivated}, " +
                $"EffectActive={_isGazeEffectActive}");

            if (!IsActivated || _isGazeEffectActive)
            {
                Debug.LogWarning("DoGaze rejected!");
                return;
            }

            PetrifiedObject = null;

            if (TryPetrify(petrifyStrategy, out var petrified))
            {
                PetrifiedObject = petrified;
            }

            NotifyGazeEffect(PetrifiedObject);
        }

        private bool TryPetrify(PetrifyStrategy strategy, out Petrifyable petrifyable)
        {
            petrifyable = strategy switch
            {
                PetrifyStrategy.Raycast => TryPetrifyRaycast(),
                PetrifyStrategy.Cone => TryPetrifyCone(),
                _ => null
            };

            return petrifyable != null;
        }

        private Petrifyable TryPetrifyRaycast()
        {
            Vector3 origin = gazeOrigin != null
                ? gazeOrigin.position
                : transform.position;

            Vector3 direction = transform.forward;

            if (Physics.Raycast(
                origin,
                direction,
                out RaycastHit hit,
                gazeRange,
                enemyLayer))
            {
                return Petrify(hit.collider);
            }

            return null;
        }

        private Petrifyable TryPetrifyCone()
        {
            if (gazeConeCollider == null)
                return null;

            Vector3 origin = gazeOrigin != null
                ? gazeOrigin.position
                : transform.position;

            Bounds bounds = gazeConeCollider.bounds;

            Collider[] candidates = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                Quaternion.identity,
                enemyLayer,
                QueryTriggerInteraction.Collide);

            Collider closestWeakSpot = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Collider candidate in candidates)
            {
                if (!candidate.CompareTag("WeakSpot"))
                    continue;

                bool overlaps = Physics.ComputePenetration(
                    gazeConeCollider,
                    gazeConeCollider.transform.position,
                    gazeConeCollider.transform.rotation,
                    candidate,
                    candidate.transform.position,
                    candidate.transform.rotation,
                    out _,
                    out _);

                if (!overlaps)
                    continue;

                if (IsBlockedByArmor(origin, candidate))
                    continue;

                float distance =
                    (candidate.ClosestPoint(origin) - origin)
                    .sqrMagnitude;

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestWeakSpot = candidate;
                }
            }

            return closestWeakSpot != null
                ? Petrify(closestWeakSpot)
                : null;
        }

        private Petrifyable Petrify(Collider hitCollider)
        {
            if (!hitCollider.CompareTag("WeakSpot"))
                return null;

            Petrifyable petrifyable = hitCollider.GetComponentInParent<Petrifyable>();

            if (petrifyable == null)
                return null;

            petrifyable.Petrify(petrifyDuration, hitCollider.transform);

            Debug.Log($"Petrified: {petrifyable.name}");

            return petrifyable;
        }

        private bool IsBlockedByArmor(Vector3 origin, Collider weakSpot)
        {
            Vector3 target = weakSpot.bounds.center;
            Vector3 direction = target - origin;
            float distance = direction.magnitude;

            if (distance <= Mathf.Epsilon)
                return false;

            direction.Normalize();

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                direction,
                distance,
                enemyLayer,
                QueryTriggerInteraction.Collide);

            float weakSpotDistance = distance;

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == weakSpot)
                {
                    weakSpotDistance = hit.distance;
                    break;
                }
            }

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.CompareTag("Armor") &&
                    hit.distance < weakSpotDistance)
                {
                    Debug.DrawLine(origin, target, Color.red, 3f);

                    Debug.Log($"Gaze blocked by: {hit.collider.name}");

                    return true;
                }
            }

            Debug.DrawLine(origin, target, Color.green, 3f);

            return false;
        }

        private void NotifyGazeEffect(Petrifyable enemy)
        {
            string enemyName = enemy == null ? "null" : enemy.name;
            Debug.Log($"Notify Gaze effect: {enemyName}");

            _isGazeEffectActive = true;
            _gazeTimer = 0;
            onPetrifyEffect.Invoke(enemy);
        }

        private void NotifyGazeCompleted()
        {
            Debug.Log($"Notify Gaze Complete");

            _isGazeEffectActive = false;
            IsActivated = false;
            onGazeCompleted.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = gazeOrigin != null
                ? gazeOrigin.position
                : transform.position;

            Gizmos.color = Color.greenYellow;
            Gizmos.DrawRay(origin, transform.forward * gazeRange);
        }
    }
}