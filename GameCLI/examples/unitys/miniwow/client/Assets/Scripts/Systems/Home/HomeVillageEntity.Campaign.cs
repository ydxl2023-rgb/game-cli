using System;
using System.Linq;
using Config;

/// <summary>Own the local captain, frozen campaign results and stage reward receipts.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Resume only the committed pending report.</summary>
    internal long campaignPending
    { get { return state.campaign.pending; } }

    /// <summary>UTC confirmation expiry, zero outside confirmation.</summary>
    internal long campaignDeadline
    { get { return state.campaign.deadline; } }

    /// <summary>Authoritative serial for stale requests.</summary>
    internal long campaignRevision
    { get { return state.campaign.revision; } }

    /// <summary>First uncleared stage in configured order, clamped after the last victory.</summary>
    private int campaignStage
    {
        get
        {
            var stages = Excel.manorCampaignConfig.Keys;
            int first = Excel.manorCampaignGlobalConfig[1].InitManorBattleID;

            return stages.Where(id => id >= first && !state.campaign.victories.ContainsKey(id))
                .DefaultIfEmpty(stages.Max()).Min();
        }
    }

    /// <summary>Project a detached list or a single selected video.</summary>
    /// <param name="page">Requested presentation.</param>
    /// <param name="id">Reward or report key.</param>
    /// <param name="now">UTC milliseconds.</param>
    /// <returns>Snapshot without unrelated video payloads.</returns>
    internal ManorCampaignView ReadCampaign(CampaignPage page, long id, long now)
    {
        var save = state.campaign;
        var setup = Excel.manorCampaignGlobalConfig[1];
        var reports = save.records.Select(record => new CampaignReportView
        {
            id = record.id,
            stageId = record.stageId,
            win = record.won,
            kills = record.kills
        }).ToArray();

        var roster = HeroCard.Capture(this).Where(card => card.star > 0 && EligibleCaptainHero(card.heroId))
            .OrderByDescending(card => card.power).Select(card => new CampaignHeroView
            {
                id = card.heroId,
                power = card.power,
                level = card.level,
                star = card.star
            }).ToArray();

        return new ManorCampaignView
        {
            page = page,
            revision = save.revision,
            currentId = campaignStage,
            claimed = save.claimed.ToArray(),
            cleared = save.victories.Keys.ToArray(),
            heroes = save.heroes.ToArray(),
            roster = roster,
            reports = reports,
            result = reports.FirstOrDefault(row => row.id == id),
            seconds = (int)Math.Max(0L, (save.deadline - now + 999) / 1000),
            rewardId = page == CampaignPage.Reward ? (int)id : 0,
            helpLimit = setup.BattleHelpTimesLimit,
            playerLimit = setup.BattlePlayerNum,
            speedup = save.speedup,
            battle = page == CampaignPage.Battle ? save.records.Find(row => row.id == id)?.Read() : null
        };
    }

    /// <summary>Commit one command against a single version of the shared village.</summary>
    /// <param name="command">Action from the current page.</param>
    /// <param name="revision">Revision presented to the player.</param>
    /// <param name="now">UTC milliseconds.</param>
    /// <param name="id">Stage or receipt.</param>
    /// <param name="selection">Edited formation.</param>
    /// <returns>Zero on success or a localized rejection.</returns>
    internal int ChangeCampaign(CampaignControl command, long revision, long now, long id, int[] selection)
    {
        if (!manorUnlocked || state.manor.level <= 0 || revision != campaignRevision
            || campaignPending != 0 && command != CampaignControl.Finish && command != CampaignControl.Speed
            || campaignDeadline != 0 && command != CampaignControl.Close && command != CampaignControl.Confirm)
            return Excel.TEXT_CAMPAIGN_REJECT;

        var next = Candidate(VillageWrite.Manor | VillageWrite.Daily | VillageWrite.Trial);
        var save = next.campaign;
        var setup = Excel.manorCampaignGlobalConfig[1];
        int stage = campaignStage;
        save.revision = checked(revision + 1);
        switch (command)
        {
            case CampaignControl.Party:
                if (stage != id)
                    return Excel.TEXT_CAMPAIGN_LOCKED;

                if (save.team != 0)
                    return 0;

                save.team = save.revision;
                break;
            case CampaignControl.Leave:
                save.team = 0;
                break;
            case CampaignControl.Save:
                int error = CheckCampaignTeam(selection);
                if (error != 0)
                    return error;

                save.heroes = selection.ToArray();
                break;
            case CampaignControl.Challenge:
            case CampaignControl.Confirm:
                if (save.team == 0 || save.victories.ContainsKey(stage))
                    return Excel.TEXT_CAMPAIGN_REJECT;

                if (!HeroCard.Capture(this).Any(card => card.deployed))
                    return Excel.TEXT_CAMPAIGN_NODEPLOY;

                int invalid = CheckCampaignTeam(save.heroes);
                if (invalid != 0)
                    return invalid;

                if (command == CampaignControl.Challenge)
                    save.deadline = checked(now + setup.BattleWaitTime);
                else if (save.deadline <= now)
                    return Excel.TEXT_CAMPAIGN_TIMEOUT;
                else if (!ResolveCaptain(save, stage))
                    return Excel.TEXT_CAMPAIGN_REJECT;
                break;
            case CampaignControl.Close:
                if (save.deadline == 0)
                    return Excel.TEXT_CAMPAIGN_REJECT;

                save.deadline = 0;
                break;
            case CampaignControl.Speed:
                save.speedup = !save.speedup;
                break;
            case CampaignControl.Finish:
                if (id == 0 || save.pending != id || save.records[0].id != id)
                    return Excel.TEXT_CAMPAIGN_EXPIRED;

                var result = save.records[0];
                if (result.won)
                {
                    save.victories.Add(result.stageId, result.Read().attemptId);
                    next.manor.population += Excel.manorCampaignConfig[result.stageId].Pop;
                    next.manor.revision++;
                }

                save.pending = 0;
                break;
            case CampaignControl.Claim:
                if (id <= 0 || id > int.MaxValue || !save.victories.ContainsKey((int)id)
                    || !save.claimed.Add((int)id))
                    return Excel.TEXT_CAMPAIGN_REJECT;

                ClaimCampaign(next, Excel.manorCampaignConfig[(int)id]);
                break;
            default:
                return Excel.TEXT_CAMPAIGN_REJECT;
        }

        Commit(next);

        return 0;
    }

    /// <summary>Require real living heroes with installed battle resources.</summary>
    /// <param name="id">Owned hero identity.</param>
    /// <returns>Whether this hero can participate.</returns>
    private bool EligibleCaptainHero(int id)
    {
        return heroes.Contains(id) && heroes.Find(id).healthPercent > 0 && HeroResources.BattleReady(id);
    }

    /// <summary>Validate the selected formation again after the countdown.</summary>
    /// <param name="ids">Selected hero identities.</param>
    /// <returns>Zero on success, otherwise a localized rejection.</returns>
    private int CheckCampaignTeam(int[] ids)
    {
        if (ids == null || ids.Length == 0)
            return Excel.TEXT_CAMPAIGN_EMPTY;

        if (ids.Length > Excel.manorCampaignGlobalConfig[1].TeamSize || ids.Distinct().Count() != ids.Length
            || !ids.All(EligibleCaptainHero))
            return Excel.TEXT_CAMPAIGN_INVALID;

        return 0;
    }

    /// <summary>Resolve once before playback and preserve the outcome through interruption.</summary>
    /// <param name="save">Candidate captain state.</param>
    /// <param name="stage">Validated current stage.</param>
    /// <returns>Whether a complete report was frozen.</returns>
    private bool ResolveCaptain(CampaignSave save, int stage)
    {
        var owners = save.heroes.Select(id => heroes.Find(id)).ToArray();
        var gear = save.heroes.Select(id => BlacksmithEntity.CaptureAttributes(state, id)).ToArray();
        var report = FightResolver.ResolveCampaign(Guid.NewGuid().ToString("N"), owners, gear, stage);
        if (report == null || report.mode != FightMode.ManorCampaign || report.stageId != stage)
            return false;

        var record = new CampaignRecord
        {
            id = save.revision,
            stageId = stage,
            won = report.won,
            kills = FightResolver.CampaignKills(report)
        };

        record.Freeze(report);
        save.records.Insert(0, record);
        if (save.records.Count > Excel.manorCampaignGlobalConfig[1].BattleRecordLimit)
            save.records.RemoveAt(save.records.Count - 1);

        save.deadline = 0;
        save.pending = record.id;

        return true;
    }

    /// <summary>Apply items and automatic worker recruitment with the stage receipt.</summary>
    /// <param name="next">Private transaction candidate.</param>
    /// <param name="stage">Cleared stage.</param>
    private static void ClaimCampaign(HomeVillageSave next, ManorCampaign stage)
    {
        var land = next.manor;
        for (int i = 0; i < stage.RewardItemIDs.Count; i++)
        {
            var item = Excel.manorCampaignItemConfig[stage.RewardItemIDs[i]];
            int amount = stage.RewardAmounts[i];
            if (item.WorkerID == 0)
            {
                Add(next, item.ID, amount);
                continue;
            }

            var template = Excel.manorWorkerConfig[item.WorkerID];
            var random = new Random();
            for (int j = 0; j < amount; j++)
            {
                var worker = new ManorWorkerState
                {
                    id = ++land.serial,
                    defId = template.ID,
                    level = 1,
                    talent = random.Next((int)template.TalentMin, (int)template.TalentMax + 1)
                };

                worker.power = ManorPower(worker);
                land.workers.Add(worker);
            }
        }

        land.revision++;
    }
}
