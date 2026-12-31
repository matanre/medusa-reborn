using UnityEngine;

namespace Assets.Scripts.General.Platforming
{
    public class OneWayPlatform : MonoBehaviour
    {
        [SerializeField] private Collider platformCollider;
        [SerializeField] private CharacterController player;
        [SerializeField] private float tolerance = 0.05f;

        private void Update()
        {
            float playerBottom = player.bounds.min.y;
            float platformTop = platformCollider.bounds.max.y;

            bool isAbove =
                playerBottom >= platformTop - tolerance;

            bool isAscending = player.velocity.y > 0.01f;

            bool shouldIgnore = !isAbove || isAscending;

            Physics.IgnoreCollision(
                player,
                platformCollider,
                shouldIgnore
            );
        }
    }
}