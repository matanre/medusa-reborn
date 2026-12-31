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
        [SerializeField] private float patrolSpeed = 2f;
        
        [Header("Chase")]
        [SerializeField] private bool canChase = true;
        [SerializeField] private float chaseSpeed = 4.5f;

        [Header("Debug")]
        [SerializeField] private float debugLogInterval = 2f;
        // ----- debug -------
        private float _lastDebugLogTime = 0;

        #region Private Members

        private NavMeshAgent _agent;
        private int _currentPointIndex;
        private float _waitTimer;
        private bool _isWaiting;
        private bool _isStopped;
        private bool _isChasing;

        #endregion

        #region Properties

        public float Speed => _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
        public bool IsNavigationEnabled => _agent.enabled;
        public float MaxSpeed => _agent.speed;
        public bool IsMoving => Speed > 0.01f;
        public bool IsChasing => _isChasing;
        public bool CanNavigate => _agent.enabled && _agent.isOnNavMesh;
        public bool CanChase => canChase;

        #endregion

        #region MonoBehavior Methods   

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
        }

        void Start()
        {
            _agent.speed = patrolSpeed;
            MoveToCurrentPoint();
        }

        void Update()
        {
            if (_isStopped)
            {
                DebugLog("STOPPED");
                return;
            }
            if (_isChasing)
            {
                DebugLog("CHASING");
                return;
            }
            if (!CanNavigate)
            {
                DebugLog("CANNOT Navigate");
                return;
            }

            if (_isStopped || _isChasing || !CanNavigate)
                return;

            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            TickPatrol();
        }

        #endregion

        #region Public Methods

        public void DisableNavigation()
        {
            _isChasing = false;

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
            _agent.speed = patrolSpeed;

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

        public void Chase(Vector3 destination)
        {
            if (!CanNavigate || !CanChase)
                return;

            _isChasing = true;
            _isStopped = false;
            _isWaiting = false;
            _waitTimer = 0f;

            _agent.isStopped = false;
            _agent.SetDestination(destination);

            _agent.speed = chaseSpeed;
        }

        public void StopChasing()
        {
            _isChasing = false;
            _isWaiting = false;
            _waitTimer = 0f;

            _agent.speed = patrolSpeed;
            Resume();
        }

        public void FaceTarget(Vector3 target, float rotationSpeed)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion rotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                rotation,
                rotationSpeed * Time.deltaTime);
        }

        #endregion

        #region Private Methods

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

        #endregion

        #region Debug Helpers

        private void DebugLog(string text)
        {
            if (Time.time - _lastDebugLogTime >= debugLogInterval)
            {
                Debug.Log($"{name}: {text}");
                _lastDebugLogTime = Time.time;
            }
        }

        #endregion
    }
}