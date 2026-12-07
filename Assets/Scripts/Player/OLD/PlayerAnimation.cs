//using UnityEngine;

//[RequireComponent(typeof(PlayerController))]
//public class PlayerAnimation : MonoBehaviour
//{
//    [Header("References")]
//    [Tooltip("If not set, will look for the first Animator comp. in the Player's hierarchy"), SerializeField]
//    private Animator animator;
//    [Tooltip("Lower (absolute) values won't be registered to the animator"), SerializeField]
//    private float verticalSpeedThreshold = 0.01f;

//    private PlayerController _ctrl;
//    private Rigidbody _rb;

//    // Animator parameter hashes
//    private static readonly int SpeedHash = Animator.StringToHash("Speed");
//    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
//    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
//    private static readonly int IsCrouchingHash = Animator.StringToHash("IsCrouching");
//    private static readonly int IsPushingHash = Animator.StringToHash("IsPushing");
//    private static readonly int StoneGazeHash = Animator.StringToHash("StoneGaze");

//    private void Awake()
//    {
//        _ctrl = GetComponent<PlayerController>();
//        _rb = GetComponentInChildren<Rigidbody>();

//        if (animator == null)
//            animator = GetComponentInChildren<Animator>();
//    }

//    private void Update()
//    {
//        if (!CanAnimate() || _rb == null)
//            return;

//        UpdateMovementAnimation();
//        UpdateStateAnimation();
//    }

//    private void UpdateMovementAnimation()
//    {
//        Vector3 velocity = _rb.linearVelocity;

//        // Horizontal movement on both X and Z axes
//        float speed = new Vector2(
//            velocity.x,
//            velocity.z
//        ).magnitude;

//        float yVelocity = velocity.y;

//        // Ignore insignificant vertical movement
//        if (Mathf.Abs(yVelocity) < verticalSpeedThreshold) yVelocity = 0f;

//        animator.SetFloat(SpeedHash, speed);
//        animator.SetFloat(VerticalSpeedHash, yVelocity);
//    }

//    private void UpdateStateAnimation()
//    {
//        animator.SetBool(IsGroundedHash, _ctrl.IsGrounded);
//        animator.SetBool(IsCrouchingHash, _ctrl.IsCrouching);
//        animator.SetBool(IsPushingHash, _ctrl.IsPushing);
//    }

//    public void PlayStoneGaze()
//    {
//        if (CanAnimate())
//            animator.SetTrigger(StoneGazeHash);
//    }

//    private bool CanAnimate()
//    {
//        return animator != null
//            && animator.isActiveAndEnabled
//            && animator.runtimeAnimatorController != null
//            && animator.isInitialized;
//    }
//}