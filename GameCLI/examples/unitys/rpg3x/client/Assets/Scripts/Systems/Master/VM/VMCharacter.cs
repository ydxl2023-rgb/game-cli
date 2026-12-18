using Oathx.Widget;

/// <summary>Commands and status of the combined character window.</summary>
public partial class VMCharacter : VM
{
    /// <summary>Close the character page.</summary>
    [Binding]
    ButtonClick closeClick;

    /// <summary>Open skills for this hero.</summary>
    [Binding]
    ButtonClick skillClick;

    /// <summary>Request the best compatible outfit.</summary>
    [Binding]
    ButtonClick wearClick;

    /// <summary>Show inventory feedback.</summary>
    [Binding(typeof(SyncText))]
    string status;

    /// <summary>Open the selected hero's talent tree.</summary>
    [Binding]
    ButtonClick talentClick;
}
