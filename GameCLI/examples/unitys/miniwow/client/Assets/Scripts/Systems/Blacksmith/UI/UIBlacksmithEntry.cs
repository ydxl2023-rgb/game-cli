using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Submits the identity of a reusable recipe or shelf row.</summary>
public sealed class UIBlacksmithEntry : UIWidget<VMBlacksmithEntry>
{
    /// <summary>Original list target owned by the currently rendered row.</summary>
    [SerializeField]
    private TaskGuideTarget guideTarget;

    /// <summary>Releases the original list key before deferred row destruction.</summary>
    /// <param name="model">The released row model.</param>
    public override void Unref(VM model)
    {
        guideTarget.BindKey(string.Empty);

        base.Unref(model);
    }

    /// <summary>Binds the current row selection.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        vm.SelectClick = OnSelectClick;
        guideTarget.BindKey(vm.shelf ? string.Empty : "Forge/EquipmentShopPage/paperCom/paperList/" + vm.sourceIndex);

        return true;
    }

    /// <summary>Sends the represented identity without executing a transaction.</summary>
    /// <param name="button">Clicked row.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnSelectClick(Button button)
    {
        return Send(new ReqBlacksmithSelect { identity = vm.identity, shelf = vm.shelf });
    }
}
