using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Formation edits and the three report-driven lane overlays.</summary>
public sealed partial class UIManorDungeonDialogs
{
    /// <summary>Native report indicators attached above the room surfaces.</summary>
    [SerializeField]
    private BattleNumberPresenter indicators;

    /// <summary>Original three room surfaces.</summary>
    [SerializeField]
    private RawImage[] battleSurfaces;

    /// <summary>Shared native report presenter.</summary>
    [SerializeField]
    private UIFight fightTemplate;

    /// <summary>Card quality resources.</summary>
    [SerializeField]
    private string[] cards;

    /// <summary>Rarity ribbon resources.</summary>
    [SerializeField]
    private string[] ribbons;

    /// <summary>Profession images.</summary>
    [SerializeField]
    private string[] trades;

    /// <summary>Star groups.</summary>
    [SerializeField]
    private string[] stars;

    /// <summary>Configured hero portraits.</summary>
    [SerializeField]
    private Sprite[] bodies;

    /// <summary>Original hero heads paired with the ordered body sprites.</summary>
    [SerializeField]
    private Sprite[] heroHeads;

    /// <summary>Profession art.</summary>
    [SerializeField]
    private Sprite[] professions;

    /// <summary>Current formation portraits.</summary>
    [SerializeField]
    private Image[] teamIcons;

    /// <summary>Profession icons.</summary>
    [SerializeField]
    private Image[] teamTrades;

    /// <summary>Power strips hidden on empty slots.</summary>
    [SerializeField]
    private GameObject[] teamPowerBars;

    /// <summary>Per-member powers.</summary>
    [SerializeField]
    private Text[] teamPower;

    /// <summary>Free slot indicators.</summary>
    [SerializeField]
    private GameObject[] vacant;

    /// <summary>Opponent, totals and team labels.</summary>
    [SerializeField]
    private Text[] deployLabels;

    /// <summary>Original one-key states.</summary>
    [SerializeField]
    private Text[] quickLabels;

    /// <summary>Current playback speed.</summary>
    [SerializeField]
    private Image speedIcon;

    /// <summary>Original playback images.</summary>
    [SerializeField]
    private Sprite[] speeds;

    /// <summary>Report victory and defeat layers.</summary>
    [SerializeField]
    private GameObject[] laneResults;

    /// <summary>Team titles and strengths.</summary>
    [SerializeField]
    private Text[] laneLabels;

    /// <summary>Map and team names.</summary>
    [SerializeField]
    private Text[] resultLabels;

    /// <summary>Highest-power team member in original formation order.</summary>
    [SerializeField]
    private Image[] resultMvp;

    /// <summary>Scaled hero frames in the battle summary.</summary>
    [SerializeField]
    private GameObject[] resultHeads;

    /// <summary>Backgrounds behind the hero levels.</summary>
    [SerializeField]
    private GameObject[] resultStars;

    /// <summary>Placeholders for unoccupied slots.</summary>
    [SerializeField]
    private GameObject[] resultEmpty;

    /// <summary>Per-team outcomes.</summary>
    [SerializeField]
    private GameObject[] resultStates;

    /// <summary>Overall outcome.</summary>
    [SerializeField]
    private GameObject[] resultHeaders;

    /// <summary>Deployed hero portraits.</summary>
    [SerializeField]
    private Image[] resultPortraits;

    /// <summary>Frozen attendee levels.</summary>
    [SerializeField]
    private Text[] resultLevels;

    /// <summary>Lane entry effects.</summary>
    [SerializeField]
    private RectTransform[] masks;

    /// <summary>Interactive deployment positions.</summary>
    [SerializeField]
    private MysticRealmDrag[] slots;

    /// <summary>Local uncommitted selections in the original three rows.</summary>
    private readonly int[][] teams = { new int[5], new int[5], new int[5] };

    /// <summary>Update just the speed image without replaying room entry.</summary>
    /// <param name="enabledSpeed">Active accelerated playback.</param>
    public void SetSpeed(bool enabledSpeed)
    {
        speedIcon.sprite = speeds[enabledSpeed ? 1 : 0];
    }

