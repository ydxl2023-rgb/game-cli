using Oathx.Widget;

/// <summary>Bindings for the source obtained-hero page and committed reward result.</summary>
public partial class VMHeroReward : VM
{
    /// <summary>Acknowledge this exact already committed result.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Original first skill detail entrance.</summary>
    [Binding]
    ButtonClick skillDetail0Click;

    /// <summary>Original second skill detail entrance.</summary>
    [Binding]
    ButtonClick skillDetail1Click;

    /// <summary>Original third skill detail entrance.</summary>
    [Binding]
    ButtonClick skillDetail2Click;

    /// <summary>Actual result hero name.</summary>
    [Binding(typeof(SyncText))]
    string heroName;

    /// <summary>Original hero profession.</summary>
    [Binding(typeof(SyncText))]
    string heroProfession;

    /// <summary>Original profession image.</summary>
    [Binding(typeof(SyncSprite))]
    string heroProfessionIcon;

    /// <summary>Original quality card.</summary>
    [Binding(typeof(SyncSprite))]
    string heroQuality;

    /// <summary>Original first recommended skill name.</summary>
    [Binding(typeof(SyncText))]
    string skillName0;

    /// <summary>Original second recommended skill name.</summary>
    [Binding(typeof(SyncText))]
    string skillName1;

    /// <summary>Original third recommended skill name.</summary>
    [Binding(typeof(SyncText))]
    string skillName2;

    /// <summary>Original first skill image.</summary>
    [Binding(typeof(SyncSprite))]
    string skillIcon0;

    /// <summary>Original second skill image.</summary>
    [Binding(typeof(SyncSprite))]
    string skillIcon1;

    /// <summary>Original third skill image.</summary>
    [Binding(typeof(SyncSprite))]
    string skillIcon2;

    /// <summary>First skill's real initial-star unlock state.</summary>
    [Binding(typeof(SyncText))]
    string skillLevel0;

    /// <summary>Second skill's real initial-star unlock state.</summary>
    [Binding(typeof(SyncText))]
    string skillLevel1;

    /// <summary>Third skill's real initial-star unlock state.</summary>
    [Binding(typeof(SyncText))]
    string skillLevel2;

    /// <summary>Original second-skill shade.</summary>
    [Binding(typeof(SyncVisible))]
    bool skillShade1;

    /// <summary>Original third-skill shade.</summary>
    [Binding(typeof(SyncVisible))]
    bool skillShade2;

    /// <summary>Original second-skill lock.</summary>
    [Binding(typeof(SyncVisible))]
    bool skillLock1;

    /// <summary>Original third-skill lock.</summary>
    [Binding(typeof(SyncVisible))]
    bool skillLock2;

    /// <summary>Committed duplicate conversion, separate from current fragment inventory.</summary>
    [Binding(typeof(SyncText))]
    string fragments;

    /// <summary>Whether this receipt actually added a new hero.</summary>
    [Binding(typeof(SyncVisible))]
    bool newHeroVisible;

    /// <summary>Whether this receipt actually converted duplicate units.</summary>
    [Binding(typeof(SyncVisible))]
    bool fragmentsVisible;

    /// <summary>Original fragment item for the exact converted result.</summary>
    [Binding(typeof(SyncSprite))]
    string fragmentIcon;

    /// <summary>The hero's own source body art when its original skeleton is not installed.</summary>
    [Binding(typeof(SyncSprite))]
    string body;

    /// <summary>Whether this actual hero currently requires its own original static body art.</summary>
    [Binding(typeof(SyncVisible))]
    bool bodyVisible;

    /// <summary>Original limited-hero badge visibility from the hero configuration.</summary>
    [Binding(typeof(SyncVisible))]
    bool limitedVisible;

    /// <summary>Actual first small star in the current tier.</summary>
    [Binding(typeof(SyncSprite))]
    string star0;

    /// <summary>Actual second small star in the current tier.</summary>
    [Binding(typeof(SyncSprite))]
    string star1;

    /// <summary>Actual third small star in the current tier.</summary>
    [Binding(typeof(SyncSprite))]
    string star2;

    /// <summary>Whether the current tier actually contains its second small star.</summary>
    [Binding(typeof(SyncVisible))]
    bool secondStarVisible;

    /// <summary>Whether the current tier actually contains its third small star.</summary>
    [Binding(typeof(SyncVisible))]
    bool thirdStarVisible;
}
