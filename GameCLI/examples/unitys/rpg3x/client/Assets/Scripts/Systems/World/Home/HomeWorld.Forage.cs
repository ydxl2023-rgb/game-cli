using Oathx.Battle;
using Oathx.Battle.Maths;
using UnityEngine;

/// <summary>Optional wild food runs alongside the current village task.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Shared interaction gate for the living chief outside combat.</summary>
    private bool canHarvest => !menuVisible && departure == null && activeTaskId == 0 && requestedRepair == 0
        && !logic.chiefInRange && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
        && logic.actor.currentSkillExecution == null && watering == 0 && forageSlot < 0 && !loggingRequested;

    /// <summary>Scene click consumed at the next completed simulation boundary.</summary>
    private Vector3? selectedPickup;

    /// <summary>Selected plant, independent of story task identifiers.</summary>
    private int forageSlot = -1;

    /// <summary>Uninterrupted work time on the village simulation clock.</summary>
    private f64 forageTime;

    /// <summary>Read the planted ground position.</summary>
    /// <param name="slot">Configured bush index.</param>
    /// <returns>World position on the village plane.</returns>
    private static Vector3 BushPoint(int slot)
    {
        var point = TownProducts.current.forage.sites[slot];

        return new Vector3(point.x, 0f, point.z);
    }

    /// <summary>Queue movement only after explicit selection.</summary>
    /// <param name="point">Selected pickup location.</param>
    /// <returns>Whether the selected resource is a bush.</returns>
    private bool VisitBush(Vector3 point)
    {
        var crop = TownProducts.current.forage;
        for (int i = 0; i < crop.sites.Length; i++)
        {
            if (point != BushPoint(i))
                continue;

            if (logic.chiefSatiety >= logic.chiefCapacity && !NeedRevivalFood())
                return ShowTaskFeedback("已经吃饱了");

            if (logic.chiefInRange)
                return ShowTaskFeedback("脱战后才能采摘");

            if ((point - chiefGround).sqrMagnitude <= crop.radius * crop.radius)
            {
                StopLogging();
                CancelTaskRoute();
                StopMove();
                forageSlot = i;
            }
            else if (RequestMove(point, false, crop.radius))
            {
                forageSlot = i;
                guideRequested = true;
            }

            return true;
        }

        return false;
    }

    /// <summary>Offer nearby fruit by day and a village shortcut at night.</summary>
    private void UpdateForage()
    {
        var patch = presentation.berries;
        if (patch == null)
            return;

        if (selectedPickup.HasValue)
        {
            var point = selectedPickup.Value;
            selectedPickup = null;
            if (!VisitBush(point))
                RequestMove(point);
        }

        var rules = TownProducts.current;
        var crop = rules.forage;
        bool available = !menuVisible && departure == null && activeTaskId == 0 && !logic.chiefInRange
            && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        if (forageSlot >= 0 && !available)
            CancelTaskRoute();

        bool offer = canHarvest;
        bool night = logic.clock.time.phase == WorldDayPhase.Night;
        bool hungry = night && logic.chiefSatiety * 100L < logic.chiefCapacity * (long)rules.hungry;
        int closest = -1;
        float distance = float.MaxValue;
        for (int i = 0; i < crop.sites.Length; i++)
        {
            bool ripe = logic.IsRipe(i);
            patch.SetRipe(i, ripe);
            if (!ripe || !offer)
                continue;

            float d = (BushPoint(i) - chiefGround).sqrMagnitude;
            bool nearby = d <= crop.radius * crop.radius;
            if (d < distance && (hungry || nearby))
            {
                closest = i;
                distance = d;
            }
        }

        Vector3? pointAbove = closest >= 0 ? BushPoint(closest) + Vector3.up : null;
        if (presentation.ShowHarvest("Forage", pointAbove, shortcut: distance > crop.radius * crop.radius))
            VisitBush(BushPoint(closest));
    }

    /// <summary>Harvest only after uninterrupted gathering in reach.</summary>
    /// <param name="steps">Completed simulation steps.</param>
    private void AdvanceForage(int steps)
    {
        if (forageSlot < 0)
            return;

        var crop = TownProducts.current.forage;
        var site = BushPoint(forageSlot);
        var at = logic.position;
        var delta = new Vector3(at.X.Float, 0f, at.Z.Float) - site;
        if (menuVisible || logic.chiefInRange || logic.actor.currentSkillExecution != null
            || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero || activeTaskId != 0)
        {
            CancelTaskRoute();

            return;
        }

        if (delta.sqrMagnitude > crop.radius * crop.radius)
        {
            if (forageTime > f64.Zero)
                CancelTaskRoute();

            return;
        }

        if (forageTime == f64.Zero)
            StopMove();

        forageTime += logic.deltaTime * f64.FromInt(steps);
        presentation.Gather(forageTime.Float, crop.seconds, site);
        if (forageTime < f64.FromInt(crop.seconds))
            return;

        int before = logic.chiefSatiety;
        bool reserve = NeedRevivalFood();
        if (logic.EatFruit(forageSlot, reserve))
        {
            presentation.berries.SetRipe(forageSlot, false);
            int gain = (logic.chiefSatiety - before + 59) / 60;
            ShowTaskFeedback(reserve ? $"{crop.name}  复活食物 +1" : $"{crop.name}  饱食度 +{gain}");
        }

        CancelTaskRoute();
    }

    /// <summary>Release the shared gather pose and forget the destination.</summary>
    private void CancelForage()
    {
        if (forageTime > f64.Zero)
            presentation.EndGathering();

        selectedPickup = null;
        forageTime = f64.Zero;
        forageSlot = -1;
    }
}
