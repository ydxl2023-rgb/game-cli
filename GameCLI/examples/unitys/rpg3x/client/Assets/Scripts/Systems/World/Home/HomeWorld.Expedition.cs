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

    /// <summary>Current room only. A construction drop must be durable before collection.</summary>
    private enum CargoStage
    {
        None,
        Save,
        Collect
    }

    /// <summary>Pending mission drop in the active room.</summary>
    private CargoStage cargoStage;

    /// <summary>Active expedition objective while the village director is paused.</summary>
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
            bodyRadius = ToFixed(Config.Excel.characterConfig[hero.configurationId].BodyRadius),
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
        logic.Pause();

        departure = new TaskInteractRequested
        {
            expeditionId = Guid.NewGuid().ToString("N"),
            taskId = presentation.formationTask,
            facilityId = expeditionRule.facilityId,
            xRaw = point.X.Raw,
            zRaw = point.Z.Raw,
            heroIds = party
        };

        presentation.ShowRetreat(map.EnemyCount(), room, RequestRetreat, ApproachRoom, trial);
        level = new LevelWorld(presentation, cameraController, master);
        PrepareCargo(master);
        level.failed += Debug.LogException;
        level.partyUpdated += presentation.UpdateChallenge;
        level.Startup(data);

        return true;
    }

    /// <summary>Restore a cleared room only for the same active contract and chapter seed.</summary>
    /// <param name="master">Authoritative village progress at entry.</param>
    private void PrepareCargo(MasterEntity master)
    {
        cargoStage = CargoStage.None;
        var task = master.tasks.GetCurrentTask();
        bool active = task?.taskId == departure.taskId && !task.claimed && room == expeditionRule.levelNumber;
        int boss = trial || active ? 0 : expeditionRoute.BossContract(room);
        if (boss > 0 && master.tasks.GetStatus(boss) != TaskStatus.Claimed)
        {
            expeditionRule = TaskParameters.Definition(boss);
            departure.taskId = boss;
            departure.facilityId = expeditionRule.facilityId;
            departure.collectedMaterialId = 0;
            task = master.tasks.GetTask(boss);
            active = true;
        }

        level.cargoFromBoss = !trial && active && expeditionRule.cargoFromBoss;
        if (!trial && active && !string.IsNullOrEmpty(expeditionRule.monsterCargo))
        {
            cargoStage = expeditionRule.buildFor > 0 ? CargoStage.Save : CargoStage.Collect;
            if (cargoStage == CargoStage.Save && task?.cargoSeed == expeditionRoute.terrain.seed
                && !string.IsNullOrEmpty(task.cargoVisit))
            {
                departure.expeditionId = task.cargoVisit;
                level.savedCargo = new Vector3(f64.FromRaw(task.cargoXRaw).Float, 0f,
                    f64.FromRaw(task.cargoZRaw).Float);
                cargoStage = CargoStage.Collect;
            }
        }

        level.visit = trial || active && task?.cargoOnly == true ? null : departure.expeditionId;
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
        else if (cargoStage == CargoStage.Save)
        {
            SubmitRoom(TaskOperation.LevelCargo);
        }
        else if (cargoStage == CargoStage.Collect)
        {
            if (presentation.CollectCargo(level, expeditionRule, deltaTime))
            {
                departure.collectedMaterialId = expeditionRule.materialId;
                cargoStage = CargoStage.None;
            }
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
            SubmitRoom(TaskOperation.LevelClear);
        }
    }

    /// <summary>Save the landing position before pickup, or settle the room after pickup.</summary>
    /// <param name="operation">The current checkpoint in this visit.</param>
    private void SubmitRoom(TaskOperation operation)
    {
        CancelLevelInput();
        savingRoom = true;
        bool drop = operation == TaskOperation.LevelCargo;
        if (!drop)
            presentation.SavingRoom();

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            operation = operation,
            taskId = departure.taskId,
            collectedMaterialId = room == expeditionRule.levelNumber ? departure.collectedMaterialId : 0,
            facilityId = departure.facilityId,
            xRaw = drop ? ToFixed(level.cargoLanding.x).Raw : departure.xRaw,
            zRaw = drop ? ToFixed(level.cargoLanding.z).Raw : departure.zRaw,
            heroIds = departure.heroIds,
            defeatedCount = level.enemyCount,
            levelNumber = room,
            routeSeed = expeditionRoute.terrain.seed,
            expeditionId = departure.expeditionId
        });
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

        if (result.operation == TaskOperation.LevelCargo)
        {
            cargoStage = CargoStage.Collect;

            return true;
        }

        if (room == expeditionRule.levelNumber)
            departure.defeatedCount = level.enemyCount;

        ShowSettlement(result);

        return true;
    }

    /// <summary>Expose committed rewards without charging the mission again on return.</summary>
    /// <param name="result">Room receipt, or null for practice.</param>
    private void ShowSettlement(TaskResponse result)
    {
        var stages = expeditionRoute.stages;
        var next = room < stages.Count ? stages[room] : null;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        bool settled = expeditionRule.buildFor > 0 && result?.taskId == departure.taskId;
        string cargo = null;
        if (settled)
            cargo = result.cargoOnly ? expeditionRule.monsterCargo
                : UILevelExpedition.Rewards(departure.taskId, presentation.tradeRoute.businesses);
        else if (!trial && room == expeditionRule.levelNumber
            && master.tasks.GetStatus(departure.taskId) != TaskStatus.Claimed)
            cargo = UILevelExpedition.Rewards(departure.taskId, presentation.tradeRoute.businesses);

        presentation.ShowSettlement(stages[room - 1], next, result, cargo, level.summary, level.gathered,
            master, RequestRetreat, () =>
        {
            CompleteRoom(master, settled ? expeditionRule.nextExpedition : 0);
            if (!chapterCleared)
                ApproachRoom();
        });
    }

    /// <summary>Keep the chapter loaded and deploy the next area as soon as the checkpoint clears.</summary>
    /// <param name="master">Progress including the previous settlement.</param>
    /// <param name="nextMission">Optional contract for the adjacent room.</param>
    private void CompleteRoom(MasterEntity master, int nextMission)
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
        if (nextMission > 0 && master.tasks.GetCurrentTask()?.taskId == nextMission)
        {
            var rule = TaskParameters.Definition(nextMission);
            if (rule.levelChapter == next.chapter && rule.levelNumber == room
                && departure.heroIds.Length >= rule.minimumParty && departure.heroIds.Length <= rule.partySize
                && expeditionRoute.CanSave(room, nextMission, master))
            {
                expeditionRule = rule;
                departure.taskId = nextMission;
                departure.facilityId = rule.facilityId;
                departure.collectedMaterialId = 0;
                departure.defeatedCount = 0;
            }
        }

        PrepareCargo(master);
        level.AdvanceRoom(next, expeditionRule);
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
        if (cargoStage == CargoStage.Collect && expeditionRule.buildFor == 0)
        {
            presentation.ShowFieldResult(level.remaining > 0 ? "击败守军，找回" + expeditionRule.monsterCargo
                : "靠近拾取" + expeditionRule.monsterCargo + "后返村");

            return;
        }

        if (level.remaining == 0 && cargoStage == CargoStage.None && !chapterCleared && !presentation.showingSettlement)
            return;

        if (!savingRoom)
            Retreat();
    }

    /// <summary>Return only the completed story objective, never rewards for future missions.</summary>
    private void Retreat()
    {
        var result = departure;
        bool practice = trial;
        bool construction = expeditionRule.buildFor > 0;
        ReturnToVillage();
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (practice)
            ShowTaskFeedback("已退出试炼，远征进度不变");
        else if (construction)
        {
            var current = master.tasks.GetCurrentTask();
            XPluginUtility.FireEvent(new TaskChanged
            {
                task = current,
                status = current == null ? TaskStatus.Claimed : master.tasks.GetStatus(current.taskId)
            });
        }
        else if (result.defeatedCount > 0 && master.tasks.GetStatus(result.taskId) != TaskStatus.Claimed)
        {
            requestedRepair = result.facilityId;
            XPluginUtility.FireEvent(result);
        }
        else
            ShowTaskFeedback("已返村，可在探索中重新编队");
    }

    /// <summary>Clear controls before saving, changing rooms or returning to the village.</summary>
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

        logic.Run();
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

        if (!isClosing)
            RefreshDefenders();
    }
}
