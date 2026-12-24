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

    /// <summary>Snapshot the formation and skills without sharing mutable Home actors.</summary>
    private LevelWorldConfigure CreateLevel(MasterEntity master, int[] party, LevelMap map)
    {
        var data = new LevelWorldConfigure
        {
            level = map,
            enemyHealthPercent = activity.enemyHealthPercent,
            enemyAttackPercent = activity.enemyAttackPercent,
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
            spawn = LevelVirtualWorld.Point(map.terrain.start),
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

    /// <summary>Offer living recruits at the configured departure point.</summary>
    /// <param name="master">Current roster.</param>
    /// <param name="facilityId">Visited facility.</param>
    /// <returns>Whether formation was opened.</returns>
    private bool OpenFormation(MasterEntity master, int facilityId)
    {
        if (departure != null || activity.facilityId != facilityId
            || !IsNearFacility(Config.Excel.facilityConfig[facilityId]))
            return false;

        if (master.tasks.GetStatus(activity.supplyTaskId) != TaskStatus.Claimed)
            return ShowTaskFeedback("请先在旅店完成补给");

        var roster = master.GetHeros().Where(value => logic.TryGetDefender(value.heroId, out _))
            .OrderBy(value => value.heroId).ToArray();
        if (roster.Length < activity.minimumParty)
            return ShowTaskFeedback("可出战的英雄不足");

        StopMove();
        pendingFacility = 0;
        ShowTaskFeedback(CommonText.Get(Config.Excel.HOME_CHIEF_FORMATION));
        DrawCombatWeapon(SkillCastCondition.SwordShield);
        presentation.ShowFormation(roster, activity.minimumParty, activity.partySize, Depart);

        return true;
    }

    /// <summary>Start only after a complete party has been selected.</summary>
    /// <param name="party">Selected hero instances.</param>
    /// <returns>Whether deployment succeeded.</returns>
    private bool Depart(int[] party)
    {
        if (departure != null || activity == null || party.Length < activity.minimumParty || party.Length > activity.partySize
            || !IsNearFacility(Config.Excel.facilityConfig[activity.facilityId]))
            return false;

        if (logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero
            || logic.actor.currentSkillExecution != null || weaponLoading != null)
            return ShowTaskFeedback("当前无法出征");

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var point = logic.position;
        if (party.Distinct().Count() != party.Length || party.Any(id => !logic.TryGetDefender(id, out _)))
            return ShowTaskFeedback("队伍未能出发，请重新编队");

        var map = LevelMap.Load(activity.levelChapter, activity.levelNumber);
        var data = CreateLevel(master, party, map);
        joystick.Cancel();
        pointerPressed = false;
        cameraController.floatingJoystick = false;
        battleThread.Pause();
        logic.StopMove();
        departure = new TaskInteractRequested
        {
            taskId = master.tasks.GetCurrentTask().taskId,
            facilityId = activity.facilityId,
            xRaw = point.X.Raw,
            zRaw = point.Z.Raw,
            heroIds = party
        };

        presentation.ShowRetreat(map.EnemyCount(), Retreat, () => level.March());
        level = new LevelWorld(presentation, cameraController, master);
        level.failed += Debug.LogException;
        level.partyUpdated += presentation.UpdateChallenge;
        level.Startup(data);

        return true;
    }

    /// <summary>Resolve combat after the fixed step has finished dispatching damage.</summary>
    private void AdvanceExpedition(float deltaTime)
    {
        ReadSkillInput();
        level.axis = ReadMoveAxis();
        level.Update(deltaTime);
        if (level.isClosed || level.defeated)
        {
            ReturnToVillage();
            ShowTaskFeedback("出征失败，已返村，可重新编队");
        }
        else if (level.remaining == 0)
        {
            var result = departure;
            result.defeatedCount = level.enemyCount;
            requestedRepair = result.facilityId;
            ReturnToVillage();
            XPluginUtility.FireEvent(result);
        }
        else
        {
            presentation.UpdateRemaining(level.remaining);
        }
    }

    /// <summary>Abandon the encounter without reporting victory.</summary>
    private void Retreat()
    {
        ReturnToVillage();
        ShowTaskFeedback("已撤退，可重新编队");
    }

    /// <summary>Restore Home controls and discard the temporary roster.</summary>
    private void ReturnToVillage()
    {
        level.Shutdown();
        level = null;
        SyncChiefControls();
        joystick.Cancel();
        presentation.CloseFormation();
        departure = null;
        ReturnToUnarmed();
    }
}
