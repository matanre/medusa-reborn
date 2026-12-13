using UnityEngine;
using Unity.Cinemachine;

namespace Assets.Scripts.Cameras
{
    [DisallowMultipleComponent]
    public class CameraRotationLock : CinemachineExtension
    {
        [Header("Rotation Settings")]
        [SerializeField] private bool lockRotation = true;
        [SerializeField] private Vector3 lockedRotation;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            if (!lockRotation)
                return;

            if (stage != CinemachineCore.Stage.Finalize)
                return;

            state.RawOrientation = Quaternion.Euler(lockedRotation);
            state.OrientationCorrection = Quaternion.identity;
        }

        [ContextMenu("Capture Current Rotation")]
        private void CaptureCurrentRotation()
        {
            lockedRotation = transform.eulerAngles;
        }
    }
}