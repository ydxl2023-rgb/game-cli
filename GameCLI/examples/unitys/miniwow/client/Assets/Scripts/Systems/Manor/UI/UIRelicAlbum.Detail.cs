using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Member detail, cost projection and post-commit overlays.</summary>
public sealed partial class UIRelicAlbum
{
    /// <summary>Collection instructions.</summary>
    [SerializeField]
    private Text instructions;

    /// <summary>Popup title.</summary>
    [SerializeField]
    private Text infoTitle;

    /// <summary>Successful promotion.</summary>
    [SerializeField]
    private Text promotionTitle;

    /// <summary>Conversion title.</summary>
    [SerializeField]
    private Text exchangeTitle;

    /// <summary>Effect names and guidance.</summary>
    [SerializeField]
    private Text[] attributeLabels;

    /// <summary>Previous, next, apply, reset, tabs and confirmation actions.</summary>
    [SerializeField]
    private Button[] detailActions;

    /// <summary>Item inspection.</summary>
    [SerializeField]
    private Button[] costs;

    /// <summary>Cost artwork.</summary>
    [SerializeField]
    private Image[] costIcons;

    /// <summary>Required and available quantities.</summary>
    [SerializeField]
    private Text[] balances;

    /// <summary>Conversion marks.</summary>
    [SerializeField]
    private GameObject[] plus;

    /// <summary>Quality header.</summary>
    [SerializeField]
    private Image heroHeader;

    /// <summary>Large collection art.</summary>
    [SerializeField]
    private Image heroIcon;

    /// <summary>Aura.</summary>
    [SerializeField]
    private Image heroAura;

    /// <summary>Collection title.</summary>
    [SerializeField]
    private Text heroName;

    /// <summary>Current level.</summary>
    [SerializeField]
    private Text heroLevel;

    /// <summary>Level plate.</summary>
    [SerializeField]
    private GameObject heroBadge;

    /// <summary>Synthesis progress.</summary>
    [SerializeField]
    private GameObject pieces;

    /// <summary>Fragment amounts.</summary>
    [SerializeField]
    private Text fraction;

    /// <summary>Fragment progress.</summary>
    [SerializeField]
    private Image progress;

    /// <summary>Current promotion.</summary>
    [SerializeField]
    private Image[] stars;

    /// <summary>Detail switch highlights.</summary>
    [SerializeField]
    private GameObject[] switches;

    /// <summary>Upgrade dots.</summary>
    [SerializeField]
    private GameObject[] indicators;

    /// <summary>Base and star attributes.</summary>
    [SerializeField]
    private Text[] attributes;

    /// <summary>Map gate.</summary>
    [SerializeField]
    private Text requirement;

    /// <summary>Apply title.</summary>
    [SerializeField]
    private Text operation;

    /// <summary>Maximum rank message.</summary>
    [SerializeField]
    private Image limit;

    /// <summary>Maximum level or star image.</summary>
    [SerializeField]
    private Sprite[] caps;

    /// <summary>Set name and ownership count.</summary>
    [SerializeField]
    private Text setTitle;

    /// <summary>Per-dialog screenshot owners, excluding the inline item bubble.</summary>
    [SerializeField]
    private GrowthPopupBackdrop[] captures;

    /// <summary>Complete named member cells in the detail dialog.</summary>
    [SerializeField]
    private GameObject[] memberCells;

    /// <summary>Captions using the catalog quality color.</summary>
    [SerializeField]
    private Text[] memberNames;

    /// <summary>Set members.</summary>
    [SerializeField]
    private UIRelicAlbumSlot[] members;

    /// <summary>Set unlock descriptions.</summary>
    [SerializeField]
    private Text[] thresholds;

    /// <summary>Complete and incomplete markers.</summary>
    [SerializeField]
    private GameObject[] checks;

    /// <summary>Configured payment.</summary>
    [SerializeField]
    private Text resetQuestion;

    /// <summary>Remaining reset time.</summary>
    [SerializeField]
    private Text countdown;

    /// <summary>Refunded items.</summary>
    [SerializeField]
    private Image[] returns;

    /// <summary>Returned quantities.</summary>
    [SerializeField]
    private Text[] quantities;

    /// <summary>Exchange result.</summary>
    [SerializeField]
    private Image exchangeIcon;

