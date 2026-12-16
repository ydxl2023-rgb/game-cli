using UnityEngine;
using UnityEngine.UI;

/// <summary>Reuse the active arena's native particle projection in each recycled portrait.</summary>
[RequireComponent(typeof(RawImage))]
public sealed class ArenaCrest : MonoBehaviour
{
    /// <summary>Attach after the cell is parented under its active owner.</summary>
    private void OnEnable()
    {
        var owner = GetComponentInParent<UIArena>();
        if (owner)
            GetComponent<RawImage>().texture = owner.CrestTexture();
    }

    /// <summary>Release the borrowed projection when the row is recycled.</summary>
    private void OnDisable()
    {
        GetComponent<RawImage>().texture = null;
    }
}
