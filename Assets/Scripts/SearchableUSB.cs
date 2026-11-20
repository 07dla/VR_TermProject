using UnityEngine;

public sealed class SearchableUSB : MonoBehaviour
{
    public bool isAuthentic;
    public string description;

    private Vector3 revealedScale;
    private bool revealAnimation;
    private float revealTime;

    private void Awake()
    {
        if (!revealAnimation) revealedScale = transform.localScale;
        gameObject.SetActive(false);
    }

    public void Reveal()
    {
        if (!gameObject.activeSelf)
        {
            revealedScale = transform.localScale;
            transform.localScale = Vector3.zero;
            gameObject.SetActive(true);
            revealAnimation = true;
            revealTime = 0f;
        }
    }

    private void Update()
    {
        if (!revealAnimation) return;
        revealTime += Time.deltaTime;
        float t = Mathf.Clamp01(revealTime / 0.32f);
        float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.28f;
        transform.localScale = revealedScale * t * pop;
        if (t >= 1f)
        {
            transform.localScale = revealedScale;
            revealAnimation = false;
        }
    }
}
