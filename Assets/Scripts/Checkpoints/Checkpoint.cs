using UnityEngine;

namespace Assets.Scripts.Checkpoints
{
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(GizmoIndicator))]
    public class Checkpoint : MonoBehaviour
    {
        private Transform _spawnPoint;
        private CheckpointManager _checkpointManager;

        private void Awake()
        {
            _checkpointManager = GetComponentInParent<CheckpointManager>();
            
            var gizmos = GetComponentsInChildren<GizmoIndicator>();
            gizmos[1].gizmoColor = gizmos[0].gizmoColor;

            _spawnPoint = gizmos[1].transform;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            _checkpointManager.SetCheckpoint(_spawnPoint != null ? _spawnPoint : transform);
        }
    }
}