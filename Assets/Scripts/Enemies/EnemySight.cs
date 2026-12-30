using System;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace Assets.Scripts.Enemies
{
    [RequireComponent(typeof(FieldOfView))]
    public partial class EnemySight : MonoBehaviour
    {
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private LayerMask obstacleLayer;

        private FieldOfView _fov;
        public FieldOfView FoV
        {
            get
            {
                if (_fov == null)
                    _fov = GetComponent<FieldOfView>();

                return _fov;
            }
        }

        /// <summary>
        /// A simple 3-step check:
        /// 1. Distance Check - Is the player close enough to even be considered?
        /// 2. Angle Check - Is the player standing inside the forward view cone?
        /// 3. Line of Sight Check - Are there no obstacles in the way between the enemy and the player?
        /// </summary>
        /// <returns>TRUE if all 3 checks are correct, FALSE otherwise.</returns>
        public bool CanSeePlayer(out Transform playerTransform)
        {
            playerTransform = null;

            // 1. Distance check
            Collider[] targetsInRadius = Physics.OverlapSphere(FoV.Position, FoV.Distance, playerLayer);

            Collider playerCollider = targetsInRadius.Where(t => t.CompareTag("Player")).FirstOrDefault();

            if (playerCollider == null)
                return false;

            playerTransform = playerCollider.transform;
            Vector3 playerPosition = playerTransform.position;
            Vector3 dirToTarget = (playerPosition - FoV.Position).normalized;

            // 2. Angle check
            if (Vector3.Angle(FoV.Forward, dirToTarget) < FoV.Angle / 2f)
            {
                float distToTarget = Vector3.Distance(FoV.Position, playerPosition);

                // 3. Line of Sight (Raycast) check
                if (!Physics.Raycast(FoV.Position, dirToTarget, distToTarget, obstacleLayer))
                {
                    return true; // Player is visible!
                }
            }

            return false;
        }

        private void OnDrawGizmos()
        {
            if (FoV == null)
                return;

            Gizmos.color = Color.yellow;
            //Gizmos.DrawWireSphere(fov.Position, fov.Distance);

            Vector3 leftDir = Quaternion.Euler(0, -FoV.Angle / 2f, 0) * FoV.Forward;
            Vector3 rightDir = Quaternion.Euler(0, FoV.Angle / 2f, 0) * FoV.Forward;

            Gizmos.DrawRay(FoV.Position, leftDir * FoV.Distance);
            Gizmos.DrawRay(FoV.Position, rightDir * FoV.Distance);
            Gizmos.DrawRay(FoV.Position, FoV.Forward * FoV.Distance);
        }
    }
}