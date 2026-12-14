using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original BattleSearchPage with the native SmallMap, currency and reusable RandomBattleCom slots.</summary>
public sealed class BattleSearchView : MonoBehaviour
{
    /// <summary>Original map-side search button.</summary>
    [SerializeField]
    private GameObject entry;

    /// <summary>Caption of the original map-side search button.</summary>
    [SerializeField]
    private Text entryTitle;

    /// <summary>Modal subtree owned by the map.</summary>
    [SerializeField]
    private GameObject page;

    /// <summary>Original BlurBG static frame and BlackBack shade owned by the modal.</summary>
    [SerializeField]
    private GrowthPopupBackdrop backdrop;

    /// <summary>Original CommonPopupMiddle title.</summary>
    [SerializeField]
    private Text title;

    /// <summary>Real current area image clipped by the SmallMap.</summary>
    [SerializeField]
    private Image background;

    /// <summary>Time remaining until the next actual automatic batch.</summary>
    [SerializeField]
    private Text countdown;

    /// <summary>Actual inventory quantity beside the small ticket icon.</summary>
    [SerializeField]
    private Text balance;

    /// <summary>Original refresh action caption.</summary>
    [SerializeField]
    private Text refresh;

    /// <summary>Original ticket quantity beside the large icon.</summary>
    [SerializeField]
    private Text cost;

    /// <summary>Original action refusal projected above the map.</summary>
    [SerializeField]
    private Text feedback;

    /// <summary>Native preview roots in source order.</summary>
    [SerializeField]
    private RectTransform[] markers;

    /// <summary>Native source entrance animation for each reusable slot.</summary>
    [SerializeField]
    private Animation[] motion;

    /// <summary>Original battle icons on the preview.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Original quality markers beneath each preview icon.</summary>
    [SerializeField]
    private Image[] beams;

    /// <summary>Original Quality controller pages indexed by the event configuration.</summary>
    [SerializeField]
    private Sprite[] qualities;

    /// <summary>Exact source event paths in the same order as the original map.</summary>
    [SerializeField]
    private string[] paths;

    /// <summary>Imported event icons paired with their source paths.</summary>
    [SerializeField]
    private Sprite[] sprites;

    /// <summary>Recently presented instances preventing replay on unrelated UI ticks.</summary>
    private string[] shown;

    /// <summary>Latest detached events in the displayed area.</summary>
    private ExploreRandomEventSave[] events;

    /// <summary>Next scheduled UTC boundary.</summary>
    private long deadline;

    /// <summary>Shows the previously projected real area without requesting a new draw.</summary>
    public void Open()
    {
        feedback.text = string.Empty;
        title.text = CommonText.Get(Config.Excel.TEXT_BATTLE_SEARCH);
        refresh.text = CommonText.Get(Config.Excel.TEXT_BATTLE_SEARCH_REFRESH);
        cost.text = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_SEARCH_COST),
            Config.Excel.exploreSearchConfig[1].Cost);
        shown = new string[markers.Length];

        page.SetActive(true);
        backdrop.presentationReady += Present;
        backdrop.Capture(null);
    }

    /// <summary>Releases all preview animations and hides the modal without consuming a ticket.</summary>
    public void Close()
    {
        backdrop.Release();
        page.SetActive(false);
    }

    /// <summary>Refreshes from the existing exploration clock without adding an independent timer.</summary>
    /// <param name="visible">Current instances in the selected region.</param>
    /// <param name="map">Actual displayed region image.</param>
    /// <param name="tickets">Actual inventory.</param>
    /// <param name="next">Next scheduled boundary in UTC ticks.</param>
    internal void Refresh(ExploreRandomEventSave[] visible, Sprite map, long tickets, long next)
    {
        events = visible;
        deadline = next;
        entryTitle.text = CommonText.Get(Config.Excel.TEXT_BATTLE_SEARCH);
        background.sprite = map;
        balance.text = tickets.ToString();

        entry.SetActive(next != 0 && map);
        if (page.activeSelf && backdrop.IsReady())
            Present();
    }

    /// <summary>Shows the real refusal reason or clears prior feedback on a successful purchase.</summary>
    /// <param name="result">Business transaction result.</param>
    internal void ShowResult(ExploreSearchStatus result)
    {
        feedback.text = result == ExploreSearchStatus.Applied ? string.Empty
            : CommonText.Get(result == ExploreSearchStatus.Gathered ? Config.Excel.TEXT_BATTLE_SEARCH_BUSY
                : result == ExploreSearchStatus.Insufficient ? Config.Excel.TEXT_BATTLE_SEARCH_LACK
                : Config.Excel.TEXT_BATTLE_SEARCH_FULL);
    }

    /// <summary>Reuses original markers, including every hidden tail slot after the list shrinks.</summary>
    private void Present()
    {
        var time = TimeSpan.FromTicks(Math.Max(0, deadline - DateTime.UtcNow.Ticks));
        countdown.text = string.Format(CommonText.Get(Config.Excel.TEXT_BATTLE_SEARCH_TIME),
            time.ToString(@"hh\:mm\:ss"));
        for (int index = 0; index < markers.Length; index++)
        {
            var marker = markers[index];
            marker.gameObject.SetActive(index < events.Length);
            if (index >= events.Length)
            {
                shown[index] = null;

                continue;
            }

            var item = events[index];
            if (shown[index] == item.eventId)
                continue;

            var definition = Config.Excel.exploreRandomEventConfig[item.defId];
            shown[index] = item.eventId;
            icons[index].sprite = sprites[Array.IndexOf(paths, definition.IconPath)];
            beams[index].sprite = qualities[definition.Quality];
            marker.anchoredPosition = new Vector2((item.x - 360) * .6f, -item.y * .6f) * 1.5f;

            motion[index].Play();
        }
    }
}
