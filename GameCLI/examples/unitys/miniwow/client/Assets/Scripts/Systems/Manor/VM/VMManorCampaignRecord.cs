using Oathx.Widget;

/// <summary>Stored result row including the original player and playback identity.</summary>
public partial class VMManorCampaignRecord : VM
{
    /// <summary>Player portrait.</summary>
    [Binding(typeof(SyncSprite))]
    string avatar;

    /// <summary>Player name.</summary>
    [Binding(typeof(SyncText))]
    string player;

    /// <summary>Frozen stage and kill values.</summary>
    [Binding(typeof(SyncText))]
    string detail;

    /// <summary>Victory or defeat.</summary>
    [Binding(typeof(SyncSprite))]
    string stamp;

    /// <summary>Play the recorded battle.</summary>
    [Binding]
    ButtonClick replayClick;
}
