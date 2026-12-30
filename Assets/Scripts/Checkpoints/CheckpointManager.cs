using System.Collections;
using Assets.Scripts.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Checkpoints
{
    public class CheckpointManager : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private ScreenFader screenFader;
        [SerializeField] private Transform startingCheckpoint;
        [SerializeField] public float blackScreenDuration = 0.3f;

        [Header("Events")]
        [Tooltip("Called after teleporting the player to the checkpoint, while the screen is still black.")]
        [SerializeField] private UnityEvent onPlayerRespawned = new();

        [Tooltip("Called after the fade-in completes, when player control can be restored.")]
        [SerializeField] private UnityEvent onRespawnCompleted = new();

        private FallDetector _fallDetector;

        private Transform _activeCheckpoint;
        private CharacterController _characterController;

        public bool IsRespawning => _isRespawning;
        private bool _isRespawning;

        void Awake()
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

            onPlayerRespawned.Invoke();

            yield return new WaitForSecondsRealtime(blackScreenDuration);

            yield return screenFader.FadeIn();

            _isRespawning = false;
            onRespawnCompleted.Invoke();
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