using Oathx.Core;
using UnityEngine;

/// <summary>Gather from the loaded chapter without advancing village tasks.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Selection being worked on between two fixed simulation snapshots.</summary>
    private LevelPlant picking;

    /// <summary>Herb awaiting an authoritative inventory receipt.</summary>
    private LevelPlant submittedPlant;

    /// <summary>Elapsed uninterrupted work.</summary>
    private float pickingTime;

    /// <summary>Village-style gathering motion on the expedition avatar.</summary>
    private BandagePose fieldPose;

    /// <summary>Deplete only after the inventory write succeeds.</summary>
    /// <param name="success">Whether the server committed this gathering action.</param>
    internal void ReceivePlant(bool success)
    {
        if (!submittedPlant)
            return;

        if (success)
        {
            presentation.ShowFieldResult(submittedPlant.title + " +1");
            int id = submittedPlant.resourceId;
            level.gathered.TryGetValue(id, out int quantity);
            level.gathered[id] = quantity + 1;
            submittedPlant.Pick();
        }
        else
            presentation.ShowFieldResult("采集未完成");

        submittedPlant = null;
    }

    /// <summary>End the motion before changing rooms, moving or returning home.</summary>
    private void CancelPicking()
    {
        fieldPose?.Restore();
        fieldPose = null;
        pickingTime = 0;
        picking = null;
        presentation.OfferPlant(null);
    }

    /// <summary>Read the last completed step only. The worker may already be simulating again.</summary>
    /// <param name="deltaTime">Elapsed game seconds.</param>
    private void GatherInField(float deltaTime)
    {
        if (level.state != PlayWorldState.Fight || submittedPlant)
            return;

        var crop = TownProducts.current.forage;
        var plant = level.nearbyPlant;
        if (!picking)
        {
            if (!presentation.OfferPlant(plant))
                return;

            if (plant.resourceId == 0 && !trial && logic.chiefSatiety >= HeroNutrition.capacity)
            {
                presentation.ShowFieldResult("已经吃饱了");

                return;
            }

            picking = plant;
            level.Halt();
            fieldPose = new BandagePose(level.chiefView, plant.transform.position, false);
        }

        if (plant != picking || level.axis != Vector2.zero)
        {
            CancelPicking();

            return;
        }

        pickingTime += deltaTime;
        fieldPose.Sample(pickingTime, crop.seconds);
        if (pickingTime < crop.seconds)
            return;

        CancelPicking();
        if (trial)
        {
            presentation.ShowFieldResult("试炼采集 · " + plant.title + "（不带回）");
            plant.Pick();

            return;
        }

        if (plant.resourceId == 0)
        {
            int before = logic.chiefSatiety;
            logic.EatWildFruit();
            plant.Pick();
            presentation.ShowFieldResult($"{crop.name}  饱食度 +{(logic.chiefSatiety - before + 59) / 60}");

            return;
        }

        submittedPlant = plant;
        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            operation = TaskOperation.LevelGather,
            taskId = departure.taskId,
            facilityId = departure.facilityId,
            routeSeed = expeditionRoute.terrain.seed,
            levelNumber = room,
            plotId = plant.cell,
            heroIds = departure.heroIds,
            xRaw = level.chiefPosition.X.Raw,
            zRaw = level.chiefPosition.Z.Raw,
            expeditionId = departure.expeditionId
        });
    }
}
