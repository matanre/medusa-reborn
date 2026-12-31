
using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Assets.Scripts.Player
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class PlayerController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 2.0f;

        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 5.335f;

        [Tooltip("How fast the character turns to face movement direction")]
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;

        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        [Space(10)]
        [Tooltip("The height the character can jump")]
        public float JumpHeight = 1.2f;

        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.50f;

        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;

        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;

        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.28f;

        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;

        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 70.0f;

        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -30.0f;

        [Tooltip("Additional degrees to override the camera. Useful for fine tuning camera position when locked")]
        public float CameraAngleOverride = 0.0f;

        [Tooltip("For locking the camera position on all axis")]
        public bool LockCameraPosition = false;

        // Cinemachine
        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;

        // Player
        private float _speed;
        private float _targetRotation = 0.0f;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = -53.0f;

        // Timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        private PlayerPushBehavior _pushBehavior;
        private PlayerCrawlBehavior _crawlBehavior;
        private GazeBehavior _gazeBehavior;
        private PlayerAnimationController _animationCtrl;

        public float TargetSpeed { get; private set; }
        public float MotionSpeed { get; private set; }
        public bool IsJumping { get; private set; }
        public bool IsFreeFalling { get; private set; }
        public bool IsDead { get; private set; }

        public bool IsPushing => _pushBehavior != null && !IsDead &&
            _pushBehavior.isActiveAndEnabled && _pushBehavior.IsPushing;

        public bool CanPush => Grounded && !IsDead && !IsCrawling && !_input.sprint;

        public bool IsCrawling => _crawlBehavior != null &&
            !IsDead && _crawlBehavior.IsCrawling;

        public bool CanCrawl => !IsDead && Grounded && !IsPushing && !_input.sprint;

        public bool IsGazeAnimating => !IsDead && (IsGazing || _animationCtrl.IsGazeAnimating);
        public bool IsGazing => !IsDead && _gazeBehavior != null && _gazeBehavior.IsActivated ;
        public bool CanGaze =>
            !IsDead &&
            Grounded &&
            !IsGazeAnimating &&
            _gazeBehavior != null &&
            _gazeBehavior.CanDoGaze &&
            !_input.sprint &&
            !IsCrawling &&
            !IsPushing;

        

#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private CharacterController _controller;
        private PlayerInputs _input;
        private GameObject _mainCamera;

        private const float _threshold = 0.01f;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
                return false;
