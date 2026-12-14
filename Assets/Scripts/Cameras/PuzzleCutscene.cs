using System.Collections;
using Assets.Scripts.Interactables;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Cameras
{
    using UnityEngine;
    using UnityEngine.Events;

    public class PuzzleCutscene : MonoBehaviour
    {
        [Header("Primary Camera")]
        [SerializeField] private CinemachineCamera puzzleCamera;
        [SerializeField] private CinemachineBrain cameraBrain;
        [SerializeField] private int activePriority = 20;

        [SerializeField, Min(0f)]
        private float holdDuration = 2f;

        [Header("Trigger Settings")]
        [SerializeField, Min(0)]
        private int initialCutsceneCount = 2;
        [SerializeField, Min(1)]
        private int triggersCountTillCompletion = 7;

        [Header("Optional Completion Cutscene")]
        [SerializeField] private PushableDestination destination;
        [SerializeField] private CinemachineCamera completionCamera;

        [SerializeField, Min(0f)]
        private float completionHoldDuration = 3f;

        [Header("Events")]
        [SerializeField] private UnityEvent onCutsceneStarted;
        [SerializeField] private UnityEvent onCompletionShotStarted;
        [SerializeField] private UnityEvent onCutsceneCompleted;

        public bool IsPlaying { get; private set; }

        private bool _completionPlayed;

        private int _triggerCount;

        public void Play()
        {
            if (IsPlaying || puzzleCamera == null || cameraBrain == null)
                return;

            _triggerCount++;

            bool isInitialShot = _triggerCount <= initialCutsceneCount;
            bool isFinalShot = _triggerCount == triggersCountTillCompletion;

            if (isInitialShot || isFinalShot)
            {
                StartCoroutine(PlaySequence());
            }
        }

        //private IEnumerator CheckAndPlay()
        //{
        //    // Allow physics to process the destination trigger.
        //    yield return new WaitForFixedUpdate();
        //    yield return null;

        //    if (IsPlaying)
        //        yield break;

        //    bool isInitialShot = _triggerCount <= initialCutsceneCount;

        //    if (isInitialShot || ShouldPlayCompletion())
        //    {
        //        yield return PlaySequence();
        //    }
        //}

        private IEnumerator PlaySequence()
        {
            ICinemachineCamera originalCamera = cameraBrain.ActiveVirtualCamera;
            IsPlaying = true;

            int originalPriority = puzzleCamera.Priority.Value;

            onCutsceneStarted.Invoke();

            // Primary shot: rotating gallery.
            puzzleCamera.Priority = activePriority;

            yield return WaitForCameraBlend(puzzleCamera);

            yield return new WaitForSeconds(holdDuration);

            // Optional second shot: opening door.
            if (ShouldPlayCompletion())
            {
                yield return PlayCompletionShot(originalPriority);
            }
            else
            {
                puzzleCamera.Priority = originalPriority;
            }

            // Return to the normal player camera.
            yield return WaitForCameraBlend(originalCamera);

            IsPlaying = false;

            onCutsceneCompleted.Invoke();
        }

        private bool ShouldPlayCompletion()
        {
            return !_completionPlayed &&
                   destination != null &&
                   destination.IsReached &&
                   completionCamera != null;
        }

        private IEnumerator PlayCompletionShot(int puzzleOriginalPriority)
        {
            _completionPlayed = true;

            int originalPriority = completionCamera.Priority.Value;

            // Switch directly from gallery to door.
            completionCamera.Priority = activePriority + 1;
            puzzleCamera.Priority = puzzleOriginalPriority;

            yield return WaitForCameraBlend(completionCamera);

            // Open the door once the camera is focused on it.
            onCompletionShotStarted.Invoke();

            yield return new WaitForSeconds(completionHoldDuration);

            completionCamera.Priority = originalPriority;
        }

        private IEnumerator WaitForCameraBlend(ICinemachineCamera targetCamera)
        {
            yield return new WaitUntil(() =>
                ReferenceEquals(cameraBrain.ActiveVirtualCamera, targetCamera) && !cameraBrain.IsBlending
            );
        }
    }
}