    /// <summary>Exchange demand and selection.</summary>
    [SerializeField]
    private Text exchangeCount;

    /// <summary>Promoted card.</summary>
    [SerializeField]
    private Image upgradedIcon;

    /// <summary>Quality glow.</summary>
    [SerializeField]
    private Image upgradedHalo;

    /// <summary>Promoted name.</summary>
    [SerializeField]
    private Text upgradedName;

    /// <summary>Rank after promotion.</summary>
    [SerializeField]
    private Image[] upgradedStars;

    /// <summary>Changed attribute values.</summary>
    [SerializeField]
    private Text[] promotions;

    /// <summary>Displayed detail definition.</summary>
    private int selected;

    /// <summary>Current progression mode.</summary>
    private RelicOperation mode;

    /// <summary>Visible cost item identifiers.</summary>
    private readonly int[] items = new int[3];

    /// <summary>Conversion rows in descending balance order.</summary>
    private readonly List<VMRelicAlbumSource> sources = new List<VMRelicAlbumSource>();

    /// <summary>Missing material selected for conversion.</summary>
    private int material;

    /// <summary>Conversion quantity to fill.</summary>
    private int demand;

    /// <summary>Display an original localized attribute with optional next-step improvement.</summary>
    /// <param name="attributeId">Attribute identity.</param>
    /// <param name="value">Current amount.</param>
    /// <param name="gain">Next upgrade increment.</param>
    /// <returns>Single attribute line.</returns>
    public static string AttributeText(int attributeId, int value, int gain = 0)
    {
        string change = gain > 0 ? $" <color=#206100>(+{Value(attributeId, gain)})</color>" : "";

        return $"{CommonText.Get(7970000 + attributeId)}: {Value(attributeId, value)}{change}";
    }

    /// <summary>Handle a read-only action against live ownership.</summary>
    /// <param name="village">Committed player state.</param>
    /// <param name="request">Selection action.</param>
    internal void Navigate(HomeVillageEntity village, ReqRelicAlbum request)
    {
        switch (request.action)
        {
            case RelicAlbumAction.Select:
            case RelicAlbumAction.Filter:
                if (request.action == RelicAlbumAction.Select)
                    pack = request.id;
                else
                    filter = request.id;

                RefreshGroups(village);
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1;
                break;
            case RelicAlbumAction.Inspect:
                selected = request.id;
                mode = village.RelicRedDots(selected).star ? RelicOperation.Star : RelicOperation.Level;
                Reveal(2);
                Detail(village);
                break;
            case RelicAlbumAction.Shift:
                if (order.Count > 0)
                {
                    selected = order[(order.IndexOf(selected) + order.Count + request.id) % order.Count];
                    Detail(village);
                }
                break;
            case RelicAlbumAction.Toggle:
                mode = request.id == 0 ? RelicOperation.Level : RelicOperation.Star;
                Detail(village);
                break;
            case RelicAlbumAction.Set:
                ShowSet(village, request.id);
                break;
            case RelicAlbumAction.Reset:
                ShowReset(village);
                break;
            case RelicAlbumAction.Recipe:
                Recipe(village, request.id);
                break;
            case RelicAlbumAction.Exchange:
                Exchange(village, request.id);
                break;
            case RelicAlbumAction.Cost:
                InspectCost(village, request.id);
                break;
        }
    }

