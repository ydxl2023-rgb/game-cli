using Oathx.Widget;

/// <summary>Bindings for skill learning presentation.</summary>
public partial class VMSkill : VM
{
    /// <summary>Presentation binding for closeClick.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Presentation binding for heros.</summary>
    [Binding(typeof(SyncFancyGridScrollView))]
    VList<VMSkillHero> heros;

    /// <summary>Presentation binding for heroClick.</summary>
    [Binding]
    FancyGridClick heroClick;

    /// <summary>Presentation binding for skills.</summary>
    [Binding(typeof(SyncFancyGridScrollView))]
    VList<VMSkillEntry> skills;

    /// <summary>Presentation binding for heroTemplate.</summary>
    [Binding(typeof(SyncVisible))]
    bool heroTemplate;

    /// <summary>Presentation binding for skillTemplate.</summary>
    [Binding(typeof(SyncVisible))]
    bool skillTemplate;

    /// <summary>Presentation binding for resultText.</summary>
    [Binding(typeof(SyncText))]
    string resultText;
}
