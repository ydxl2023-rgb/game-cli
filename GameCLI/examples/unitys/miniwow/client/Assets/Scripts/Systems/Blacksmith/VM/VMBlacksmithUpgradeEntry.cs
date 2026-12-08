using Oathx.Widget;

/// <summary>Bindings for one original newly unlocked equipment formula.</summary>
public partial class VMBlacksmithUpgradeEntry : VM
{
    /// <summary>Actual configured formula identity represented by this reusable original icon.</summary>
    public int recipeId
    { get; set; }

    /// <summary>Original configured equipment icon.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

}
