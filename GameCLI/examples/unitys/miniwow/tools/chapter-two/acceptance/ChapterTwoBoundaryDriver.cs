using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;

/// <summary>Explicit isolated test actions at an observed real presentation boundary.</summary>
public enum ChapterTwoBoundaryMode
{
    /// <summary>No action remains armed.</summary>
    None,

    /// <summary>Start and advance a real paid patient's route after the income amount was captured.</summary>
    ServiceDuringIncome,

    /// <summary>Return to Login through the normal contract before the income callback.</summary>
    ExitDuringIncome,

    /// <summary>Send an unrelated collection completion and observe its rejection.</summary>
    WrongIncomeRequest
}

/// <summary>Controlled test setup compiled outside Assets, never used as natural-flow evidence.</summary>
public static class ChapterTwoBoundaryDriver
{
    /// <summary>Reflection flags for observation of the current request owner.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>One explicit fault or fixture action waiting for an actual scene presentation.</summary>
    private static ChapterTwoBoundaryMode mode;

    /// <summary>Raw boundary observations retained independently from the product.</summary>
    private static readonly List<object> events = new List<object>();

    /// <summary>One isolated patient whose real production route must be installed before advancing time.</summary>
    private static ActorEntity pendingPatient;

    /// <summary>Arms one test action without moving actors or changing progress yet.</summary>
    /// <param name="requested">Declared test mode.</param>
    /// <returns>The armed mode.</returns>
    public static string Arm(string requested)
    {
        Stop();
        events.Clear();
        mode = (ChapterTwoBoundaryMode)Enum.Parse(typeof(ChapterTwoBoundaryMode), requested);
        if (!Enum.IsDefined(typeof(ChapterTwoBoundaryMode), mode) || mode == ChapterTwoBoundaryMode.None)
            throw new ArgumentException("Unsupported isolated boundary action.", nameof(requested));

        EditorApplication.update += OnUpdate;

        return mode.ToString();
    }

    /// <summary>Releases only the independent test callback.</summary>
    /// <returns>The retained observations.</returns>
    public static string Stop()
    {
        EditorApplication.update -= OnUpdate;
        mode = ChapterTwoBoundaryMode.None;
        pendingPatient = null;

        return Read();
    }

    /// <summary>Reads observations without changing the test or product.</summary>
    /// <returns>The current arm state and raw boundary events.</returns>
    public static string Read()
    {
        return JsonConvert.SerializeObject(new { armed = mode.ToString(), events });
    }

    /// <summary>Starts through the real gather pointer and cancels its actual owner before resource completion.</summary>
    /// <returns>The native loading boundary and immediate cleanup observation.</returns>
    public static string CancelGatherBeforeReady()
    {
        if (!MiniwowHospitalProbe.Click("GatherClick"))
            throw new InvalidOperationException("The actual gather pointer was not accepted.");

        string remembered = MiniwowBattleSessionProbe.RememberEntrance();
        string closed = MiniwowBattleSessionProbe.Close();

        return JsonConvert.SerializeObject(new { remembered, closed });
    }

    /// <summary>Uses the original dialogue skip pointer, then returns before the new modal finishes opening.</summary>
    /// <returns>Actual native pointer acceptance and modal count at cancellation.</returns>
    public static string SkipDialogueAndReturn()
    {
        bool accepted = MiniwowChapterProbe.ClickButton("CloseClick");
        if (!accepted)
            throw new InvalidOperationException("The source dialogue skip pointer was not accepted.");

        int callInstances = UnityEngine.Object.FindObjectsOfType<UIRecruitCall>().Length;
        int whistleInstances = UnityEngine.Object.FindObjectsOfType<UIRecruitWhistle>().Length;
        var pending = (System.Collections.IDictionary)typeof(UISystem).GetField("loadingMap", fields)
            .GetValue(UISystem.GetSingleton());
        bool callLoading = pending.Contains("UIRecruitCall");
        string preferences = MiniwowChapterProbe.CapturePreferences();
        MiniwowSessionProbe.Return();

        return JsonConvert.SerializeObject(new { accepted, callInstances, whistleInstances, callLoading,
            callLoadingAfterReturn = pending.Contains("UIRecruitCall"), preferences });
    }

