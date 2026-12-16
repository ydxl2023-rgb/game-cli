using UnityEngine;
using UnityEngine.UI;

/// <summary>Retains the authored label reference when an original purchase template is cloned.</summary>
public sealed class HomeEquipmentPurchaseCaption : MonoBehaviour
{
    /// <summary>Original text bound by native scene authoring.</summary>
    [SerializeField]
    private Text label;

    /// <summary>Original ChatCom background, bound only on the two waiting templates.</summary>
    [SerializeField]
    private RectTransform waitingBackground;

    /// <summary>Original n32 tail, independent of the content width.</summary>
    [SerializeField]
    private RectTransform waitingPointer;

    /// <summary>Projects the actual amount or attributes without discovering controls at runtime.</summary>
    /// <param name="value">Already formatted truthful display value.</param>
    public void SetCaption(string value)
    {
        label.text = value;
    }
}
