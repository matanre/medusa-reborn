using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Player
{
    public class GazeBehavior : MonoBehaviour
    {
        [Header("Gaze Settings")]
        [SerializeField] private float gazeRange = 8f;
        [SerializeField] private float animationDuration = 1f;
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

        public bool OnCooldown => Time.time - _lastGazeTime < cooldown;

        public bool CanDoGaze => !OnCooldown;

        private float _lastGazeTime = float.NegativeInfinity;
        private bool _isGazeActive = false;
        private float _gazeTimer;

        private PlayerAnimationController _animationCtrl;

        void Awake()
        {
            _animationCtrl = GetComponent<PlayerAnimationController>();
        }

        private void Update()
        {
            _gazeTimer += Time.deltaTime;

            if (_isGazeActive && _gazeTimer >= animationDuration)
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

            onGazeStarted.Invoke();

            return true;
        }

        public void AnimEnemyHit()
        {
            // NOP ?
        }

        // Called by the Gaze animation event
        public void DoGaze()
        {
            Vector3 origin = gazeOrigin != null
                ? gazeOrigin.position
                : transform.position;

            Vector3 direction = transform.forward;

            // stay on the gaze frame
            _animationCtrl.PauseAnimation(animationDuration);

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

        private void NotifyGazeEffect(Petrifyable enemyTransform)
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