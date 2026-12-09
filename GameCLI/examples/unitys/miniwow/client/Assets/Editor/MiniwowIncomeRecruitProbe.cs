using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Read-only visual diagnostics and detached-candidate transaction checks for income and first recruitment.</summary>
public static class MiniwowIncomeRecruitProbe
{
    /// <summary>Observes the actual source animations, input blocker and dynamically loaded result sprite.</summary>
    /// <returns>Detached live visual evidence without changing playback or progress.</returns>
    public static string Observe()
    {
        var graphics = UnityEngine.Object.FindObjectsOfType<SkeletonGraphic>();
        var images = UnityEngine.Object.FindObjectsOfType<Image>();

        return JsonConvert.SerializeObject(new {
            callEntranceReady = UnityEngine.Object.FindObjectsOfType<RecruitCallDoor>().Length == 0,
            calling = UnityEngine.Object.FindObjectsOfType<RecruitCallingView>().Any(view => view.IsPlaying()),
            skeletons = graphics.Select(DescribeGraphic),
            resultSprite = images.FirstOrDefault(image => image.name == "ResultPortrait")?.sprite?.name
        });
    }

    /// <summary>Reads the current real assembly without submitting or changing a match.</summary>
    /// <returns>Current native formation and action counter.</returns>
    public static string ObserveAssembly()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var report = (FightReport)typeof(FightRuntime).GetField("report", flags).GetValue(runtime);
        var deployment = (BattleDeploymentEntity)typeof(FightRuntime).GetField("deployment", flags).GetValue(runtime);

        return JsonConvert.SerializeObject(new {
            stageId = report.stageId,
            attemptId = report.attemptId,
            heroes = report.formation.OrderBy(lane => lane.number).Select(lane => lane.hero.modelId),
            remaining = deployment.remainingActions,
            noBattleInputs = typeof(FightReport).GetProperty("inputs", flags).GetValue(report) == null,
            rooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Length
        });
    }

    /// <summary>Checks actual pointer routing without pressing a button or generating a gameplay result.</summary>
    /// <param name="name">Exact native button identity.</param>
    /// <returns>Whether a real click at the visible center would reach that button.</returns>
    public static bool IsButtonReady(string name)
    {
        foreach (var button in UnityEngine.Object.FindObjectsOfType<Button>()
            .Where(item => item.name == name && item.IsInteractable()))
        {
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var pointer = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center))
            };

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject)
                return true;
        }

        return false;
    }

    /// <summary>Verifies first-call boundaries on detached candidates while retaining the actual live archive.</summary>
    /// <returns>Raw assertions suitable for development evidence, without granting a live hero or reward.</returns>
    public static string CheckFirstCallCandidates()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var recruit = XEntityManager.GetSingleton().QueryEntity<RecruitEntity>();
        var step = Config.Excel.recruitStepConfig.Values.Single(row => (RecruitStepKind)row.Kind == RecruitStepKind.Call);
        var initial = home.village.Snapshot();
        string before = JsonConvert.SerializeObject(initial);
        if (initial.recruit.regularCount != 0 || !tasks.IsClaimed(step.RequiredTaskID))
            throw new InvalidOperationException("Run detached first-call checks before the actual first normal call.");

        var success = home.village.Snapshot();
        if (!recruit.Call(success, step, tasks) || success.recruit.regularCount != 1
            || !success.recruit.heroes.Contains(step.HeroID)
            || success.items[step.CostItemID] != initial.items[step.CostItemID] - step.CostCount)
            throw new InvalidOperationException("Source-backed first normal call did not commit its detached candidate.");

        string after = JsonConvert.SerializeObject(success);
        if (recruit.Call(success, step, tasks) || JsonConvert.SerializeObject(success) != after)
            throw new InvalidOperationException("Repeated first-call candidate changed a committed result.");

        var missing = home.village.Snapshot();
        missing.items[step.CostItemID] = 0;
        missing.items[83010] = 100;
        string rejected = JsonConvert.SerializeObject(missing);
        if (recruit.Call(missing, step, tasks) || JsonConvert.SerializeObject(missing) != rejected)
            throw new InvalidOperationException("A story whistle was incorrectly accepted as normal-call currency.");

        if (JsonConvert.SerializeObject(home.village.Snapshot()) != before)
            throw new InvalidOperationException("Detached candidate checks changed the actual player archive.");

        return JsonConvert.SerializeObject(new {
            passed = true,
            configuredPool = Config.Excel.recruitHeroConfig.Values.Where(row => row.TaskID == step.ID)
                .Select(row => row.ID),
            result = step.HeroID,
            actualRegularCallsBefore = initial.recruit.regularCount,
            freeHeroesBefore = initial.recruit.heroes.Count + 1,
            insufficientCurrencyRejected = true,
            wrongWhistleRejected = true,
            repeatedCandidateUnchanged = true,
            actualArchiveUnchanged = true
        });
    }

    /// <summary>Captures actual native graphic bounds and material inputs without changing them.</summary>
    /// <param name="graphic">Live original skeleton graphic.</param>
    /// <returns>Detached renderer and source data observations.</returns>
    private static object DescribeGraphic(SkeletonGraphic graphic)
    {
        float x = 0;
        float y = 0;
        float width = 0;
        float height = 0;
        float[] vertices = null;
        graphic.Skeleton?.GetBounds(out x, out y, out width, out height, ref vertices);

        return new {
            graphic.name,
            scale = graphic.transform.localScale.ToString(),
            position = graphic.transform.position.ToString(),
            bounds = new[] { x, y, width, height },
            graphic.MeshScale,
            shader = graphic.material?.shader.name,
            texture = graphic.mainTexture?.name,
            color = graphic.color.ToString(),
            culled = graphic.canvasRenderer.cull,
            skin = graphic.Skeleton?.Skin?.Name,
            defaultSkin = graphic.SkeletonData?.DefaultSkin?.Name,
            skins = graphic.SkeletonData?.Skins.Select(skin => skin.Name),
            track = graphic.AnimationState?.GetCurrent(0)?.Animation.Name,
            time = graphic.AnimationState?.GetCurrent(0)?.TrackTime
        };
    }
}
