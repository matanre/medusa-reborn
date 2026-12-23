using System;
using Assets.Scripts.Checkpoints;
using UnityEngine;

namespace Assets.Scripts.Player
{
    public class FallDetector : MonoBehaviour
    {
        [SerializeField] private float deathY = -10f;

        public event Action OnFallDetected;

        private bool _hasFallen;

        private void Update()
        {
            bool belowThreshold = transform.position.y < deathY;

            if (belowThreshold && !_hasFallen)
            {
                _hasFallen = true;
                OnFallDetected?.Invoke();
            }
            else if (!belowThreshold)
            {
                _hasFallen = false;
            }
        }
    }
}