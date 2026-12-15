using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects actual explorers into the original six fixed map dispatch slots.</summary>
public sealed class BattleMapRosterView : MonoBehaviour
{
    /// <summary>Original HeroProxy.MaxTierStar used by its count and tier conversion.</summary>
    private const int maxTierStar = 3;

    /// <summary>Occupied hero groups in the source dispatch order.</summary>
    [SerializeField]
    private GameObject[] occupied;

    /// <summary>Original empty-slot images displayed only when no actual explorer occupies the slot.</summary>
    [SerializeField]
    private GameObject[] empty;

    /// <summary>Native padded hero portraits in the fixed dispatch slots.</summary>
    [SerializeField]
    private Image[] heads;

    /// <summary>Original profession badges paired with the displayed actual explorers.</summary>
    [SerializeField]
    private Image[] trades;

    /// <summary>Three native star images per fixed dispatch slot, flattened in slot order.</summary>
    [SerializeField]
    private Image[] stars;

    /// <summary>Original HeroStar images in tier-controller selection order, excluding its empty page.</summary>
    [SerializeField]
    private Sprite[] starIcons;

    /// <summary>Actual configured hero levels in the source badges.</summary>
    [SerializeField]
    private Text[] levels;

    /// <summary>Selected hero names below the dispatch row.</summary>
    [SerializeField]
    private Text[] names;

    /// <summary>Source selection borders for the selected dispatch member.</summary>
    [SerializeField]
    private GameObject[] selections;

    /// <summary>Model configuration identities paired with imported native portraits.</summary>
    [SerializeField]
    private int[] modelIds;

    /// <summary>Native portraits corresponding to the serialized model identities.</summary>
    [SerializeField]
    private Sprite[] portraits;

    /// <summary>Recovered profession sprites in the original TradeType controller order.</summary>
    [SerializeField]
    private Sprite[] tradeIcons;

    /// <summary>Recovered markers corresponding to the original six-explorer capacity.</summary>
    [SerializeField]
    private BattleMapExplorerView[] markers;

    /// <summary>Raw padded portraits in the same model-identity order as the footer composites.</summary>
    [SerializeField]
    private Sprite[] rawPortraits;

    /// <summary>Original fixed appearance controller pages paired with the imported hero portraits.</summary>
    [SerializeField]
    private int[] portraitQualities;

    /// <summary>Existing quality backings in the original fixed footer slots.</summary>
    [SerializeField]
    private Image[] backings;

    /// <summary>Original quality backings paired with the serialized model identities.</summary>
    [SerializeField]
    private Sprite[] portraitBackings;

    /// <summary>Original selected hero event detail with its private scene and source model choreography.</summary>
    [SerializeField]
    private ExploreEventDetailView eventDetail;

    /// <summary>Actual selected identity, retained through refreshes and reordered snapshots.</summary>
    private int selectedId;

    /// <summary>Latest detached actual exploration list, never inferred from ownership.</summary>
    private ExploreMapHeroSnapshot[] explorers = Array.Empty<ExploreMapHeroSnapshot>();

    /// <summary>Owned appearances read only while projecting the current actual exploration snapshot.</summary>
    private HeroCollectionEntity heroes;

    /// <summary>Area whose actual explorers are visible on this map.</summary>
    private int areaId;

    /// <summary>Selects the actual explorer currently occupying an original footer slot.</summary>
    /// <param name="slot">Native fixed dispatch slot.</param>
    public void SelectSlot(int slot)
    {
        if (slot >= 0 && slot < explorers.Length)
            SelectHero(explorers[slot].heroId);
    }

    /// <summary>Reads the actual initialized source scene instead of assuming selection implies readiness.</summary>
    /// <param name="area">Region whose actual native resources are required.</param>
    /// <returns>Whether the native event scene has actually been instantiated for that region.</returns>
    public bool IsDetailReady(int area)
    {
        return eventDetail && eventDetail.IsAreaReady(area);
    }

    /// <summary>Projects the top edge of the bottom-anchored event landscape.</summary>
    /// <returns>Foreground boundary in the shared map canvas.</returns>
    internal float LandscapeTop()
    {
        var area = (RectTransform)eventDetail.transform;

        return area.TransformPoint(area.rect.max).y;
    }

    /// <summary>Refreshes the visible roster without changing hero ownership or battle selection.</summary>
    /// <param name="roster">Actual persistent owned hero appearances.</param>
    /// <param name="current">Detached actually exploring heroes.</param>
    /// <param name="area">Visible original exploration area.</param>
    internal void Show(HeroCollectionEntity roster, ExploreMapHeroSnapshot[] current, int area)
    {
        heroes = roster;
        explorers = current;
        areaId = area;
        int[] ids = current.Select(hero => hero.heroId).ToArray();
        if (ids.Length > occupied.Length || ids.Distinct().Count() != ids.Length)
            throw new InvalidOperationException("Actual explorer identities exceed the native dispatch contract.");

        if (!ids.Contains(selectedId))
            selectedId = ids.Length > 0 ? ids[0] : 0;

        for (int index = 0; index < occupied.Length; index++)
        {
            bool present = index < ids.Length;
            occupied[index].SetActive(present);
            empty[index].SetActive(!present);
            selections[index].SetActive(present && ids[index] == selectedId);
            if (!present)
                continue;

            int id = ids[index];
            var hero = roster.Find(id);
            int starCount = (hero.star - 1) % maxTierStar + 1;
            int tier = (hero.star - 1) / maxTierStar + 1;
            int modelIndex = Array.IndexOf(modelIds, id);
            heads[index].sprite = portraits[modelIndex];
            backings[index].sprite = portraitBackings[modelIndex];
            trades[index].sprite = tradeIcons[Config.Excel.fightModelConfig[id].TradeType];
            levels[index].text = hero.level.ToString();
            names[index].text = CommonText.Get(Config.Excel.blacksmithHeroConfig[id].NameTextID);
            names[index].gameObject.SetActive(id == selectedId);
            for (int starIndex = 0; starIndex < maxTierStar; starIndex++)
            {
                var image = stars[index * maxTierStar + starIndex];
                image.sprite = starIcons[tier - 1];
                image.gameObject.SetActive(starIndex < starCount);
            }
        }
        for (int index = 0; index < markers.Length; index++)
        {
            bool visible = index < current.Length && current[index].areaId == areaId;
            markers[index].gameObject.SetActive(visible);
            if (!visible)
                continue;

            var explorer = current[index];
            int modelIndex = Array.IndexOf(modelIds, explorer.heroId);
            markers[index].Show(explorer, rawPortraits[modelIndex], portraitQualities[modelIndex],
                Config.Excel.fightModelConfig[explorer.heroId].TradeType, explorer.heroId == selectedId, SelectHero);
        }
        if (eventDetail)
        {
            var selected = current.FirstOrDefault(hero => hero.heroId == selectedId && hero.areaId == areaId);
            eventDetail.Show(selected, areaId, selected == null ? 0 : roster.Find(selected.heroId).level);
        }
    }

    /// <summary>Updates local map selection by stable hero identity.</summary>
    /// <param name="identity">Actual explorer selected by a marker or footer control.</param>
    private void SelectHero(int identity)
    {
        if (!explorers.Any(hero => hero.heroId == identity))
            return;

        selectedId = identity;
        Show(heroes, explorers, areaId);
    }
}
