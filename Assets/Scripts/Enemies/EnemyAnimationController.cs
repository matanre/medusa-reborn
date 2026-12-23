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

        private int _animIDSpeed;
        private int _animIDMotionSpeed;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _navigation = GetComponent<EnemyNavigation>();

            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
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
    }
}