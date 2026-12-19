using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class DangerLightZone : MonoBehaviour
{
    [Tooltip("Assign the player root. If empty, objects tagged Player are detected.")]
    [SerializeField] private Transform player;
    [SerializeField] private Light[] spotLights;
    [SerializeField] private bool debugLogs;

    private readonly HashSet<Collider> inside = new HashSet<Collider>();

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();

        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnEnable()
    {
        inside.Clear();
        SetLights(false);
    }

    private void OnTriggerEnter(Collider other) => Register(other);
    private void OnTriggerStay(Collider other) => Register(other);

    private void Register(Collider other)
    {
        if (!isActiveAndEnabled || !IsPlayer(other))
            return;

        if (inside.Add(other) && inside.Count == 1)
        {
            SetLights(true);
            if (debugLogs) Debug.Log("DangerLightZone: player entered", this);
        }
    }

    private bool IsPlayer(Collider other)
    {
        if (player != null)
            return other.transform == player || other.transform.IsChildOf(player);

        for (Transform t = other.transform; t != null; t = t.parent)
        {
            if (t.CompareTag("Player"))
                return true;
        }

        return false;
    }

    private void OnTriggerExit(Collider other)
    {
        if (inside.Remove(other) && inside.Count == 0)
        {
            SetLights(false);
            if (debugLogs) Debug.Log("DangerLightZone: player exited", this);
        }
    }

    private void FixedUpdate()
    {
        if (inside.Count == 0)
            return;

        inside.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);

        if (inside.Count == 0)
            SetLights(false);
    }

    private void OnDisable()
    {
        inside.Clear();
        SetLights(false);
    }

    private void SetLights(bool enabled)
    {
        if (spotLights == null)
            return;

        foreach (Light light in spotLights)
        {
            if (light != null)
                light.enabled = enabled;
        }
    }
}
