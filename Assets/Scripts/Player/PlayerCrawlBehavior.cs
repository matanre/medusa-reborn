using UnityEngine;

namespace Assets.Scripts.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCrawlBehavior : MonoBehaviour
    {
        [Range(0.1f, 1f)] public float crawlSpeedMultiplier = 0.4f;
        [Min(0.01f)] public float crawlHeight = 0.6f;
        public LayerMask obstructionLayers = ~0;
        public bool IsCrawling { get; private set; }

        private CharacterController _controller;
        private float _standingHeight;
        private Vector3 _standingCenter;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _standingHeight = _controller.height;
            _standingCenter = _controller.center;
        }

        public void UpdateCrawl(bool requested, bool grounded, bool pushing)
        {
            bool before = IsCrawling;

            IsCrawling = isActiveAndEnabled &&
                         requested &&
                         grounded &&
                         !pushing;

            if (before != IsCrawling)
                Debug.Log($"IsCrawling changed: {IsCrawling}");
        }

        //public void UpdateCrawl(bool requested, bool grounded, bool pushing)
        //{
        //    bool wantsCrawl = isActiveAndEnabled && requested && grounded && !pushing;
        //    if (wantsCrawl && !IsCrawling)
        //    {
        //        float height = Mathf.Clamp(crawlHeight, 2f * _controller.radius, _standingHeight);
        //        _controller.height = height;
        //        _controller.center = _standingCenter - Vector3.up * ((_standingHeight - height) * 0.5f);
        //        IsCrawling = true;
        //    }
        //    else if (!wantsCrawl && IsCrawling && CanStand())
        //    {
        //        _controller.center = _standingCenter;
        //        _controller.height = _standingHeight;
        //        IsCrawling = false;
        //    }
        //}

        private bool CanStand()
        {
            // Test the additional volume swept by the upper capsule hemisphere.
            // Assumes an upright player with unit transform scale.
            float radius = _controller.radius;
            Vector3 currentTop = transform.TransformPoint(_controller.center +
                Vector3.up * (_controller.height * 0.5f - radius));
            Vector3 standingTop = transform.TransformPoint(_standingCenter +
                Vector3.up * (_standingHeight * 0.5f - radius));
            foreach (Collider hit in Physics.OverlapCapsule(currentTop, standingTop,
                         radius, obstructionLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit == _controller || hit.transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }
    }
}
