namespace Assets.Scripts.Sequences
{
    using System.Collections;
    using Assets.Scripts.Player;
    using Unity.Cinemachine;
    using UnityEngine;
    using UnityEngine.Events;

    public class IntroCutscene : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private CinemachineCamera closeupCamera;
        [SerializeField] private int inactivePriority = 0;
        [SerializeField] private int activePriority = 13;
        [SerializeField] private bool blendImmediately = true;
        [SerializeField][Min(0)] private float blendDelayInSeconds = 1f;

        [Header("Events")]
        [SerializeField] private UnityEvent onIntroStarted;
        [SerializeField] private UnityEvent onIntroCompleted;
        [SerializeField] private PlayerInputs player;

        [Header("Debug")]
        [SerializeField] private bool skipIntro;
        [SerializeField] private Animator playerAnimator;

        private static readonly int LocomotionState =
            Animator.StringToHash("Base Layer.Idle Walk Run Blend");

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            closeupCamera.Priority = activePriority;
        }

        private void Start()
        {
            if (skipIntro)
            {
                if (blendImmediately) BlendToGameplayRoutine(0);

                playerAnimator.Play("Base Layer.Idle Walk Run Blend", 0, 0f);
                onIntroCompleted.Invoke();
                return;
            }

            if (blendImmediately) BlendToGameplayRoutine(blendDelayInSeconds);
            IsPlaying = true;
            onIntroStarted.Invoke();
        }

        private void OnEnable()
        {
            player.OnLocomotionStarted += CompleteIntro;
        }

        private void OnDisable()
        {
            player.OnLocomotionStarted -= CompleteIntro;
        }

        internal void BlendToGameplayRoutine(float delay)
        {
            StartCoroutine(BlendToGameplay(delay));
        }

        private IEnumerator BlendToGameplay(float delay)
        {
            yield return new WaitForSeconds(delay);

            closeupCamera.Priority = inactivePriority;
        }

        public void CompleteIntro()
        {
            if (!IsPlaying)
                return;

            playerAnimator.CrossFadeInFixedTime(LocomotionState, 0.25f);

            if (!blendImmediately) BlendToGameplayRoutine(blendDelayInSeconds);

            IsPlaying = false;
            onIntroCompleted.Invoke();
        }
    }
}