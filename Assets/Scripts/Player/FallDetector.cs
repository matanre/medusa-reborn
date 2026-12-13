using System;
using Assets.Scripts.Checkpoints;
using UnityEngine;

namespace Assets.Scripts.Player
{
    public class FallDetector : MonoBehaviour
    {
        [SerializeField] private float deathY = -10f;

        public event Action OnPlayerFell;

        private bool _hasFallen;

        private void Update()
        {
            bool belowThreshold = transform.position.y < deathY;

            if (belowThreshold && !_hasFallen)
            {
                _hasFallen = true;
                OnPlayerFell?.Invoke();
            }
            else if (!belowThreshold)
            {
                _hasFallen = false;
            }
        }
    }
}