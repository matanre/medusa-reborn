using UnityEngine;
using Unity.Cinemachine;
using System.Collections;

namespace Assets.Scripts.Cameras
{
    public class PuzzleCameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera puzzleCamera;

        [Header("Camera Settings")]
        [SerializeField] private int activePriority = 20;
        [SerializeField] private int inactivePriority = 0;
        [SerializeField] private float holdDuration = 3f;

        private Coroutine _deactivateRoutine;

        public void Activate()
        {
            CancelDeactivation();
            puzzleCamera.Priority = activePriority;
        }

        public void Deactivate()
        {
            CancelDeactivation();
            _deactivateRoutine = StartCoroutine(DelayedDeactivation());
        }

        private IEnumerator DelayedDeactivation()
        {
            yield return new WaitForSeconds(holdDuration);

            puzzleCamera.Priority = inactivePriority;
            _deactivateRoutine = null;
        }

        private void CancelDeactivation()
        {
            if (_deactivateRoutine == null)
                return;

            StopCoroutine(_deactivateRoutine);
            _deactivateRoutine = null;
        }
    }
}