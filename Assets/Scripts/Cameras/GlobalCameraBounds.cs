using UnityEngine;
using Unity.Cinemachine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[RequireComponent(typeof(CinemachineBrain))]
public class GlobalCameraBounds : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoxCollider boundsCollider;
    [SerializeField] private CinemachineCamera[] constrainedCameras;

    [Header("Constraints")]
    [SerializeField] private bool constrainX = false;
    [SerializeField] private bool constrainY = false;
    [SerializeField] private bool constrainZ = true;

    [Header("Runtime Control")]
    [SerializeField] private bool boundsEnabled = false;

    private bool pendingEnable;
    private CinemachineBrain brain;

    private void Awake()
    {
        brain = GetComponent<CinemachineBrain>();
    }

    private void OnEnable()
    {
        CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
    }

    private void OnDisable()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
    }

    private void OnCameraUpdated(CinemachineBrain updatedBrain)
    {
        if (updatedBrain != brain)
            return;

        if (brain.IsBlending)
            return;

        if (!IsConstrainedCamera())
            return;

        if (pendingEnable)
        {
            boundsEnabled = true;
            pendingEnable = false;
        }

        if (!boundsEnabled || boundsCollider == null)
            return;

        ApplyBounds();
    }

    private bool IsConstrainedCamera()
    {
        if (constrainedCameras == null)
            return false;

        foreach (CinemachineCamera camera in constrainedCameras)
        {
#pragma warning disable CS0252 // Possible unintended reference comparison; left hand side needs cast
            if (camera != null &&
                brain.ActiveVirtualCamera == camera)
            {
                return true;
            }
#pragma warning restore CS0252 // Possible unintended reference comparison; left hand side needs cast
        }

        return false;
    }

    private void ApplyBounds()
    {
        Bounds bounds = boundsCollider.bounds;
        Vector3 position = transform.position;

        if (constrainX)
            position.x = Mathf.Clamp(
                position.x, bounds.min.x, bounds.max.x);

        if (constrainY)
            position.y = Mathf.Clamp(
                position.y, bounds.min.y, bounds.max.y);

        if (constrainZ)
            position.z = Mathf.Clamp(
                position.z, bounds.min.z, bounds.max.z);

        transform.position = position;
    }

    public void SetBounds(BoxCollider newBounds)
    {
        boundsCollider = newBounds;
    }

    public void ClearBounds()
    {
        boundsCollider = null;
    }

    public void DisableBounds()
    {
        boundsEnabled = false;
        pendingEnable = false;
    }

    public void EnableBounds()
    {
        pendingEnable = true;
    }
}