"""Prepare scoped integration hunks without writing the shared Unity project."""
import difflib
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
changes = []


def change(relative, edits):
    path = ROOT / relative
    before = path.read_text(encoding="utf-8-sig")
    after = before
    for old, new in edits:
        assert after.count(old) == 1, (relative, old[:80], after.count(old))
        after = after.replace(old, new)
    patch = "".join(difflib.unified_diff(before.splitlines(True), after.splitlines(True),
        fromfile="a/" + str(path.relative_to(ROOT.parents[2])).replace("\\", "/"),
        tofile="b/" + str(path.relative_to(ROOT.parents[2])).replace("\\", "/")))
    name = path.stem + ".patch"
    (HERE / name).write_text(patch, encoding="utf-8")
    candidate = HERE / "candidate" / relative
    candidate.parent.mkdir(parents=True, exist_ok=True)
    candidate.write_text(after, encoding="utf-8")
    changes.append({"path": relative, "baseSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                    "patch": name, "candidateSha256": hashlib.sha256(after.encode()).hexdigest()})


change("client/Assets/Scripts/Systems/Recruit/RecruitEntity.cs", [
    ("/// <summary>Recruitment receipts committed with village inventory and rewards.</summary>",
     """/// <summary>A committed hero activation reward still awaiting presentation acknowledgement.</summary>
public sealed class HeroRewardReceipt
{
    /// <summary>Task receipt that atomically owns this result.</summary>
    public int taskId { get; set; }

    /// <summary>Original AutoUse activation item.</summary>
    public int itemId { get; set; }

    /// <summary>Actual activated or duplicate hero.</summary>
    public int heroId { get; set; }

    /// <summary>Whether this result added a new owned hero.</summary>
    public bool newHero { get; set; }

    /// <summary>Fragments committed for duplicate units of this result.</summary>
    public long fragments { get; set; }
}

/// <summary>Recruitment receipts committed with village inventory and rewards.</summary>"""),
    ("public sealed class RecruitSave\n{", """public sealed class RecruitSave
{
    /// <summary>Reward results awaiting acknowledgement, separate from paid normal-call results.</summary>
    public List<HeroRewardReceipt> pendingRewards
    { get; set; } = new List<HeroRewardReceipt>();
""")])

change("client/Assets/Scripts/Systems/Home/HeroCollectionEntity.cs", [
    ("using System.Collections.Generic;", "using System;\nusing System.Collections.Generic;"),
    ("    /// <summary>Updates primary data and materializes newly committed recruits.</summary>",
     """    /// <summary>Applies a configured AutoUse hero reward inside the caller's aggregate transaction.</summary>
    /// <param name="next">Detached village candidate, including other rewards in the same batch.</param>
    /// <param name="result">Existing recruitment result definition and original activation item.</param>
    /// <param name="amount">Number of activation items in this reward.</param>
    /// <param name="taskId">Task receipt committed by the caller with the complete batch.</param>
    public void ActivateReward(HomeVillageSave next, Config.RecruitResult result, long amount, int taskId)
    {
        if (amount <= 0 || result.AutoUseItemID <= 0 || result.ChipID <= 0 || result.DuplicateFragments <= 0
            || !Config.Excel.recruitHeroConfig.ContainsKey(result.ID)
            || !Config.Excel.blacksmithHeroConfig.ContainsKey(result.ID))
            throw new InvalidOperationException("Hero activation reward configuration is incomplete.");

        bool owned = next.heroId == result.ID || next.recruit.heroes.Contains(result.ID);
        long duplicates = amount - (owned ? 0 : 1);
        long fragments = checked(duplicates * result.DuplicateFragments);
        next.items.TryGetValue(result.ChipID, out long pieces);
        next.items[result.ChipID] = checked(pieces + fragments);
        if (!owned)
            next.recruit.heroes.Add(result.ID);

        next.recruit.pendingRewards.Add(new HeroRewardReceipt {
            taskId = taskId,
            itemId = result.AutoUseItemID,
            heroId = result.ID,
            newHero = !owned,
            fragments = fragments
        });
    }

    /// <summary>Updates primary data and materializes newly committed recruits.</summary>""")])

change("client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs", [
    ("        foreach (var reward in definition.Rewards)\n            Add(next, reward.Id, reward.Num);", """        foreach (var reward in definition.Rewards)
        {
            var activation = Config.Excel.recruitResultConfig.Values
                .SingleOrDefault(result => result.AutoUseItemID > 0 && result.AutoUseItemID == reward.Id);
            if (activation != null)
                heroes.ActivateReward(next, activation, reward.Num, definition.ID);
            else
                Add(next, reward.Id, reward.Num);
        }"""),
    ("    /// <summary>Releases the owned entity projections.</summary>", """    /// <summary>Acknowledges only the currently displayed durable hero-reward result.</summary>
    /// <param name="taskId">Task receipt captured by the visible widget.</param>
    /// <param name="itemId">Activation item captured by the visible widget.</param>
    /// <returns>Whether the first pending result matched and was removed exactly once.</returns>
    public bool AcknowledgeHeroReward(int taskId, int itemId)
    {
        var pending = state.recruit.pendingRewards.FirstOrDefault();
        if (pending == null || pending.taskId != taskId || pending.itemId != itemId)
            return false;

        var next = Snapshot();
        next.recruit.pendingRewards.RemoveAt(0);
        Commit(next);

        return true;
    }

    /// <summary>Releases the owned entity projections.</summary>""")])

change("client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs", [
    ("        var saved = home.village.Snapshot().blacksmith;\n        long count = saved.forged.Values.Sum();", """        var saved = home.village.Snapshot().blacksmith;
        var blacksmith = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.HeroEquipmentLevel,
            param1 = 1,
            param2 = 0,
            param3 = 1,
            value = blacksmith.CountEquippedHeroes(home.village)
        });
        long count = saved.forged.Values.Sum();""")])

change("client/Assets/Scripts/Systems/BattleEntry/BattleEntrySystem.cs", [
    ("        Subscribe<HomeVillageChanged>(OnVillageChanged);", """        Subscribe<HomeVillageChanged>(OnVillageChanged);
        Subscribe<TaskChanged>(OnTaskChanged);"""),
    ("    private void OnVillageChanged(HomeVillageChanged message)\n    {", """    private void OnVillageChanged(HomeVillageChanged message)
    {
        ReportDeployment();"""),
    ("        var village = home.village;\n        foreach (int stageId", """        var village = home.village;
        ReportDeployment();
        foreach (int stageId"""),
    ("    /// <summary>Accepts only the current runtime's actual ready formation as an assembly observation.</summary>",
     """    /// <summary>Replays committed deployment when the task collection advances.</summary>
    /// <param name="message">Authoritative task change.</param>
    private void OnTaskChanged(TaskChanged message)
    {
        ReportDeployment();
    }

    /// <summary>Reports current real village residents, never cumulative toggle operations.</summary>
    private static void ReportDeployment()
    {
        var manager = XEntityManager.GetSingleton();
        if (!manager.TryGetEntity(nameof(HomeEntity), out var value))
            return;

        var home = (HomeEntity)value;
        if (!home || !home.IsInitialized())
            return;

        var saved = home.village.Snapshot();
        var deployment = BattleDeploymentEntity.Capture(saved, home.village.heroes);
        if (BattleDeploymentEntity.Validate(saved, home.village.heroes, deployment, false)
            != BattleDeploymentStatus.Unchanged)
            return;

        XPluginUtility.FireEvent(new TaskProgressReported {
            condition = Config.ETaskConditionType.EquipHeroTimes,
            value = deployment.slots.Count
        });
    }

    /// <summary>Accepts only the current runtime's actual ready formation as an assembly observation.</summary>""")])

change("client/Assets/Scripts/Systems/Recruit/RecruitSystem.cs", [
    ("        Subscribe<TaskChanged>(OnTaskChanged);", """        Subscribe<TaskChanged>(OnTaskChanged);
        Subscribe<TaskClaimed>(OnTaskClaimed);
        Subscribe<ReqHeroRewardClose>(OnHeroRewardClose);"""),
    ("        CloseRecruit();\n        if (navigation != null)", """        CloseRecruit();

        Type[] widgets = {
            typeof(UIHeroReward)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        if (navigation != null)"""),
    ("using System.Linq;", "using System.Linq;\nusing System;"),
    ("            || UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out _))", """            || UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out _)
            || UISystem.GetSingleton().TryGetWidget<UIHeroReward>(out _))"""),
    ("        CloseRecruit();\n    }\n\n    /// <summary>Releases modal ownership", """        CloseRecruit();
        ShowHeroReward();
    }

    /// <summary>Releases modal ownership"""),
    ("        CloseRecruit();\n    }\n\n    /// <summary>Acknowledges the displayed result", """        CloseRecruit();
        ShowHeroReward();
    }

    /// <summary>Acknowledges the displayed result"""),
    ("                .Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call));\n    }", """                .Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call));

        ShowHeroReward();
    }"""),
    ("    /// <summary>Publishes the saved absolute count when the Home transaction owner is available.</summary>", """    /// <summary>Opens activation presentation only after a successful aggregate reward commit.</summary>
    /// <param name="message">Actual task claim result.</param>
    private void OnTaskClaimed(TaskClaimed message)
    {
        if (message.result != TaskClaimResult.Claimed)
            return;

        ShowHeroReward();
    }

    /// <summary>Replays the durable reward queue through the framework's existing page ownership.</summary>
    private void ShowHeroReward()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        var ui = UISystem.GetSingleton();
        if (!IsActive() || saved.recruit.pendingRewards.Count == 0 || saved.recruit.pendingCall != 0
            || saved.recruit.pendingHorn != 0 || openingStep != null
            || ui.TryGetWidget<UIRecruitCall>(out _) || ui.TryGetWidget<UIRecruit>(out _)
            || ui.TryGetWidget<UIRecruitWhistle>(out _))
            return;

        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged {
            systemId = 10010,
            visible = true,
            hideMainUI = true
        });
        ui.OpenWidget<UIHeroReward>(OnHeroRewardOpened);
    }

    /// <summary>Projects the latest pending receipt after actual widget resource readiness.</summary>
    /// <param name="widget">Framework-owned obtained-hero page.</param>
    private void OnHeroRewardOpened(UIHeroReward widget)
    {
        if (widget)
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var receipt = home.village.Snapshot().recruit.pendingRewards.FirstOrDefault();
            if (receipt != null)
                widget.Invalidate(receipt);
        }
        else
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = false });
    }

    /// <summary>Consumes only the matching presentation receipt, never hero ownership or reward money.</summary>
    /// <param name="message">Actual page acknowledgement.</param>
    private void OnHeroRewardClose(ReqHeroRewardClose message)
    {
        var ui = UISystem.GetSingleton();
        if (!ui.TryGetWidget<UIHeroReward>(out var widget))
            return;

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home.village.AcknowledgeHeroReward(message.taskId, message.itemId))
            return;

        var next = home.village.Snapshot().recruit.pendingRewards.FirstOrDefault();
        if (next != null)
            widget.Invalidate(next);
        else
        {
            Type[] widgets = {
                typeof(UIHeroReward)
            };

            ui.CloseWidget(widgets, immediate: true);
            XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10010, visible = false });
        }
    }

    /// <summary>Publishes the saved absolute count when the Home transaction owner is available.</summary>""")])

change("client/Assets/Scripts/Systems/Home/HomeSystem.cs", [
    ("        var configuration = Config.Excel.taskConfig[message.taskId];\n        if (configuration.Rewards.Count == 0)",
     """        XPluginUtility.FireEvent(new HomeVillageChanged());
        var configuration = Config.Excel.taskConfig[message.taskId];
        if (configuration.Rewards.Count == 0)""")])

change("client/Assets/Scripts/Systems/Home/UI/UIHomeOpening.Rewards.cs", [
    ("using System.Collections.Generic;", "using System.Collections.Generic;\nusing System.Linq;"),
    ("            var configuration = pendingRewards.Dequeue();\n            var icons", """            var configuration = pendingRewards.Dequeue();
            var rewards = configuration.Rewards.Where(reward => !Config.Excel.recruitResultConfig.Values
                .Any(result => result.AutoUseItemID > 0 && result.AutoUseItemID == reward.Id)).ToArray();
            if (rewards.Length == 0)
                continue;

            var icons"""),
    ("            foreach (var reward in configuration.Rewards)", "            foreach (var reward in rewards)")])

(HERE / "patch-manifest.json").write_text(json.dumps(changes, indent=2), encoding="utf-8")
print(json.dumps(changes, indent=2))
