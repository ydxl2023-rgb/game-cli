using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Reuses the retained declared-stage owner pattern for isolated original hero playback.</summary>
public sealed partial class CompletionPlaybackDriver : MonoBehaviour
{
    /// <summary>The sole independent prepared report, never a gameplay runtime or reward source.</summary>
    private static FightReport prepared;

    /// <summary>The sole test-owned native playback instance.</summary>
    private static CompletionPlaybackDriver active;

    /// <summary>The exact original widget opened by this owner.</summary>
    private UIFight screen;

    /// <summary>Original lane components consuming the frozen report.</summary>
    private BattleLaneView[] lanes;

    /// <summary>Isolated native scene owned only by this driver.</summary>
    private Scene roomScene;

    /// <summary>Actual source lane speed.</summary>
    private int speed;

    /// <summary>Recorded opening or playback failure.</summary>
    private string failure;

    /// <summary>Whether this exact owner is closing.</summary>
    private bool closing;

    /// <summary>Exact owned transition reset retained with the declared-stage input.</summary>
    private object passageInitialization;

    /// <summary>Whether source result presentation has started for this frozen report.</summary>
    private bool resultShown;

    /// <summary>Retains one already produced report; never resolves or chooses a new attempt.</summary>
    /// <param name="path">Frozen detached report from the production resolver or archived report.</param>
    /// <returns>Exact explicit isolation scope and frozen identity.</returns>
    public static string Prepare(string path)
    {
        if (active || prepared != null)
            throw new InvalidOperationException("Finish the existing isolated playback first.");

        closingResultOnly = false;
        closingMode = null;
        closingPath = null;
        var input = JObject.Parse(File.ReadAllText(path));
        prepared = (input["report"] ?? input).ToObject<FightReport>().CapturePlayback();

        return JsonConvert.SerializeObject(new
        {
            report = prepared,
            detached = true,
            ownershipGranted = false,
            skippedNaturalEntry = true,
            skippedGathering = true,
            progressOrRewardCommit = false,
            naturalAcquisitionClaimed = false,
            mechanism = "Retained BattleDeclaredStageDriver PrepareReplay/OnOpened/Initialize/Update/Release pattern"
        });
    }

    /// <summary>Opens original UIFight and native rooms only after normal Return to Login.</summary>
    /// <param name="playbackSpeed">One or two.</param>
    public static void Begin(int playbackSpeed)
    {
        if (prepared == null || active || (playbackSpeed != 1 && playbackSpeed != 2))
            throw new InvalidOperationException("One prepared report and a supported speed are required.");

        if (XEntityManager.GetSingleton().TryGetEntity(nameof(HomeEntity), out var entity)
            && entity is HomeEntity home && home && home.IsInitialized())
            throw new InvalidOperationException("Normal Return must finish before isolated playback.");

        var owner = new GameObject("R-MW070-Declared-Playback");
        active = owner.AddComponent<CompletionPlaybackDriver>();
        try
        {
            active.speed = playbackSpeed;
            active.InitializeClosingContext();
            UISystem.GetSingleton().OpenWidget<UIFight>(active.OnOpened);
        }
        catch
        {
            End();
            throw;
        }
    }

