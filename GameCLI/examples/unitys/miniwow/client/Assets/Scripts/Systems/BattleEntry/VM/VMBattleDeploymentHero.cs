using Oathx.Widget;

/// <summary>Source deployment presentation bindings.</summary>
public partial class VMBattleDeploymentHero : VM
{
    /// <summary>Actual owned identity represented by this reusable cell.</summary>
    public int heroId { get; set; }

    /// <summary>Original padded HalfIcon for this owned hero.</summary>
    [Binding(typeof(SyncSprite))]
    string half;

    /// <summary>Original quality-controller card frame.</summary>
    [Binding(typeof(SyncSprite))]
    string cardFrame;

    /// <summary>Original quality-controller name backing.</summary>
    [Binding(typeof(SyncSprite))]
    string nameBacking;

    /// <summary>Actual original profession icon.</summary>
    [Binding(typeof(SyncSprite))]
    string tradeIcon;

    /// <summary>Localized actual owned hero name.</summary>
    [Binding(typeof(SyncText))]
    string nameText;

    /// <summary>Actual configured supported combat power.</summary>
    [Binding(typeof(SyncText))]
    string power;

    /// <summary>Actual supported original starting level.</summary>
    [Binding(typeof(SyncText))]
    string level;

    /// <summary>Actual first starting star.</summary>
    [Binding(typeof(SyncVisible))]
    bool firstStar;

    /// <summary>Actual second starting star.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondStar;

    /// <summary>Actual third starting star.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdStar;

    /// <summary>Original selected controller overlay for actual deployment.</summary>
    [Binding(typeof(SyncVisible))]
    bool selected;
}
