using System.Collections;
using Assets.Scripts.Player;
using UnityEngine;

namespace Assets.Scripts.Interactables
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(FallDetector))]
    public class PushableRespawn : MonoBehaviour
    {
        [Header("Respawn Settings")]
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private float respawnHeight = 5f;

        [Header("Respawn Safety")]
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private Vector3 safetyCheckSize = new Vector3(1.5f, 7f, 1.5f);
        [SerializeField] private float safetyCheckInterval = 0.1f;

        private bool _isRespawning;

        private Rigidbody _rb;
        private FallDetector _fallDetector;

        private Vector3 _initialPosition;
        private Quaternion _initialRotation;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _fallDetector = GetComponent<FallDetector>();

            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
        }

        private void OnEnable()
        {
            _fallDetector.OnFallDetected += Respawn;
        }

        private void OnDisable()
        {
            _fallDetector.OnFallDetected -= Respawn;
        }

        public void Respawn()
        {
            if (_isRespawning)
                return;

            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            _isRespawning = true;

            Vector3 position = respawnPoint != null
                ? respawnPoint.position
                : _initialPosition + Vector3.up * respawnHeight;

            Quaternion rotation = respawnPoint != null
                ? respawnPoint.rotation
                : _initialRotation;

            // Wait until Medusa is out of the way.
            while (IsPlayerInRespawnArea(position))
            {
                yield return new WaitForSeconds(safetyCheckInterval);
            }

            if (!_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            var pushable = GetComponent<PushableObject>();
            if (pushable != null) pushable.ResetAndSettle();

            _rb.position = position;
            _rb.rotation = rotation;
            _isRespawning = false;
        }

        private bool IsPlayerInRespawnArea(Vector3 spawnPosition)
        {
            Vector3 center = spawnPosition -
                Vector3.up * (respawnHeight * 0.5f);

            return Physics.CheckBox(
                center,
                safetyCheckSize * 0.5f,
                Quaternion.identity,
                playerLayer,
                QueryTriggerInteraction.Ignore
            );
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 position = respawnPoint != null
                ? respawnPoint.position
                : (Application.isPlaying
                    ? _initialPosition
                    : transform.position) + Vector3.up * respawnHeight;

            Vector3 center = position -
                Vector3.up * (respawnHeight * 0.5f);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(center, safetyCheckSize);
        }

        //public void Respawn()
        //{
        //    Vector3 position = respawnPoint != null
        //        ? respawnPoint.position
        //        : _initialPosition + Vector3.up * respawnHeight;

        //    Quaternion rotation = respawnPoint != null
        //        ? respawnPoint.rotation
        //        : _initialRotation;

        //    if (!_rb.isKinematic)
        //    {
        //        _rb.linearVelocity = Vector3.zero;
        //        _rb.angularVelocity = Vector3.zero;
        //    }

        //    _rb.position = position;
        //    _rb.rotation = rotation;
        //}
    }
}