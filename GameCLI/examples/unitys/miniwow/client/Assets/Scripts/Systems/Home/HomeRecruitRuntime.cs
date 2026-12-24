using Oathx.Entity;
using Oathx.Core;
using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>Executes original recruitment walks without owning recruitment rules or task outcomes.</summary>
public sealed class HomeRecruitRuntime
{
    /// <summary>Scene-only presentation bindings.</summary>
    private readonly HomeRecruitScene scene;

    /// <summary>Actors whose entry walk was issued during this scene attachment.</summary>
    private readonly HashSet<int> routes = new HashSet<int>();

    /// <summary>Actual arrival notifications already emitted during this attachment.</summary>
    private readonly HashSet<int> arrivals = new HashSet<int>();

    /// <summary>Binds the authored presentation.</summary>
    /// <param name="context">Original actor and entrance mounts.</param>
    public HomeRecruitRuntime(HomeRecruitScene context)
    {
        scene = context;
    }

    /// <summary>Projects eligible heroes and advances entry only when their visuals are ready.</summary>
    /// <param name="advance">Whether the town has entered its normal update loop.</param>
    /// <param name="ready">Whether every currently visible hero is initialized.</param>
    /// <returns>Whether all requested visuals are loading or ready.</returns>
    public bool Tick(bool advance, out bool ready)
    {
        ready = true;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        int index = 0;
        foreach (var definition in Config.Excel.recruitHeroConfig.Values)
        {
            if (definition.ActorID == 0)
                continue;

            Config.Excel.recruitStepConfig.TryGetValue(definition.TaskID, out var step);
            bool owned = home.village.heroes.Contains(definition.ID);
            bool visible = IsAvailable(owned, step, tasks) && !home.village.IsDispatchHidden(definition.ID);
            int slot = index++;
            if (!scene.ShowActor(slot, visible))
                return false;

            if (!visible)
                continue;

            if (!scene.IsActorReady(slot))
            {
                ready = false;

                continue;
            }

            if (!advance || owned || step == null || step.Kind != 3)
                continue;

            var actor = home.FindActor(definition.ActorID);
            if (!routes.Add(definition.ActorID))
            {
                if (actor.phase == ActorPhase.Waiting && arrivals.Add(definition.ID))
                    XPluginUtility.FireEvent(new RecruitActorArrived { heroId = definition.ID });

                continue;
            }

            var target = new Vector3(definition.EndX, definition.EndY, definition.EndZ);
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(actor.position, target, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete || !actor.FollowRoute(path.corners))
                throw new System.InvalidOperationException("Recruit entry route is outside original navigation.");
        }

        return true;
    }

    /// <summary>Uses the same roster and task eligibility before readiness and during normal updates.</summary>
    /// <param name="owned">Whether the current save owns this hero.</param>
    /// <param name="step">Optional original recruitment operation.</param>
    /// <param name="tasks">Current task state.</param>
    /// <returns>Whether the original recruitment rules expose the hero.</returns>
    private static bool IsAvailable(bool owned, Config.RecruitStep step, TaskCollectionEntity tasks)
    {
        return owned || step != null && step.Kind == 3 && tasks.IsClaimed(step.RequiredTaskID);
    }
}
