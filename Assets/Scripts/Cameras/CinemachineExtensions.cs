using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Assets.Scripts.Cameras
{
    public static class CinemachineExtensions
    {
        public static IEnumerator WaitForCamera(this CinemachineBrain brain,
            CinemachineCamera targetCamera,
            float camHoldDuration,
            float timeoutInSeconds,
            bool switchBackToPrevCam = true,
            int activePriority = 20,
            int inactivePriority = 0)
        {
            CinemachineCamera previousCamera = brain.SwitchCameraPriority(targetCamera, activePriority, inactivePriority);

            yield return null;

            float cameraTimeout = timeoutInSeconds;
            float elapsed = 0f;

            while (brain.ActiveVirtualCamera != (ICinemachineCamera)targetCamera
                   || brain.IsBlending)
            {
                elapsed += Time.unscaledDeltaTime;

                if (elapsed >= cameraTimeout)
                {
                    Debug.LogWarning($"Camera timeout: {targetCamera.Name}");
                    yield break;
                }

                yield return null;
            }

            float remainingTime = cameraTimeout - elapsed;
            float holdTime = Mathf.Min(camHoldDuration, remainingTime);

            if (holdTime > 0f)
                yield return new WaitForSecondsRealtime(holdTime);

            if (switchBackToPrevCam)
            {
                brain.SwitchCameraPriority(previousCamera, activePriority, inactivePriority);
            }
        }

        public static CinemachineCamera SwitchCameraPriority(this CinemachineBrain brain,
            CinemachineCamera targetCamera, int activePriority, int inactivePriority)
        {
            CinemachineCamera activeCamera = (CinemachineCamera)brain.ActiveVirtualCamera;
            
            if (activeCamera != null)
                activeCamera.Priority.Value = inactivePriority;
            targetCamera.Priority.Value = activePriority;
            
            return activeCamera;
        }
    }
}