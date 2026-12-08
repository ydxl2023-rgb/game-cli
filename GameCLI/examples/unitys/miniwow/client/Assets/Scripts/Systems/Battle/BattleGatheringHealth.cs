using UnityEngine;

/// <summary>Projects the frozen deployment health through the recovered world bar geometry.</summary>
public sealed class BattleGatheringHealth : MonoBehaviour
{
    /// <summary>Original red foreground quad.</summary>
    [SerializeField]
    private MeshRenderer foreground;

    /// <summary>Sets the initial fraction without modifying a shared material or player state.</summary>
    /// <param name="fraction">Frozen deployment health fraction.</param>
    public void Show(float fraction)
    {
        var properties = new MaterialPropertyBlock();
        foreground.GetPropertyBlock(properties);
        properties.SetFloat("_Progress", Mathf.Clamp01(fraction));
        foreground.SetPropertyBlock(properties);
    }
}
