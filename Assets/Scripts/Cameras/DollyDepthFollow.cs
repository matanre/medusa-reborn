using UnityEngine;

namespace Assets.Scripts.Cameras
{
    public class DollyDepthFollow : MonoBehaviour
    {
        [SerializeField] private Transform player;

        [Header("Depth Settings")]
        [SerializeField] private float zThreshold = 8f;
        [SerializeField] private float xThreshold = 25f;
        [SerializeField] private float targetSplineZ = 8f;
        [SerializeField] private float smoothTime = 0.5f;

        private float _originalZ;
        private float _velocity;

        private void Awake()
        {
            _originalZ = transform.position.z;
        }

        private void Update()
        {
            float targetZ = player.position.z >= zThreshold && player.position.x < xThreshold
                ? targetSplineZ
                : _originalZ;

            Vector3 position = transform.position;

            position.z = Mathf.SmoothDamp(
                position.z,
                targetZ,
                ref _velocity,
                smoothTime);

            transform.position = position;
        }
    }
}