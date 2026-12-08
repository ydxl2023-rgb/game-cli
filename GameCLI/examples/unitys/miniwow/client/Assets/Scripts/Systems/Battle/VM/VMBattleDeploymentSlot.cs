using Oathx.Widget;
using UnityEngine;

/// <summary>Source deployment presentation bindings.</summary>
public partial class VMBattleDeploymentSlot : VM
{
    /// <summary>Actual owned identity represented by this reusable cell.</summary>
    public int heroId { get; set; }

    /// <summary>Undeploys the actual displayed owned hero.</summary>
    [Binding]
    ButtonClick removeClick;

    /// <summary>Source auto-size loader dimensions after native padding and scale.</summary>
    [Binding(typeof(SyncSizeDelta))]
    Vector2 bodySize;

    /// <summary>Source pivot-corrected body loader position in canvas units.</summary>
    [Binding(typeof(SyncAnchoredPosition))]
    Vector2 bodyPosition;

    /// <summary>Original padded full-body icon.</summary>
    [Binding(typeof(SyncSprite))]
    string body;

    /// <summary>Actual original profession icon.</summary>
    [Binding(typeof(SyncSprite))]
    string tradeIcon;

    /// <summary>Source status zero occupied presentation.</summary>
    [Binding(typeof(SyncVisible))]
    bool occupied;

    /// <summary>Source status one available empty presentation.</summary>
    [Binding(typeof(SyncVisible))]
    bool empty;

    /// <summary>Source status two locked presentation.</summary>
    [Binding(typeof(SyncVisible))]
    bool locked;

    /// <summary>Source status three next village-level presentation.</summary>
    [Binding(typeof(SyncVisible))]
    bool nextUnlock;

    /// <summary>Next source village level with additional deployed capacity.</summary>
    [Binding(typeof(SyncText))]
    string unlockText;
}
