using UnityEngine;

/// <summary>Original serialized presentation settings without battle callbacks.</summary>
public sealed class LegacyBulletSettings : MonoBehaviour
{
    /// <summary>Authored fireEffectPrefab value.</summary>
    public GameObject fireEffectPrefab = null;

    /// <summary>Authored hitEffectPrefab value.</summary>
    public GameObject hitEffectPrefab = null;

    /// <summary>Authored gravity value.</summary>
    public float gravity = 0f;

    /// <summary>Authored speed value.</summary>
    public float speed = 10f;

    /// <summary>Authored euler value.</summary>
    public bool euler = true;

    /// <summary>Authored height value.</summary>
    public float height = 1f;

    /// <summary>Authored lifetime value.</summary>
    public float lifetime = 10f;

    /// <summary>Authored autoDestroy value.</summary>
    public bool autoDestroy = true;

    /// <summary>Authored trace value.</summary>
    public bool trace = true;

}
