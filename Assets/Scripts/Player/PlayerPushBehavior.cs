using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerPushBehavior : MonoBehaviour
    {
        public LayerMask pushLayers;
        public bool canPush = true;
        [Min(0f)] public float strength = 30f;
        [Range(0.1f, 1f)] public float pushSpeedMultiplier = 0.5f;
        public bool IsPushing { get; private set; }

        private Vector3 _direction;
        private Vector3 _lastNormal;
        private bool _allowPush;
        private readonly HashSet<Rigidbody> _pushedBodies = new();

        // Retain last movement's contact only while input still points into it.
        public void RefreshState(Vector3 direction, bool grounded)
        {
            if (!isActiveAndEnabled || !canPush || !grounded ||
                Vector3.Dot(direction.normalized, -_lastNormal) < 0.5f)
                IsPushing = false;
        }

        public void BeginMovement(Vector3 direction, bool allowed)
        {
            IsPushing = false;
            _direction = direction.normalized;
            _allowPush = isActiveAndEnabled && canPush && allowed &&
                         direction.sqrMagnitude > 0.001f;
            _pushedBodies.Clear();
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!_allowPush || !isActiveAndEnabled) return;
            Rigidbody body = hit.collider.attachedRigidbody;
            if (body == null || body.isKinematic) return;
            if ((pushLayers.value & (1 << body.gameObject.layer)) == 0) return;
            if (Mathf.Abs(hit.normal.y) > 0.5f) return;
            if (Vector3.Dot(_direction, -hit.normal) < 0.5f) return;

            IsPushing = true;
            _lastNormal = hit.normal;
            if (_pushedBodies.Add(body))
                body.AddForce(_direction * strength * Time.deltaTime, ForceMode.Impulse);
        }

        private void OnDisable()
        {
            IsPushing = false;
            _allowPush = false;
        }
    }
}
