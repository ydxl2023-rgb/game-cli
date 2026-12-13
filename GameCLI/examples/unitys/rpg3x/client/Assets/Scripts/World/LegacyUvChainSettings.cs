using UnityEngine;

/// <summary>Original serialized presentation settings without battle callbacks.</summary>
public sealed class LegacyUvChainSettings : MonoBehaviour
{
    /// <summary>Authored hitEffectPrefab value.</summary>
    public GameObject hitEffectPrefab = null;

    /// <summary>Authored offset value.</summary>
    public Vector3 offset = new Vector3(0f, -0.5f, 0f);

    /// <summary>Authored detail value.</summary>
    public float detail = 1f;

    /// <summary>Authored displacement value.</summary>
    public float displacement = 15f;

    /// <summary>Authored yOffset value.</summary>
    public float yOffset = 0f;

    /// <summary>Authored autoDestroy value.</summary>
    public bool autoDestroy = true;

}
