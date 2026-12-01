using UnityEngine;

public sealed class ArrangementItem : MonoBehaviour
{
    public string itemId;
    [HideInInspector] public Vector3 originalPosition;
    [HideInInspector] public Quaternion originalRotation;
    [HideInInspector] public bool placed;
    private Renderer[] renderers;
    private Collider[] colliders;
    private bool[] colliderWasEnabled;
    private MaterialPropertyBlock block;
    private bool questGlow;
    private bool selected;
    private float phase;
    private static readonly Color QuestBlue = new Color(0.08f, 0.65f, 1f);

    private void Awake()
    {
        originalPosition = transform.position;
        originalRotation = transform.rotation;
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>(true);
        colliderWasEnabled = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
            colliderWasEnabled[i] = colliders[i] != null && colliders[i].enabled;
        block = new MaterialPropertyBlock();
    }

    public void SetQuestGlow(bool enabled)
    {
        questGlow = enabled;
        if (!enabled)
        {
            SetSelected(false);
            if (renderers != null)
                foreach (Renderer itemRenderer in renderers)
                    if (itemRenderer != null) itemRenderer.SetPropertyBlock(null);
        }
    }

    public void SetSelected(bool enabled)
    {
        selected = enabled;
        if (colliders == null) return;
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) colliders[i].enabled = !enabled && colliderWasEnabled[i];
    }

    private void Update()
    {
        if (!questGlow || placed || renderers == null) return;
        phase += Time.deltaTime * (selected ? 6f : 3f);
        float pulse = (Mathf.Sin(phase) + 1f) * 0.5f;
        float strength = Mathf.Lerp(0.45f, 3.2f, pulse);
        Color glow = QuestBlue;
        foreach (Renderer itemRenderer in renderers)
        {
            if (itemRenderer == null) continue;
            itemRenderer.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", glow * strength);
            Color tint = Color.Lerp(Color.white, glow, Mathf.Lerp(0.08f, 0.48f, pulse));
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            itemRenderer.SetPropertyBlock(block);
        }
    }
}
