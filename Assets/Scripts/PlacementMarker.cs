using UnityEngine;

public sealed class PlacementMarker : MonoBehaviour
{
    public string expectedItemId;
    public float snapRadius = 0.85f;
    [HideInInspector] public bool occupied;
}
