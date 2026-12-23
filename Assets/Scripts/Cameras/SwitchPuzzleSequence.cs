using System.Collections;
using Assets.Scripts.Interactables;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts.Cameras
{
    public class SwitchPuzzleSequence : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DoorController door;
        [SerializeField] private PlayerInput playerInput;

        [Header("Cameras")]
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private CinemachineCamera switchCamera;
        [SerializeField] private CinemachineCamera doorCamera;
        [SerializeField] private CinemachineBrain brain;

        //[Header("Switch Animation")]
        //[SerializeField] private Transform pressedPart;
        //[SerializeField] private float pressDistance = 0.15f;
        //[SerializeField] private float pressDuration = 0.3f;

        [Header("Sequence Timing")]
        [SerializeField] private float switchHoldDuration = 1.5f;
        [SerializeField] private float doorOpenDuration = 4f;

        private Vector3 originalPartPosition;
        private bool hasPlayed;

        //private void Awake()
        //{
        //    originalPartPosition = pressedPart.localPosition;
        //}

        public void Play()
        {
            if (hasPlayed)
            {
                door.Open();
                return;
            }

            hasPlayed = true;
            StartCoroutine(PlaySequence());
        }

        private IEnumerator PlaySequence()
        {
            Debug.Log("INPUT DISABLED");
            playerInput.DeactivateInput();

            // 1. Focus the camera on the switch.
            gameplayCamera.Priority.Value = 10;
            switchCamera.Priority.Value = 20;
            doorCamera.Priority.Value = 0;

            // 2. Press the switch.
            //yield return MoveSwitchPart(originalPartPosition - Vector3.up * pressDistance);

            yield return WaitForCamera(switchCamera);

            yield return new WaitForSeconds(switchHoldDuration);

            // 3. Shift to the door and open it during the camera blend.
            switchCamera.Priority.Value = 0;
            doorCamera.Priority.Value = 20;

            door.Open();

            //yield return WaitForCamera(doorCamera);
            Debug.Log("DOOR OPEN");
            yield return new WaitForSeconds(doorOpenDuration);
            Debug.Log("DOOR OPEN OVER");

            // 4. Return to gameplay.
            doorCamera.Priority.Value = 0;
            gameplayCamera.Priority.Value = 10;

            yield return WaitForCamera(gameplayCamera);

            Debug.Log("INPUT ENABLED");
            playerInput.ActivateInput();
        }

        //private IEnumerator MoveSwitchPart(Vector3 targetPosition)
        //{
        //    Vector3 startPosition = pressedPart.localPosition;
        //    float elapsed = 0f;

        //    while (elapsed < pressDuration)
        //    {
        //        elapsed += Time.deltaTime;

        //        float t = Mathf.Clamp01(elapsed / pressDuration);
        //        t = Mathf.SmoothStep(0f, 1f, t);

        //        pressedPart.localPosition =
        //            Vector3.Lerp(startPosition, targetPosition, t);

        //        yield return null;
        //    }

        //    pressedPart.localPosition = targetPosition;
        //}

        private IEnumerator WaitForCamera(CinemachineCamera targetCamera)
        {
            yield return null;

#pragma warning disable CS0252 // Possible unintended reference comparison; left hand side needs cast
            while (brain.ActiveVirtualCamera != targetCamera || brain.IsBlending)
                yield return null;
#pragma warning restore CS0252 // Possible unintended reference comparison; left hand side needs cast
        }
    }

}