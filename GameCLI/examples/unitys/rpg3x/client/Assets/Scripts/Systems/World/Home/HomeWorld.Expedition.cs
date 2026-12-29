using System;
using System.Linq;
using UnityEngine;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Coordinate a field encounter and report the returning party.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Quest and departure point retained until the party returns.</summary>
    private TaskInteractRequested departure;

    /// <summary>Active encounter while village simulation is paused.</summary>
    private LevelWorld level;

    /// <summary>Shared chapter and the one encounter currently deployed.</summary>
    private LevelRoute expeditionRoute;
    private int room;
    private bool savingRoom;
    private bool chapterCleared;
    private bool trial;
    private bool needsCargo;

    /// <summary>Keep the original departure rule while the village director is paused.</summary>
    private TaskParameters expeditionRule;

    /// <summary>One click may arrive before the equipment load finishes.</summary>
    private int[] pendingParty;

    /// <summary>Snapshot the formation and skills without sharing mutable Home actors.</summary>
    private LevelWorldConfigure CreateLevel(MasterEntity master, int[] party, LevelMap map)
    {
        var data = new LevelWorldConfigure
        {
            level = map,
            enemyHealthPercent = expeditionRule.enemyHealthPercent,
            enemyAttackPercent = expeditionRule.enemyAttackPercent,
            fightId = map.chapter * 100 + map.number,
            threadMode = setting.threadMode,
            deltaTime = setting.deltaTime,
            actorId = setting.actorId,
            campId = setting.campId,
            weapon = GetWeaponCondition(),
            canBlock = weaponPreviews[weaponIndex].canBlock,
            detectionRadius = ToFixed(WorldEventConfiguration.GetAI(hero.configurationId).DetectionRadius),
            guard = WorldEventConfiguration.GetGuard(hero.configurationId),
            time = setting.CreateCalendar(),
            spawnGroups = WorldEventConfiguration.BuildSpawnGroups(presentation.GetMonsterTemplate),
            chiefHeroId = master.mainHeroId,
            walkSpeed = ToFixed(setting.walkSpeed),
            map = map.terrain.CreateGrid(),
            spawn = LevelVirtualWorld.Point(map.SpawnPoint()),
            speed = ToFixed(hero.GetPropertyValue(UnitProperty.Speed)),
            properties = Enum.GetValues(typeof(UnitProperty)).Cast<UnitProperty>()
                .ToDictionary(value => (int)value, value => ToFixed(hero.GetPropertyValue(value))),
            buffs = BattleEffectConfiguration.BuildBuffs(),
            hitTimeline = presentation.hitTimeline,
            skillTimelines = presentation.skillPresentations.ToDictionary(
                authored => authored.animation,
                authored => new SkillTimeline(ToFixed(authored.duration), authored.events.Select(
                    value => new SkillFrameEvent(ToFixed(value.time), value.kind, value.dataId, value.checkType))))
        };

        PrepareSkills(data);
        foreach (var skill in logic.actor.GetSkills())
        {
            if (skill.isEnabled)
                data.learned.Add((skill.skillId, skill.level));
        }

        foreach (int id in party)
        {
            var recruit = master.GetHero(id);
            var shape = presentation.GetMonsterTemplate(recruit.configurationId);
            data.team.Add((id, WorldEventConfiguration.BuildCombatant(recruit, shape)));
        }

        return data;
    }

    /// <summary>Open the current chapter, including trial entries before the first expedition.</summary>
    internal bool OpenExpedition()
    {
        if (menuVisible || presentation.formationOpen || departure != null)
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        int id = master.tasks.GetCurrentTask()?.taskId ?? 0;
        if (id == 0 || Config.Excel.taskConfig[id].Condition != "Expedition")
        {
            id = Config.Excel.taskConfig.Values.Where(task => task.Condition == "Expedition"
                && master.tasks.GetStatus(task.ID) == TaskStatus.Claimed
                && TaskParameters.Definition(task.ID).type != TaskType.Commission)
                .OrderByDescending(task => TaskParameters.Definition(task.ID).levelChapter)
                .ThenBy(task => TaskParameters.Definition(task.ID).levelNumber)
                .Select(task => task.ID).FirstOrDefault();
        }

        if (id == 0)
            id = Config.Excel.taskConfig.Values.Where(task => task.Condition == "Expedition"
                && TaskParameters.Definition(task.ID).type != TaskType.Commission)
                .OrderBy(task => task.Order).First().ID;

        return OpenFormation(master, TaskParameters.Definition(id).facilityId, id);
    }

    /// <summary>Use the same map from the Home menu and the station.</summary>
    private bool OpenFormation(MasterEntity master, int facilityId, int id = 0)
    {
        if (id == 0)
            id = master.tasks.GetCurrentTask().taskId;

        var rule = TaskParameters.Definition(id);
        if (departure != null || rule.facilityId != facilityId)
            return false;

        var roster = master.GetHeros().Where(value => !value.injured && logic.TryGetDefender(value.heroId, out _))
            .OrderBy(value => value.heroId).ToArray();

        StopMove();
        pendingFacility = 0;
        pendingParty = null;
        presentation.ShowFormation(master, id, roster, Depart);

        return true;
    }

    /// <summary>Deploy to a named entry. Only eligible sorties can update SQL progress.</summary>
    private bool Depart(int number, int[] party)
    {
        if (departure != null || presentation.formationTask == 0 || pendingParty != null)
            return false;

        expeditionRule = TaskParameters.Definition(presentation.formationTask);
        if (party.Length > expeditionRule.partySize)
            return false;

        room = number;
        DrawCombatWeapon(SkillCastCondition.SwordShield);
        if (weaponLoading != null)
        {
            pendingParty = party;

            return true;
        }

        if (logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || logic.actor.currentSkillExecution != null)
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var point = logic.position;
        if (party.Distinct().Count() != party.Length || party.Any(id => !logic.TryGetDefender(id, out _)))
            return ShowTaskFeedback("队伍未能出发，请重新编队");

        int chapter = expeditionRule.levelChapter;
        expeditionRoute = LevelRoute.Load(chapter);
        trial = party.Length < expeditionRule.minimumParty
            || !expeditionRoute.CanSave(room, presentation.formationTask, master);
        var map = expeditionRoute.stages[room - 1];
        var data = CreateLevel(master, party, map);
        joystick.Cancel();
        pointerPressed = false;
        cameraController.floatingJoystick = false;
        battleThread.Pause();
        logic.StopMove();
        departure = new TaskInteractRequested
        {
            expeditionId = Guid.NewGuid().ToString("N"),
            taskId = presentation.formationTask,
            facilityId = expeditionRule.facilityId,
            xRaw = point.X.Raw,
            zRaw = point.Z.Raw,
            heroIds = party
        };

        needsCargo = !trial && !string.IsNullOrEmpty(expeditionRule.monsterCargo)
            && master.tasks.GetStatus(departure.taskId) != TaskStatus.Claimed;
        presentation.ShowRetreat(map.EnemyCount(), room, RequestRetreat, ApproachRoom, trial);
        level = new LevelWorld(presentation, cameraController, master);
        level.visit = trial ? null : departure.expeditionId;
        level.failed += Debug.LogException;
        level.partyUpdated += presentation.UpdateChallenge;
        level.Startup(data);

        return true;
    }

    /// <summary>Resolve combat after the fixed step has finished dispatching damage.</summary>
    private void AdvanceExpedition(float deltaTime)
    {
        if (savingRoom || presentation.showingSettlement)
        {
            level.displayWorld.Update(deltaTime, 1f);

            return;
        }

        if (level.state == PlayWorldState.Fight)
        {
            if (!chapterCleared)
                ReadSkillInput();

            ReadPointer();
            level.axis = ReadMoveAxis();
        }

        level.Update(deltaTime);
        if (level.isClosed || level.defeated)
        {
            Retreat();
            ShowTaskFeedback("队伍已返村，已通过的区域会保留。");
        }
        else if (chapterCleared || level.remaining > 0)
        {
            if (!chapterCleared)
                presentation.UpdateRemaining(level.remaining);

            GatherInField(deltaTime);
        }
        else if (needsCargo && room == expeditionRule.levelNumber && departure.collectedMaterialId == 0)
        {
            if (presentation.CollectCargo(level, expeditionRule.monsterCargo, deltaTime))
                departure.collectedMaterialId = expeditionRule.materialId;
        }
        else if (presentation.collectingFieldLoot || submittedPlant)
        {
            presentation.UpdateRemaining(0);
        }
        else if (trial)
        {
            CancelLevelInput();
            ShowSettlement(null);
        }
        else
        {
            CancelLevelInput();
            savingRoom = true;
            presentation.SavingRoom();
            XPluginUtility.FireEvent(new TaskInteractRequested
            {
                operation = TaskOperation.LevelClear, taskId = departure.taskId,
                collectedMaterialId = departure.collectedMaterialId,
                facilityId = departure.facilityId, xRaw = departure.xRaw, zRaw = departure.zRaw,
                heroIds = departure.heroIds, defeatedCount = level.enemyCount,
                levelNumber = room, routeSeed = expeditionRoute.terrain.seed, expeditionId = departure.expeditionId
            });
        }
    }

    /// <summary>Allow continuation only after durable progress has been acknowledged.</summary>
    internal bool ReceiveLevelClear(TaskResponse result)
    {
        if (!savingRoom || departure == null)
            return false;

        savingRoom = false;
        if (result == null)
        {
            Retreat();

            return ShowTaskFeedback("区域保存失败，已返村");
        }

        if (room == expeditionRule.levelNumber)
            departure.defeatedCount = level.enemyCount;

        ShowSettlement(result);

        return true;
    }

    private void ShowSettlement(TaskResponse result)
    {
        var stages = expeditionRoute.stages;
        var next = room < stages.Count ? stages[room] : null;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        string cargo = !trial && room == expeditionRule.levelNumber
            && master.tasks.GetStatus(departure.taskId) != TaskStatus.Claimed
            ? UILevelExpedition.Rewards(departure.taskId, presentation.tradeRoute.businesses) : null;
        presentation.ShowSettlement(stages[room - 1], next, result, cargo, level.summary, level.gathered, master, RequestRetreat, () =>
        {
            CompleteRoom();
            if (!chapterCleared)
                ApproachRoom();
        });
    }

    /// <summary>Keep the chapter loaded and deploy the next area as soon as the checkpoint clears.</summary>
    private void CompleteRoom()
    {
        var completed = expeditionRoute.stages[room - 1];
        chapterCleared = room == expeditionRoute.stages.Count;
        if (chapterCleared)
        {
            presentation.FinishChapter(completed);

            return;
        }

        var next = expeditionRoute.stages[room];
        room = next.number;
        level.AdvanceRoom(next);
        presentation.OpenNextRoom(completed, next, level.remaining);
    }

    /// <summary>Travel is optional. The new guards already exist before this click.</summary>
    private void ApproachRoom()
    {
        CancelPicking();
        level.ApproachRoom();
    }

    /// <summary>Defeat and save failures still have an unconditional exit.</summary>
    private void RequestRetreat()
    {
        if (needsCargo && room == expeditionRule.levelNumber && departure.collectedMaterialId == 0)
        {
            presentation.ShowFieldResult(level.remaining > 0 ? "击败守军，找回" + expeditionRule.monsterCargo
                : "靠近拾取" + expeditionRule.monsterCargo + "后返村");

            return;
        }

        if (level.remaining == 0 && !chapterCleared && !presentation.showingSettlement)
            return;

        if (!savingRoom)
            Retreat();
    }

    /// <summary>Return only the completed story objective, never rewards for future missions.</summary>
    private void Retreat()
    {
        var result = departure;
        bool practice = trial;
        ReturnToVillage();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (practice)
            ShowTaskFeedback("已退出试炼，远征进度不变");
        else if (result.defeatedCount > 0 && master.tasks.GetStatus(result.taskId) != TaskStatus.Claimed)
        {
            requestedRepair = result.facilityId;
            XPluginUtility.FireEvent(result);
        }
        else
            ShowTaskFeedback("已返村，可在探索中重新编队");
    }

    private void CancelLevelInput()
    {
        CancelPicking();
        pointerPressed = false;
        joystick.Cancel();
        level.axis = Vector2.zero;
    }

    /// <summary>Restore Home controls and discard the temporary roster.</summary>
    private void ReturnToVillage()
    {
        CancelLevelInput();
        submittedPlant = null;
        presentation.ClearFieldLoot();
        presentation.ClearCargo();
        level.Shutdown();
        level = null;
        SyncChiefControls();
        joystick.Cancel();
        presentation.CloseFormation();
        departure = null;
        expeditionRoute = null;
        trial = false;
        expeditionRule = null;
        chapterCleared = false;
        savingRoom = false;
        ReturnToUnarmed();
    }
}