    /// <summary>Repeats a normal-call completion intention to test the durable guard, not a fake UI click.</summary>
    /// <returns>Before and after business snapshots of the isolated fixture.</returns>
    public static string DuplicateCall()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        XPluginUtility.FireEvent(new ReqRecruitCall());

        return JsonConvert.SerializeObject(new { before, after = home.village.Snapshot() });
    }

    /// <summary>Sends the same normal hospital visit intent as the authored entrance after a test restart.</summary>
    /// <returns>The unchanged collection ledger before actual navigation and arrival.</returns>
    public static string VisitHospital()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        XPluginUtility.FireEvent(new ReqHomeHospitalVisit());

        return JsonConvert.SerializeObject(new { before, afterIntent = home.village.Snapshot() });
    }

    /// <summary>Sends the authored resident visit intent for the wrong-building task boundary.</summary>
    /// <param name="buildingId">Real configured resident building identity.</param>
    /// <returns>The ledger before actual navigation and arrival.</returns>
    public static string VisitResident(int buildingId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        XPluginUtility.FireEvent(new ReqHomeResidentVisit { buildingId = buildingId });

        return JsonConvert.SerializeObject(new { buildingId, before, afterIntent = home.village.Snapshot() });
    }

    /// <summary>Reissues only the five already claimed chapter-two rewards through their production request.</summary>
    /// <returns>Actual business snapshots around all duplicate requests.</returns>
    public static string DuplicateSecondClaims()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        foreach (int taskId in new[] { 60212, 60217, 60218, 60219, 60220 })
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = taskId });

        return JsonConvert.SerializeObject(new { before, after = home.village.Snapshot() });
    }

    /// <summary>Acts only when the actual Widget owns a real captured collection request.</summary>
    private static void OnUpdate()
    {
        if (pendingPatient != null && EditorApplication.isPlaying)
        {
            if (pendingPatient.phase != ActorPhase.Moving)
                return;

            // Production has installed its real route; advance only that existing actor's route.
            pendingPatient.Update(120f);
            events.Add(new { action = "ProductionPatientRouteAdvanced", fixtureRouteAdvanceSeconds = 120,
                patientPosition = pendingPatient.position.ToString(), phase = pendingPatient.phase.ToString() });
            pendingPatient = null;
            EditorApplication.update -= OnUpdate;

            return;
        }

        if (!EditorApplication.isPlaying || mode == ChapterTwoBoundaryMode.None)
            return;

        var entry = UnityEngine.Object.FindObjectOfType<UIHomeHospitalEntry>();
        if (!entry)
            return;

        var request = (HospitalIncomePresentationRequested)typeof(UIHomeHospitalEntry)
            .GetField("incomeRequest", fields).GetValue(entry);
        if (request == null)
            return;

        var requested = mode;
        EditorApplication.update -= OnUpdate;
        mode = ChapterTwoBoundaryMode.None;
        try
        {
            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var village = home.village;
            var before = village.Snapshot();
            if (requested == ChapterTwoBoundaryMode.WrongIncomeRequest)
            {
                XPluginUtility.FireEvent(new HospitalIncomePresentationFinished {
                    request = new HospitalIncomePresentationRequested { amount = request.amount },
                    succeeded = true
                });
                events.Add(new { action = requested.ToString(), request.amount, before, after = village.Snapshot() });
            }
            else if (requested == ChapterTwoBoundaryMode.ExitDuringIncome)
            {
                events.Add(new { action = requested.ToString(), request.amount, before,
                    preferencesBefore = MiniwowChapterProbe.CapturePreferences() });
                MiniwowSessionProbe.Return();
            }
            else
            {
                var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
                if (!village.Execute(HomeVillageAction.Heal, tasks))
                    throw new InvalidOperationException("The isolated wounded patient did not accept a real treatment request.");

                pendingPatient = home.FindActor(village.configuration.ActorID);
                EditorApplication.update += OnUpdate;
                events.Add(new { action = requested.ToString(), request.amount, before,
                    patientPosition = pendingPatient.position.ToString(),
                    afterRequest = village.Snapshot() });
            }
        }
        catch (Exception error)
        {
            events.Add(new { action = requested.ToString(), error = error.ToString() });
        }
    }
}
