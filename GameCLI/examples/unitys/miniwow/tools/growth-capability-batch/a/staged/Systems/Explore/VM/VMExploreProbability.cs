using Oathx.Widget;

/// <summary>One fixed original quality row with current and actual next probabilities.</summary>
public partial class VMExploreProbability : VM
{
    /// <summary>Current quality probability.</summary>
    [Binding(typeof(SyncText))]
    string currentProbability;

    /// <summary>Actual next quality probability.</summary>
    [Binding(typeof(SyncText))]
    string nextProbability;

    /// <summary>Whether an actual next row exists.</summary>
    [Binding(typeof(SyncVisible))]
    bool nextVisible;
}
