using System.Collections.Generic;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Village recovery is available while the spring is standing.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Attack penalty owned by the current recovery episode.</summary>
    private const int revivalWeakness = 81301;

    /// <summary>Report only effective healing. The presentation owns all particle state.</summary>
    public event System.Action<int> springHealed;

    /// <summary>Announce a revived hero's selected destination.</summary>
    public event System.Action<int, bool> recoveryStarted;

    /// <summary>Notify the display when a patient starts or leaves treatment.</summary>
    public event System.Action<int, bool> treatmentChanged;

    /// <summary>Only an unlocked and intact clinic accepts patients.</summary>
    private bool ClinicAvailable()
    {
        var clinic = ((PartyVirtualWorldConfigure)configure).clinic;

        return IsFacilityUnlocked(clinic.facilityId) && !deadActors.Contains(clinic.buildingId);
    }

    /// <summary>A ruined or disabled spring cannot serve a revived hero.</summary>
    private bool SpringAvailable()
    {
        var setting = (PartyVirtualWorldConfigure)configure;

        return springPoints.Count > 0 && setting.springHealPercent > 0 && !deadActors.Contains(setting.invasionBuildingId);
    }

    /// <summary>Release a waiting customer after the server has spent one dose.</summary>
    internal bool SupplyPatient(int heroId)
    {
        return TryGetDefender(heroId, out var guard) && monsterControls[guard.actorId].TakeMedicine();
    }

    /// <summary>Retry pending purchases at the next checkpoint after a supply change.</summary>
    internal void RefreshClinic()
    {
        foreach (int id in defenders.Values)
        {
            if (monsterControls[id].treatmentTicks != HeroRecovery.waiting)
                continue;

            eventRevision++;
            break;
        }
    }

    /// <summary>Navigation cells inside the aura, clear of the basin.</summary>
    private readonly List<F64Vector3D> springPoints = new List<F64Vector3D>();

    /// <summary>Build the approach ring once per Home instance.</summary>
    private void InstallSpring(PartyVirtualWorldConfigure setting)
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
        var setting = (PartyVirtualWorldConfigure)configure;
        var delta = point - setting.springCenter;

        return delta.X * delta.X + delta.Z * delta.Z <= setting.springRadius * setting.springRadius;
    }

    /// <summary>Use the same fixed-step pulse for manually controlled and autonomous allies.</summary>
    private void HealAtSpring()
    {
        var setting = (PartyVirtualWorldConfigure)configure;
        if (deadActors.Contains(setting.invasionBuildingId) || setting.springInterval <= 0 || setting.springHealPercent <= 0
            || (currentTick + 1) % setting.springInterval != 0)
            return;

        foreach (var unit in GetActors())
            RestoreAtSpring(unit, setting.springHealPercent);
    }

    /// <summary>Heal living allied units only. Buildings and fallen heroes keep their own recovery flows.</summary>
    private void RestoreAtSpring(IActor unit, int percent)
    {
        if (unit is BuildingActor || unit.campId != campId)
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

        /// <summary>Post-revival treatment remains mandatory even after incidental healing.</summary>
        public bool surgery { get; private set; }

        /// <summary>Progress accumulated only while standing at the clinic.</summary>
        public int treatmentTicks { get; private set; }

        /// <summary>Recovery that must survive a village reload.</summary>
        public bool aftercare { get; private set; }

        /// <summary>Commit a destination once per revival.</summary>
        /// <param name="hospital">Whether the hero needs surgery.</param>
        /// <param name="ticks">Saved procedure progress.</param>
        public void BeginAftercare(bool hospital, int ticks = 0)
        {
            BeginRecovery();
            aftercare = true;
            surgery = hospital;
            treatmentTicks = ticks;
            var setting = (PartyVirtualWorldConfigure)world.configure;
            world.Modify(owner, owner, revivalWeakness, 0, UnitProperty.Attack, -setting.reviveWeaknessPercent, true);

            world.recoveryStarted?.Invoke(owner.actorId, surgery);
            if (ticks > HeroRecovery.waiting)
                world.treatmentChanged?.Invoke(owner.actorId, true);
        }

        /// <summary>Release the tent light and stop the procedure.</summary>
        public void EndAftercare()
        {
            if (treatmentTicks > HeroRecovery.waiting)
                world.treatmentChanged?.Invoke(owner.actorId, false);

            var weakness = world.Aura(owner, revivalWeakness);
            if (weakness != null)
                world.EndTalent(weakness);

            surgery = false;
            aftercare = false;
            recovering = false;
            treatmentTicks = 0;
        }

        /// <summary>Only an acknowledged purchase starts treatment.</summary>
        public bool TakeMedicine()
        {
            if (!surgery || treatmentTicks > HeroRecovery.waiting)
                return false;

            // A paid dose can arrive during the move from the clinic to the fight.
            treatmentTicks = HeroRecovery.waiting + 1;
            if (recovering)
                world.treatmentChanged?.Invoke(owner.actorId, true);

            return true;
        }

        /// <summary>Walk to the clinic and remain there for the configured surgery duration.</summary>
        private bool VisitClinic()
        {
            var setting = (PartyVirtualWorldConfigure)world.configure;
            var point = world.GetActorPosition(owner.actorId);
            var clinic = setting.clinic.point;
            if (world.ClinicAvailable())
            {
                if (F64Vector3D.Distance(point, clinic) <= f64.FromInt(2))
                {
                    if (world.navigation.HasDestination(owner.actorId))
                        Stop();

                    if (treatmentTicks == 0)
                    {
                        treatmentTicks = HeroRecovery.waiting;
                        world.eventRevision++;
                    }

                    if (treatmentTicks == HeroRecovery.waiting)
                        return true;

                    if (++treatmentTicks >= setting.surgeryTicks + HeroRecovery.waiting + 1)
                    {
                        world.Pulse(owner, owner, Stat(owner, UnitProperty.MaxHp) - Stat(owner, UnitProperty.Hp));
                        world.springHealed?.Invoke(owner.actorId);
                        EndAftercare();
                        world.eventRevision++;
                    }

                    return true;
                }

                if (world.navigation.HasDestination(owner.actorId))
                    return true;

                if (world.currentTick >= springRetry)
                {
                    springRetry = world.currentTick + f64.CeilToInt(f64.One / world.deltaTime);
                    if (TryFindEntry(point, clinic, out var entry, 1))
                        world.navigation.TrySetDestination(owner.actorId, entry);
                }

                return true;
            }

            if (!world.SpringAvailable())
                return true;

            EndAftercare();
            BeginAftercare(false);
            world.eventRevision++;

            return false;
        }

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
        private bool NeedsRecovery()
        {
            if (owner != world.actor && !onDuty)
                return false;

            if (aftercare)
            {
                if (MustDefend())
                    return false;

                if (!surgery && !world.SpringAvailable())
                    surgery = true;

                return surgery || !world.InSpring(world.GetActorPosition(owner.actorId))
                    || Below(owner, ((PartyVirtualWorldConfigure)world.configure).springResumePercent);
            }

            var setting = (PartyVirtualWorldConfigure)world.configure;
            if (!world.SpringAvailable())
                return false;

            var threshold = recovering ? setting.springResumePercent : setting.springRetreatPercent;

            return Below(owner, threshold) && !MustDefend();
        }

        /// <summary>Preempt patrol and pursuit. Manual movement already takes priority over the leader's tree.</summary>
        private bool Recover()
        {
            if (recovering && MustDefend())
            {
                Stop();
                ResetGuard();
                recovering = false;
                if (treatmentTicks == HeroRecovery.waiting)
                    treatmentTicks = 0;
                else if (treatmentTicks > HeroRecovery.waiting)
                    world.treatmentChanged?.Invoke(owner.actorId, false);

                world.eventRevision++;

                return false;
            }

            if (!NeedsRecovery())
            {
                if (recovering || aftercare && !MustDefend())
                {
                    if (aftercare)
                        world.eventRevision++;

                    EndAftercare();
                    Stop();
                }

                return false;
            }

            if (!recovering)
            {
                BeginRecovery();
                if (treatmentTicks > HeroRecovery.waiting)
                    world.treatmentChanged?.Invoke(owner.actorId, true);
            }

            if (surgery && onDuty && VisitClinic())
                return true;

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

            springRetry = world.currentTick + ((PartyVirtualWorldConfigure)world.configure).springInterval;
            if (navigation.TryFindNearestFree(point, world.springPoints, out int index, out _, out _))
                navigation.TrySetDestination(owner.actorId, world.springPoints[index]);

            return true;
        }
    }
}
