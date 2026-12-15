using Oathx.Widget;

/// <summary>One reusable sign reward and its authored status layers.</summary>
public partial class VMSevenDaySignDay : VM
{
    /// <summary>Localized day caption.</summary>
    [Binding(typeof(SyncText))]
    string dayTime;

    /// <summary>Normal inventory item.</summary>
    [Binding(typeof(SyncVisible))]
    bool dayItemVisible;

    /// <summary>Hero activation item.</summary>
    [Binding(typeof(SyncVisible))]
    bool dayHeroVisible;

    /// <summary>Normal item image.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Item quality border.</summary>
    [Binding(typeof(SyncSprite))]
    string frame;

    /// <summary>Hero portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string hero;

    /// <summary>Hero portrait quality border.</summary>
    [Binding(typeof(SyncSprite))]
    string dayHeroFrame;

    /// <summary>Actual quantity from the sign response.</summary>
    [Binding(typeof(SyncText))]
    string amount;

    /// <summary>Shows this slot's item or hero information.</summary>
    [Binding]
    ButtonClick inspectClick;

    /// <summary>Requests only this day.</summary>
    [Binding]
    ButtonClick dayGetClick;

    /// <summary>Source state one input layer.</summary>
    [Binding(typeof(SyncVisible))]
    bool claimable;

    /// <summary>Receipt mark.</summary>
    [Binding(typeof(SyncVisible))]
    bool claimed;

    /// <summary>Source claim highlight.</summary>
    [Binding(typeof(SyncVisible))]
    bool effect;
}
