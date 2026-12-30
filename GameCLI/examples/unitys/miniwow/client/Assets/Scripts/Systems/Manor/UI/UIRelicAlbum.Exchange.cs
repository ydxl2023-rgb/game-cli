using System;
using System.Collections;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Reset cooldown and same-quality surplus exchange.</summary>
public sealed partial class UIRelicAlbum
{

    /// <summary>Quote payment, accumulated refunds and remaining cooldown before confirmation.</summary>
    /// <param name="village">Current player state.</param>
    private void ShowReset(HomeVillageEntity village)
    {
        var quote = village.QuoteRelic(RelicOperation.Reset, selected, revision);
        if (quote.grants.Count > 0)
        {
            var settings = Excel.relicSettingConfig[1024];
            resetQuestion.text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_RESET),
                CommonText.Get(Excel.TEXT_RELIC_ALBUM_GEM), settings.ResetCost);
            foreach (var icon in returns)
                icon.transform.parent.gameObject.SetActive(false);

            int index = 0;
            foreach (var pair in quote.grants)
            {
                returns[index].transform.parent.gameObject.SetActive(true);
                returns[index].sprite = art[pair.Key];
                refundBorders[index].sprite = borders[materialIndex[pair.Key]];
                quantities[index].text = pair.Value.ToString();
                index++;
            }

            Reveal(3);
            StartCoroutine(Cooldown(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + quote.seconds));
        }
    }

    /// <summary>Use the same UTC seconds as the authoritative reset quote.</summary>
    /// <param name="deadline">Earliest permitted reset.</param>
    /// <returns>One tick per second while the confirmation is open.</returns>
    private IEnumerator Cooldown(long deadline)
    {
        detailActions[6].interactable = false;
        var tick = new WaitForSecondsRealtime(1);
        long left = deadline - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        while (left > 0)
        {
            countdown.text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_COOLDOWN),
                $"{left / 3600:00}:{left / 60 % 60:00}:{left % 60:00}");
            yield return tick;
            left = deadline - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        countdown.text = "";
        detailActions[6].interactable = true;
    }

    /// <summary>Inspect a cost and show conversion for a missing universal fragment.</summary>
    /// <param name="village">Current collection.</param>
    /// <param name="id">Cost item.</param>
    private void Exchange(HomeVillageEntity village, int id)
    {
        layers[8].SetActive(false);
        long gap = need - village.Count(id);
        if (gap <= 0 || !village.TryRelicConversionQuality(id, out int quality))
        {
            notice.Show(Excel.TEXT_RELIC_ALBUM_ENOUGH);

            return;
        }

        material = id;
        demand = checked((int)gap);
        exchangeIcon.sprite = art[id];
        exchangeBorder.sprite = borders[materialIndex[id]];
        sources.Clear();
        foreach (var pool in Excel.relicPoolConfig.Values)
        {
            foreach (int key in village.RelicGroup(pool.ID, quality))
            {
                var row = Excel.relicDefinitionConfig[key];
                if (row.ConvertID != material || !village.TryGetRelic(key, out _, out int starsHeld)
                    || starsHeld < row.MaxStar || village.Count(row.FragmentID) == 0)
                    continue;

                int balance = (int)Math.Min(int.MaxValue, village.Count(row.FragmentID));
                sources.Add(new VMRelicAlbumSource
                {
                    id = key,
                    art = art[row.FragmentID],
                    NameTxt = CommonText.Get(row.FragmentNameTextID),
                    NumTxt = $"0/{balance}",
                    maximum = balance,
                    change = ChangeAmount
                });
            }
        }

        sources.Sort((left, right) => right.maximum.CompareTo(left.maximum));
        vm.Sources = new VList<VMRelicAlbumSource>(new List<VMRelicAlbumSource>(sources));
        ShowDemand(0);
        Reveal(4);
    }

    /// <summary>Clamp one slider against the other committed choices.</summary>
    /// <param name="source">Changed row.</param>
    /// <param name="amount">Requested selection.</param>
    /// <returns>Actual allowed amount.</returns>
    private int ChangeAmount(VMRelicAlbumSource source, int amount)
    {
        int total = 0;
        foreach (var row in sources)
        {
            if (row != source)
                total += row.selected;
        }

        source.selected = Math.Min(demand - total, amount);
        source.NumTxt = $"{source.selected}/{source.maximum}";
        ShowDemand(total + source.selected);

        return source.selected;
    }

    /// <summary>Fill demand using the largest available surpluses first.</summary>
    private void FillSources()
    {
        int remaining = demand;
        foreach (var source in sources)
        {
            source.selected = Math.Min(remaining, source.maximum);
            source.NumTxt = $"{source.selected}/{source.maximum}";
            remaining -= source.selected;
        }

        ShowDemand(demand - remaining);
        if (remaining > 0)
            notice.Show(Excel.TEXT_RELIC_ALBUM_SHORT);
    }

    /// <summary>Show submit only when the requested gap is filled.</summary>
    /// <param name="total">Sum of chosen units.</param>
    private void ShowDemand(int total)
    {
        string tint = total >= demand ? "#4fec18" : "#ff2b2b";
        exchangeCount.text = $"<color={tint}>{total}</color>/{demand}";
        detailActions[7].gameObject.SetActive(total < demand);
        detailActions[8].gameObject.SetActive(total == demand);
    }

    /// <summary>Submit all selected donors in one inventory transaction.</summary>
    private void ConvertFragments()
    {
        var chosen = new Dictionary<int, int>();
        foreach (var source in sources)
        {
            if (source.selected > 0)
                chosen.Add(source.id, source.selected);
        }

        Post(new ReqRelicAlbum
        {
            action = RelicAlbumAction.Convert,
            revision = revision,
            id = material,
            sources = chosen
        });
    }
}
