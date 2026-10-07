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

    private void Awake() { renderers=GetComponentsInChildren<Renderer>(); block=new MaterialPropertyBlock(); baseScale=transform.localScale; }

    public void SetTargeted(bool value)
    {
        if (targeted == value) return;
        targeted = value;
        phase = 0f;
    }

    private void Update()
    {
        if(occupied) return;
        phase+=Time.deltaTime*(targeted ? 6f : 3.2f);
        float pulse=.55f+.45f*Mathf.Sin(phase);
        foreach(Renderer r in renderers)
        {
            if(r==null || r.sharedMaterial==null || !r.sharedMaterial.HasProperty("_EmissionColor")) continue;
            Color cue = targeted ? new Color(1f, .48f, .06f) : new Color(.02f,.72f,.95f);
            r.GetPropertyBlock(block); block.SetColor("_EmissionColor",cue*Mathf.Lerp(targeted ? 1.8f : .7f,targeted ? 5f : 3.2f,pulse)); r.SetPropertyBlock(block);
        }
        float pulseScale = 1f + Mathf.Sin(phase)*(targeted ? .04f : .012f);
        transform.localScale=baseScale*pulseScale*(targeted ? 1.12f : 1f);
    }
}
