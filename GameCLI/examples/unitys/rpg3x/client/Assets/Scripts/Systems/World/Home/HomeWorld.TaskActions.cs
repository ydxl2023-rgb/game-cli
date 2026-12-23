using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using Oathx.Core;
using Oathx.Pathfinder;
using Oathx.Widget;
using UnityEngine;

/// <summary>Sequence task presentation on completed world steps, independently of rewards.</summary>
public sealed partial class HomeWorld
{
    private readonly Queue<(TaskAction step, int visitor)> actions = new Queue<(TaskAction, int)>();
    private TaskParameters pendingLetter;
    private bool entryQueued;
    private float actionTime;
    private GridPath actionPath;
    private int actionIndex;
    private bool actionStarted;

    /// <summary>Release temporary presentation without invoking any action callbacks.</summary>
    private void CancelActions()
    {
        if (actions.Count > 0)
        {
            var (step, visitor) = actions.Peek();
            presentation.CancelFlight();
            presentation.ClearActionEffect();
            if (visitor > 0 && step.action is ("PlayAnimation" or "MoveTo"))
                presentation.StopVisitor(visitor);

            if (step.action == "PlayDialogue" && actionStarted && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
                hud.CloseTaskDialogue();

            actions.Clear();
        }

        actionPath = null;
        actionTime = 0f;
        actionStarted = false;
        pendingLetter = null;
        entryQueued = false;
    }

    /// <summary>Run the previous receipt before the next entry. A suspension is not a receipt.</summary>
    private void BeginActions(MasterEntity master)
    {
        CancelActions();
        if (objective?.onComplete != null && master.tasks.GetStatus(storyId) == TaskStatus.Claimed)
            EnqueueActions(objective, objective.onComplete);
    }

    /// <summary>Resolve actor references without mutating the shared task definition.</summary>
    private void EnqueueActions(TaskParameters task, TaskAction[] sequence)
    {
        foreach (var step in sequence)
            actions.Enqueue((step, step.actor > 0 ? step.actor : task.visitorTaskId));
    }

    /// <summary>Restore an existing receipt without replaying the approach or posting twice.</summary>
    private bool AdvanceActions(f64 elapsed)
    {
        if (pendingLetter != null && !entryQueued)
        {
            var inbox = presentation.inbox;
            if (!inbox || !inbox.synchronized || courier != null)
                return false;

            var letter = pendingLetter;
            if (inbox.HasLetter((VillageLetter)letter.letterId))
            {
                if (letter.visitorTaskId > 0)
                    presentation.ShowVisitor(letter.visitorTaskId);

                pendingLetter = null;
            }
            else
            {
                if (letter.onEnter != null)
                    EnqueueActions(letter, letter.onEnter);

                entryQueued = true;
            }
        }

        while (actions.Count > 0)
        {
            var (step, visitor) = actions.Peek();
            if (!AdvanceAction(step, visitor, elapsed))
                return false;

            actions.Dequeue();
            actionStarted = false;
            actionPath = null;
            actionTime = 0f;
            elapsed = f64.Zero;
        }

        if (pendingLetter != null)
        {
            courier = new NpcCourier(pendingLetter, presentation);
            pendingLetter = null;
        }

        return true;
    }

    /// <summary>Wait for the individual command before dispatching its successor.</summary>
    private bool AdvanceAction(TaskAction step, int visitor, f64 elapsed)
    {
        switch (step.action)
        {
            case "FlyTo":
                return presentation.TryLandVisitor(visitor, step);

            case "MoveTo":
                return MoveTaskVisitor(step, visitor, elapsed);

            case "PlayDialogue":
                if (!UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
                    return false;

                if (!actionStarted)
                    actionStarted = hud.ShowDialogue(step.dialogue, null);

                return actionStarted && !hud.dialogueOpen;
        }

        if (!actionStarted)
        {
            if (step.action == "PlayBubble" && step.facilityId > 0 && !presentation.ClinicReady(step.facilityId))
                return false;

            presentation.PlayTaskAction(step, visitor);
            actionTime = step.seconds;
            actionStarted = true;
        }

        actionTime -= elapsed.Float;
        if (actionTime > 0f)
            return false;

        if (step.action == "PlayEffect")
            presentation.ClearActionEffect();

        if (step.action == "PlayAnimation")
            presentation.StopVisitor(visitor);

        return true;
    }

    /// <summary>Use the same baked navigation as walking couriers.</summary>
    private bool MoveTaskVisitor(TaskAction step, int visitor, f64 elapsed)
    {
        presentation.ShowVisitor(visitor);
        var start = presentation.PatientPosition(visitor);
        var point = F64Vector3D.FromFloat(start.x, start.y, start.z);
        if (actionPath == null)
        {
            actionTime -= elapsed.Float;
            if (actionTime > 0f)
                return false;

            var end = presentation.ActionTarget(step);
            if (!logic.TryGuestPath(point, F64Vector3D.FromFloat(end.x, end.y, end.z), out actionPath))
            {
                actionTime = 1f;
                return false;
            }

            actionIndex = 0;
        }

        var remaining = ToFixed(step.speed) * elapsed;
        while (actionIndex < actionPath.points.Count)
        {
            var next = actionPath.points[actionIndex];
            var distance = F64Vector3D.Distance(point, next);
            if (distance > remaining)
            {
                point += (next - point) * (remaining / distance);
                break;
            }

            remaining -= distance;
            point = next;
            actionIndex++;
        }

        bool done = actionIndex == actionPath.points.Count;
        presentation.WalkVisitor(visitor, new Vector3(point.X.Float, point.Y.Float, point.Z.Float), done ? 0f : step.speed);

        return done;
    }
}

/// <summary>Resolve task targets and reuse Home visitor, item, bubble and effect views.</summary>
public sealed partial class HomeDisplayWorld
{
    private GameObject actionEffect;

    /// <summary>Resolve a scene destination independent of the current mail or story.</summary>
    internal Vector3 ActionTarget(TaskAction step)
    {
        if (step.target == "Facility")
        {
            var facility = Config.Excel.facilityConfig[step.facilityId];
            return new Vector3(facility.X, facility.Y, facility.Z);
        }

        if (step.target == "Master" && TryGetView(actorId, out var chief))
            return chief.position;

        return new Vector3(step.x, 0f, step.z);
    }

    /// <summary>Release the active effect on completion, cancellation or scene teardown.</summary>
    internal void ClearActionEffect()
    {
        if (actionEffect)
            EffectPool.GetSingleton().Release(actionEffect);

        actionEffect = null;
    }

    /// <summary>Restore the guest's normal standing pose.</summary>
    internal void StopVisitor(int visitor)
    {
        var shape = patients[visitor];
        shape.MoveVisitor(shape.transform.position, 0f);
        shape.Play(ActorAnimationNames.idle);
    }

    /// <summary>Only presentation is allowed here. Inventory transfers remain on the server.</summary>
    internal void PlayTaskAction(TaskAction step, int visitor)
    {
        switch (step.action)
        {
            case "Wait":
                break;

            case "SpawnActor":
                ShowVisitor(visitor);
                patients[visitor].SetPosition(ActionTarget(step));
                break;

            case "PlayAnimation":
                ShowVisitor(visitor);
                patients[visitor].Play(step.animation);
                break;

            case "PlayBubble":
                if (step.facilityId > 0)
                    ShowFacilitySpeech(step.facilityId, CommonText.GetConfigured(step.text));
                else if (visitor > 0)
                    ShowGuestSpeech(visitor, step.text);
                else
                    ShowRecoverySpeech(actorId, CommonText.GetConfigured(step.text));

                break;

            case "PlayEffect":
                actionEffect = EffectPool.GetSingleton().Rent(taskTemplates[step.prefab], root.transform);
                actionEffect.transform.position = step.target == "Visitor" ? PatientPosition(visitor) : ActionTarget(step);
                actionEffect.SetActive(true);
                break;

            case "DeliverItem":
                var origin = visitor > 0 ? PatientPosition(visitor) : facilityNpcs[step.facilityId].transform.position;
                FlyItem(origin + Vector3.up, ActionTarget(step) + Vector3.up, step.target == "Master", step.itemId);
                break;

            default:
                throw new System.InvalidOperationException("Unknown task action " + step.action);
        }
    }
}
