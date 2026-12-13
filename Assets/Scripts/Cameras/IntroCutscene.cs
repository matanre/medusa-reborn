namespace Assets.Scripts.Cameras
{
    using UnityEngine;
    using UnityEngine.Events;
    using Unity.Cinemachine;
    using System.Collections;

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

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            closeupCamera.Priority = activePriority;
        }

        private void Start()
        {
            IsPlaying = true;
            onIntroStarted.Invoke();

            if (blendImmediately) BlendToGameplayRoutine();
        }

        internal void BlendToGameplayRoutine()
        {
            StartCoroutine(BlendToGameplay());
        }

        private IEnumerator BlendToGameplay()
        {
            yield return new WaitForSeconds(blendDelayInSeconds);

            closeupCamera.Priority = inactivePriority;
        }

        public void CompleteIntro()
        {
            if (!IsPlaying)
                return;

            if (!blendImmediately) BlendToGameplayRoutine();

            IsPlaying = false;
            onIntroCompleted.Invoke();
        }
    }
}