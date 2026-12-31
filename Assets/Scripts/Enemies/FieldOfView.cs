using UnityEngine;
using System;

namespace Assets.Scripts.Enemies
{
    public class FieldOfView : MonoBehaviour
    {
        [Range(1, 20)] public float radius = 8f;
        [Range(0, 360)] public float horizontalAngle = 100f; // in degrees
        public Transform viewOrigin;

        public float Angle => horizontalAngle;
        public float Distance => radius;
        public Transform ViewOrigin => viewOrigin;
        public Vector3 Forward => viewOrigin.forward;
        public Vector3 Position => viewOrigin.position;
    }
}