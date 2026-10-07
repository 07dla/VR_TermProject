using UnityEngine;

/// <summary>A physical search point that reveals the USBs hidden in that part of the lab.</summary>
public sealed class SearchSpot : MonoBehaviour
{
    public string locationName;
    [TextArea] public string clue;
    public SearchableUSB[] contents;
    [HideInInspector] public bool searched;

    public int Search()
    {
        if (searched) return -1;
        searched = true;
        int revealed = 0;
        if (contents == null) return revealed;
        foreach (SearchableUSB item in contents)
        {
            if (item == null) continue;
            item.gameObject.SetActive(true);
            revealed++;
        }
        return revealed;
    }
}
