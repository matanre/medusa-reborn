using System.Linq;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody))]
public class PushableObject : MonoBehaviour
{
    private Rigidbody _body;
    private BoxCollider _box;
    private Object _owner;

    [SerializeField] private bool restrictToXAxis = true;
    [SerializeField, Min(0.001f)] private float clearance = 0.02f;

    [Header("Events")]
    [SerializeField] private UnityEvent onPushCompleted = new();

    public void NotifyPushCompleted()
    {
        onPushCompleted.Invoke();
    }

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _box = GetComponentsInChildren<BoxCollider>().Where(box => box.CompareTag("Pushable")).FirstOrDefault();
        _body.isKinematic = true;
        _body.useGravity = false;
        _body.interpolation = RigidbodyInterpolation.None;
    }

    public Vector3 Position => _body.position;

    /// <summary>
    /// Can I take control of the Push-Object and move it this distance in this direction?
    /// </summary>
    /// <param name="owner">The object in hierarchy to take control of the PushObj</param>
    /// <param name="direction">Direction to move</param>
    /// <param name="distance">Distance to move</param>
    /// <param name="player">The player initiating the move</param>
    /// <returns>True if the block is available, the entire movement path and destination are both clear. Otherwise false.</returns>
    public bool TryReserve(Object owner, Vector3 direction, float distance, Transform player, LayerMask obstacleLayers)
    {
        if (_owner != null)
        {
            Debug.LogWarning($"Block already reserved by: {_owner}");
            return false;
        }

        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("PushableObject is disabled");
            return false;
        }

        if (restrictToXAxis && Mathf.Abs(direction.x) < 0.99f)
        {
            Debug.LogWarning($"Invalid push direction: {direction}");
            return false;
        }

        Vector3 scale = transform.lossyScale;
        Vector3 half = Vector3.Scale(_box.size * 0.5f,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        half = Vector3.Max(half - Vector3.one * clearance, Vector3.one * 0.001f);
        Vector3 center = transform.TransformPoint(_box.center);

        // MOVEMENT PATH CHECK
        foreach (RaycastHit hit in Physics.BoxCastAll(center, half, direction,
                     transform.rotation, distance, obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.attachedRigidbody == _body || hit.transform.IsChildOf(player)) continue;
            return false;
        }

        // DESTINATION CLEAR CHECK
        foreach (Collider hit in Physics.OverlapBox(center + direction * distance, half,
                     transform.rotation, obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.attachedRigidbody == _body || hit.transform.IsChildOf(player)) continue;
            return false;
        }

        _owner = owner;
        return true;
    }

    public void SetPosition(Object owner, Vector3 position)
    {
        if (_owner != owner) return;
        _body.position = position;
        Physics.SyncTransforms();
    }

    public void Release(Object owner)
    {
        if (_owner == owner) _owner = null;
    }
}
