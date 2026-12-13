using Oathx.Widget;

/// <summary>One original ordered recruitment quality probability comparison.</summary>
public partial class VMRecruitLevelRow : VM
{
    /// <summary>Current level probability.</summary>
    [Binding(typeof(SyncText))]
    string current;

    /// <summary>Following level probability, absent at the maximum.</summary>
    [Binding(typeof(SyncText))]
    string next;

    /// <summary>Positive probability change in the obtained-level result.</summary>
    [Binding(typeof(SyncText))]
    string difference;
}