    /// <summary>Refresh after a committed transaction and show only its actual results.</summary>
    /// <param name="village">Committed state.</param>
    /// <param name="request">Request that finished.</param>
    /// <param name="accepted">Whether the whole transaction succeeded.</param>
    internal void Resolve(HomeVillageEntity village, ReqRelicAlbum request, bool accepted)
    {
        if (!accepted)
        {
            notice.Show(request.operation == RelicOperation.Reset
                ? string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_LACK), CommonText.Get(Excel.TEXT_RELIC_ALBUM_GEM))
                : CommonText.Get(Excel.TEXT_RELIC_ALBUM_SHORT));
        }
        else if (request.action == RelicAlbumAction.Craft)
            layers[7].SetActive(false);
        else if (request.operation == RelicOperation.Reset || request.action == RelicAlbumAction.Convert)
            Dismiss();

        Invalidate(village);
        if (layers[7].activeSelf)
            RefreshRecipe(village);

        if (accepted && request.action == RelicAlbumAction.Batch)
        {
            var entries = new VList<VMRelicAlbumCard>();
            foreach (int id in request.ids)
                entries.Add(Card(village, id, true));

            vm.Results = entries;
            Reveal(6);
        }
        else if (accepted && request.operation == RelicOperation.Star)
        {
            var entry = Card(village, request.id);
            upgradedName.text = entry.Caption;
            upgradedIcon.sprite = entry.art;
            upgradedHalo.sprite = entry.halo;
            for (int i = 0; i < upgradedStars.Length; i++)
                upgradedStars[i].enabled = i < entry.stars;

            var row = Excel.relicStarConfig[request.id * 1000 + entry.stars];
            var before = Excel.relicStarConfig[row.ID - 1];
            for (int i = 0; i < promotions.Length / 3; i++)
            {
                bool changed = i < row.AttributeIDs.Count && row.AttributeValues[i] != before.AttributeValues[i];
                promotions[i * 3].transform.parent.gameObject.SetActive(changed);
                if (!changed)
                    continue;

                int key = row.AttributeIDs[i];
                promotions[i * 3].text = CommonText.Get(7970000 + key);
                promotions[i * 3 + 1].text = Value(key, before.AttributeValues[i]);
                promotions[i * 3 + 2].text = Value(key, row.AttributeValues[i]);
            }

            Reveal(5);
        }
    }

    /// <summary>Wire the original detail tabs and confirmations.</summary>
    private void BindDetails()
    {
        instructions.text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_INFO);
        infoTitle.text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_TITLE);
        promotionTitle.text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_EFFECT);
        exchangeTitle.text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_MATERIAL);
        attributeLabels[0].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_BASE);
        attributeLabels[1].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_RESONATE);
        attributeLabels[2].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_BONUS);
        attributeLabels[3].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_PROMOTE);
        detailActions[0].onClick.AddListener(() => Request(RelicAlbumAction.Shift, -1));
        detailActions[1].onClick.AddListener(() => Request(RelicAlbumAction.Shift, 1));
        detailActions[2].onClick.AddListener(() => Submit(mode));
        detailActions[3].onClick.AddListener(() => Request(RelicAlbumAction.Reset, selected));
        detailActions[4].onClick.AddListener(() => Request(RelicAlbumAction.Toggle, 0));
        detailActions[5].onClick.AddListener(() => Request(RelicAlbumAction.Toggle, 1));
        detailActions[6].onClick.AddListener(() => Submit(RelicOperation.Reset));
        detailActions[7].onClick.AddListener(FillSources);
        detailActions[8].onClick.AddListener(ConvertFragments);
        for (int i = 0; i < costs.Length; i++)
        {
            int index = i;
            costs[i].onClick.AddListener(() => Request(RelicAlbumAction.Cost, items[index]));
        }
    }

    /// <summary>Apply a single operation only through the manor owner.</summary>
    /// <param name="action">Displayed recipe.</param>
    private void Submit(RelicOperation action)
    {
        Post(new ReqRelicAlbum
        {
            action = RelicAlbumAction.Progress,
            operation = action,
            revision = revision,
            id = selected
        });
    }

    /// <summary>Open the requested overlay over the active page.</summary>
    /// <param name="index">Layer in source display order.</param>
    private void Reveal(int index)
    {
        layers[index].SetActive(true);
        if (index < captures.Length && !captures[index].IsReady())
        {
            bool started = captures[index].Capture(null);
            if (started && (index == 5 || index == 6))
                StartCoroutine(Promotion(index));
        }
    }

    /// <summary>Sample the original reward panel timeline at the unscaled display clock.</summary>
    /// <param name="index">Single or batch reward.</param>
    /// <returns>Frames until dismissal or the last title key.</returns>
    private IEnumerator Promotion(int index)
    {
        while (layers[index].activeSelf && !captures[index].IsReady())
            yield return null;

        int offset = (index - 5) * 4;
        float start = Time.unscaledTime;
        while (layers[index].activeSelf)
        {
            float frame = (Time.unscaledTime - start) * 24;
            float body = 1 - Mathf.Clamp01((frame - 2) / 6);
            float ribbon = 1 - Mathf.Clamp01(frame / 7);
            float title = Mathf.Clamp01((frame - 5) / 8);
            float visible = Mathf.Clamp01((frame - 5) / 5);
            rewards[offset].color = new Color(1, 1, 1, 1 - body * body);
            rewards[offset + 1].color = rewards[offset].color;
            rewards[offset + 2].color = new Color(1, 1, 1, 1 - ribbon * ribbon);
            rewards[offset + 2].transform.localScale = new Vector3(.1f + .9f * BackOut(1 - ribbon), 1, 1);
            rewards[offset + 3].color = new Color(1, 1, 1, BounceOut(visible));
            rewards[offset + 3].transform.localScale = Vector3.one * BackOut(title);
            if (frame >= 13)
                break;

            yield return null;
        }
    }

    /// <summary>FGUI back-out easing for the two scale tracks.</summary>
    /// <param name="t">Normalized transition position.</param>
    /// <returns>Interpolated scale.</returns>
    private static float BackOut(float t)
    {
        t -= 1;

        return 1 + t * t * (2.70158f * t + 1.70158f);
    }

    /// <summary>FGUI bounce-out easing for the title opacity.</summary>
    /// <param name="t">Normalized transition position.</param>
    /// <returns>Interpolated opacity.</returns>
    private static float BounceOut(float t)
    {
        if (t < 1 / 2.75f)
            return 7.5625f * t * t;
        if (t < 2 / 2.75f)
            return 7.5625f * Mathf.Pow(t - 1.5f / 2.75f, 2) + .75f;
        if (t < 2.5f / 2.75f)
            return 7.5625f * Mathf.Pow(t - 2.25f / 2.75f, 2) + .9375f;

        return 7.5625f * Mathf.Pow(t - 2.625f / 2.75f, 2) + .984375f;
    }

    /// <summary>Close only the frontmost overlay.</summary>
    private void Dismiss()
    {
        for (int i = layers.Length - 1; i >= 0; i--)
        {
            if (!layers[i].activeSelf || i == 7 && layers[4].activeSelf)
                continue;

            layers[i].SetActive(false);
            if (i == 3)
                StopAllCoroutines();

            break;
        }
    }

    /// <summary>Display the entire unlock sequence of the chosen set.</summary>
    /// <param name="village">Current ownership.</param>
    /// <param name="id">Set definition.</param>
    private void ShowSet(HomeVillageEntity village, int id)
    {
        var set = Excel.relicSetConfig[id];
        int tier = village.ReadRelicSet(id, out int owned);
        setTitle.text = $"{CommonText.Get(set.NameTextID)}({owned}/{set.Members.Count})";
        for (int i = 0; i < members.Length; i++)
        {
            memberCells[i].SetActive(i < set.Members.Count);
            if (i >= set.Members.Count)
                continue;

            var entry = Card(village, set.Members[i]);
            members[i].Render(entry);
            memberNames[i].text = entry.Caption;
            memberNames[i].color = UIRelicAlbumCard.NameColor(entry.id);
        }

        for (int i = 0; i < thresholds.Length; i++)
        {
            thresholds[i].text = CommonText.Get(7971000 + id * 10 + i);
            thresholds[i].color = i <= tier ? new Color32(32, 97, 0, 255) : new Color32(115, 91, 59, 255);
            checks[i * 2].SetActive(i <= tier);
            checks[i * 2 + 1].SetActive(i > tier);
        }

        Reveal(1);
    }

    /// <summary>Show original composition, resonance or star state.</summary>
    /// <param name="village">Committed collection.</param>
    private void Detail(HomeVillageEntity village)
    {
        var entry = Card(village, selected);
        var row = Excel.relicDefinitionConfig[selected];
        if (!entry.owned)
            mode = RelicOperation.Synthesize;
        else if (mode == RelicOperation.Synthesize)
            mode = RelicOperation.Level;

        var quote = village.QuoteRelic(mode, selected, revision);
        bool level = mode == RelicOperation.Level;
        bool star = mode == RelicOperation.Star;
        bool max = quote.status == RelicAvailability.MaxLevel || quote.status == RelicAvailability.MaxStar;
        heroHeader.sprite = headers[row.Quality];
        heroIcon.sprite = entry.art;
        heroAura.sprite = entry.halo;
        heroName.text = entry.Caption;
        heroBadge.SetActive(entry.owned);
        heroLevel.text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_LEVEL), entry.level);
        pieces.SetActive(!entry.owned);
        fraction.text = $"{entry.pieces}/{row.Synthesis}";
        progress.fillAmount = (float)entry.pieces / row.Synthesis;
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].transform.parent.gameObject.SetActive(entry.owned);
            stars[i].enabled = i < entry.stars;
        }

        detailActions[0].gameObject.SetActive(!showingSets);
        detailActions[1].gameObject.SetActive(!showingSets);
        detailActions[2].gameObject.SetActive(!max);
        detailActions[2].interactable = quote.status == RelicAvailability.Ready;
        detailActions[3].gameObject.SetActive(level);
        detailActions[4].gameObject.SetActive(entry.owned);
        detailActions[5].gameObject.SetActive(entry.owned);
        switches[0].SetActive(level);
        switches[1].SetActive(star);
        switches[2].SetActive(entry.owned);
        limit.gameObject.SetActive(max);
        limit.sprite = caps[level ? 0 : 1];
        indicators[0].SetActive(entry.owned && entry.progress);
        indicators[1].SetActive(entry.owned && entry.promote);
        indicators[2].SetActive(!max && (star ? entry.promote : entry.progress));
        int title = level ? Excel.TEXT_RELIC_ALBUM_PROGRESS
            : star ? Excel.TEXT_RELIC_ALBUM_STAR : Excel.TEXT_RELIC_ALBUM_COMPOSE;
        operation.text = CommonText.Get(title);
        requirement.text = quote.status == RelicAvailability.MapLocked
            ? string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_REQUIRE), quote.requiredMap) : "";
        foreach (var button in costs)
            button.gameObject.SetActive(false);

        if (entry.owned)
        {
            int index = 0;
            foreach (var pair in quote.costs)
            {
                long have = village.Count(pair.Key);
                string tint = have >= pair.Value ? "#4fec18" : "#ff2b2b";
                items[index] = pair.Key;
                costIcons[index].sprite = art[pair.Key];
                costBorders[index].sprite = borders[materialIndex[pair.Key]];
                balances[index].text = $"<color={tint}>{have}</color>/{pair.Value}";
                var button = costs[index];
                button.gameObject.SetActive(true);
                float x = 319 + (index - (quote.costs.Count - 1) / 2f) * 153;
                ((RectTransform)button.transform).anchoredPosition = new Vector2(x, -62.5f) * 1.5f;
                bool add = have < pair.Value && (Excel.relicCraftConfig.ContainsKey(pair.Key)
                    || village.TryRelicConversionQuality(pair.Key, out _));
                plus[index * 2].SetActive(add);
                plus[index * 2 + 1].SetActive(add);
                index++;
            }
        }

        int prefix = selected * 1000;
        var basic = Excel.relicLevelConfig[prefix + entry.level];
        var bonus = Excel.relicStarConfig[prefix + entry.stars];
        var nextLevel = level && !max ? Excel.relicLevelConfig[basic.ID + 1] : basic;
        var nextStar = star && !max ? Excel.relicStarConfig[bonus.ID + 1] : bonus;
        attributes[0].text = AttributeText(basic.AttributeIDs[0], basic.AttributeValues[0],
            nextLevel.AttributeValues[0] - basic.AttributeValues[0]);
        for (int i = 0; i < attributes.Length - 1; i++)
            attributes[i + 1].text = i < bonus.AttributeIDs.Count
                ? AttributeText(bonus.AttributeIDs[i], bonus.AttributeValues[i],
                    nextStar.AttributeValues[i] - bonus.AttributeValues[i]) : "";
    }

    /// <summary>Format absolute and permyriad values using the configured effect category.</summary>
    /// <param name="id">Attribute identity.</param>
    /// <param name="value">Stored amount.</param>
    /// <returns>Formatted value.</returns>
    private static string Value(int id, int value)
    {
        switch (Excel.relicAttributeConfig[id].TypeID)
        {
            case 1:
            case 2:
            case 5:
            case 68:
            case 69:
            case 70:
            case 71:
                return value.ToString();
            default:
                return $"{value / 100f:F2}%";
        }
    }
}
