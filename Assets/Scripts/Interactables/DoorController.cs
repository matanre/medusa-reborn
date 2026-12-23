using UnityEngine;

namespace Assets.Scripts.Interactables
{
    public class DoorController : MonoBehaviour
    {
        [Header("Door Settings")]
        [SerializeField, Min(0f)] private float openHeight = 4f;
        [SerializeField, Min(0.01f)] private float openSpeed = 2f;
        [SerializeField, Min(0.01f)] private float closeSpeed = 15f;

        private Vector3 _closedPosition;
        private Vector3 _openPosition;
        private Vector3 _targetPosition;

        public bool IsOpen { get; private set; }

        public bool IsMoving =>
            Vector3.Distance(transform.position, _targetPosition) > 0.001f;

        private void Awake()
        {
            _closedPosition = transform.position;
            _openPosition = _closedPosition + Vector3.up * openHeight;
            _targetPosition = _closedPosition;
        }

        private void Update()
        {
            if (!IsMoving)
                return;

            float speed = IsOpen ? openSpeed : closeSpeed;

            transform.position = Vector3.MoveTowards(
                transform.position,
                _targetPosition,
                speed * Time.deltaTime
            );
        }

        public void Open()
        {
            _targetPosition = _openPosition;
            IsOpen = true;
        }

        public void Close()
        {
            _targetPosition = _closedPosition;
            IsOpen = false;
        }

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }
    }
}