using UnityEngine;
using Unity.Cinemachine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[RequireComponent(typeof(CinemachineBrain))]
public class GlobalCameraBounds : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoxCollider boundsCollider;

    [Header("Constraints")]
    [SerializeField] private bool constrainX = true;
    [SerializeField] private bool constrainY = true;
    [SerializeField] private bool constrainZ = false;

    [Header("Framing")]
    [SerializeField, Min(0.01f)]
    private float referenceDistance = 15f;

    [SerializeField, Min(0f)]
    private float edgePadding = 0.2f;

    private Camera mainCamera;
    private CinemachineBrain brain;

    private void Awake()
    {
        mainCamera = GetComponent<Camera>();
        brain = GetComponent<CinemachineBrain>();
    }

    private void OnEnable()
    {
        CinemachineCore.CameraUpdatedEvent.AddListener(
            OnCameraUpdated
        );
    }

    private void OnDisable()
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(
            OnCameraUpdated
        );
    }

    private void OnCameraUpdated(CinemachineBrain updatedBrain)
    {
        if (updatedBrain != brain || boundsCollider == null)
            return;

        ApplyBounds();
    }

    private void ApplyBounds()
    {
        Bounds bounds = boundsCollider.bounds;

        Vector3 position = transform.position;
        Vector3 forward = transform.forward;

        float halfHeight = mainCamera.orthographic
            ? mainCamera.orthographicSize
            : Mathf.Tan(
                mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad
            ) * referenceDistance;

        float halfWidth = halfHeight * mainCamera.aspect;

        Vector3 right = transform.right * halfWidth;
        Vector3 up = transform.up * halfHeight;

        Vector3 extents = new Vector3(
            Mathf.Abs(right.x) + Mathf.Abs(up.x),
            Mathf.Abs(right.y) + Mathf.Abs(up.y),
            Mathf.Abs(right.z) + Mathf.Abs(up.z)
        );

        Vector3 viewOffset = forward * referenceDistance;
        Vector3 viewCenter = position + viewOffset;

        if (constrainX)
        {
            viewCenter.x = ClampAxis(
                viewCenter.x,
                bounds.min.x + extents.x + edgePadding,
                bounds.max.x - extents.x - edgePadding
            );
        }

        if (constrainY)
        {
            viewCenter.y = ClampAxis(
                viewCenter.y,
                bounds.min.y + extents.y + edgePadding,
                bounds.max.y - extents.y - edgePadding
            );
        }

        position = viewCenter - viewOffset;

        if (constrainZ)
        {
            position.z = Mathf.Clamp(
                position.z,
                bounds.min.z,
                bounds.max.z
            );
        }

        transform.position = position;
    }

    private static float ClampAxis(
        float value, float min, float max)
    {
        if (min > max)
            return (min + max) * 0.5f;

        return Mathf.Clamp(value, min, max);
    }

    public void SetBounds(BoxCollider newBounds)
    {
        boundsCollider = newBounds;
    }

    public void ClearBounds()
    {
        boundsCollider = null;
    }
}