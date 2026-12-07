using UnityEngine;
using UnityEngine.UI;

/// <summary>Retains the authored label reference when an original purchase template is cloned.</summary>
public sealed class HomeEquipmentPurchaseCaption : MonoBehaviour
{
    /// <summary>Original text bound by native scene authoring.</summary>
    [SerializeField]
    private Text label;

    /// <summary>Projects the actual amount or attributes without discovering controls at runtime.</summary>
    /// <param name="value">Already formatted truthful display value.</param>
    public void SetCaption(string value)
    {
        label.text = value;
    }
}
