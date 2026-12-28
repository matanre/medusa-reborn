
namespace Assets.Scripts.Cameras
{
    using UnityEngine;
    using Unity.Cinemachine;

    public enum CamZoneType
    {
        Both = 0, OnlyEnter, OnlyExit
    }

    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(GizmoIndicator))]
    public class CameraZone : MonoBehaviour
    {
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineCamera zoneCamera;
        [SerializeField] private CinemachineCamera defaultCamera;

        [SerializeField] private int activePriority = 10;
        [SerializeField] private int inactivePriority = 0;

        [SerializeField] private CamZoneType zoneType = CamZoneType.Both;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Awake()
        {
            if (brain == null)
            {
                var mainCam = GameObject.Find("Main Camera");
                brain = mainCam.GetComponent<CinemachineBrain>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (zoneType == CamZoneType.OnlyExit)
                return;

            if (!other.CompareTag("Player"))
                return;

            var activeCam = brain.ActiveVirtualCamera as CinemachineCamera;
            if (activeCam != defaultCamera)
            {
                //Debug.LogWarning(
                //    $"{name}: about to switch from camera {activeCam.name} to {zoneCamera.name}," +
                //    $"\n but the default camera is set to {defaultCamera.name}.");
            }

            activeCam.Priority = inactivePriority;
            defaultCamera.Priority = inactivePriority;
            zoneCamera.Priority = activePriority;
        }

        private void OnTriggerExit(Collider other)
        {
            if (zoneType == CamZoneType.OnlyEnter)
                return;

            if (!other.CompareTag("Player"))
                return;

            zoneCamera.Priority = inactivePriority;

            if (defaultCamera != null)
                defaultCamera.Priority = activePriority;
        }
    }
}