    /// <summary>Reads exact actual native playback completion, failures and owned object counts.</summary>
    /// <returns>Current test owner state.</returns>
    public static string State()
    {
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            active = active != null,
            opened = active && active.screen,
            failure = active ? active.failure : null,
            ready = active && active.lanes != null,
            finished = active && active.lanes != null && active.lanes.All(lane => lane.IsFinished()),
            speed = active ? active.speed : 0,
            rooms = active?.lanes?.Length ?? 0,
            viewport = active ? active.Viewport() : null,
            preparedAttempt = prepared?.attemptId,
            passageInitialization = active ? active.passageInitialization : null,
            resultShown = active && active.resultShown,
            closingEvidence = ClosingStatus()
        });
    }

    /// <summary>Closes this owner's native rooms, widget request and dedicated scene.</summary>
    public static void End()
    {
        if (active)
        {
            active.Release();
            Destroy(active.gameObject);
        }

        active = null;
        prepared = null;
    }

    /// <summary>Initializes the exact source UI and rooms using the existing internal contracts.</summary>
    /// <param name="widget">Original UISystem-created widget with its real Metadata.</param>
    private void OnOpened(UIFight widget)
    {
        if (closing || active != this)
            return;

        screen = widget;
        try
        {
            if (!screen || !(screen.GetVM() is VMFight model))
                throw new InvalidOperationException("Original UIFight binding is required.");

            model.ContinueClick = button => ChangeSpeed();
            var passage = Member(screen, "passage");
            InitializePassagePresentation((BattlePassageView)passage);
            var gathering = Member(passage, "gathering");
            var captions = ((Text[])Member(gathering, "gatheringProfessionTexts"))
                .Take(3).Select(text => text.text).ToArray();
            var holder = new GameObject("R-MW070-Explicitly-Skipped-Camp");
            holder.transform.SetParent(transform, false);
            gathering.GetType().GetField("nativeGathering", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(gathering, holder);
            Call(Member(passage, "fightHud"), "Initialize", prepared);
            Call(Member(passage, "outcomeView"), "Initialize", prepared, captions);
            Call(passage, "BindResultNavigation", (Action<BattleResultDestination>)OnNavigation);
            if (closingResultOnly)
            {
                lanes = Array.Empty<BattleLaneView>();
                Call(screen, "Begin");
                resultShown = true;
                Call(screen, "ShowResult", prepared, null);
                Canvas.ForceUpdateCanvases();

                return;
            }

            var room = (BattleLaneView)Call(screen, "GetRoom", prepared);
            roomScene = SceneManager.CreateScene("R_MW070_" + prepared.attemptId);
            var ordered = prepared.formation.OrderBy(lane => lane.displayOrder).ToArray();
            lanes = new BattleLaneView[ordered.Length];
            for (int index = 0; index < lanes.Length; index++)
            {
                var path = ordered[index];
                var members = path.GetMembers();
                var models = members.Select(member => (SkeletonDataAsset)Call(screen, "FindModel", member.modelId))
                    .ToArray();
                var lane = Instantiate(room, new Vector3(1000 + index * 120, 1000, 0), Quaternion.identity);
                SceneManager.MoveGameObjectToScene(lane.gameObject, roomScene);
                lanes[index] = lane;
                Call(screen, "ShowLane", prepared.stageId, index, index + 1, members.Sum(member => member.power),
                    lane.Open(models, path, index));
                Call(screen, "AttachIndicators", index, lane);
            }

            Call(screen, "Begin");
            Call(screen, "ShowSpeed", speed);
            // The isolation starts at Login; explicitly use the framework's normal top-widget
            // contract, then READ actual visibility. No alpha/order/graphic values are forced.
            UISystem.GetSingleton().SetTopWidget(screen);
            Canvas.ForceUpdateCanvases();
        }
        catch (Exception error)
        {
            failure = error.ToString();
            Debug.LogException(error);
            Release();
        }
    }

    /// <summary>Matches production Assemble and the retained declared-stage transition initialization.</summary>
    /// <param name="passage">Exact passage owned by this UISystem-created screen.</param>
    private void InitializePassagePresentation(BattlePassageView passage)
    {
        var nodes = PassageTransitions(passage);
        var before = nodes.Select(node => new { node.name, node.activeSelf }).ToArray();
        foreach (var node in nodes)
            node.SetActive(false);

        passageInitialization = new
        {
            frame = Time.frameCount,
            skippedActualGathering = true,
            sourceEquivalentFields = new[] { "loading", "iris", "entryLoadingFade" },
            before,
            after = nodes.Select(node => new { node.name, node.activeSelf }).ToArray()
        };
    }

    /// <summary>Validates the three original transition references inside the exact owned passage.</summary>
    /// <param name="passage">Current source passage.</param>
    /// <returns>Loading, iris and entry fade, in original initialization order.</returns>
    private GameObject[] PassageTransitions(BattlePassageView passage)
    {
        if (active != this || !screen || !passage
            || !ReferenceEquals(Member(screen, "passage"), passage)
            || !ReferenceEquals(passage.GetComponentInParent<UIFight>(true), screen))
            throw new InvalidOperationException("Transition initialization requires the exact owned fight passage.");

        var nodes = new[]
        {
            (GameObject)Member(passage, "loading"),
            ((Image)Member(passage, "iris")).gameObject,
            ((Image)Member(passage, "entryLoadingFade")).gameObject
        };

        if (nodes.Distinct().Count() != 3 || nodes.Any(node => !node
            || !node.transform.IsChildOf(passage.transform)
            || !ReferenceEquals(node.GetComponentInParent<UIFight>(true), screen)
            || !ReferenceEquals(node.GetComponentInParent<BattlePassageView>(true), passage)))
            throw new InvalidOperationException("Transitions must remain inside their original owning passage.");

        return nodes;
    }

    /// <summary>Reads the actual GameView-facing widget, canvas chain and lane render surfaces.</summary>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    private object Viewport()
    {
        if (!screen)
            return new { visible = false, reason = "UIFight is not open" };

        var surfaces = ((RawImage[])Member(screen, "surfaces")).Take(lanes?.Length ?? 0).ToArray();
        var groups = screen.GetComponentsInParent<CanvasGroup>(true);
        var canvases = screen.GetComponentsInParent<Canvas>(true);
        var top = UISystem.GetSingleton().GetTopWidget();
        var transitions = PassageTransitions((BattlePassageView)Member(screen, "passage"));
        bool visible = screen.gameObject.activeInHierarchy && top == screen && surfaces.Length > 0
            && transitions.All(node => !node.activeInHierarchy)
            && groups.All(group => !group.enabled || group.alpha > .99f)
            && canvases.All(canvas => canvas.enabled && canvas.gameObject.activeInHierarchy)
            && surfaces.All(surface => surface.enabled && surface.gameObject.activeInHierarchy
                && surface.texture && surface.color.a > .99f && !surface.canvasRenderer.cull);

        return new
        {
            visible,
            width = Screen.width, height = Screen.height,
            screenActive = screen.gameObject.activeInHierarchy,
            screenInstance = screen.GetInstanceID(),
            topWidget = top ? top.GetType().Name : null,
            login = UnityEngine.Object.FindObjectsOfType<UILogin>(true).Select(page => new
            {
                instance = page.GetInstanceID(), active = page.gameObject.activeInHierarchy,
                sibling = page.transform.GetSiblingIndex(),
                canvases = page.GetComponentsInParent<Canvas>(true).Select(canvas => new
                    { canvas.name, canvas.enabled, canvas.overrideSorting, canvas.sortingOrder })
            }),
            sibling = screen.transform.GetSiblingIndex(),
            transitions = transitions.Select(node => new
            {
                node.name, node.activeSelf, active = node.activeInHierarchy,
                graphics = node.GetComponentsInChildren<Graphic>(true).Select(graphic => new
                {
                    graphic.name, graphic.enabled, active = graphic.gameObject.activeInHierarchy,
                    alpha = graphic.color.a, rendererAlpha = graphic.canvasRenderer.GetAlpha(),
                    culled = graphic.canvasRenderer.cull
                })
            }),
            groups = groups.Select(group => new { group.name, group.enabled, group.alpha,
                group.interactable, group.blocksRaycasts }),
            canvases = canvases.Select(canvas => new { canvas.name, canvas.enabled,
                canvas.overrideSorting, canvas.sortingOrder, mode = canvas.renderMode.ToString(),
                camera = canvas.worldCamera ? canvas.worldCamera.name : null }),
            surfaces = surfaces.Select(surface => new
            {
                surface.name, surface.enabled, active = surface.gameObject.activeInHierarchy,
                alpha = surface.color.a, culled = surface.canvasRenderer.cull,
                texture = surface.texture ? surface.texture.name : null,
                textureWidth = surface.texture ? surface.texture.width : 0,
                textureHeight = surface.texture ? surface.texture.height : 0,
                worldCorners = SurfaceCorners(surface.rectTransform)
            })
        };
    }

    /// <summary>Projects lane corners to scalar world coordinates without Unity JSON recursion.</summary>
    /// <param name="rect">Actual native surface rectangle.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    private static float[][] SurfaceCorners(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        return corners.Select(point => new[] { point.x, point.y, point.z }).ToArray();
    }

    /// <summary>Advances only production lane clocks on actual rendered Unity frames.</summary>
    private void Update()
    {
        if (closing || lanes == null || failure != null)
            return;

        foreach (var lane in lanes)
            lane.Tick(Time.deltaTime, speed);

        var passage = Member(screen, "passage");
        if (resultShown)
        {
            Call(passage, "TickOutcome", Time.deltaTime);

            return;
        }

        for (int index = 0; index < lanes.Length; index++)
            Call(passage, "UpdateRoom", index, lanes[index], Time.deltaTime);
        if (!lanes.All(lane => lane.IsFinished()))
            return;

        resultShown = true;
        Call(screen, "ShowResult", prepared, null);
    }

    /// <summary>Uses the same real source button to propagate production playback speed.</summary>
    /// <returns>Whether the fixture accepted the source speed intent.</returns>
    private bool ChangeSpeed()
    {
        speed = speed == 1 ? 2 : 1;
        foreach (var lane in lanes)
            Call(lane, "SetPlaybackSpeed", speed);
        Call(screen, "ShowSpeed", speed);

        return true;
    }

    /// <summary>Records no gameplay navigation for this isolated presentation.</summary>
    /// <param name="destination">Source UI destination; no result is submitted.</param>
    private void OnNavigation(BattleResultDestination destination)
    {
        closingNavigation = new { frame = Time.frameCount, realtime = Time.realtimeSinceStartup,
            destination = destination.ToString(), attemptId = prepared.attemptId };
        End();
    }

    /// <summary>Releases exactly the owned request and resources, including loading cancellation.</summary>
    private void Release()
    {
        if (closing)
            return;

        closing = true;
        ReleaseClosingContext();
        if (lanes != null)
            foreach (var lane in lanes)
                if (lane)
                    Call(lane, "Close");

        Type[] widgets = new Type[]
        {
            typeof(UIFight)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);
        if (roomScene.IsValid() && roomScene.isLoaded)
            SceneManager.UnloadSceneAsync(roomScene);
    }

    /// <summary>Ensures destruction uses the same normal fixture cleanup.</summary>
    private void OnDestroy()
    {
        Release();
    }

    /// <summary>Reads an existing producer-owned field.</summary>
    /// <param name="owner">Original producer.</param>
    /// <param name="name">Actual field name.</param>
    /// <returns>Current field value.</returns>
    private static object Member(object owner, string name)
    {
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }

    /// <summary>Invokes the exact existing source method rather than introducing a product API.</summary>
    /// <param name="owner">Actual source owner.</param>
    /// <param name="name">Existing method.</param>
    /// <param name="arguments">Exact current overload arguments.</param>
    /// <returns>Original method result.</returns>
    private static object Call(object owner, string name, params object[] arguments)
    {
        var method = owner.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(value => value.Name == name && value.GetParameters().Length == arguments.Length)
            .Single(value => value.GetParameters().Select((parameter, index) => arguments[index] == null
                || parameter.ParameterType.IsInstanceOfType(arguments[index])).All(value => value));

        return method.Invoke(owner, arguments);
    }
}
