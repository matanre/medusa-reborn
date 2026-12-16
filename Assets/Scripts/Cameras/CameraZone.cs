
namespace Assets.Scripts.Cameras
{
    using UnityEngine;
    using Unity.Cinemachine;

    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(GizmoIndicator))]
    public class CameraZone : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera zoneCamera;
        [SerializeField] private CinemachineCamera defaultCamera;

        [SerializeField] private int activePriority = 10;
        [SerializeField] private int inactivePriority = 0;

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

            if (defaultCamera != null)
                defaultCamera.Priority = activePriority;
        }
    }
}
