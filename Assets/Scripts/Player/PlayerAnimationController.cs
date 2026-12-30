using System.Collections;
using UnityEngine;


namespace Assets.Scripts.Player
{
    [RequireComponent(typeof(Animator), typeof(PlayerController), typeof(CharacterController))]
    public class PlayerAnimationController : MonoBehaviour
    {
        [Header("Animation Audio")]
        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        private Animator _animator;
        private PlayerController _controller;
        private CharacterController _characterController;
        private float _animationBlend;

        private int _animIDSpeed;
        private int _animIDGrounded;
        private int _animIDJump;
        private int _animIDFreeFall;
        private int _animIDMotionSpeed;
        private int _animIDPushing;
        private int _animIDCrawling;
        private int _animIDStoneGaze;
        private int _animIDDead;

        public bool IsGazeAnimating => _animator.GetCurrentAnimatorStateInfo(0).IsTag("Gaze") ||
                                      (_animator.IsInTransition(0) && _animator.GetNextAnimatorStateInfo(0).IsTag("Gaze"));

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _controller = GetComponent<PlayerController>();
            _characterController = GetComponent<CharacterController>();
            AssignAnimationIDs();
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
            _animIDPushing = Animator.StringToHash("Pushing");
            _animIDCrawling = Animator.StringToHash("Crawling");
            _animIDStoneGaze = Animator.StringToHash("Gazing");
            _animIDDead = Animator.StringToHash("Dead");
        }

        [Header("Push Animation")]
        [SerializeField] private string pushStatePath = "Base Layer.Push";

        public bool TryGetPushProgress(out float progress)
        {
            int hash = Animator.StringToHash(pushStatePath);
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            if (_animator.IsInTransition(0))
            {
                var next = _animator.GetNextAnimatorStateInfo(0);
                if (next.fullPathHash == hash) state = next;
            }
            progress = state.normalizedTime;
            return state.fullPathHash == hash;
        }

        public void OnDeath()
        {
            _animator.SetBool(_animIDDead, true);
            _controller.SetDead(true);
        }

        public void OnRevive()
        {
            _animator.SetBool(_animIDDead, false);
            _controller.SetDead(false);
        }

        private void LateUpdate()
        {
            _animationBlend = Mathf.Lerp(_animationBlend, _controller.TargetSpeed,
                Time.deltaTime * _controller.SpeedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            _animator.SetFloat(_animIDSpeed, _animationBlend);
            _animator.SetFloat(_animIDMotionSpeed, _controller.MotionSpeed);
            _animator.SetBool(_animIDGrounded, _controller.Grounded);
            _animator.SetBool(_animIDJump, _controller.IsJumping);
            _animator.SetBool(_animIDFreeFall, _controller.IsFreeFalling);
            _animator.SetBool(_animIDPushing, _controller.IsPushing);
            _animator.SetBool(_animIDCrawling, _controller.IsCrawling);
            _animator.SetBool(_animIDStoneGaze, _controller.IsGazing);
        }

        public void PauseAnimation(float duration)
        {
            StartCoroutine(PauseAnimationRoutine(duration));
        }

        private IEnumerator PauseAnimationRoutine(float duration)
        {
            float previousSpeed = _animator.speed;

            _animator.speed = 0f;

            yield return new WaitForSeconds(duration);

            _animator.speed = previousSpeed;
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight <= 0.5f ||
                FootstepAudioClips == null || FootstepAudioClips.Length == 0) return;

            var clip = FootstepAudioClips[Random.Range(0, FootstepAudioClips.Length)];
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, transform.TransformPoint(_characterController.center), FootstepAudioVolume);
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f && LandingAudioClip != null)
                AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(_characterController.center), FootstepAudioVolume);
        }
    }
}
