using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Pathfinder;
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

        /// <summary>Wait for the server to settle the bill.</summary>
        CheckingOut
    }

    /// <summary>Current automatic story objective.</summary>
    private int storyId;

    /// <summary>Clock window for the active objective.</summary>
    private TaskParameters period;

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

    /// <summary>Recover the current visit or the discharge receipt from the authoritative chapter.</summary>
    /// <param name="master">Village profile.</param>
    /// <param name="taskId">Active objective.</param>
    /// <param name="condition">Active condition.</param>
    private void RefreshStory(MasterEntity master, int taskId, string condition)
    {
        if (storyId == taskId && taskId != 0)
            return;

        bool paid = care != null && Config.Excel.taskConfig[storyId].Condition == "TreatGuest"
            && carePhase == CarePhase.CheckingOut
            && master.tasks.GetStatus(storyId) == TaskStatus.Claimed;
        if (paid && taskId != care.recruitTaskId)
            presentation.Discharge(care.facilityId, true);

        storyId = taskId;
        period = condition == "WaitForPeriod" ? TaskParameters.Read(taskId) : null;
        var objective = taskId != 0 ? TaskParameters.Read(taskId) : null;
        care = condition == "AdmitGuest" ? TaskParameters.Read(objective.careTaskId)
            : condition == "TreatGuest" ? objective : null;
        if (condition == "CollectMail" && objective.deliveryRadius > 0f)
            courier = new NpcCourier(objective);
        carePhase = CarePhase.AwaitingClinic;
        routeRetry = f64.Zero;
        if (condition == "RescueHero")
        {
            presentation.ShowRescue(taskId, activity.clearSeconds == 0, false);

            return;
        }

        if (condition == "ReceiveFreeHero" && activity.rescueTaskId > 0)
        {
            presentation.ShowRescue(activity.rescueTaskId, true, true);
            if (activity.careTaskId > 0)
                presentation.Discharge(activity.facilityId, paid);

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

    /// <summary>Use completed steps for time gates, walking and treatment.</summary>
    /// <param name="steps">Number of completed game steps.</param>
    private void AdvanceStory(int steps)
    {
        if (period != null && period.IncludesHour(logic.clock.time.hour))
        {
            period = null;
            XPluginUtility.FireEvent(new TaskTalkFinished
            {
                taskId = storyId,
                villageMinute = logic.clock.time.totalMinutes
            });
        }

        var elapsed = setting.deltaTime * f64.FromInt(steps);
        if (courier != null && courier.Advance(this, elapsed))
            courier = null;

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

        if (carePhase == CarePhase.Walking)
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

            carePhase = CarePhase.Inside;
            treatment = f64.Zero;
            presentation.WalkPatient(new Vector3(guest.X.Float, guest.Y.Float, guest.Z.Float), care.walkSpeed);
            presentation.Admit(clinic.ID);

            return;
        }

        treatment += elapsed;
        if (Config.Excel.taskConfig[storyId].Condition == "TreatGuest" && treatment < f64.FromInt(care.duration))
            return;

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
