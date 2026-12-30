using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Unlocked set with live membership and minimum star rank.</summary>
public partial class VMRelicAlbumSet : VM
{
    /// <summary>Localized set title.</summary>
    [Binding(typeof(SyncText))]
    string setName;

    /// <summary>Configuration identity.</summary>
    public int id { get; set; }

    /// <summary>Current shared rank.</summary>
    public int tier { get; set; }

    /// <summary>Displayed revision.</summary>
    public long revision { get; set; }

    /// <summary>Ordered set members.</summary>
    public VMRelicAlbumCard[] members { get; set; }
}
