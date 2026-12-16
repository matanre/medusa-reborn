using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Interactables
{
    public class PressureSwitch : MonoBehaviour
    {
        [Header("Events")]
        [SerializeField] private UnityEvent onPressed;
        [SerializeField] private UnityEvent onReleased;

        private readonly HashSet<Collider> occupants = new();
        private bool isPressed;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PushableObject>() == null)
                return;

            occupants.Add(other);
            UpdateSwitchState();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!occupants.Remove(other))
                return;

            UpdateSwitchState();
        }

        private void UpdateSwitchState()
        {
            bool shouldBePressed = occupants.Count > 0;

            if (shouldBePressed == isPressed)
                return;

            isPressed = shouldBePressed;

            if (isPressed)
                onPressed.Invoke();
            else
                onReleased.Invoke();
        }

        private void OnDisable()
        {
            occupants.Clear();

            if (!isPressed)
                return;

            isPressed = false;
            onReleased.Invoke();
        }
    }
}