using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Cameras
{
    public class PuzzleCutscene : MonoBehaviour
    {
        [Header("Camera Settings")]
        [SerializeField] private CinemachineCamera puzzleCamera;
        [SerializeField] private CinemachineBrain cameraBrain;
        [SerializeField] private int activePriority = 20;

        [Header("Timing")]
        [SerializeField, Min(0f)]
        private float holdDuration = 2f;

        [Header("Events")]
        [SerializeField] private UnityEvent onCutsceneStarted;
        [SerializeField] private UnityEvent onCutsceneCompleted;

        public bool IsPlaying { get; private set; }

        private int _originalPriority;

        public void Play()
        {
            if (IsPlaying || puzzleCamera == null || cameraBrain == null)
                return;

            StartCoroutine(PlaySequence());
        }

        private IEnumerator PlaySequence()
        {
            IsPlaying = true;

            _originalPriority = puzzleCamera.Priority.Value;

            // Lock player controls.
            onCutsceneStarted.Invoke();

            // Switch to puzzle camera.
            puzzleCamera.Priority = activePriority;

            // Allow Cinemachine to process the priority change.
            yield return null;

            // Wait for the camera transition.
            yield return new WaitUntil(() => !cameraBrain.IsBlending);

            // Hold the shot.
            yield return new WaitForSeconds(holdDuration);

            // Return to the player camera.
            puzzleCamera.Priority = _originalPriority;

            yield return null;

            yield return new WaitUntil(() => !cameraBrain.IsBlending);

            // Restore player controls.
            IsPlaying = false;
            onCutsceneCompleted.Invoke();
        }
    }
}