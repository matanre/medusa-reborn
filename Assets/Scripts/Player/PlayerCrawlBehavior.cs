
using UnityEngine;

namespace Assets.Scripts.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCrawlBehavior : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField, Range(0.1f, 1f)]
        private float crawlSpeedMultiplier = 0.4f;

        [Header("Collider Settings")]
        [SerializeField] private float crawlHeight = 0.6f;
        [SerializeField] private float crawlRadius = 0.3f;
        [SerializeField] private float crawlForwardOffset = 0.1f;

        [Header("Standing Clearance")]
        [SerializeField] private LayerMask obstacleLayers;
        [SerializeField] private float clearanceTolerance = 0.02f;

        public bool IsCrawling { get; private set; }

        public float SpeedMultiplier =>
            IsCrawling ? crawlSpeedMultiplier : 1f;

        private CharacterController _controller;

        private float _standingHeight;
        private float _standingRadius;
        private Vector3 _standingCenter;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            _standingHeight = _controller.height;
            _standingRadius = _controller.radius;
            _standingCenter = _controller.center;
        }

        public void ToggleCrawl(
            bool grounded,
            bool pushing,
            bool sprinting)
        {
            if (!isActiveAndEnabled)
                return;

            if (IsCrawling)
            {
                ExitCrawl();
                return;
            }

            if (!grounded || pushing || sprinting)
                return;

            EnterCrawl();
        }

        private void EnterCrawl()
        {
            float radius = Mathf.Max(0.01f, crawlRadius);
            float height = Mathf.Max(crawlHeight, radius * 2f);

            // Preserve the original bottom of the collider.
            float bottom = _standingCenter.y -
                           _standingHeight * 0.5f;

            Vector3 center = _standingCenter;

            center.y = bottom + height * 0.5f;
            center.z += crawlForwardOffset;

            if (!HasClearance(height, radius, center))
                return;

            SetColliderDimensions(height, radius, center);

            IsCrawling = true;
        }

        private void ExitCrawl()
        {
            if (!CanStand())
                return;

            SetColliderDimensions(
                _standingHeight,
                _standingRadius,
                _standingCenter
            );

            IsCrawling = false;
        }

        public bool CanStand()
        {
            return HasClearance(
                _standingHeight,
                _standingRadius,
                _standingCenter
            );
        }

        private bool HasClearance(
            float height,
            float radius,
            Vector3 center)
        {
            float halfSegment = Mathf.Max(
                0f,
                height * 0.5f - radius
            );

            Vector3 bottom = transform.TransformPoint(
                center - Vector3.up * halfSegment
            );

            Vector3 top = transform.TransformPoint(
                center + Vector3.up * halfSegment
            );

            float checkRadius = Mathf.Max(
                0.001f,
                radius - clearanceTolerance
            );

            return !Physics.CheckCapsule(
                bottom,
                top,
                checkRadius,
                obstacleLayers,
                QueryTriggerInteraction.Ignore
            );
        }

        private void SetColliderDimensions(
            float height,
            float radius,
            Vector3 center)
        {
            // Reduce the radius first when necessary,
            // to respect the capsule's minimum height.
            if (radius < _controller.radius)
                _controller.radius = radius;

            _controller.height = height;
            _controller.radius = radius;
            _controller.center = center;
        }
    }
}
