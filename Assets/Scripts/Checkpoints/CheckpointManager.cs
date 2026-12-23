using System.Collections;
using Assets.Scripts.Player;
using UnityEngine;

namespace Assets.Scripts.Checkpoints
{
    public class CheckpointManager : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private ScreenFader screenFader;
        [SerializeField] private Transform startingCheckpoint;
        [SerializeField] private float blackScreenDuration = 0.3f;

        private FallDetector _fallDetector;

        private Transform _activeCheckpoint;
        private CharacterController _characterController;
        private bool _isRespawning;

        private void Awake()
        {
            _activeCheckpoint = startingCheckpoint;
            _characterController = player.GetComponent<CharacterController>();
            _fallDetector = player.GetComponent<FallDetector>();
        }

        public void SetCheckpoint(Transform checkpoint)
        {
            if (_isRespawning || checkpoint == null)
                return;

            _activeCheckpoint = checkpoint;
        }

        public void Respawn()
        {
            if (_isRespawning || _activeCheckpoint == null)
                return;

            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            _isRespawning = true;

            yield return screenFader.FadeOut();

            _characterController.enabled = false;

            player.SetPositionAndRotation(
                _activeCheckpoint.position,
                _activeCheckpoint.rotation
            );

            _characterController.enabled = true;

            yield return new WaitForSecondsRealtime(blackScreenDuration);

            yield return screenFader.FadeIn();

            _isRespawning = false;
        }

        private void OnEnable()
        {
            _fallDetector.OnFallDetected += Respawn;
        }

        private void OnDisable()
        {
            _fallDetector.OnFallDetected -= Respawn;
        }
    }
}