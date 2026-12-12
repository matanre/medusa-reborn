using System.Collections;
using Assets.Scripts.Interactables;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Cameras
{
    public class PuzzleCutscene : MonoBehaviour
    {
        [Header("Primary Camera")]
        [SerializeField] private CinemachineCamera puzzleCamera;
        [SerializeField] private CinemachineBrain cameraBrain;
        [SerializeField] private int activePriority = 20;

        [SerializeField, Min(0f)]
        private float holdDuration = 2f;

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

        public void Play()
        {
            if (IsPlaying || puzzleCamera == null || cameraBrain == null)
                return;

            StartCoroutine(PlaySequence());
        }

        private IEnumerator PlaySequence()
        {
            IsPlaying = true;

            int originalPriority = puzzleCamera.Priority.Value;

            onCutsceneStarted.Invoke();

            // Primary shot: rotating gallery.
            puzzleCamera.Priority = activePriority;

            yield return WaitForCameraBlend();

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
            yield return WaitForCameraBlend();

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

            yield return WaitForCameraBlend();

            // Open the door once the camera is focused on it.
            onCompletionShotStarted.Invoke();

            yield return new WaitForSeconds(completionHoldDuration);

            completionCamera.Priority = originalPriority;
        }

        private IEnumerator WaitForCameraBlend()
        {
            yield return null;

            yield return new WaitUntil(
                () => !cameraBrain.IsBlending
            );
        }
    }
}