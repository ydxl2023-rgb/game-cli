using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>One catalog entry, also used by set cells and batch results.</summary>
public partial class VMRelicAlbumCard : VM
{
    /// <summary>Localized card title.</summary>
    [Binding(typeof(SyncText))]
    string caption;

    /// <summary>Definition identity.</summary>
    public int id { get; set; }

    /// <summary>Revision used to request details.</summary>
    public long revision { get; set; }

    /// <summary>Whether the relic has been collected.</summary>
    public bool owned { get; set; }

    /// <summary>Current resonance level.</summary>
    public int level { get; set; }

    /// <summary>Current stars.</summary>
    public int stars { get; set; }

    /// <summary>Committed fragment count.</summary>
    public long pieces { get; set; }

    /// <summary>Authored image.</summary>
    public Sprite art { get; set; }

    /// <summary>Quality backing.</summary>
    public Sprite frame { get; set; }

    /// <summary>Quality insert.</summary>
    public Sprite inset { get; set; }

    /// <summary>Quality aura.</summary>
    public Sprite halo { get; set; }

    /// <summary>New ownership indicator.</summary>
    public bool fresh { get; set; }

    /// <summary>Resonance or synthesis available.</summary>
    public bool progress { get; set; }

    /// <summary>Star affordable.</summary>
    public bool promote { get; set; }

    /// <summary>Batch promotion display.</summary>
    public bool result { get; set; }
}
