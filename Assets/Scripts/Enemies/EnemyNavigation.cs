using UnityEngine;
using UnityEngine.AI;

namespace Assets.Scripts.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyNavigation : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float waitDuration = 2f;

        private NavMeshAgent _agent;
        private int _currentPointIndex;
        private float _waitTimer;
        private bool _isWaiting;
        private bool _isStopped;

        public float Speed => _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
        public bool IsNavigationEnabled => _agent.enabled;
        public float MaxSpeed => _agent.speed;
        public bool IsMoving => Speed > 0.01f;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        private void Start()
        {
            MoveToCurrentPoint();
        }

        private void Update()
        {
            if (_isStopped || !_agent.enabled || !_agent.isOnNavMesh)
                return;

            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            TickPatrol();
        }

        public void DisableNavigation()
        {
            Stop();

            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.velocity = Vector3.zero;
            }

            _agent.enabled = false;
        }

        public void EnableNavigation()
        {
            _agent.enabled = true;

            if (!_agent.isOnNavMesh)
            {
                _agent.enabled = false;
                Debug.LogWarning("Enemy is outside the NavMesh.");
                return;
            }

            _isWaiting = false;
            _waitTimer = 0f;

            Resume();
        }

        private void TickPatrol()
        {
            if (_isWaiting)
            {
                _waitTimer += Time.deltaTime;

                if (_waitTimer >= waitDuration)
                {
                    _isWaiting = false;

                    _currentPointIndex =
                        (_currentPointIndex + 1) % patrolPoints.Length;

                    MoveToCurrentPoint();
                }

                return;
            }

            if (!_agent.pathPending &&
                _agent.pathStatus == NavMeshPathStatus.PathComplete &&
                _agent.remainingDistance <= _agent.stoppingDistance)
            {
                _isWaiting = true;
                _waitTimer = 0f;
            }
        }

        private void MoveToCurrentPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            if (!_agent.enabled || !_agent.isOnNavMesh)
                return;

            _agent.SetDestination(
                patrolPoints[_currentPointIndex].position);
        }

        public void Stop()
        {
            _isStopped = true;

            if (_agent.enabled && _agent.isOnNavMesh)
                _agent.isStopped = true;
        }

        public void Resume()
        {
            _isStopped = false;

            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;

                if (!_isWaiting)
                    MoveToCurrentPoint();
            }
        }
    }
}