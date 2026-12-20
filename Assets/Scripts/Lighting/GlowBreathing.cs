using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Renderer))]
public class GlowBreathing : MonoBehaviour
{
    [Header("Breathing Settings")]

    [SerializeField, Range(0f, 0.5f)]
    private float amplitude = 0.1f;

    [SerializeField, Min(0f)]
    private float speed = 0.6f;

    private static readonly int EmissionIntensityID =
        Shader.PropertyToID("_EmissionIntensity");

    private static readonly int EmissionColorID =
        Shader.PropertyToID("_EmissionColor");

    private Renderer targetRenderer;
    private MaterialPropertyBlock propertyBlock;

    private bool useIntensity;
    private bool useColor;

    private float baseIntensity;
    private Color baseColor;
    private float offset;

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();

        Material material = targetRenderer.sharedMaterial;

        if (material == null)
        {
            enabled = false;
            return;
        }

        useIntensity = material.HasProperty(EmissionIntensityID);
        useColor = !useIntensity &&
                   material.HasProperty(EmissionColorID);

        if (useIntensity)
            baseIntensity = material.GetFloat(EmissionIntensityID);

        if (useColor)
            baseColor = material.GetColor(EmissionColorID);

        offset = Random.Range(0f, 1000f);

        if (!useIntensity && !useColor)
        {
            Debug.LogWarning(
                "GlowBreathing: No supported emission property.",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(
            offset, Time.time * speed
        );

        float variation =
            (Mathf.Clamp01(noise) * 2f - 1f) * amplitude;

        ApplyEmission(1f + variation);
    }

    private void ApplyEmission(float multiplier)
    {
        targetRenderer.GetPropertyBlock(propertyBlock);

        if (useIntensity)
        {
            propertyBlock.SetFloat(
                EmissionIntensityID,
                baseIntensity * multiplier
            );
        }

        if (useColor)
        {
            Color color = baseColor * multiplier;
            color.a = baseColor.a;

            propertyBlock.SetColor(EmissionColorID, color);
        }

        targetRenderer.SetPropertyBlock(propertyBlock);
    }

    private void OnDisable()
    {
        if (targetRenderer != null && propertyBlock != null)
            ApplyEmission(1f);
    }
}