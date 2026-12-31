using Assets.Scripts.General;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Player
{
    public class PlayerHit : MonoBehaviour, IHittable
    {
        [SerializeField] private UnityEvent onHit = new();

        private bool _isHit;

        public bool IsHit => _isHit;

        public void ReceiveHit()
        {
            if (_isHit)
                return;

            _isHit = true;

            onHit.Invoke();
        }

        public void ResetHit()
        {
            _isHit = false;
        }
    }
}
