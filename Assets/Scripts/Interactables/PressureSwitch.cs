using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Interactables
{
    public class PressureSwitch : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private LayerMask activationLayers;
        [SerializeField] private Transform surfaceReference;
        [SerializeField] private float heightTolerance = 0.05f;

        [Header("Switch Animation")]
        [SerializeField] private Transform pressedPart;
        [SerializeField] private float pressDistance = 0.15f;
        [SerializeField] private float pressDuration = 0.3f;

        [Header("Events")]
        [SerializeField] private UnityEvent onPressed;
        [SerializeField] private UnityEvent onReleased;

        private readonly HashSet<Collider> occupants = new();

        private bool isPressed;
        private Vector3 originalPartPosition;
        private float pressAmount;

        public bool IsPressed => isPressed;

        private void Awake()
        {
            originalPartPosition = pressedPart.localPosition;
        }

        private void Update()
        {
            float target = isPressed ? 1f : 0f;

            pressAmount = Mathf.MoveTowards(
                pressAmount,
                target,
                Time.deltaTime / Mathf.Max(pressDuration, 0.001f));

            float t = Mathf.SmoothStep(0f, 1f, pressAmount);

            pressedPart.localPosition =
                originalPartPosition - Vector3.up * pressDistance * t;
        }

        private void OnTriggerEnter(Collider other)
        {
            if ((activationLayers.value & (1 << other.gameObject.layer)) == 0)
                return;

            // Check that the object's bottom is above the switch.
            float objectBottom = other.bounds.min.y;
            float switchTop = surfaceReference.position.y;

            if (objectBottom < switchTop - heightTolerance)
                return;

            occupants.Add(other);
            UpdateSwitchState();
        }

        private void OnTriggerStay(Collider other)
        {
            OnTriggerEnter(other);
        }

        //private void OnTriggerEnter(Collider other)
        //{
        //    if ((activationLayers.value & (1 << other.gameObject.layer)) == 0)
        //        return;

        //    occupants.Add(other);
        //    UpdateSwitchState();
        //}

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

            pressAmount = 0f;
            pressedPart.localPosition = originalPartPosition;

            if (!isPressed)
                return;

            isPressed = false;
            onReleased.Invoke();
        }
    }
}