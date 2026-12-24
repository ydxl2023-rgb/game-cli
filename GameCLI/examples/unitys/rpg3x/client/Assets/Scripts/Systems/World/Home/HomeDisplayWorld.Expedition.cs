using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Party selection and remaining enemies on the Home HUD.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Selection or retreat controls for the current visit.</summary>
    private GameObject formation;

    /// <summary>Enemy counter on the retreat control.</summary>
    private Text retreatLabel;
    private Transform villageHud;
    private UIWorldTime villageTime;
    private UIHome partyHud;

    /// <summary>Last enemy count rendered.</summary>
    private int remaining;

    /// <summary>Whether the visit occupies the facility prompt.</summary>
    public bool formationOpen
    {
        get { return formation; }
    }

    /// <summary>Preselect a party and allow replacements before deployment.</summary>
    /// <param name="heroes">Available defenders.</param>
    /// <param name="minimum">Fewest companions allowed to depart.</param>
    /// <param name="size">Maximum companions in the formation.</param>
    /// <param name="depart">Submit a snapshot of the selection.</param>
    public void ShowFormation(HeroEntity[] heroes, int minimum, int size, Func<int[], bool> depart)
    {
        CloseFormation();
        formation = CreateVisit("ExpeditionFormation", 0.43f);
        var selected = heroes.Take(size).Select(value => value.heroId).ToList();
        var labels = new Dictionary<int, Text>();
        var buttons = new Dictionary<int, Button>();
        var launch = VisitButton(formation, "Depart", new Vector2(160, -146), "Expedition");
        var cancel = VisitButton(formation, "CancelFormation", new Vector2(-160, -146), "Dismiss");
        ActionLabel(cancel).text = "取消";
        cancel.onClick.AddListener(CloseFormation);
        launch.onClick.AddListener(() => depart(selected.ToArray()));

        int columns = heroes.Length == 4 ? 2 : 3;
        for (int i = 0; i < heroes.Length; i++)
        {
            int id = heroes[i].heroId;
            int rowSize = Math.Min(columns, heroes.Length - i / columns * columns);
            float x = (i % columns - (rowSize - 1) * 0.5f) * 306;
            var position = new Vector2(x, 65 + i / columns * 210);
            var button = VisitButton(formation, "Companion_" + id, position, "Companion");
            buttons.Add(id, button);
            labels.Add(id, ActionLabel(button));

            button.onClick.AddListener(() =>
            {
                if (!selected.Remove(id))
                {
                    if (selected.Count == size)
                        selected.RemoveAt(0);

                    selected.Add(id);
                }

                RefreshSelection();
            });
        }

        RefreshSelection();

        void RefreshSelection()
        {
            foreach (var hero in heroes)
            {
                int slot = selected.IndexOf(hero.heroId);
                string name = TaskParameters.Read(hero.recruitTaskId).heroName;
                buttons[hero.heroId].image.color = slot < 0 ? new Color(0.65f, 0.65f, 0.65f) : Color.white;
                labels[hero.heroId].color = slot < 0 ? Color.white : new Color(1f, 0.9f, 0.45f);
                labels[hero.heroId].text = name + (slot < 0 ? "\n留守" : "\n出战 " + (slot + 1));
            }

            launch.interactable = selected.Count >= minimum;
            ActionLabel(launch).text = CommonText.Get(Config.Excel.HOME_HERO_DEPLOY, selected.Count, size);
        }
    }

    /// <summary>Replace the party selector with one compact retreat control.</summary>
    /// <param name="count">Initial wave size.</param>
    /// <param name="retreat">Leave without claiming the task.</param>
    public void ShowRetreat(int count, Action retreat, Action march)
    {
        CloseFormation();
        formation = CreateVisit("ExpeditionCombat", 0.91f);
        var button = VisitButton(formation, "Retreat", new Vector2(-298, 0), "Dismiss");
        var advance = VisitButton(formation, "March", new Vector2(298, 0), "Expedition");
        ActionLabel(advance).text = "前往营地";
        advance.onClick.AddListener(() => march());
        button.onClick.AddListener(() => retreat());
        villageHud = formation.transform.parent;
        formation.transform.SetParent(villageHud.parent, false);
        partyHud = villageHud.GetComponent<UIHome>();
        partyHud.PlaceChallenge(formation.transform);
        villageHud.gameObject.SetActive(false);
        if (UISystem.GetSingleton().TryGetWidget(out villageTime))
            villageTime.gameObject.SetActive(false);

        retreatLabel = ActionLabel(button);
        remaining = -1;
        UpdateRemaining(count);
    }

    /// <summary>Share the chief's taunt control while the village HUD is hidden.</summary>
    public void UpdateChallenge(Oathx.Battle.IActor chief)
    {
        partyHud.ShowChallenge(chief, true);
    }

    /// <summary>Refresh the counter only on enemy deaths.</summary>
    /// <param name="count">Living enemies in this wave.</param>
    public void UpdateRemaining(int count)
    {
        if (remaining != count)
        {
            remaining = count;
            retreatLabel.text = $"撤退 · 剩余 {count}";
        }
    }

    /// <summary>Remove the current controls immediately on return or cancellation.</summary>
    public void CloseFormation()
    {
        if (formation)
        {
            if (villageHud)
            {
                partyHud.PlaceChallenge(null);
                partyHud = null;
                villageHud.gameObject.SetActive(true);
            }

            if (villageTime)
                villageTime.gameObject.SetActive(true);

            villageTime = null;
            villageHud = null;
            formation.SetActive(false);
            UnityEngine.Object.Destroy(formation);
            formation = null;
            retreatLabel = null;
        }
    }
}
