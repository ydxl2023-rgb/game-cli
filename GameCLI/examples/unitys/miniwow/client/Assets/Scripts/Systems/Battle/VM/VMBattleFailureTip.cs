using Oathx.Widget;

/// <summary>One original noninteractive improvement suggestion.</summary>
public partial class VMBattleFailureTip : VM
{
    /// <summary>Original feature icon.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Original localized suggestion title.</summary>
    [Binding(typeof(SyncText))]
    string title;
}
