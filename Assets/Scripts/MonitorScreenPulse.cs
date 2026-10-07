using UnityEngine;

/// <summary>Subtle late-night display flicker without instantiating per-screen materials.</summary>
[RequireComponent(typeof(Renderer))]
public sealed class MonitorScreenPulse : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private Renderer targetRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color baseEmission;
    private float phase;
    private float nextGlitch;
    private float glitchUntil;

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        if (targetRenderer.sharedMaterial != null && targetRenderer.sharedMaterial.HasProperty(EmissionColorId))
            baseEmission = targetRenderer.sharedMaterial.GetColor(EmissionColorId);
        phase = Random.Range(0f, 100f);
        nextGlitch = Time.time + Random.Range(4f, 9f);
    }

    private void Update()
    {
        if (targetRenderer == null || baseEmission.maxColorComponent <= 0f) return;
        if (Time.time >= nextGlitch)
        {
            glitchUntil = Time.time + Random.Range(0.045f, 0.11f);
            nextGlitch = Time.time + Random.Range(5f, 11f);
        }

        float noise = Mathf.PerlinNoise(phase, Time.time * 3.5f);
        float intensity = Time.time < glitchUntil ? 1.55f : Mathf.Lerp(0.86f, 1.12f, noise);
        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(EmissionColorId, baseEmission * intensity);
        targetRenderer.SetPropertyBlock(propertyBlock);
    }
}
