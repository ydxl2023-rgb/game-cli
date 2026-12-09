using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>External independent observations and verified ordinary pointer delivery for dungeon and tax.</summary>
public static class DungeonTaxReviewObserver
{
    /// <summary>Private product fields read without changing their owners.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reads the stable actual preview geometry, colors and native sibling order.</summary>
    /// <returns>Original named controls as observed; no authored component is modified.</returns>
    public static string PreviewLayout()
    {
        var page = UnityEngine.Object.FindObjectOfType<BattleRandomEntranceView>();
        if (!page)
            throw new InvalidOperationException("Open the actual original event preview first.");

        var title = page.GetComponentsInChildren<Text>(true).Single(value => value.name == "RandomBattleName");
        var model = page.GetComponentsInChildren<RectTransform>(true).Single(value => value.name == "PreviewMonster90001");
        var banner = model.parent.Cast<Transform>().Single(value => value.name == "n20");
        var fitter = title.GetComponent<ContentSizeFitter>();
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            page = page.GetInstanceID(),
            title = new { title.text, color = new[] { title.color.r, title.color.g, title.color.b, title.color.a },
                alignment = title.alignment.ToString(), horizontalOverflow = title.horizontalOverflow.ToString(),
                verticalOverflow = title.verticalOverflow.ToString(),
                horizontalFit = fitter ? fitter.horizontalFit.ToString() : null,
                verticalFit = fitter ? fitter.verticalFit.ToString() : null,
                size = new[] { title.rectTransform.rect.width, title.rectTransform.rect.height } },
            model = new { position = new[] { model.anchoredPosition.x, model.anchoredPosition.y },
                scale = Vector(model.localScale), sibling = model.GetSiblingIndex() },
            bannerSibling = banner.GetSiblingIndex()
        });
    }

    /// <summary>Restores ordinary background stepping without changing the GameView size list.</summary>
    /// <returns>Actual viewport and frame identity.</returns>
    public static string Environment()
    {
        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();

        return JsonConvert.SerializeObject(new { width = Screen.width, height = Screen.height, frame = Time.frameCount });
    }

    /// <summary>Resumes only a prepared native opening decoder stalled before its first frame.</summary>
    /// <returns>Recorded native state; no task, opening model or completion callback is changed.</returns>
    public static string ResumePreparedOpeningMovie()
    {
        var owner = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();
        var movie = owner ? (UnityEngine.Video.VideoPlayer)typeof(UIHomeOpening).GetField("movie", fields).GetValue(owner) : null;
        bool accepted = movie && movie.isPrepared && !movie.isPlaying && movie.time <= 1d
            && movie.frame <= 0 && !EditorApplication.isPaused;
        var before = movie ? new { movie.isPrepared, movie.isPlaying, movie.isPaused, movie.time, movie.frame } : null;
        if (accepted)
        {
            movie.Play();
            var music = (AudioSource)typeof(UIHomeOpening).GetField("music", fields).GetValue(owner);
            if (music)
                music.Play();
        }

        return JsonConvert.SerializeObject(new { accepted, before, noGameplayStateOrCompletionEventChanged = true });
    }

    /// <summary>Reads exact native page instances and pending framework loads for explicit fault cases.</summary>
    /// <returns>Actual page identities and current framework loading keys.</returns>
    public static string PageLifecycle()
    {
        var names = new[] { "UIHomeTax", "UIHomeTaxReport", "UIBattleEntry", "BattleRandomEntranceView", "BattleRandomMapCellView" };
        var pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true)
            .Where(value => names.Contains(value.GetType().Name));
        var pending = typeof(Oathx.Widget.UISystem).GetField("loadingMap", fields)
            .GetValue(Oathx.Widget.UISystem.GetSingleton()) as System.Collections.IDictionary;

        return JsonConvert.SerializeObject(new
        {
            pages = pages.Select(value => new { type = value.GetType().Name,
                instance = value.GetInstanceID(), active = value.gameObject.activeInHierarchy }),
            loading = pending?.Keys.Cast<object>().Select(value => value.ToString()).ToArray()
        });
    }

    /// <summary>Reads registered and retiring fight owners without forcing their cleanup.</summary>
    /// <returns>Actual state-machine states and native scene identity of each remaining owner.</returns>
    public static string FightLifecycle()
    {
        var current = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            registered = current ? current.GetInstanceID() : 0,
            instances = UnityEngine.Object.FindObjectsOfType<FightRuntime>(true).Select(value => new
            {
                instance = value.GetInstanceID(), state = value.GetCurrentState().state.ToString(),
                scene = value.gameObject.scene.name
            })
        });
    }

    /// <summary>Injects one explicit rendering-model fault after a real paid assembly for isolated cleanup checks.</summary>
    /// <returns>The actual attempt and changed presentation identity; no aggregate or resource is edited.</returns>
    public static string FaultPaidMemberModel()
    {
        var current = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!current)
            throw new InvalidOperationException("A real paid random assembly must exist first.");
        var report = (FightReport)typeof(FightRuntime).GetField("report", fields).GetValue(current);
        if (report.mode != FightMode.Random)
            throw new InvalidOperationException("This declared fee-boundary case requires the random mode.");
        var member = report.formation.First().GetMembers()[0];
        int before = member.modelId;
        member.modelId = int.MaxValue;

        return JsonConvert.SerializeObject(new { report.attemptId, report.eventId,
            originalModel = before, invalidModel = member.modelId,
            declaration = "Isolated paid-attempt rendering failure; no natural outcome, ownership, config, HP or income edited." });
    }

    /// <summary>Reads event, attempt, conserved tax ledger and actual native scene routes.</summary>
    /// <returns>Detached observations, with vectors expanded to avoid recursive serialization.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var saved = home.village.Snapshot();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var homeRuntime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var report = runtime ? (FightReport)typeof(FightRuntime).GetField("report", fields).GetValue(runtime) : null;
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var player = home.FindActor(4);
        var actorRoute = player ? (Vector3[])typeof(ActorEntity).GetField("route", fields).GetValue(player) : null;
        var selections = new JArray();
        if (scene)
        {
            var serialized = new SerializedObject(scene);
            var residents = serialized.FindProperty("npcSelections");
            var nativeResidents = (HomeNpcSelection[])typeof(HomeScene).GetField("npcSelections", fields).GetValue(scene);
            for (int index = 0; index < residents.arraySize; index++)
            {
                var resident = residents.GetArrayElementAtIndex(index);
                int buildingId = resident.FindPropertyRelative("buildingId").intValue;
                if (buildingId != 60020)
                    continue;

                var entrance = (Transform)resident.FindPropertyRelative("entrance").objectReferenceValue;
                var center = resident.FindPropertyRelative("center").vector3Value;
                selections.Add(JObject.FromObject(new
                {
                    buildingId,
                    entrance = entrance ? entrance.name : null,
                    position = entrance ? Vector(entrance.position) : null,
                    center = Vector(center),
                    volumeCenterWorld = entrance ? Vector(entrance.TransformPoint(center)) : null,
                    actualTarget = Vector(nativeResidents[index].GetNavigationPosition()),
                    entryVisible = scene.IsNpcEntryVisible(buildingId)
                }));
            }
        }
        var points = scene ? (Transform[])typeof(HomeScene).GetField("taxPoints", fields).GetValue(scene) : null;
        var actors = new JArray();
        var identities = saved.recruit.heroes.Concat(new[] { saved.heroId }).Where(id => id > 0).Distinct();
        foreach (int identity in identities)
        {
            int actorId = identity == saved.heroId ? home.village.configuration.ActorID
                : Config.Excel.recruitHeroConfig[identity].ActorID;
            var actor = home.FindActor(actorId);
            if (actor)
            {
                actors.Add(JObject.FromObject(new
                {
                    heroId = identity,
                    actorId,
                    phase = actor.phase.ToString(),
                    position = Vector(actor.position),
                    actor.arrivals,
                    actor.moveSpeed
                }));
            }
        }

        object routes = null;
        if (homeRuntime)
        {
            var villageRuntime = typeof(HomeRuntime).GetField("village", fields).GetValue(homeRuntime);
            var taxRuntime = villageRuntime?.GetType().GetField("tax", fields).GetValue(villageRuntime);
            var currentRoutes = taxRuntime?.GetType().GetField("routes", fields).GetValue(taxRuntime)
                as System.Collections.IDictionary;
            if (currentRoutes != null)
            {
                var values = new JArray();
                foreach (System.Collections.DictionaryEntry entry in currentRoutes)
                {
                    var value = entry.Value;
                    values.Add(JObject.FromObject(new
                    {
                        heroId = entry.Key,
                        receiptId = value.GetType().GetField("receiptId").GetValue(value),
                        actorId = value.GetType().GetField("actorId").GetValue(value),
                        destination = Vector((Vector3)value.GetType().GetField("destination").GetValue(value)),
                        arrivedSeconds = value.GetType().GetField("arrivedSeconds").GetValue(value)
                    }));
                }

                routes = values;
            }
        }

        var pages = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Where(value => value.GetType().Name == "UIHomeTax" || value.GetType().Name == "UIHomeTaxReport"
                || value is BattleRandomMapCellView || value is BattleRandomEntranceView);

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            chapter = tasks.chapterId,
            tracked = tasks.GetTrackedTask()?.configuration.ID,
            saved,
            report,
            player = player ? new
            {
                player.actorId,
                phase = player.phase.ToString(),
                position = Vector(player.position),
                direction = Vector(player.direction),
                player.moveSpeed,
                route = actorRoute?.Select(Vector),
                waypoint = typeof(ActorEntity).GetField("waypoint", fields).GetValue(player)
            } : null,
            taxResidentSelections = selections,
            innService = home.village.buildings.GetService(60017),
            actors,
            taxPoints = points?.Select(point => new
            {
                name = point ? point.name : null,
                position = point ? Vector(point.position) : null
            }),
            routes,
            pages = pages.Select(page => new
            {
                type = page.GetType().Name,
                name = page.name,
                instance = page.GetInstanceID(),
                buttons = page.GetComponentsInChildren<Button>(true).Select(DescribeButton),
                texts = page.GetComponentsInChildren<Text>(true).Select(text => new
                {
                    name = text.name,
                    text = text.text,
                    active = text.isActiveAndEnabled
                })
            })
        });
    }

    /// <summary>Reads the current shared reward queue without assuming its historical task-only element type.</summary>
    /// <returns>Actual bindings, queued reward arrays and transient instances.</returns>
    public static string TaskRewardPresentation()
    {
        return JsonConvert.SerializeObject(UnityEngine.Object.FindObjectsOfType<UIHomeOpening>(true).Select(page =>
        {
            var root = (RectTransform)page.GetType().GetField("rewardRoot", fields).GetValue(page);
            var ids = (int[])page.GetType().GetField("rewardItemIds", fields).GetValue(page);
            var sprites = (Sprite[])page.GetType().GetField("rewardSprites", fields).GetValue(page);
            var queue = (System.Collections.IEnumerable)page.GetType().GetField("pendingRewards", fields).GetValue(page);
            var instances = (System.Collections.IList)page.GetType().GetField("rewardInstances", fields).GetValue(page);

            return new
            {
                page = page.GetInstanceID(),
                active = page.gameObject.activeInHierarchy,
                covered = (bool)page.GetType().GetField("rewardsCovered", fields).GetValue(page),
                pending = queue.Cast<object>().Select(value => JToken.FromObject(value)),
                playing = page.GetType().GetField("rewardPlayback", fields).GetValue(page) != null,
                bindings = ids.Select((id, index) => new
                {
                    id,
                    source = index < sprites.Length && sprites[index] ? AssetDatabase.GetAssetPath(sprites[index]) : null,
                    guid = index < sprites.Length && sprites[index]
                        ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprites[index])) : null
                }),
                instances = instances.Cast<GameObject>().Where(value => value).Select(value => new
                {
                    instance = value.GetInstanceID(),
                    name = value.name,
                    active = value.activeInHierarchy,
                    ownedByRoot = value.transform.IsChildOf(root),
                    images = value.GetComponentsInChildren<Image>(true).Select(image => new
                    {
                        name = image.name,
                        active = image.gameObject.activeInHierarchy,
                        source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null,
                        alpha = image.color.a,
                        inheritedAlpha = image.canvasRenderer.GetInheritedAlpha()
                    }),
                    texts = value.GetComponentsInChildren<Text>(true).Select(text => new
                    {
                        name = text.name,
                        text = text.text,
                        active = text.gameObject.activeInHierarchy,
                        alpha = text.color.a
                    })
                })
            };
        }));
    }

    /// <summary>Reads the existing flow observer and distinguishes permanent children from live transient rewards.</summary>
    /// <returns>Actual flow state with a stable native-root cleanup target.</returns>
    public static string RewardFlowSnapshot()
    {
        var value = JObject.Parse(TaskRewardFlowReviewObserver.Snapshot());
        var page = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();
        if (page)
        {
            var root = (RectTransform)page.GetType().GetField("rewardRoot", fields).GetValue(page);
            var instances = (System.Collections.IList)page.GetType().GetField("rewardInstances", fields).GetValue(page);
            int transient = instances.Cast<GameObject>().Count(item => item && item.transform.parent == root);
            value["rootPermanentChildren"] = root.childCount - transient;
        }

        return value.ToString(Formatting.None);
    }

    /// <summary>Clicks one named actual button owned by one active native component.</summary>
    /// <param name="ownerType">Actual component type, including the original random subtree.</param>
    /// <param name="buttonName">Actual named button read from Snapshot.</param>
    /// <returns>Real pointer and foremost raycast ownership evidence.</returns>
    public static string Click(string ownerType, string buttonName)
    {
        var owners = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .Where(owner => owner.GetType().Name == ownerType && owner.gameObject.activeInHierarchy).ToArray();
        var buttons = owners.SelectMany(owner => owner.GetComponentsInChildren<Button>())
            .Where(button => button.name == buttonName).Distinct().ToArray();
        if (buttons.Length != 1)
            throw new InvalidOperationException("One actual component-owned button is required.");

        var button = buttons[0];
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var economicBefore = ownerType == "UIHomeTax" ? home.village.Snapshot() : null;
        object collectionAmount = ownerType == "UIHomeTax"
            ? owners[0].GetType().GetField("collectionAmount", fields).GetValue(owners[0]) : null;
        object collectionReceipt = ownerType == "UIHomeTax"
            ? owners[0].GetType().GetField("collectionReceipt", fields).GetValue(owners[0]) : null;
        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = point,
            button = PointerEventData.InputButton.Left
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = button.IsInteractable() && button.gameObject.activeInHierarchy && hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        if (accepted)
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return JsonConvert.SerializeObject(new
        {
            accepted,
            ownerType,
            buttonName,
            collectionAmount,
            collectionReceipt,
            economicBefore,
            economicAfter = ownerType == "UIHomeTax" ? home.village.Snapshot() : null,
            point = new[] { point.x, point.y },
            foremost = hits.Count > 0 ? hits[0].gameObject.name : null
        });
    }

    /// <summary>Describes one actual native button without delivering input.</summary>
    /// <param name="button">Native authored control.</param>
    /// <returns>Screen bounds and top-raycast readiness.</returns>
    private static object DescribeButton(Button button)
    {
        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var screen = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new
        {
            name = button.name,
            active = button.gameObject.activeInHierarchy,
            interactable = button.IsInteractable(),
            minimum = new[] { screen.Min(value => value.x), screen.Min(value => value.y) },
            maximum = new[] { screen.Max(value => value.x), screen.Max(value => value.y) },
            hitOwnsCenter = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject
        };
    }

    /// <summary>Expands a Unity vector into stable scalar JSON.</summary>
    /// <param name="value">Actual world position.</param>
    /// <returns>Three unchanged coordinates.</returns>
    private static float[] Vector(Vector3 value)
    {
        return new[] { value.x, value.y, value.z };
    }
}
