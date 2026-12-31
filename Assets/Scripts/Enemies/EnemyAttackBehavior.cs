using Assets.Scripts.General;
using UnityEngine;

namespace Assets.Scripts.Enemies
{
    public class EnemyAttackBehavior : MonoBehaviour
    {

        public enum EnemyState
        {
            Patrol,
            Chase,
            Attack,
            Victory
        }

        [Header("Attack")]
        [SerializeField] private float attackRange = 1.5f;
        [SerializeField] private float loseInterestRange = 10f;
        [SerializeField] private float rotationSpeed = 540f;
        [SerializeField] private float attackCooldown = 3f;

        [Header("Impact")]
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private float impactRadius = 1.8f;
        [SerializeField, Range(0f, 360f)]
        private float impactAngle = 180f;
        [SerializeField] private LayerMask playerLayer;

        [Header("Debug")]
        [SerializeField] private EnemyState _state;
        [SerializeField] private bool _isPerformingAttack;

        private EnemyNavigation _navigation;
        private EnemySight _sight;
        private EnemyAnimationController _animationController;
        private Transform _target;

        private float _nextAttackTime;
        private bool _attackDisabled;
        private bool _impactPerformed;

        public bool IsAttacking => _isPerformingAttack;

        private void Awake()
        {
            _navigation = GetComponent<EnemyNavigation>();
            _sight = GetComponentInChildren<EnemySight>();
            _animationController =
                GetComponent<EnemyAnimationController>();
        }

        private void Update()
        {
            if (_attackDisabled || !_navigation.CanNavigate)
            {
                CancelAttack();
                return;
            }

            switch (_state)
            {
                case EnemyState.Patrol:
                    TickDetection();
                    break;

                case EnemyState.Chase:
                    TickChase();
                    break;

                case EnemyState.Attack:
                    TickAttack();
                    break;
            }
        }

        #region State Ticks

        private void TickDetection()
        {
            if (!_sight.CanSeePlayer(out Transform player))
                return;

            _target = player;

            if (IsTargetInAttackRange())
            {
                _navigation.Stop();
                _state = EnemyState.Attack;
            }
            else if (_navigation.CanChase)
            {
                _state = EnemyState.Chase;
                _navigation.Chase(_target.position);
            }
            else
            {
                _target = null;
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
                return;
            }

            _navigation.Chase(_target.position);
        }

        private void TickAttack()
        {
            // Commit to the attack until the animation
            // completes or petrification interrupts it.
            if (_isPerformingAttack)
                return;

            if (ShouldLoseTarget())
            {
                ReturnToPatrol();
                return;
            }

            if (!IsTargetInAttackRange())
            {
                if (_navigation.CanChase)
                {
                    _state = EnemyState.Chase;
                    _navigation.Chase(_target.position);
                }
                else
                {
                    ReturnToPatrol();
                }

                return;
            }

            _navigation.FaceTarget(
                _target.position, rotationSpeed);

            if (Time.time >= _nextAttackTime)
                StartAttack();
        }

        #endregion

        #region Attack Lifecycle

        private void StartAttack()
        {
            if (_attackDisabled || _isPerformingAttack)
                return;

            _isPerformingAttack = true;
            _impactPerformed = false;

            _navigation.Stop();
            _animationController.PlayAttack();

            Debug.Log("Attack started!");
        }

        public void DoAttack() // should be called from the animation event control
        {
            if (_attackDisabled ||
                !_isPerformingAttack ||
                !_navigation.CanNavigate ||
                _impactPerformed)
                return;

            _impactPerformed = true;

            if (TryHitPlayer())
            {
                Debug.LogWarning("Medusa was hit!");

                // TODO: Kill / respawn Medusa.
            }
            else
            {
                Debug.Log("Attack missed!");
            }
        }

        private bool TryHitPlayer()
        {
            Vector3 origin = attackOrigin.position;

            Collider[] hits = Physics.OverlapSphere(
                origin,
                impactRadius,
                playerLayer,
                QueryTriggerInteraction.Ignore);

            foreach (Collider hit in hits)
            {
                Vector3 direction = hit.transform.position - origin;
                direction.y = 0f;

                if (Vector3.Angle(transform.forward, direction)
                    > impactAngle * 0.5f)
                    continue;

                IHittable hittable =
                    hit.GetComponentInParent<IHittable>();

                if (hittable == null)
                    continue;

                hittable.ReceiveHit();
                return true;
            }

            return false;
        }

        public void CompleteAttack()
        {
            if (!_isPerformingAttack)
                return;

            _isPerformingAttack = false;
            _nextAttackTime = Time.time + attackCooldown;

            Debug.Log("Attack completed!");
        }

        public void CancelAttack()
        {
            _isPerformingAttack = false;
            _impactPerformed = false;
            _target = null;
            _state = EnemyState.Patrol;

            _animationController.CancelAttack();
        }

        public void DisableAttack()
        {
            _attackDisabled = true;
            CancelAttack();
        }

        public void EnableAttack()
        {
            _attackDisabled = false;
            _nextAttackTime = Time.time + attackCooldown;
        }

        #endregion

        #region Helpers

        private bool IsTargetInAttackRange()
        {
            if (_target == null)
                return false;

            float distance = Vector3.Distance(
                transform.position,
                _target.position);

            return distance <= attackRange;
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

        #endregion

        private void OnDrawGizmosSelected()
        {
            if (attackOrigin == null)
                return;

            Vector3 origin = attackOrigin.position;
            //Vector3 viewOrigin = _sight.FoV.ViewOrigin.position;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(origin, impactRadius);

            Gizmos.color = Color.orange;
            Gizmos.DrawWireSphere(transform.position, attackRange);

            Vector3 leftDir = Quaternion.Euler(
                0, -impactAngle * 0.5f, 0) * transform.forward;

            Vector3 rightDir = Quaternion.Euler(
                0, impactAngle * 0.5f, 0) * transform.forward;

            Gizmos.DrawRay(origin, leftDir * impactRadius);
            Gizmos.DrawRay(origin, rightDir * impactRadius);
            Gizmos.DrawRay(origin, transform.forward * impactRadius);
        }
    }
}