using UnityEngine;

public sealed class ArrangementItem : MonoBehaviour
{
    public string itemId;
    [HideInInspector] public Vector3 originalPosition;
    [HideInInspector] public Quaternion originalRotation;
    [HideInInspector] public bool placed;
    private void Awake() { originalPosition = transform.position; originalRotation = transform.rotation; }
}
