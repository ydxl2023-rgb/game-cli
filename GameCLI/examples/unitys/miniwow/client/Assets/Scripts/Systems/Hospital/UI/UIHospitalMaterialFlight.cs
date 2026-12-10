using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays one independent original material flight through the existing sprite binding.</summary>
public sealed class UIHospitalMaterialFlight : UIWidget<VMHospitalMaterialFlight>
{
    /// <summary>Original material image, hidden until the actual bound artwork is ready.</summary>
    [SerializeField]
    private Image iconImage;

    /// <summary>Releases the sprite before the owning page destroys this one flight.</summary>
    /// <param name="value">Actual flight model being detached.</param>
    public override void Unref(VM value)
    {
        if (!vm || !ReferenceEquals(vm, value))
            return;

        base.Unref(value);
        iconImage.enabled = false;
        iconImage.sprite = null;
    }

    /// <summary>Shows only the actual artwork supplied by the existing asynchronous sprite synchronizer.</summary>
    private void LateUpdate()
    {
        iconImage.enabled = vm && iconImage.sprite;
    }
}
