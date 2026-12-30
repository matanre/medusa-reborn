using UnityEngine;
using Assets.Scripts.Checkpoints;
using Unity.Cinemachine;
using Assets.Scripts.Player;
using System.Collections;
using Assets.Scripts.Cameras;

namespace Assets.Scripts.Sequences
{
    public class PlayerDeathSequence : MonoBehaviour
    {
        [SerializeField] private float cutsceneRuntimeInSeconds = 5f;
        [SerializeField] private Transform player;
        [SerializeField] private CinemachineBrain mainCamera;
        [SerializeField] private CinemachineCamera deathCamera;
        [SerializeField] private CheckpointManager checkpointMgr;
        
        private PlayerAnimationController _playerAnimation;
        private PlayerInputs _playerInput;

        private void Awake()
        {
            if (player == null)
            {
                Debug.LogError("Death Sequence missing player ref.");
                return;
            }

            _playerAnimation = player.GetComponentInChildren<PlayerAnimationController>();
            _playerInput = player.GetComponentInChildren<PlayerInputs>();
        }

        public void Play()
        {
            // TODO: Death Sound (Here) + Hit Sound (OnPlayerHit)
            // TODO: Disable player input.
            // TODO: Play death animation.
            // TODO: Play death camera sequence.

            // sub fade in and fade out time from total
            float waitTime = cutsceneRuntimeInSeconds - checkpointMgr.blackScreenDuration * 2;

            StartCoroutine(DeathRoutine(waitTime));
        }

        private IEnumerator DeathRoutine(float holdDuration)
        {
            // play death animation
            _playerAnimation.OnDeath();

            // blend into death cam - TODO: check that blends BACK to correct cam
            yield return mainCamera.WaitForCamera(deathCamera, holdDuration, cutsceneRuntimeInSeconds);

            checkpointMgr.Respawn();

            _playerAnimation.OnRevive();
        }
    }
}