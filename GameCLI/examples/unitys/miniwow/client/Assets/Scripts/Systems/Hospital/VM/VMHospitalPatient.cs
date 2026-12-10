using Oathx.Widget;

/// <summary>Original ShopHero display of one actual paid hospital patient.</summary>
public partial class VMHospitalPatient : VM
{
    /// <summary>Actual service owner, independent of sibling order.</summary>
    public int heroId
    { get; set; }

    /// <summary>Original hero BodyIcon path.</summary>
    [Binding(typeof(SyncSprite))]
    string body;

    /// <summary>Remaining time from the paid service deadline.</summary>
    [Binding(typeof(SyncText))]
    string countdown;

    /// <summary>Elapsed fraction of the same paid service.</summary>
    [Binding(typeof(SyncSlider))]
    float progress;
}
