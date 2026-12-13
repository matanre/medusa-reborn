using Assets.Scripts.Checkpoints;
using UnityEngine;

namespace Assets.Scripts.Player
{
    public class FallDetector : MonoBehaviour
    {
        [SerializeField] private CheckpointManager checkpointManager;
        [SerializeField] private float deathY = -10f;

        private void Update()
        {
            if (transform.position.y < deathY)
            {
                checkpointManager.Respawn();
            }
        }
    }
}