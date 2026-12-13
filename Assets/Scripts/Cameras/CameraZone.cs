namespace Assets.Scripts.Cameras
{
    using UnityEngine;
    using Unity.Cinemachine;

    [RequireComponent(typeof(BoxCollider))]
    public class CameraZone : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera zoneCamera;
        [SerializeField] private int activePriority = 10;
        [SerializeField] private int inactivePriority = 0;

        [Header("Debug")]
        public Color gizmoColor = Color.mediumPurple * new Color(1, 1, 1, 0.2f);

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            zoneCamera.Priority = activePriority;
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            zoneCamera.Priority = inactivePriority;
        }


        // Automatically draws this zone's collider gizmo in the Scene view
        private void OnDrawGizmos()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Color wireColor = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);

                if (col is BoxCollider box)
                {
                    Gizmos.color = gizmoColor;
                    Gizmos.DrawCube(box.center, box.size);
                    Gizmos.color = wireColor;
                    Gizmos.DrawWireCube(box.center, box.size);
                }
                else if (col is SphereCollider sphere)
                {
                    Gizmos.color = gizmoColor;
                    Gizmos.DrawSphere(sphere.center, sphere.radius);
                    Gizmos.color = wireColor;
                    Gizmos.DrawWireSphere(sphere.center, sphere.radius);
                }
            }
        }
    }
}