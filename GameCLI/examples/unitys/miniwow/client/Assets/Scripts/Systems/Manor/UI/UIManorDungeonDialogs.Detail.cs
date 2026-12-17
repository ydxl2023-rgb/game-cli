using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Project the selected lane's effective health changes into the original statistics modal.</summary>
public sealed partial class UIManorDungeonDialogs
{
    /// <summary>Ordered combatants.</summary>
    [SerializeField]
    private GameObject[] statRows;

    /// <summary>Selected and unselected tab states.</summary>
    [SerializeField]
    private GameObject[] statTabs;

    /// <summary>Participant portraits.</summary>
    [SerializeField]
    private Image[] statFaces;

    /// <summary>Proportional result bars.</summary>
    [SerializeField]
    private Image[] statBars;

    /// <summary>Damage, resistance and healing colors.</summary>
    [SerializeField]
    private Sprite[] statColors;

    /// <summary>Participant names and signed totals.</summary>
    [SerializeField]
    private Text[] statLabels;

    /// <summary>Project each effective hit once against its recorded source and recipient.</summary>
    /// <param name="mode">Damage, received damage or healing tab.</param>
    private void Detail(int mode)
    {
        StopAllCoroutines();
        var lane = snapshot.run.pending.formation.OrderBy(row => row.displayOrder).ElementAt(target);
        var members = lane.GetMembers();
        var values = new long[members.Length];
        foreach (var action in lane.encounters.SelectMany(room => room.rounds).SelectMany(round => round.actions))
        {
            foreach (var effect in action.effects)
            {
                foreach (var hit in effect.targets)
                {
                    int id = mode == 1 ? hit.instanceId : effect.sourceId ?? action.casterId;
                    int slot = Array.FindIndex(members, member => member.instanceId == id);
                    if (slot >= 0)
                        values[slot] += mode == 2 ? Math.Max(0L, hit.delta) : Math.Max(0L, -(long)hit.delta);
                }
            }
        }

        long total = Math.Max(1, values.Sum());
        for (int i = 0; i < 3; i++)
        {
            statTabs[i * 2].SetActive(i == mode);
            statTabs[i * 2 + 1].SetActive(i != mode);
        }

        for (int i = 0; i < statRows.Length; i++)
        {
            statRows[i].SetActive(i < members.Length);
            if (i >= members.Length)
                continue;

            int hero = members[i].ownedHeroId;
            statFaces[i].sprite = HeroHead(hero);
            statLabels[i * 2].text = CommonText.Get(Excel.blacksmithHeroConfig[hero].NameTextID);
            statLabels[i * 2 + 1].text = $"{values[i]} <color=#ffa627>( {100d * values[i] / total:F0}% )</color>";
            statBars[i].sprite = statColors[mode];
        }

        StartCoroutine(RaiseBars(values));
    }

    /// <summary>Animate against the highest individual value for half a second.</summary>
    /// <param name="values">Selected category totals.</param>
    /// <returns>One display update per frame.</returns>
    private IEnumerator RaiseBars(long[] values)
    {
        float maximum = Math.Max(1L, values.DefaultIfEmpty().Max());
        float start = Time.unscaledTime;
        float t;
        do
        {
            t = Mathf.Clamp01((Time.unscaledTime - start) * 2);
            for (int i = 0; i < values.Length; i++)
                statBars[i].fillAmount = values[i] / maximum * (1 - Mathf.Pow(1 - t, 5));

            yield return null;
        }
        while (t < 1);
    }
}
