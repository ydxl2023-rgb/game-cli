using Oathx.Widget;

/// <summary>Releases report actions when the party leaves the report list.</summary>
public sealed class UIManorCampaignRecord : UIWidget<VMManorCampaignRecord>
{
    /// <summary>Detach metadata from a removed history entry.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
