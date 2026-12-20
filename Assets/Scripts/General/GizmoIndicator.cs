using UnityEngine;

public class GizmoIndicator : MonoBehaviour
{
    public Color gizmoColor = Color.mediumPurple * new Color(1, 1, 1, 0.2f);
    public float size = 0.2f;

    private void OnDrawGizmos()
    {
        Color wireColor = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.color = wireColor;

        Collider col = GetComponent<Collider>();
        if (col == null) // assume POINT transform
        {
            Gizmos.DrawWireSphere(transform.position, size);
            return;
        }

        Gizmos.matrix = transform.localToWorldMatrix;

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
        else if (col is CapsuleCollider capsule)
        {
            var size = new Vector2(capsule.radius, capsule.height);
            Gizmos.color = gizmoColor;
            Gizmos.DrawCube(capsule.center, size);
            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(capsule.center, size);
        }
    }
}