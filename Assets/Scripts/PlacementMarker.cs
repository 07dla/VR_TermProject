using UnityEngine;
using System.Collections.Generic;

public sealed class PlacementMarker : MonoBehaviour
{
    public string expectedItemId;
    public float snapRadius = 0.85f;
    [HideInInspector] public bool occupied;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;
    private float phase;
    private bool targeted;
    private Vector3 baseScale;
    private Material[][] originalMaterials;
    private Material[][] transparentMaterials;
    private bool[] originalRendererEnabled;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        baseScale = transform.localScale;
        originalMaterials = new Material[renderers.Length][];
        transparentMaterials = new Material[renderers.Length][];
        originalRendererEnabled = new bool[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            originalMaterials[i] = renderers[i].sharedMaterials;
            originalRendererEnabled[i] = renderers[i].enabled;
            renderers[i].enabled = false;
        }
    }

    public void SetTargeted(bool value)
    {
        if (targeted == value) return;
        targeted = value;
        phase = 0f;
        SetMarkerTransparency(targeted);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            r.enabled = targeted && originalRendererEnabled[i];
            if (!targeted) r.SetPropertyBlock(null);
        }
        if (!targeted) transform.localScale = baseScale;
    }

    private void Update()
    {
        if (!targeted || occupied) return;
        phase += Time.deltaTime * (targeted ? 6f : 3.2f);
        float pulse = .55f + .45f * Mathf.Sin(phase);
        Color cue = new Color(1f, .48f, .06f, .52f);
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", cue * Mathf.Lerp(1.8f, 5f, pulse));
            block.SetColor("_BaseColor", cue);
            block.SetColor("_Color", cue);
            r.SetPropertyBlock(block);
        }
        float pulseScale = 1f + Mathf.Sin(phase) * .04f;
        transform.localScale = baseScale * pulseScale * 1.12f;
    }

    private void SetMarkerTransparency(bool enabled)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            if (!enabled)
            {
                r.sharedMaterials = originalMaterials[i];
                continue;
            }

            Material[] original = originalMaterials[i];
            Material[] transparent = transparentMaterials[i];
            if (transparent == null)
            {
                transparent = new Material[original.Length];
                for (int j = 0; j < original.Length; j++)
                {
                    if (original[j] == null) continue;
                    transparent[j] = new Material(original[j]);
                    transparent[j].name = original[j].name + " (quest target translucent)";
                    transparent[j].SetOverrideTag("RenderType", "Transparent");
                    transparent[j].renderQueue = 3000;
                    if (transparent[j].HasProperty("_Surface")) transparent[j].SetFloat("_Surface", 1f);
                    if (transparent[j].HasProperty("_Blend")) transparent[j].SetFloat("_Blend", 0f);
                    if (transparent[j].HasProperty("_SrcBlend")) transparent[j].SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (transparent[j].HasProperty("_DstBlend")) transparent[j].SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (transparent[j].HasProperty("_SrcBlendAlpha")) transparent[j].SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                    if (transparent[j].HasProperty("_DstBlendAlpha")) transparent[j].SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (transparent[j].HasProperty("_ZWrite")) transparent[j].SetFloat("_ZWrite", 0f);
                    transparent[j].EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    transparent[j].DisableKeyword("_ALPHATEST_ON");
                }
                transparentMaterials[i] = transparent;
            }
            r.sharedMaterials = transparent;
        }
    }

    private void OnDestroy()
    {
        if (transparentMaterials == null) return;
        foreach (Material[] materials in transparentMaterials)
            if (materials != null)
                foreach (Material material in materials)
                    if (material != null) Destroy(material);
    }
}
