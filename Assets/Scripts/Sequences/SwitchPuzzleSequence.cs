using System.Collections;
using Assets.Scripts.Cameras;
using Assets.Scripts.Interactables;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts.Sequences
{
    public class SwitchPuzzleSequence : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DoorController door;
        [SerializeField] private PlayerInput playerInput;

        [Header("Cameras")]
        [SerializeField] private CinemachineCamera gameplayCamera;
        //[SerializeField] private CinemachineCamera switchCamera;
        [SerializeField] private CinemachineCamera doorCamera;
        [SerializeField] private CinemachineBrain brain;

        //[Header("Switch Animation")]
        //[SerializeField] private Transform pressedPart;
        //[SerializeField] private float pressDistance = 0.15f;
        //[SerializeField] private float pressDuration = 0.3f;

        [Header("Sequence Timing")]
        [SerializeField] private float switchHoldDuration = 1.5f;
        [SerializeField] private float doorOpenDuration = 4f;
        [SerializeField] private float timeoutInSeconds = 2f;

        //private Vector3 originalPartPosition;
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

            Debug.Log("DOOR OPEN START");
            
            // Open the door and blend to its camera, then switch back
            door.Open();
            yield return brain.WaitForCamera(doorCamera, switchHoldDuration + doorOpenDuration, timeoutInSeconds);

            Debug.Log("Door camera blended END");           
            Debug.Log("DOOR OPEN OVER");

            // Blend back to the gameplay camera
            yield return brain.WaitForCamera(gameplayCamera, 0f, timeoutInSeconds, false);

            Debug.Log("INPUT ENABLED");
            playerInput.ActivateInput();
        }
    }
}