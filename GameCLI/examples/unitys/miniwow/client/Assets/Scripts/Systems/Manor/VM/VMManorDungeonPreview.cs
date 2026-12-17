using Oathx.Widget;

/// <summary>One advertised rescue candidate.</summary>
public partial class VMManorDungeonPreview : VM
{
    /// <summary>Original large portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string portrait;

    /// <summary>Worker rarity art.</summary>
    [Binding(typeof(SyncSprite))]
    string frameArt;

    /// <summary>Probability in the selected range.</summary>
    [Binding(typeof(SyncText))]
    string probability;

    /// <summary>Population required on recruitment.</summary>
    [Binding(typeof(SyncText))]
    string population;
}
