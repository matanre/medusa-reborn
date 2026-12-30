using UnityEngine;

namespace Assets.Scripts.Enemies
{
    public class EnemyAttackBehavior : MonoBehaviour
    {
        public enum EnemyState
        {
            Patrol,
            Chase,
            Attack
        }

        [Header("Attack")]
        [SerializeField] private float attackRange = 1.5f;
        [SerializeField] private float loseInterestRange = 10f;
        [SerializeField] private float rotationSpeed = 540f;

        [Header("Debug")]
        [SerializeField] private EnemyState _state;

        private EnemyNavigation _navigation;
        private EnemySight _sight;
        private Transform _target;

        public bool IsAttacking => _state == EnemyState.Attack;

        private void Awake()
        {
            _navigation = GetComponent<EnemyNavigation>();
            _sight = GetComponentInChildren<EnemySight>();
        }

        private void Update()
        {
            if (!_navigation.CanNavigate)
            {
                _state = EnemyState.Patrol;
                _target = null;
                return;
            }

            switch (_state)
            {
                case EnemyState.Patrol:
                    TickPatrol();
                    break;

                case EnemyState.Chase:
                    TickChase();
                    break;

                case EnemyState.Attack:
                    TickAttack();
                    break;
            }
        }

        private void TickPatrol()
        {
            if (_sight.CanSeePlayer(out Transform player))
            {
                _target = player;
                _state = EnemyState.Chase;

                _navigation.Chase(_target.position);

                Debug.Log("Player detected!");
            }
        }

        private void TickChase()
        {
            if (ShouldLoseTarget())
            {
                ReturnToPatrol();
                return;
            }

            if (IsTargetInAttackRange())
            {
                _navigation.Stop();
                _state = EnemyState.Attack;

                Debug.Log("Player in attack range!");
                return;
            }

            _navigation.Chase(_target.position);
        }

        private void TickAttack()
        {
            if (ShouldLoseTarget())
            {
                ReturnToPatrol();
                return;
            }

            if (!IsTargetInAttackRange())
            {
                _state = EnemyState.Chase;
                _navigation.Chase(_target.position);
                return;
            }

            _navigation.FaceTarget(
                _target.position, rotationSpeed);
        }

        private bool IsTargetInAttackRange()
        {
            return Vector3.Distance(
                transform.position,
                _target.position) <= attackRange
                && _sight.CanSeePlayer(out Transform visiblePlayer)
                && visiblePlayer == _target;
        }

        private bool ShouldLoseTarget()
        {
            return _target == null ||
                   Vector3.Distance(
                       transform.position,
                       _target.position) > loseInterestRange;
        }

        private void ReturnToPatrol()
        {
            _target = null;
            _state = EnemyState.Patrol;

            _navigation.StopChasing();

            Debug.Log("Returning to patrol.");
        }
    }
}