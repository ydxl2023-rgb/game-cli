using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Conversion slider with shared remaining-demand accounting.</summary>
public sealed class UIRelicAlbumSource : UIWidget<VMRelicAlbumSource>
{
    /// <summary>Surplus chosen.</summary>
    [SerializeField]
    private Slider amount;

    /// <summary>Fragment artwork.</summary>
    [SerializeField]
    private Image fragment;

    /// <summary>Release changes with this list instance.</summary>
    /// <param name="model">Detached model.</param>
    public override void Unref(VM model)
    {
        amount.onValueChanged.RemoveListener(Change);
        base.Unref(model);
    }

    /// <summary>Bind a sorted source entry.</summary>
    /// <returns>Whether the source is ready.</returns>
    protected override bool Bind()
    {
        fragment.sprite = vm.art;
        amount.maxValue = vm.maximum;
        amount.SetValueWithoutNotify(vm.selected);
        amount.onValueChanged.AddListener(Change);

        return true;
    }

    /// <summary>Keep the existing row and slider in sync when automatic allocation changes the quantity.</summary>
    /// <param name="sender">Bound model.</param>
    /// <param name="propertyIndex">Generated binding index.</param>
    /// <param name="propertyName">Bound field.</param>
    /// <param name="newValue">Updated display value.</param>
    protected override void OnPropertyChanaged(object sender, int propertyIndex, string propertyName, object newValue)
    {
        base.OnPropertyChanaged(sender, propertyIndex, propertyName, newValue);
        amount.SetValueWithoutNotify(vm.selected);
    }

    /// <summary>Clamp without reentering the slider callback.</summary>
    /// <param name="value">New integral quantity.</param>
    private void Change(float value)
    {
        amount.SetValueWithoutNotify(vm.change(vm, Mathf.RoundToInt(value)));
    }
}
