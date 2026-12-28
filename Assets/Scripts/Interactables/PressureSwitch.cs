using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using VFolders.Libs;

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
        private BoxCollider triggerZone;
        private float pressAmount;

        public bool IsPressed => isPressed;

        private void Awake()
        {
            originalPartPosition = pressedPart.localPosition;
            triggerZone = GetComponent<BoxCollider>();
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
            EvaluateOccupant(other);
        }

        private void OnTriggerStay(Collider other)
        {
            EvaluateOccupant(other);
        }

        private void EvaluateOccupant(Collider other)
        {
            if (CanActivate(other))
                occupants.Add(other);
            else
                occupants.Remove(other);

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

        private bool CanActivate(Collider other)
        {
            if ((activationLayers.value & (1 << other.gameObject.layer)) == 0)
                return false;

            // this is ofc bad coding - Polymorphism could solve this, but it's too much hassle

            if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
            {
                // Once accepted, Medusa can remain on the depressed switch.
                if (occupants.Contains(other))
                    return true;

                return other.bounds.min.y >=
                    surfaceReference.position.y - heightTolerance;
            }

            if (other.gameObject.layer == LayerMask.NameToLayer("Pushables"))
            {
                //Debug.Log("pushable detected");
                Vector3 center = other.bounds.center;
                center.y = other.bounds.min.y;

                // check the BOTTOM center of thep ushable object against the Switch's trigger zone
                var distance = triggerZone.ClosestPoint(center).DistanceTo(center);
                
                //Debug.Log($"pushable bottom center: {center} || distance to switch: {distance}");

                if (distance <= 0.1)
                {
                    //Debug.Log("pushable switch success!");
                    return true;
                }
            }

            return false;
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