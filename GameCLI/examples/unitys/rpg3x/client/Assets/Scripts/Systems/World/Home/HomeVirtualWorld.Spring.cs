using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Village recovery is available while the spring is standing.</summary>
public sealed partial class HomeVirtualWorld
{
    /// <summary>Report only effective healing. The presentation owns all particle state.</summary>
    public event System.Action<int> springHealed;

    /// <summary>Navigation cells inside the aura, clear of the basin.</summary>
    private readonly List<F64Vector3D> springPoints = new List<F64Vector3D>();

    /// <summary>Build the approach ring once per Home instance.</summary>
    private void InstallSpring(HomeVirtualWorldConfigure setting)
    {
        springPoints.Clear();
        if (setting.springRadius <= f64.Zero)
            return;

        var ring = new FormationOptions
        {
            nodeCount = 24,
            radius = setting.springRadius * f64.Ratio(4, 5)
        };

        foreach (var node in navigation.GetFormationContour(setting.springCenter, ring))
        {
            if (node.status != FormationNodeStatus.OutsideMap && InSpring(node.navigationPosition))
                springPoints.Add(node.navigationPosition);
        }
    }

    /// <summary>Test the horizontal distance independently of the terrain elevation.</summary>
    private bool InSpring(F64Vector3D point)
    {
        var setting = (HomeVirtualWorldConfigure)configure;
        var delta = point - setting.springCenter;

        return delta.X * delta.X + delta.Z * delta.Z <= setting.springRadius * setting.springRadius;
    }

    /// <summary>Use the same fixed-step pulse for manually controlled and autonomous allies.</summary>
    private void HealAtSpring()
    {
        var setting = (HomeVirtualWorldConfigure)configure;
        if (deadActors.Contains(setting.invasionBuildingId) || setting.springInterval <= 0 || setting.springHealPercent <= 0
            || (currentTick + 1) % setting.springInterval != 0)
            return;

        // The leader's friend list excludes the village while the party is on expedition.
        foreach (var unit in GetActors())
            RestoreAtSpring(unit, setting.springHealPercent);
    }

    /// <summary>Heal living allied units only. Buildings and fallen heroes keep their own recovery flows.</summary>
    private void RestoreAtSpring(IActor unit, int percent)
    {
        if (unit is BuildingActor || unit.campId != campId || IsExpeditionActor(unit))
            return;

        var hp = Stat(unit, UnitProperty.Hp);

        if (hp > f64.Zero && hp < Stat(unit, UnitProperty.MaxHp) && InSpring(GetActorPosition(unit.actorId)))
        {
            Pulse(unit, unit, Percent(unit, percent, UnitProperty.MaxHp));
            springHealed?.Invoke(unit.actorId);
        }
    }

    private sealed partial class MonsterControl
    {
        /// <summary>Stay in recovery until the upper threshold is reached.</summary>
        private bool recovering;

        /// <summary>Earliest navigation retry for an occupied approach.</summary>
        private long springRetry;

        /// <summary>Leave combat and patrol for recovery after revival or a low-health retreat.</summary>
        public void BeginRecovery()
        {
            recovering = true;
            springRetry = 0;
            Stop();
            ResetGuard();
            world.monsterTargets.Remove(owner.actorId);
        }

        /// <summary>Only the leader and village guards may abandon combat for recovery.</summary>
        private bool NeedsSpring()
        {
            if (owner != world.actor && !onDuty)
                return false;

            var setting = (HomeVirtualWorldConfigure)world.configure;
            if (world.deadActors.Contains(setting.invasionBuildingId) || setting.springHealPercent <= 0
                || world.springPoints.Count == 0 || world.IsExpeditionActor(owner))
                return false;

            var threshold = recovering ? setting.springResumePercent : setting.springRetreatPercent;

            return Below(owner, threshold);
        }

        /// <summary>Preempt patrol and pursuit. Manual movement already takes priority over the leader's tree.</summary>
        private bool RecoverAtSpring()
        {
            if (!NeedsSpring())
            {
                if (recovering)
                {
                    recovering = false;
                    Stop();
                }

                return false;
            }

            if (!recovering)
                BeginRecovery();

            var point = world.GetActorPosition(owner.actorId);
            var navigation = world.navigation;
            if (world.InSpring(point))
            {
                if (navigation.HasDestination(owner.actorId))
                    Stop();

                return true;
            }

            if (navigation.HasDestination(owner.actorId) || world.currentTick < springRetry)
                return true;

            springRetry = world.currentTick + ((HomeVirtualWorldConfigure)world.configure).springInterval;
            if (navigation.TryFindNearestFree(point, world.springPoints, out int index, out _, out _))
                navigation.TrySetDestination(owner.actorId, world.springPoints[index]);

            return true;
        }
    }
}
