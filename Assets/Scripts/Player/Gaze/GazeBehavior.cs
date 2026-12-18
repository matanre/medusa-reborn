using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Player
{
    public class GazeBehavior : MonoBehaviour
    {
        [Header("Gaze Settings")]
        [SerializeField] private float gazeRange = 8f;
        [SerializeField] private float duration = 1f;
        [SerializeField] private float cooldown = 2f;
        [SerializeField] private float petrifyDuration = 5f;
        [SerializeField] private LayerMask enemyLayer;

        [Header("Gaze Origin")]
        [SerializeField] private Transform gazeOrigin;

        [Header("Events")]
        [SerializeField] private UnityEvent onGazeStarted = new();
        [SerializeField] private UnityEvent<Transform> onPetrifyEffect = new();
        [SerializeField] private UnityEvent onGazeCompleted = new();


        public Transform PetrifiedEnemy { get; private set; }

        public bool OnCooldown => Time.time - _lastGazeTime < cooldown;

        public bool CanDoGaze => !OnCooldown;

        private float _lastGazeTime = float.NegativeInfinity;
        private bool _isGazeActive = false;
        private float _gazeTimer;

        // Called by PlayerController when the player requests a gaze
        public bool TryActivate()
        {
            if (!CanDoGaze)
                return false;

            _lastGazeTime = Time.time;

            onGazeStarted.Invoke();

            return true;
        }

        // Called by the Gaze animation event
        public void DoGaze()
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
                Debug.Log($"Gaze hit: {hit.collider.name}");

                // Temporary testing
                PetrifiedEnemy = hit.collider.transform;

                // Later:
                // hit.collider.GetComponentInParent<EnemyBehavior>()
                //     ?.Petrify(petrifyDuration);
            }
            else
            {
                PetrifiedEnemy = null;
            }

            NotifyGazeEffect(PetrifiedEnemy);
        }

        private void NotifyGazeEffect(Transform enemyTransform)
        {
            _isGazeActive = true;
            _gazeTimer = 0;
            onPetrifyEffect.Invoke(enemyTransform);
        }

        private void NotifyGazeCompleted()
        {
            _isGazeActive = false;
            onGazeCompleted.Invoke();
        }

        private void Update()
        {
            _gazeTimer += Time.deltaTime;

            if ( _isGazeActive && _gazeTimer >= duration )
            {
                NotifyGazeCompleted();
            }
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