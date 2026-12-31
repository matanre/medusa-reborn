using UnityEngine;

namespace Assets.Scripts.Enemies
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(EnemyNavigation))]
    public class EnemyAnimationController : MonoBehaviour
    {
        //[SerializeField]
        //[Range(0.1f, 2f)]
        //float motionSpeedFactor = 0.5f;

        public float accelerationTransitionDamping = 0.05f;
        public float decelerationTransitionDamping = 0.8f;

        private Animator _animator;
        private EnemyNavigation _navigation;
        private EnemyAttackBehavior _attack;
        private int _animIDSpeed;
        private int _animIDMotionSpeed;
        private int _animIDAttack;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _navigation = GetComponent<EnemyNavigation>();
            _attack = GetComponent<EnemyAttackBehavior>();

            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
            _animIDAttack = Animator.StringToHash("Attack");
        }

        private void Start()
        {
            
        }

        private void LateUpdate()
        {
            if (!_navigation.IsNavigationEnabled)
            {
                _animator.SetFloat(_animIDSpeed, 0f);
                return;
            }

            float speed = _navigation.Speed;
            float currentSpeed = _animator.GetFloat(_animIDSpeed);

            bool isAccelerating = speed > currentSpeed;
            float dampTime = isAccelerating ? accelerationTransitionDamping : decelerationTransitionDamping;

            _animator.SetFloat(_animIDSpeed, speed, dampTime, Time.deltaTime);

            //float motionSpeed = _navigation.MaxSpeed;
            //_animator.SetFloat(_animIDMotionSpeed, motionSpeed);
        }

        public void PlayAttack()
        {
            _animator.SetTrigger(_animIDAttack);
        }

        public void AnimSwirlAttackImpact() // Animation event
        {
            _attack.DoAttack();
        }

        public void AnimSwirlAttackCompleted() // Animation event
        {
            _attack.CompleteAttack();
        }

        public void AnimSlash() // Animation event
        {
            _attack.DoAttack();
        }

        public void AnimSlashDone() // Animation event
        {
            _attack.CompleteAttack();
        }

        public void CancelAttack()
        {
            _animator.ResetTrigger(_animIDAttack);
        }
    }
}