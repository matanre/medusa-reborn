using Unity.VisualScripting.Dependencies.Sqlite;
using UnityEngine;

public class RotatingMechanism : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;

    [SerializeField, Range(0f, 360f)]
    private float rotationStepInDegrees = 45f;

    [SerializeField, Min(0.01f)]
    private float rotationSpeed = 90f;

    [Header("Push Settings")]
    [SerializeField] private Vector3 clockwisePushDirection = Vector3.right;
    [SerializeField] private bool invertDirection;

    private Quaternion _initialRotation;

    private float _currentAngle;
    private float _targetAngle;

    public bool IsRotating =>
        Mathf.Abs(_targetAngle - _currentAngle) > 0.001f;

    private void Awake()
    {
        _initialRotation = transform.localRotation;
    }

    private void Update()
    {
        if (!IsRotating)
            return;

        _currentAngle = Mathf.MoveTowards(
            _currentAngle,
            _targetAngle,
            rotationSpeed * Time.deltaTime
        );

        transform.localRotation = _initialRotation *
            Quaternion.AngleAxis(
                _currentAngle,
                rotationAxis.normalized
            );
    }

    public void DoRotate(Vector3 direction)
    {
        float alignment = Vector3.Dot(
            direction.normalized,
            clockwisePushDirection.normalized
        );

        if (Mathf.Abs(alignment) < 0.5f)
            return;

        float sign = Mathf.Sign(alignment);

        if (invertDirection)
            sign *= -1f;

        RotateBy(rotationStepInDegrees * sign);
    }

    public void RotateBy(float degrees)
    {
        _targetAngle += degrees;
    }

    public void RotateClockwise()
    {
        RotateBy(rotationStepInDegrees);
    }

    public void RotateCounterClockwise()
    {
        RotateBy(-rotationStepInDegrees);
    }
}