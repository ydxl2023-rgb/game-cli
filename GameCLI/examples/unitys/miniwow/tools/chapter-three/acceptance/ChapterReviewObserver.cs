using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Independent chapter and settlement observations, compiled outside product Assets.</summary>
public static class ChapterReviewObserver
{
    /// <summary>The production root entry state observed without sampling or changing animation time.</summary>
    private const string openState = "Open";

    /// <summary>Reads the committed rules and actual native settlement page content.</summary>
    /// <returns>Detached business and visual observations without writing progress.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var saved = home.village.Snapshot();
        var pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Where(page => page.GetType().Name.StartsWith("UIHomeSettlement"));

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            safeArea = new
            {
                x = Screen.safeArea.x,
                y = Screen.safeArea.y,
                width = Screen.safeArea.width,
                height = Screen.safeArea.height
            },
            chapter = tasks.chapterId,
            tracked = tasks.GetTrackedTask()?.configuration.ID,
            level = saved.settlementLevel,
            capacity = BattleDeploymentEntity.Capacity(saved),
            eligible = home.village.CanUpgradeSettlement(tasks),
            definitions = Config.Excel.homeSettlementConfig.Values.Take(4),
            pages = pages.Select(page => new
            {
                type = page.GetType().Name,
                instance = page.GetInstanceID(),
                active = page.gameObject.activeInHierarchy,
                animators = page.GetComponentsInChildren<Animator>(true).Select(animator => DescribeAnimator(animator, page)),
                groups = page.GetComponentsInChildren<CanvasGroup>(true).Select(group => new
                {
                    group.name,
                    group.alpha,
                    group.interactable,
                    group.blocksRaycasts
                }),
                texts = page.GetComponentsInChildren<Text>(true).Select(text => new
                {
                    text.name,
                    text.text,
                    active = text.isActiveAndEnabled,
                    bounds = Bounds(text.rectTransform),
                    text.horizontalOverflow,
                    text.verticalOverflow
                }),
                images = page.GetComponentsInChildren<Image>(true).Select(image => new
                {
                    image.name,
                    active = image.isActiveAndEnabled,
                    source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null,
                    image.preserveAspect,
                    bounds = Bounds(image.rectTransform)
                }),
                buttons = page.GetComponentsInChildren<Button>(true).Select(DescribeButton)
            })
        });
    }

    /// <summary>Issues a declared direct duplicate upgrade intention through the production event boundary.</summary>
    /// <returns>Actual state after synchronous event delivery.</returns>
    public static string UpgradeIntent()
    {
        XPluginUtility.FireEvent(new ReqHomeSettlementUpgrade());

        return Snapshot();
    }

    /// <summary>Replays the actual committed level observation without changing level or paying a reward.</summary>
    /// <returns>Actual state after production absolute progress reporting.</returns>
    public static string RepeatLevel()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        HomeVillageRuntime.ReportProgress(home.village);

        return Snapshot();
    }

    /// <summary>Retries an explicit already claimed task at its production business boundary.</summary>
    /// <param name="taskId">Task whose durable receipt already exists.</param>
    /// <returns>Actual state after synchronous duplicate delivery.</returns>
    public static string DuplicateClaim(int taskId)
    {
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = taskId });

        return Snapshot();
    }

    /// <summary>Checks six-member validation on a declared detached ownership fixture without committing it.</summary>
    /// <returns>Actual production validation results and unchanged live aggregate.</returns>
    public static string DetachedCapacityBoundary()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        var fixture = home.village.Snapshot();
        fixture.settlementLevel = 2;
        fixture.recruit.heroes = new HashSet<int> { 129, 133, 139, 143, 127 };
        var roster = new HeroCollectionEntity(fixture);
        var deployment = new BattleDeploymentSave();
        var ids = new[] { 125, 129, 133, 139, 143, 127 };
        for (int index = 0; index < ids.Length; index++)
        {
            deployment.slots.Add(new BattleDeploymentSlot
            {
                ownedHeroId = ids[index],
                lane = index / 2 + 1,
                slot = index % 2
            });
        }

        var six = BattleDeploymentEntity.Validate(fixture, roster, deployment, false);
        deployment.slots.Add(new BattleDeploymentSlot { ownedHeroId = 999999, lane = 1, slot = 2 });
        var seven = BattleDeploymentEntity.Validate(fixture, roster, deployment, false);
        roster.Destroy();

        return JsonConvert.SerializeObject(new
        {
            kind = "Detached level2 ownership rule fixture; no live ownership or progress write",
            fixtureOwnedHeroIds = ids,
            syntheticSeventhSentinel = 999999,
            capacity = BattleDeploymentEntity.Capacity(fixture),
            six = six.ToString(),
            seven = seven.ToString(),
            before,
            after = home.village.Snapshot()
        });
    }

    /// <summary>Reads page loading ownership and remaining actual instances during teardown.</summary>
    /// <returns>Actual loading keys and all settlement instances without querying disposed entities.</returns>
    public static string Lifecycle()
    {
        var ui = UISystem.GetSingleton();
        var loading = (IDictionary)typeof(UISystem).GetField("loadingMap",
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            loading = loading.Keys.Cast<string>().Where(name => name.StartsWith("UIHomeSettlement")),
            pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
                .Where(page => page.GetType().Name.StartsWith("UIHomeSettlement")).Select(page => new
                {
                    type = page.GetType().Name,
                    instance = page.GetInstanceID(),
                    active = page.gameObject.activeInHierarchy
                })
        });
    }

    /// <summary>Requests the production page and returns in the same call to exercise actual loading cancellation.</summary>
    /// <param name="upgrade">True for the success result request, false for the settlement main page.</param>
    /// <returns>Actual state before return and immediately after the normal session return request.</returns>
    public static string RequestAndReturn(bool upgrade)
    {
        if (upgrade)
            XPluginUtility.FireEvent(new ReqHomeSettlementUpgrade());
        else
            XPluginUtility.FireEvent(new ReqHomeSettlement());

        string requested = Lifecycle();
        MiniwowSessionProbe.Return();

        return JsonConvert.SerializeObject(new
        {
            directLifecycleBoundary = true,
            upgrade,
            requested = JsonConvert.DeserializeObject(requested),
            returned = JsonConvert.DeserializeObject(Lifecycle())
        });
    }

    /// <summary>Checks the actual JSON constructor contract on distinct action values and a whole report.</summary>
    /// <returns>Exact before and captured action/report data; this fixture never resolves or settles gameplay.</returns>
    public static string SerializationContract()
    {
        var first = new FightAction(10100201, 7, true, 14, 76, 24, 10100202, 2)
        {
            casterId = 1,
            playId = 3001
        };

        var second = new FightAction(10100201, 8, false, 9, 67, 24, 10100202, 3)
        {
            casterId = -1,
            playId = 3002
        };

        var round = new FightRound { number = 7, actions = new List<FightAction> { first, second } };
        var encounter = new FightEncounter
        {
            waveId = 10100202,
            enemies = new[] { new FightParticipant { instanceId = -1, modelId = 205, health = 24 } },
            rounds = new List<FightRound> { round }
        };

        var lane = new FightLane
        {
            id = 10100201,
            number = 1,
            displayOrder = 1,
            members = new List<FightParticipant>
            {
                new FightParticipant { instanceId = 1, ownedHeroId = 125, modelId = 125, slot = 1, health = 76 }
            },
            encounters = new List<FightEncounter> { encounter }
        };

        var report = new FightReport
        {
            attemptId = "independent-serialization-contract-only",
            stageId = 101002,
            ruleVersion = 3,
            formatVersion = 5,
            lanes = 1,
            formation = new List<FightLane> { lane },
            actions = new List<FightAction> { first, second }
        };

        var source = JToken.Parse(JsonConvert.SerializeObject(report));
        var captured = JToken.Parse(JsonConvert.SerializeObject(report.Capture()));
        var actionSource = JToken.Parse(JsonConvert.SerializeObject(new[] { first, second }));
        var actionCaptured = JToken.Parse(JsonConvert.SerializeObject(
            JsonConvert.DeserializeObject<FightAction[]>(actionSource.ToString())));

        return JsonConvert.SerializeObject(new
        {
            declaredFixture = "Two distinct read-only action payloads and one full report; no battle result or inventory write",
            actionRoundTripEqual = JToken.DeepEquals(actionSource, actionCaptured),
            fullReportCaptureEqual = JToken.DeepEquals(source, captured),
            actionSource,
            actionCaptured,
            source,
            captured
        });
    }

    /// <summary>Captures an actual native button and its top pointer ownership.</summary>
    /// <param name="button">Rendered button to inspect.</param>
    /// <returns>Geometry and top raycast evidence.</returns>
    private static object DescribeButton(Button button)
    {
        var camera = CameraFor(button.transform);
        var center = RectTransformUtility.WorldToScreenPoint(camera,
            button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = center };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new
        {
            button.name,
            active = button.isActiveAndEnabled,
            interactable = button.IsInteractable(),
            bounds = Bounds((RectTransform)button.transform),
            center = new[] { center.x, center.y },
            foremost = hits.Count > 0 ? hits[0].gameObject.name : null,
            hitOwnsCenter = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject
        };
    }

    /// <summary>Reads animator scalar state while its authored entry or decoration plays naturally.</summary>
    /// <param name="animator">Actual native animator.</param>
    /// <param name="page">Owning settlement page.</param>
    /// <returns>Scalar playback state and exact controller identity without advancing or sampling it.</returns>
    private static object DescribeAnimator(Animator animator, MonoBehaviour page)
    {
        var state = animator.GetCurrentAnimatorStateInfo(0);

        return new
        {
            animator.name,
            root = animator.transform == page.transform,
            animator.enabled,
            controller = animator.runtimeAnimatorController ? AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) : null,
            state.fullPathHash,
            state.normalizedTime,
            state.length,
            state.loop,
            isOpen = state.IsName(openState),
            animator.speed
        };
    }

    /// <summary>Reads screen bounds without changing layout.</summary>
    /// <param name="rect">Actual authored rectangle.</param>
    /// <returns>Screen-space native corners.</returns>
    private static object Bounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(CameraFor(rect), point));

        return points.Select(point => new[] { point.x, point.y });
    }

    /// <summary>Uses the actual owning canvas projection.</summary>
    /// <param name="target">UI transform inside the canvas.</param>
    /// <returns>Null for overlay or the actual canvas camera.</returns>
    private static Camera CameraFor(Transform target)
    {
        var canvas = target.GetComponentInParent<Canvas>();

        return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }
}
