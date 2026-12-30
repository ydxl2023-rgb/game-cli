using System.Linq;
using Oathx.Battle;
using Oathx.Entity;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Pathfinder;
using Oathx.Widget;
using UnityEngine;

/// <summary>Advance story gates and noncombat visitors between completed simulation batches.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Hospital visit milestones.</summary>
    private enum CarePhase
    {
        /// <summary>Wait for the healer after construction.</summary>
        AwaitingClinic,

        /// <summary>Follow the route to the entrance.</summary>
        Walking,

        /// <summary>Receive care for the configured duration.</summary>
        Inside,

        /// <summary>Walk outside to settle the bill.</summary>
        Leaving,

        /// <summary>Wait for the server to settle the bill.</summary>
        CheckingOut
    }

    /// <summary>Current automatic story objective.</summary>
    private int storyId;

    /// <summary>Current task parameters shared by manual guidance and story progression.</summary>
    private TaskParameters objective;

    /// <summary>Clock window for the active objective.</summary>
    private TaskParameters period;

    /// <summary>Wait for the saved result of this objective's invasion.</summary>
    private TaskParameters defense;

    /// <summary>Conversation pending after the clinic fee reaches the healer.</summary>
    private TaskParameters conversation;

    /// <summary>Clinic whose repair must finish before the return trip starts.</summary>
    private int pendingClinic;

    /// <summary>Visit linked to the rescued guest.</summary>
    private TaskParameters care;

    /// <summary>Current admission phase.</summary>
    private CarePhase carePhase;

    /// <summary>Committed grid route from the rescue site.</summary>
    private GridPath patientPath;

    /// <summary>Retry a blocked route once per second.</summary>
    private f64 routeRetry;

    /// <summary>Next waypoint.</summary>
    private int nextPoint;

    /// <summary>Guest position on the village grid.</summary>
    private F64Vector3D guest;

    /// <summary>Precise threshold within the last walkable cell.</summary>
    private F64Vector3D entrance;

    /// <summary>Time spent inside the clinic.</summary>
    private f64 treatment;

    /// <summary>Director reminders expire on the server without a second completion request.</summary>
    private bool IsStoryPeriod(string condition)
    {
        return condition == "WaitForPeriod" && !Config.Excel.taskDirectorConfig.Values.Any(
            rule => rule.TaskId == storyId && rule.Mode == "While");
    }

    /// <summary>Recover the current visit or the discharge receipt from the authoritative chapter.</summary>
    /// <param name="master">Village profile.</param>
    /// <param name="taskId">Active objective.</param>
    /// <param name="condition">Active condition.</param>
    private void RefreshStory(MasterEntity master, int taskId, string condition)
    {
        if (storyId == taskId && (taskId != 0 || actions.Count > 0))
            return;

        bool paid = care != null && Config.Excel.taskConfig[storyId].Condition == "TreatGuest"
            && carePhase == CarePhase.CheckingOut
            && master.tasks.GetStatus(storyId) == TaskStatus.Claimed;
        if (paid)
            presentation.Discharge(care.facilityId, Config.Excel.taskConfig[storyId].Rewards);

        if (guideRequested)
            StopMove();

        BeginActions(master);
        storyId = taskId;
        CancelTaskRoute();
        bool wasArmed = objective?.counterWeapon != null;
        objective = taskId == 0 ? null : activity ?? TaskParameters.Read(taskId);

        // Evaluate patrol rules on entry instead of waiting for the next clock hour.
        if (objective == null || objective.type == TaskType.Idle)
            checkpointHour = -1;

        if (wasArmed && objective?.counterWeapon == null)
            ReturnToUnarmed();

        rescuePoint = condition == "RescueHero" && objective.standRadius > 0 ? objective : null;
        if (objective?.joinAtRescue == true)
        {
            rescuePoint = TaskParameters.Read(objective.rescueTaskId);
            rescuePoint.facilityId = objective.facilityId;
        }
        else if (condition == "FinishTalk" && objective.rescueTaskId > 0 && objective.careTaskId == 0)
            rescuePoint = TaskParameters.Read(objective.rescueTaskId);

        speechShown = false;
        period = IsStoryPeriod(condition) ? objective : null;
        defense = condition == "DefendVillage" ? objective : null;
        guideTarget = null;
        conversation = condition == "FinishTalk" && objective.dialogue != null ? objective : null;
        pendingClinic = conversation?.guideAfterRepair ?? 0;
        care = condition == "AdmitGuest" ? TaskParameters.Read(objective.careTaskId)
            : condition == "TreatGuest" ? objective : null;
        if (condition == "CollectMail" && objective.deliveryRadius > 0f)
            pendingLetter = objective;
        else if (objective?.onEnter != null)
            EnqueueActions(objective, objective.onEnter);

        carePhase = CarePhase.AwaitingClinic;
        routeRetry = f64.Zero;
        if (objective?.visitorTaskId > 0)
        {
            if (objective.onEnter?.Any(step => step.action is "FlyTo" or "SpawnActor") != true)
                presentation.ShowVisitor(objective.visitorTaskId);
            else
                presentation.ShowRescue(0, false, false);

            if (condition == "ReceiveFreeHero")
                rescuePoint = objective;

            return;
        }

        if (condition == "RescueHero")
        {
            presentation.ShowRescue(taskId, activity.clearSeconds == 0, false);

            return;
        }

        if ((conversation != null || condition == "ReceiveFreeHero") && objective.rescueTaskId > 0)
        {
            if (!paid)
            {
                presentation.ShowRescue(objective.rescueTaskId, true, true);
                if (objective.careTaskId > 0 && !objective.joinAtRescue)
                    presentation.Discharge(objective.facilityId);
            }

            return;
        }

        if (objective != null && objective.admissionTaskId > 0)
        {
            var admission = TaskParameters.Read(objective.admissionTaskId);
            var visit = TaskParameters.Read(admission.careTaskId);
            presentation.ShowRescue(visit.rescueTaskId, true, true);
            presentation.Admit(visit.facilityId);
            if (condition == "TreatGuest")
            {
                var clinic = Config.Excel.facilityConfig[visit.facilityId];
                guest = new F64Vector3D(ToFixed(visit.entranceX ?? clinic.X), ToFixed(clinic.Y),
                    ToFixed(visit.entranceZ ?? clinic.Z));
                treatment = f64.Zero;
                carePhase = CarePhase.Inside;
            }

            return;
        }

        var patient = presentation.PendingRescue(master);
        presentation.ShowRescue(patient, true, true);
    }

    /// <summary>Resolve a recruited speaker for both approach guidance and face-to-face dialogue.</summary>
    /// <param name="task">Conversation with a configured recruitment reference.</param>
    /// <param name="speaker">Live actor identity.</param>
    /// <param name="point">Current location on the village map.</param>
    /// <returns>Whether the speaker is alive and deployed.</returns>
    private bool TrySpeaker(TaskParameters task, out int speaker, out Vector3 point)
    {
        speaker = 0;
        point = default;
        if (!recruits.TryGetValue(task.senderRecruitId, out int hero) || !logic.TryGetDefender(hero, out var unit))
            return false;

        speaker = unit.actorId;
        var position = logic.GetActorPosition(speaker);
        point = new Vector3(position.X.Float, 0f, position.Z.Float);

        return true;
    }

    /// <summary>Leave the story pending until the chief can meet the speaker.</summary>
    /// <param name="task">Current talk objective.</param>
    /// <returns>Whether dialogue may open now.</returns>
    private bool CanStartConversation(TaskParameters task)
    {
        if (logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero)
            return false;

        if (task.senderRecruitId > 0)
        {
            if (!TrySpeaker(task, out int speaker, out var point)
                || (point - chiefGround).sqrMagnitude > task.guideRadius * task.guideRadius)
                return false;

            return presentation.TryGetView(speaker, out var view) && presentation.CanSeeSpeaker(view)
                && logic.HasConversationSight(F64Vector3D.FromFloat(point.x, 0f, point.z));
        }

        if (task.facilityId == 0)
            return true;

        var site = Config.Excel.facilityConfig[task.facilityId];
        if (!IsNearFacility(site))
            return false;

        return presentation.CanMeetAttendant(task.rescueTaskId, site);
    }

    /// <summary>Use completed steps for time gates, walking and treatment.</summary>
    /// <param name="steps">Number of completed game steps.</param>
    private void AdvanceStory(int steps)
    {
        var elapsed = setting.deltaTime * f64.FromInt(steps);
        AdvanceCustomer(elapsed);
        AdvanceShops(elapsed);
        if (courier != null && courier.Advance(this, elapsed))
            courier = null;

        if (kitchenLetterPending && courier == null && pendingLetter == null && presentation.inbox
            && presentation.inbox.synchronized && presentation.ClinicReady(mealOffer.facilityId))
        {
            if (!presentation.inbox.HasLetter((VillageLetter)mealOffer.letterId))
            {
                courier = new NpcCourier(mealOffer, presentation);
                kitchenLetterPending = false;
            }
        }

        if (!AdvanceActions(elapsed))
            return;

        if (defense != null && !presentation.payingClinic && !presentation.trading)
        {
            if (logic.defenseTaskId != storyId)
            {
                if (!defense.counterWeapon.HasValue || logic.equippedWeapon == defense.counterWeapon.Value)
                    StartRaid(defense.raidGroupId, defense.raidMessage, storyId);
            }
            else if (XEntityManager.GetSingleton().QueryEntity<MasterEntity>().HasDefended(storyId))
            {
                defense = null;
                XPluginUtility.FireEvent(new TaskTalkFinished { taskId = storyId });
            }
        }

        if (period != null && period.IncludesHour(logic.clock.time.hour))
        {
            period = null;
            XPluginUtility.FireEvent(new TaskTalkFinished
            {
                taskId = storyId,
                villageMinute = logic.clock.time.totalMinutes
            });
        }

        if (pendingClinic != 0 && !menuVisible && presentation.ClinicReady(pendingClinic))
        {
            pendingClinic = 0;
            GuideTask(storyId);
        }

        if (pendingClinic == 0 && conversation != null && !menuVisible
            && !presentation.payingClinic && !presentation.payingCustomer && CanStartConversation(conversation)
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            int id = storyId;
            if (!speechShown && !string.IsNullOrEmpty(conversation.speech))
            {
                speechShown = true;
                presentation.ShowGuestSpeech(conversation.rescueTaskId, conversation.speech);
            }

            if (!presentation.guestSpeaking && hud.ShowDialogue(conversation.dialogue, () =>
            {
                if (storyId == id)
                    XPluginUtility.FireEvent(new TaskTalkFinished { taskId = id });
            }))
            {
                StopMove();
                if (conversation.focusSeconds > 0 && conversation.facilityId > 0)
                {
                    var center = presentation.FacilityCenter(conversation.facilityId);
                    cameraController.PreviewSite(center, conversation.focusSeconds);
                }

                if (rescuePoint != null)
                    presentation.FaceGuest(conversation.rescueTaskId);

                conversation = null;
            }
        }

        if (care == null || carePhase == CarePhase.CheckingOut || courier != null)
            return;

        var clinic = Config.Excel.facilityConfig[care.facilityId];
        if (carePhase == CarePhase.AwaitingClinic)
        {
            routeRetry -= elapsed;
            if (routeRetry > f64.Zero || !presentation.ClinicReady(clinic.ID))
                return;

            var start = presentation.PatientPosition(care.rescueTaskId);
            guest = new F64Vector3D(ToFixed(start.x), ToFixed(start.y), ToFixed(start.z));
            entrance = new F64Vector3D(ToFixed(care.entranceX ?? clinic.X), ToFixed(clinic.Y),
                ToFixed(care.entranceZ ?? clinic.Z));
            if (!logic.TryGuestPath(guest, entrance, out patientPath))
            {
                routeRetry = f64.One;

                return;
            }

            nextPoint = 0;
            carePhase = CarePhase.Walking;
        }

        if (carePhase == CarePhase.Inside)
        {
            treatment += elapsed;
            if (Config.Excel.taskConfig[storyId].Condition == "TreatGuest")
            {
                if (treatment < f64.FromInt(care.duration))
                    return;

                if (care.walkOut)
                {
                    routeRetry -= elapsed;
                    if (routeRetry > f64.Zero)
                        return;

                    var exit = presentation.ClinicExit(clinic);
                    entrance = new F64Vector3D(ToFixed(exit.x), ToFixed(exit.y), ToFixed(exit.z));
                    if (!logic.TryGuestPath(guest, entrance, out patientPath))
                    {
                        routeRetry = f64.One;

                        return;
                    }

                    presentation.LeaveClinic(new Vector3(guest.X.Float, guest.Y.Float, guest.Z.Float), exit);
                    if (!string.IsNullOrEmpty(care.speech))
                        presentation.ShowGuestSpeech(care.rescueTaskId, care.speech);

                    nextPoint = 0;
                    carePhase = CarePhase.Leaving;
                }
            }
        }

        if (carePhase == CarePhase.Walking || carePhase == CarePhase.Leaving)
        {
            var remaining = elapsed * ToFixed(care.walkSpeed);
            while (nextPoint <= patientPath.points.Count)
            {
                var point = nextPoint == patientPath.points.Count ? entrance : patientPath.points[nextPoint];
                var distance = F64Vector3D.Distance(guest, point);
                if (distance > remaining)
                {
                    guest += (point - guest) * (remaining / distance);
                    presentation.WalkPatient(new Vector3(guest.X.Float, guest.Y.Float, guest.Z.Float), care.walkSpeed);

                    return;
                }

                guest = point;
                remaining -= distance;
                nextPoint++;
            }

            presentation.WalkPatient(new Vector3(guest.X.Float, guest.Y.Float, guest.Z.Float), care.walkSpeed);
            if (carePhase == CarePhase.Walking)
            {
                carePhase = CarePhase.Inside;
                treatment = f64.Zero;
                presentation.Admit(clinic.ID);

                return;
            }
        }

        carePhase = CarePhase.CheckingOut;
        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            taskId = storyId,
            facilityId = clinic.ID,
            xRaw = guest.X.Raw,
            zRaw = guest.Z.Raw,
            durationRaw = treatment.Raw
        });
    }
}
