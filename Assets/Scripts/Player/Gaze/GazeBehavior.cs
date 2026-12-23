using Assets.Scripts.Enemies;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Player
{
    public class GazeBehavior : MonoBehaviour
    {
        [Header("Gaze Settings")]
        [SerializeField] private float gazeRange = 8f;
        [SerializeField] private float gazeDuration = 1f;
        [SerializeField] private float cooldown = 2f;
        [SerializeField, Range(1f, 20f)] private float petrifyDuration = 10f;
        [SerializeField] private LayerMask enemyLayer;

        [Header("Gaze Origin")]
        [SerializeField] private Transform gazeOrigin;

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
            if (!IsActivated || _isGazeEffectActive)
                return;

            Debug.Log("DoGaze called");

            PetrifiedObject = null;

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
                Debug.Log($"Gaze hit: {hit.collider.name}");

                if (hit.collider.CompareTag("WeakSpot"))
                {
                    PetrifiedObject = hit.collider.GetComponentInParent<Petrifyable>();

                    if (PetrifiedObject != null)
                    {
                        PetrifiedObject.Petrify(petrifyDuration, hit.transform);
                    }
                }
            }

            NotifyGazeEffect(PetrifiedObject);
        }


        private void NotifyGazeEffect(Petrifyable enemy)
        {
            _isGazeEffectActive = true;
            _gazeTimer = 0;
            onPetrifyEffect.Invoke(enemy);
        }

        private void NotifyGazeCompleted()
        {
            Debug.Log("NotifyGazeCompleted");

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