    /// <summary>Initialize the actual prior deployment and currently eligible roster.</summary>
    /// <param name="state">Current ownership projection.</param>
    private void Deploy(MysticRealmSave state)
    {
        var battle = Excel.mysticRealmBattleConfig[state.run.cells[target].battleId];
        deployLabels[0].text = Local(battle.Name);
        deployLabels[1].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_NEED), battle.RecommendPower);
        for (int row = 0; row < 3; row++)
        {
            Array.Clear(teams[row], 0, 5);
            var previous = state.teams?.ElementAtOrDefault(row);
            if (previous != null)
                previous.Where(id => state.heroes.Contains(id)).Take(5).ToArray().CopyTo(teams[row], 0);
        }

        vm.Heroes.Clear();
        foreach (var card in state.roster)
        {
            int group = (card.star - 1) / 3 + 1;
            int last = (card.star - 1) % 3;
            vm.Heroes.Add(new VMArenaHero
            {
                heroId = card.heroId,
                target = string.Empty,
                ChooseClick = button => Toggle(card.heroId),
                CardName = card.name,
                CardPower = card.power.ToString(),
                CardLevel = card.level.ToString(),
                CardFrame = cards[card.quality],
                Ribbon = ribbons[card.quality],
                Profession = trades[card.profession],
                Portrait = card.portrait,
                Star0 = stars[group],
                Star1 = stars[last >= 1 ? group : 0],
                Star2 = stars[last >= 2 ? group : 0]
            });
        }

        for (int i = 0; i < slots.Length; i++)
            slots[i].Bind(i, Swap);

        RefreshTeams();
    }

    /// <summary>Remove an assigned hero or fill the earliest available slot.</summary>
    /// <param name="id">Selected owner.</param>
    /// <returns>Whether an edit was made.</returns>
    private bool Toggle(int id)
    {
        if (id == 0)
            return false;

        bool present = teams.Any(row => row.Contains(id));
        foreach (var row in teams)
        {
            int index = Array.IndexOf(row, present ? id : 0);
            if (index < 0)
                continue;

            row[index] = present ? 0 : id;
            RefreshTeams();

            return true;
        }

        ShowTip(CommonText.Get(Excel.TEXT_MYSTIC_FULL_TEAM));

        return false;
    }

    /// <summary>Apply the ordered roster across three lanes or clear a full formation.</summary>
    private void Quick()
    {
        bool clear = teams.All(row => !row.Contains(0));
        for (int i = 0; i < 15; i++)
            teams[i % 3][i / 3] = clear ? 0 : snapshot.heroes.ElementAtOrDefault(i);

        RefreshTeams();
    }

    /// <summary>Swap an occupied card onto a destination within the source threshold.</summary>
    /// <param name="source">Dragged position.</param>
    /// <param name="point">Drop anchor.</param>
    private void Swap(int source, Vector2 point)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (i == source || Vector2.Distance(((RectTransform)slots[i].transform).anchoredPosition, point) >= 75)
                continue;

            int prior = teams[i / 5][i % 5];
            teams[i / 5][i % 5] = teams[source / 5][source % 5];
            teams[source / 5][source % 5] = prior;
            RefreshTeams();

            return;
        }
    }

    /// <summary>Resolve the actual imported portrait path.</summary>
    /// <param name="id">Original owner.</param>
    /// <returns>Bound body sprite.</returns>
    private Sprite Body(int id)
    {
        string key = System.IO.Path.GetFileNameWithoutExtension(Excel.heroGrowthConfig[id].BodyPortrait);

        return Array.Find(bodies, sprite => sprite.name == key);
    }

    /// <summary>Resolve the corresponding original head for a battle member.</summary>
    /// <param name="id">Hero owner.</param>
    /// <returns>Configured HeadIcon.</returns>
    private Sprite HeroHead(int id)
    {
        return heroHeads[Array.IndexOf(bodies, Body(id))];
    }

    /// <summary>Match UIManorDungeonDeployView.SortHero, including empty slots.</summary>
    /// <param name="left">First hero or zero.</param>
    /// <param name="right">Second hero or zero.</param>
    /// <returns>Descending formation column with empty slots last.</returns>
    private static int CompareColumn(int left, int right)
    {
        if (left == 0 || right == 0)
            return right.CompareTo(left);

        return Excel.fightModelConfig[right].Column.CompareTo(Excel.fightModelConfig[left].Column);
    }

    /// <summary>Sort by the original formation column, then recalculate visual totals.</summary>
    private void RefreshTeams()
    {
        long power = 0;
        for (int row = 0; row < 3; row++)
        {
            var ordered = teams[row];
            Array.Sort(ordered, CompareColumn);
            long sum = 0;
            for (int col = 0; col < 5; col++)
            {
                int id = ordered[col];
                int index = row * 5 + col;
                vacant[index].SetActive(id == 0);
                slots[index].enabled = id != 0;
                teamIcons[index].gameObject.SetActive(id != 0);
                teamTrades[index].gameObject.SetActive(id != 0);
                teamPower[index].gameObject.SetActive(id != 0);
                teamPowerBars[index].SetActive(id != 0);
                if (id == 0)
                    continue;

                var body = Body(id);
                teamIcons[index].sprite = body;
                teamIcons[index].rectTransform.sizeDelta = body.rect.size;
                teamTrades[index].sprite = professions[snapshot.roster.First(c => c.heroId == id).profession];
                teamPower[index].text = snapshot.powers[id].ToString();
                sum += snapshot.powers[id];
            }

            deployLabels[3 + row].text = sum.ToString();
            power += sum;
        }

        deployLabels[2].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_POWER), power);
        bool full = teams.All(row => !row.Contains(0));
        quickLabels[0].gameObject.SetActive(!full);
        quickLabels[1].gameObject.SetActive(full);
        for (int i = 0; i < vm.Heroes.Count; i++)
        {
            var card = vm.Heroes[i];
            card.Selected = teams.Any(row => row.Contains(card.heroId));
        }
    }

    /// <summary>Refresh the combat overlay or the final frozen results.</summary>
    /// <param name="state">Current battle.</param>
    /// <param name="ended">Whether the actual report reached the end.</param>
    private void Battle(MysticRealmSave state, bool ended)
    {
        var run = state.run;
        var report = run.pending;
        speedIcon.sprite = speeds[state.speedup ? 1 : 0];
        int index = 0;
        foreach (var lane in report.formation.OrderBy(path => path.displayOrder))
        {
            var heroes = lane.GetMembers();
            string title = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_TEAM), index + 1);
            string power = heroes.Sum(hero => (long)hero.power).ToString();
            laneLabels[2 * index].text = title;
            laneLabels[2 * index + 1].text = power;
            laneResults[2 * index].SetActive(false);
            laneResults[2 * index + 1].SetActive(false);
            if (ended)
            {
                var mvp = resultMvp[index];
                mvp.gameObject.SetActive(heroes.Length > 0);
                if (heroes.Length > 0)
                    mvp.sprite = Body(heroes.OrderByDescending(hero => hero.power).First().ownedHeroId);

                resultLabels[1 + 2 * index].text = title;
                resultLabels[2 + 2 * index].text = power;
                resultStates[2 * index].SetActive(lane.won != true);
                resultStates[2 * index + 1].SetActive(lane.won == true);
                for (int slot = 0; slot < 5; slot++)
                {
                    int field = index * 5 + slot;
                    bool active = slot < heroes.Length;
                    resultHeads[field].SetActive(active);
                    resultStars[field].SetActive(active);
                    resultEmpty[field].SetActive(!active);
                    resultLevels[field].gameObject.SetActive(active);
                    if (!active)
                        continue;

                    resultPortraits[field].sprite = HeroHead(heroes[slot].ownedHeroId);
                    resultLevels[field].text = heroes[slot].level.ToString();
                }
            }

            index++;
        }

        if (ended)
        {
            resultHeaders[0].SetActive(!report.won);
            resultHeaders[1].SetActive(report.won);
            resultLabels[0].text = Local(Excel.mysticRealmBattleConfig[run.cells[run.battleIndex].battleId].Name);
        }
        else
            StartCoroutine(EnterLanes());
    }

    /// <summary>Use the original battle cover timing.</summary>
    /// <returns>One projection per frame.</returns>
    private IEnumerator EnterLanes()
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 3)
        {
            float t = Time.unscaledTime - start;
            foreach (var mask in masks)
            {
                mask.gameObject.SetActive(true);
                mask.anchoredPosition = Vector2.right * (Mathf.Lerp(-88, 735, t / 3 * (2 - t / 3)) * 1.5f);
                mask.GetComponent<Image>().color = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01((2 - t) * 2), 2));
            }

            yield return null;
        }

        foreach (var mask in masks)
            mask.gameObject.SetActive(false);
    }
}
