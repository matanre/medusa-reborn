using UnityEngine;

namespace Assets.Scripts.Player.Gaze
{
    public class GazeBehavior : MonoBehaviour
    {
        [Header("Gaze Settings")]
        [SerializeField] private float gazeRange = 20f;
        [SerializeField] private float gazeRadius = 0.5f;
        [SerializeField] private float petrifyDuration = 5f;
        [SerializeField] private LayerMask enemyLayer;
        [SerializeField] private float cooldown = 2f;

        [Header("Gaze Origin")]
        [SerializeField] private Transform gazeOrigin;

        public bool IsActivated { get; private set; }
        public Transform PetrifiedEnemy { get; private set; }
        public bool OnCooldown => Time.time - _lastGazeTime < cooldown;

        public bool CanDoGaze => !IsActivated && !OnCooldown;// && PetrifiedEnemy == null;

        private float _lastGazeTime;

        private void Start()
        {
            _lastGazeTime = Time.time;
        }

        // Called by the Gaze animation event
        public void DoGaze()
        {
            if (!CanDoGaze)
                return;

            _lastGazeTime = Time.time;
            IsActivated = true;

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

                // DELETE THIS
                PetrifiedEnemy = hit.collider.transform;

                // Later:
                // hit.collider.GetComponentInParent<EnemyBehavior>()
                //     ?.Petrify(petrifyDuration);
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