#endif
            }
        }

        void Awake()
        {
            // Get a reference to our main camera
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        void Start()
        {
            _cinemachineTargetYaw =
                CinemachineCameraTarget.transform.rotation.eulerAngles.y;

            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputs>();
            _pushBehavior = GetComponent<PlayerPushBehavior>();
            _crawlBehavior = GetComponent<PlayerCrawlBehavior>();
            _gazeBehavior = GetComponent<GazeBehavior>();
            _animationCtrl = GetComponent<PlayerAnimationController>();

#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#else
            Debug.LogError("Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            // Reset our timeouts on start
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }

        void Update()
        {
            if (IsDead) return;

            GroundedCheck();

            bool crawlRequested = _input.ConsumeCrawlRequest();
            bool gazeRequested = _input.ConsumeGazeRequest();

            if (gazeRequested)
            {
                //Debug.Log(
                //    $"Gaze requested | " +
                //    $"CanGaze: {CanGaze} | " +
                //    $"CanDoGaze: {_gazeBehavior.CanDoGaze} | " +
                //    $"IsGazing: {IsGazing} | " +
                //    $"IsGazeAnimating: {IsGazeAnimating} | " +
                //    $"Grounded: {Grounded} | " +
                //    $"Pushing: {IsPushing} | " +
                //    $"Sprinting: {_input.sprint} | " +
                //    $"Crawling: {_crawlBehavior.IsCrawling}");

                if (CanGaze)
                {
                    _gazeBehavior.TryActivate();
                }
            }

            if (IsPushing)
            {
                _pushBehavior.TickPush(
                    GetMoveDirection(),
                    Grounded && !_input.sprint
                );

                TargetSpeed = 0f;
                MotionSpeed = 1f;
                _speed = 0f;
                _verticalVelocity = -2f;
                IsJumping = false;
                IsFreeFalling = false;
                return;
            }

            if (crawlRequested && _crawlBehavior != null)
            {
                _crawlBehavior.ToggleCrawl(
                    Grounded,
                    IsPushing,
                    _input.sprint
                );
            }

            if (gazeRequested && CanGaze)
            {
                _gazeBehavior.TryActivate();
            }

            JumpAndGravity();
            Move();
        }

        public void Die()
        {
            SetDead(true);
        }

        public void Revive()
        {
            SetDead(false);
        }

        private void GroundedCheck()
        {
            // Set sphere position, with offset
            Vector3 spherePosition = new Vector3(
                transform.position.x,
                transform.position.y - GroundedOffset,
                transform.position.z
            );

            Grounded = Physics.CheckSphere(
                spherePosition,
                GroundedRadius,
                GroundLayers,
                QueryTriggerInteraction.Ignore
            );
        }

        private void CameraRotation()
        {
            // If there is an input and camera position is not fixed
            if (_input.look.sqrMagnitude >= _threshold &&
                !LockCameraPosition)
            {
                float deltaTimeMultiplier =
                    _input.lookFromTouch ? Time.deltaTime : 1.0f;

                _cinemachineTargetYaw +=
                    _input.look.x * deltaTimeMultiplier;

                _cinemachineTargetPitch +=
                    _input.look.y * deltaTimeMultiplier;
            }

            _cinemachineTargetYaw = ClampAngle(
                _cinemachineTargetYaw,
                float.MinValue,
                float.MaxValue
            );

            _cinemachineTargetPitch = ClampAngle(
                _cinemachineTargetPitch,
                BottomClamp,
                TopClamp
            );

            CinemachineCameraTarget.transform.rotation =
                Quaternion.Euler(
                    _cinemachineTargetPitch + CameraAngleOverride,
                    _cinemachineTargetYaw,
                    0.0f
                );
        }

        private Vector3 GetMoveDirection()
        {
            if (_input.move == Vector2.zero)
                return Vector3.zero;

            Vector3 direction = new Vector3(
                _input.move.x,
                0f,
                _input.move.y
            ).normalized;

            return Quaternion.Euler(
                0f,
                _mainCamera.transform.eulerAngles.y,
                0f
            ) * direction;
        }

        private void Move()
        {
            float targetSpeed = _input.sprint
                ? SprintSpeed
                : MoveSpeed;

            if (IsGazeAnimating)
            {
                _speed = 0f;
                _controller.Move(
                    Vector3.up * _verticalVelocity * Time.deltaTime);

                return;
            }

            if (IsCrawling)
                targetSpeed = MoveSpeed * _crawlBehavior.SpeedMultiplier;

            if (_input.move == Vector2.zero)
                targetSpeed = 0.0f;

            float currentHorizontalSpeed = new Vector3(
                _controller.velocity.x,
                0.0f,
                _controller.velocity.z
            ).magnitude;

            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement
                ? _input.move.magnitude
                : 1f;

            if (currentHorizontalSpeed < targetSpeed - speedOffset ||
                currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                _speed = Mathf.Lerp(
                    currentHorizontalSpeed,
                    targetSpeed * inputMagnitude,
                    Time.deltaTime * SpeedChangeRate
                );

                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            TargetSpeed = targetSpeed;
            MotionSpeed = inputMagnitude;

            Vector3 inputDirection = new Vector3(
                _input.move.x,
                0.0f,
                _input.move.y
            ).normalized;

            if (_input.move != Vector2.zero)
            {
                _targetRotation =
                    Mathf.Atan2(inputDirection.x, inputDirection.z) *
                    Mathf.Rad2Deg +
                    _mainCamera.transform.eulerAngles.y;

                float rotation = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    _targetRotation,
                    ref _rotationVelocity,
                    RotationSmoothTime
                );

                transform.rotation = Quaternion.Euler(
                    0.0f,
                    rotation,
                    0.0f
                );
            }

            Vector3 targetDirection =
                Quaternion.Euler(0.0f, _targetRotation, 0.0f) *
                Vector3.forward;

            if (IsCrawling || IsPushing)
                _speed = Mathf.Min(_speed, targetSpeed);

            if (_pushBehavior != null)
            {
                _pushBehavior.BeginMovement(
                    GetMoveDirection(),
                    CanCrawl && _verticalVelocity <= 0f
                );
            }

            _controller.Move(
                targetDirection.normalized *
                (_speed * Time.deltaTime) +
                new Vector3(0.0f, _verticalVelocity, 0.0f) *
                Time.deltaTime
            );
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimeoutDelta = FallTimeout;

                IsJumping = false;
                IsFreeFalling = false;

                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                if (_input.jump &&
                    _jumpTimeoutDelta <= 0.0f &&
                    !IsPushing &&
                    !IsCrawling)
                {
                    _verticalVelocity =
                        Mathf.Sqrt(JumpHeight * -2f * Gravity);

                    IsJumping = true;
                }

                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                _jumpTimeoutDelta = JumpTimeout;

                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }
                else
                {
                    IsFreeFalling = true;
                }

                _input.jump = false;
            }

            if (_verticalVelocity > _terminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }
        }

        private static float ClampAngle(
            float lfAngle,
            float lfMin,
            float lfMax)
        {
            if (lfAngle < -360f)
                lfAngle += 360f;

            if (lfAngle > 360f)
                lfAngle -= 360f;

            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen =
                new Color(0.0f, 1.0f, 0.0f, 0.35f);

            Color transparentRed =
                new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded)
                Gizmos.color = transparentGreen;
            else
                Gizmos.color = transparentRed;

            Gizmos.DrawSphere(
                new Vector3(
                    transform.position.x,
                    transform.position.y - GroundedOffset,
                    transform.position.z
                ),
                GroundedRadius
            );
        }


        internal void SetDead(bool isDead)
        {
            IsDead = isDead;

            if (isDead)
            {
                RemainStationary();

                _playerInput.DeactivateInput();
            }
            else
            {
                _targetRotation = transform.eulerAngles.y;
                _playerInput.ActivateInput();
            }
        }

        private void RemainStationary()
        {
            _speed = 0f;
            _verticalVelocity = 0f;
            _rotationVelocity = 0f;

            TargetSpeed = 0f;
            MotionSpeed = 1f;

            IsJumping = false;
            IsFreeFalling = false;
        }
    }
}
