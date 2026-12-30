using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Common set cell used by catalog cards and membership previews.</summary>
public sealed class UIRelicAlbumSlot : MonoBehaviour
{
    /// <summary>Quality backing.</summary>
    [SerializeField]
    private Image frame;

    /// <summary>Quality insert.</summary>
    [SerializeField]
    private Image inset;

    /// <summary>Collectible.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Shared full grayscale for the unowned icon.</summary>
    [SerializeField]
    private Material unownedMaterial;

    /// <summary>Filled stars.</summary>
    [SerializeField]
    private Image[] lights;

    /// <summary>Resonance level.</summary>
    [SerializeField]
    private Text rank;

    /// <summary>Level background.</summary>
    [SerializeField]
    private GameObject levelBadge;

    /// <summary>Five star slots.</summary>
    [SerializeField]
    private GameObject starRow;

    /// <summary>Progress bar.</summary>
    [SerializeField]
    private GameObject fragments;

    /// <summary>Fragment progress.</summary>
    [SerializeField]
    private Image fill;

    /// <summary>Fragment count.</summary>
    [SerializeField]
    private Text quantity;

    /// <summary>Render the committed state of a member.</summary>
    /// <param name="entry">Card displayed for the current set.</param>
    public void Render(VMRelicAlbumCard entry)
    {
        frame.sprite = entry.frame;
        inset.sprite = entry.inset;
        icon.sprite = entry.art;
        icon.material = entry.owned ? null : unownedMaterial;
        icon.color = entry.owned ? Color.white : new Color(1f, 1f, 1f, .6f);
        starRow.SetActive(entry.owned);
        levelBadge.SetActive(entry.owned);
        rank.text = entry.owned ? string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_LEVEL), entry.level) : "";
        fragments.SetActive(!entry.owned);
        int need = Excel.relicDefinitionConfig[entry.id].Synthesis;
        quantity.text = $"{entry.pieces}/{need}";
        fill.fillAmount = (float)entry.pieces / need;
        for (int i = 0; i < lights.Length; i++)
            lights[i].enabled = i < entry.stars;
    }
}
