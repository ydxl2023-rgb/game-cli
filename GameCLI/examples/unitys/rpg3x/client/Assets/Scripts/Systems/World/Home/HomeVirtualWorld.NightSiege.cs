using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;

/// <summary>Night raids share navigation and combat with regular waves but have their own lifecycle.</summary>
public abstract partial class PartyVirtualWorld
{
    private readonly HashSet<int> nightRaiders = new HashSet<int>();
    private CampfireData hearthSnapshot;
    private long nextSiegeMinute;
    private long lastSiegeCheck;
    private WorldSpawnConfigure nightGroup;

    private void InstallNightSiege(PartyVirtualWorldConfigure setting)
    {
        nightRaiders.Clear();
        hearthSnapshot = null;
        nextSiegeMinute = setting.checkpoint?.nextSiegeMinute ?? 0;
        lastSiegeCheck = -1;
        var siege = (setting as HomeVirtualWorldConfigure)?.fireRules?.nightSiege;
        nightGroup = siege == null ? null : setting.spawnGroups.Single(group => group.id == siege.raidGroupId);
    }

    /// <summary>Receive the committed fire state at the simulation boundary.</summary>
    internal void SyncHearth(CampfireData snapshot)
    {
        hearthSnapshot = snapshot;
        lastSiegeCheck = -1;
    }

    private void RegisterNightRaider(IActor monster)
    {
        var siege = ((HomeVirtualWorldConfigure)configure).fireRules.nightSiege;
        nightRaiders.Add(monster.actorId);
        ScaleInvader(monster, siege.raidHealthPercent, siege.raidAttackPercent);
    }

    /// <summary>Scheduled raids respect the same recovery window as unlit campfire waves.</summary>
    internal bool CanReceiveRaid()
    {
        return clock.time.totalMinutes >= nextSiegeMinute && HasStandingDefender();
    }

    private bool HasStandingDefender()
    {
        if (Stat(actor, UnitProperty.Hp) > f64.Zero)
            return true;

        foreach (int id in defenders.Values)
        {
            if (TryFindActor(id, out var hero) && Stat(hero, UnitProperty.Hp) > f64.Zero)
                return true;
        }

        return false;
    }

    private void OnRaiderKilled(int id)
    {
        if (!nightRaiders.Remove(id) || nightRaiders.Count != 0)
            return;

        var siege = ((HomeVirtualWorldConfigure)configure).fireRules.nightSiege;
        nextSiegeMinute = System.Math.Max(nextSiegeMinute, clock.time.totalMinutes + siege.recoveryMinutes);
    }

    /// <summary>Remove survivors without invoking deaths, rewards or defense progress.</summary>
    private void UpdateNightSiege()
    {
        if (nightGroup == null)
            return;

        var fire = ((HomeVirtualWorldConfigure)configure).fireRules;
        long minute = clock.time.totalMinutes;
        if (invasionTarget == null || fire.nightSiege.retreatOnDefeat && !HasStandingDefender())
        {
            if (nightRaiders.Count == 0)
                return;

            foreach (int id in nightRaiders.OrderBy(value => value).ToArray())
                DestroyActor(id);

            nextSiegeMinute = System.Math.Max(fire.Day(minute) * 1440 + fire.dawn,
                minute + fire.nightSiege.recoveryMinutes);
            eventRevision++;

            return;
        }

        if (hearthSnapshot == null || minute == lastSiegeCheck)
            return;

        lastSiegeCheck = minute;
        if (minute < nextSiegeMinute)
            return;

        bool standing = TryFindActor(fire.buildingId, out var hearth) && Stat(hearth, UnitProperty.Hp) > f64.Zero;
        if (!DirectorSystem.NightSiegeDue(fire, hearthSnapshot, minute, standing,
            nextSiegeMinute, monsters.Count - corpseExpiry.Count, nightGroup.count))
            return;

        var random = new WorldSpawnRandom(spawnRandom.state);
        if (!TryPrepareWave(nightGroup, random, out var points))
            return;

        SpawnWave(nightGroup, random, points, false, true);
        spawnRandom = random;
        nextSiegeMinute = minute + fire.nightSiege.intervalMinutes;
        eventRevision++;
    }

    /// <summary>Town defenders are strategic targets. The chief can intervene without drawing the raid out of town.</summary>
    private bool HuntDefender(IActor source, IActor target)
    {
        return nightRaiders.Contains(source.actorId) && monsterControls.TryGetValue(target.actorId, out var control)
            && control.isDefender && target.campId != source.campId;
    }

    /// <summary>Taunts and damage threat take precedence over the nearest standing defender.</summary>
    private IActor SiegeTarget(IActor source)
    {
        if (!nightRaiders.Contains(source.actorId))
            return GetInvasionTarget(source);

        IActor closest = null;
        var origin = GetActorPosition(source.actorId);
        var best = f64.Zero;
        foreach (var enemy in source.enemies)
        {
            if (enemy is not MasterActor || Stat(enemy, UnitProperty.Hp) <= f64.Zero
                || !HuntDefender(source, enemy) && !IsWithinDetection(source, enemy))
                continue;

            var distance = F64Vector3D.Distance(origin, GetActorPosition(enemy.actorId));
            if (closest == null || distance < best || distance == best && enemy.actorId < closest.actorId)
            {
                closest = enemy;
                best = distance;
            }
        }

        return closest ?? GetInvasionTarget(source);
    }
}
