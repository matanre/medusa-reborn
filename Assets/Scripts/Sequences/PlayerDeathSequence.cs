using UnityEngine;
using Assets.Scripts.Checkpoints;
using Unity.Cinemachine;
using Assets.Scripts.Player;
using System.Collections;
using Assets.Scripts.Cameras;
using System;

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
        private PlayerController _playerController;
        private Coroutine _deathRoutine;

        private void Awake()
        {
            if (player == null)
            {
                Debug.LogError("Death Sequence missing player ref.");
                return;
            }

            _playerAnimation = player.GetComponent<PlayerAnimationController>();
            _playerController = player.GetComponent<PlayerController>();
        }

        public void Play()
        {
            if (_deathRoutine != null)
                return;

            float waitTime = Mathf.Max(0f,
                cutsceneRuntimeInSeconds -
                checkpointMgr.blackScreenDuration * 2f);

            _deathRoutine = StartCoroutine(DeathRoutine(waitTime));
        }

        private IEnumerator DeathRoutine(float holdDuration)
        {
            _playerAnimation.OnDeath();
            _playerController.Die();

            yield return mainCamera.WaitForCamera(
                deathCamera,
                holdDuration,
                cutsceneRuntimeInSeconds);

            checkpointMgr.Respawn();

            if (checkpointMgr.IsRespawning)
            {
                yield return new WaitUntil(() => !checkpointMgr.IsRespawning);
            }

            _deathRoutine = null;
        }
    }
}