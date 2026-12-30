using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Available surplus of a single fully promoted collection item.</summary>
public partial class VMRelicAlbumSource : VM
{
    /// <summary>Localized material title.</summary>
    [Binding(typeof(SyncText))]
    string nameTxt;

    /// <summary>Current selection on the conversion strip.</summary>
    [Binding(typeof(SyncText))]
    string numTxt;

    /// <summary>Relic definition.</summary>
    public int id { get; set; }

    /// <summary>Fragment icon.</summary>
    public Sprite art { get; set; }

    /// <summary>Quantity available.</summary>
    public int maximum { get; set; }

    /// <summary>Quantity selected.</summary>
    public int selected { get; set; }

    /// <summary>Clamp selection against the other sources.</summary>
    public System.Func<VMRelicAlbumSource,int,int> change { get; set; }
}
