using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using Oathx.Widget;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Current authored controls and finite read-only native sampling.</summary>
public static partial class CompletionReviewObserver
{
    /// <summary>Independent trace destination, never a product component.</summary>
    private static StreamWriter trace;

    /// <summary>Next passive snapshot time.</summary>
    private static double nextTrace;


    /// <summary>Projects real buttons and scalar VM bindings on the active authored page.</summary>
    /// <param name="type">Actual Widget type.</param>
    /// <returns>Native geometry, raycast, text and binding values.</returns>
    public static string Page(string type)
    {
        var pages = Object.FindObjectsOfType<IWidget>().Where(page => page.GetType().Name == type);

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            width = Screen.width,
            height = Screen.height,
            pages = pages.Select(page => new
            {
                instance = page.GetInstanceID(),
                active = page.gameObject.activeInHierarchy,
                bindings = page.GetVM().GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .Where(property => property.CanRead && property.GetIndexParameters().Length == 0
                        && (property.PropertyType.IsPrimitive || property.PropertyType == typeof(string)))
                    .ToDictionary(property => property.Name, property => property.GetValue(page.GetVM())),
                texts = page.GetComponentsInChildren<Text>().Select(text => new
                {
                    text.name,
                    text.text,
                    bounds = Bounds(text.rectTransform)
                }),
                buttons = page.GetComponentsInChildren<Button>().Select(button => Button(button)),
                scrolls = page.GetComponentsInChildren<ScrollRect>().Select(scroll => new
                {
                    scroll.name,
                    position = new { scroll.normalizedPosition.x, scroll.normalizedPosition.y },
                    bounds = Bounds(scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform)
                })
            })
        });
    }




    /// <summary>Clicks the named actual active page control, with same-frame village evidence.</summary>
    /// <param name="type">Actual Widget type.</param>
    /// <param name="name">Authored control.</param>
    /// <param name="index">Index when multiple active controls share the binding.</param>
    /// <returns>One real pointer, never a direct VM invocation.</returns>
    public static string Click(string type, string name, int index)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            throw new InvalidOperationException("Home is unavailable.");

        var page = Object.FindObjectsOfType<IWidget>().Single(item => item.GetType().Name == type);
        var button = page.GetComponentsInChildren<Button>().Where(item => item.name == name
            || item.name.StartsWith(name + "__", StringComparison.Ordinal)).ElementAt(index);
        var before = home.village.Snapshot();
        int frame = Time.frameCount;
        var pointer = Deliver(button);

        return JsonConvert.SerializeObject(new { before, after = home.village.Snapshot(), pointer, frame });
    }

    /// <summary>Clicks a real bound material recipe by its business product identity.</summary>
    /// <param name="owner">Inn or Hospital.</param>
    /// <param name="product">Actual product identity.</param>
    /// <returns>Native recipe pointer and exact village delta.</returns>
    public static string Craft(string owner, int product)
    {
        var button = RecipeButton(owner, product);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!home)
            throw new InvalidOperationException("Home is unavailable.");

        var before = home.village.Snapshot();
        var pointer = Deliver(button);

        return JsonConvert.SerializeObject(new { before, after = home.village.Snapshot(), pointer });
    }

    /// <summary>Reads the exact product button without delivering input or advancing a service.</summary>
    /// <param name="owner">Actual Inn or Hospital page.</param>
    /// <param name="product">Recipe business identity.</param>
    /// <returns>Current native cooldown and pointer eligibility.</returns>
    public static string CraftReady(string owner, int product)
    {
        var page = Object.FindObjectsOfType<IWidget>().SingleOrDefault(item => item.GetType().Name == "UI" + owner);
        if (!page)
            return JsonConvert.SerializeObject(new { pagePresent = false, owner, product,
                frame = Time.frameCount, unscaledTime = Time.unscaledTime, timeScale = Time.timeScale });

        var button = RecipeButton(owner, product);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!home || !tasks)
            throw new InvalidOperationException("CraftReady requires the actual Home and task owner.");

        int building = owner == "Inn" ? 60017 : 60018;
        var services = home.village.buildings.GetServices(building);
        var recipe = services.SingleOrDefault(item => item.productId == product);
        int materialCount = owner == "Inn" ? Config.Excel.homeInnSettingConfig[building].MaterialCount
            : Config.Excel.villageSettingConfig[1].MaterialCost;
        int outputCount = owner == "Inn" ? Config.Excel.homeInnSettingConfig[building].OutputCount
            : Config.Excel.villageSettingConfig[1].OutputCount;
        object model = owner == "Inn" ? (object)((UIInn)page).vm.Materials.Find(item => item.productId == product)
            : ((UIHospital)page).vm.Materials.Find(item => item.productId == product);
        var cooldowns = (Dictionary<int, float>)Field(page, "manualCooldowns");
        bool hasCooldown = cooldowns.TryGetValue(product, out float deadline);
        var saved = home.village.Snapshot();

        return JsonConvert.SerializeObject(new
        {
            pagePresent = true,
            owner,
            product,
            pageInstance = page.GetInstanceID(),
            pageActive = page.gameObject.activeInHierarchy,
            modelPresent = model != null,
            vmSelectInteractable = model == null ? (bool?)null
                : (bool)model.GetType().GetProperty("SelectInteractable").GetValue(model),
            button = Button(button),
            buttonInteractable = button.interactable,
            canvasGroups = button.GetComponentsInParent<CanvasGroup>(true).Select(group => new
            {
                instance = group.GetInstanceID(), group.name, group.enabled,
                active = group.gameObject.activeInHierarchy,
                group.interactable, group.blocksRaycasts, group.ignoreParentGroups, group.alpha
            }),
            hasCooldown,
            cooldownDeadline = hasCooldown ? (float?)deadline : null,
            cooldownRemaining = hasCooldown ? Mathf.Max(0, deadline - Time.unscaledTime) : 0,
            productionPresent = Field(page, "production") != null,
            progressImages = page.GetComponentsInChildren<Image>(true).Where(image => image.type == Image.Type.Filled)
                .Select(image => new { image.name, image.fillAmount, active = image.gameObject.activeInHierarchy }),
            recipeUnlocked = recipe != null,
            materialId = recipe == null ? 0 : recipe.materialId,
            materialStock = recipe == null ? 0 : home.village.Count(recipe.materialId),
            materialCount,
            outputCount,
            productStock = home.village.Count(product),
            buildingLevel = home.village.buildings.Level(building),
            buildingAvailable = home.village.buildings.IsAvailable(building, tasks),
            serviceState = owner == "Inn" ? JObject.FromObject(saved.inn) : JObject.FromObject(saved.hospital),
            frame = Time.frameCount,
            unscaledTime = Time.unscaledTime,
            realtime = Time.realtimeSinceStartup,
            timeScale = Time.timeScale
        });
    }

    /// <summary>Reads a current officially loaded configuration table.</summary>
    /// <param name="field">Actual generated Excel field name.</param>
    /// <returns>Current exported data without opening a workbook.</returns>
    public static string Configuration(string field)
    {
        return JsonConvert.SerializeObject(typeof(Config.Excel).GetField(field).GetValue(null));
    }

    /// <summary>Reads actual room, renderer and audio cleanup identities without advancing them.</summary>
    /// <returns>Current native resource owners and real audio sample cursors.</returns>
    public static string NativeObjects()
    {
        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            rooms = Object.FindObjectsOfType<BattleLaneView>().Select(room => room.GetInstanceID()),
            audio = Object.FindObjectsOfType<AudioSource>().Select(source => new
            {
                instance = source.GetInstanceID(),
                source.name,
                source.isPlaying,
                source.timeSamples,
                source.time,
                clip = source.clip ? AssetDatabase.GetAssetPath(source.clip) : string.Empty,
                samples = source.clip ? source.clip.samples : 0,
                frequency = source.clip ? source.clip.frequency : 0
            })
        });
    }

    /// <summary>Reads one real world actor, its original skeleton and durable service/dispatch ownership.</summary>
    /// <param name="heroId">Actual owned hero identity.</param>
    /// <returns>Scalar native observations without advancing movement, payment or HP.</returns>
    public static string World(int heroId)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var saved = home.village.Snapshot();
        int actorId = heroId == saved.heroId ? home.village.configuration.ActorID
            : Config.Excel.recruitHeroConfig[heroId].ActorID;
        var actor = home.FindActor(actorId);
        saved.hospital.visits.TryGetValue(heroId, out var visit);
        saved.inn.visits.TryGetValue(heroId, out var innVisit);
        saved.explore.dispatches.TryGetValue(heroId, out var dispatch);
        int power = InnEntity.ReadPower(saved, heroId, out int powerCapacity);
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var shapeFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        var shapes = Object.FindObjectsOfType<ActorShape>(true).Where(shape => actor
            && ReferenceEquals(typeof(ActorShape).GetField("actor", shapeFlags).GetValue(shape), actor)).Select(shape =>
        {
            var animation = (SkeletonAnimation)typeof(ActorShape).GetField("animationView", shapeFlags).GetValue(shape);
            var track = animation && animation.AnimationState != null ? animation.AnimationState.GetCurrent(0) : null;

            return new
            {
                instance = shape.GetInstanceID(),
                active = shape.gameObject.activeInHierarchy,
                skeleton = animation ? AssetDatabase.GetAssetPath(animation.skeletonDataAsset) : string.Empty,
                clip = track?.Animation?.Name,
                cursor = track?.TrackTime,
                position = new { shape.transform.position.x, shape.transform.position.y, shape.transform.position.z }
            };
        });

        return JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            utcTicks = DateTime.UtcNow.Ticks,
            heroId,
            actorId,
            present = (bool)actor,
            phase = actor ? actor.phase.ToString() : null,
            position = actor ? new[] { actor.position.x, actor.position.y, actor.position.z } : null,
            arrivals = actor ? actor.arrivals : 0,
            shapes,
            health = HeroEntity.ReadHealth(saved, heroId),
            maximum = HeroEntity.ReadMaxHealth(saved, heroId),
            gold = home.village.ReadHeroGold(heroId),
            saved.items,
            saved.hospitalRevenue,
            visit,
            innVisit,
            power,
            powerCapacity,
            purchases = forge.CapturePurchases(),
            equipped = saved.blacksmith.equipped,
            purchaseFeedback = PurchaseEvidence(),
            serviceFeedback = ServiceFeedbackEvidence(),
            dispatch,
            eventReceipts = saved.explore.eventReceipts
        });
    }

    /// <summary>Reads bound service choices and actual original sprite references.</summary>
    /// <param name="owner">Inn or Blacksmith page.</param>
    /// <returns>Scalar rows, current unlocked recipes and actual raycast controls.</returns>
    public static string ServiceRows(string owner)
    {
        if (owner == "Inn")
            return JsonConvert.SerializeObject(new
            {
                rows = Object.FindObjectsOfType<UIInnDiner>(true).Where(row => row.vm)
                    .Select(row => ServiceRow(row, row.vm.heroId)),
                selected = Object.FindObjectsOfType<UIInn>().Select(page => page.GetInstanceID())
            });

        if (owner != "Blacksmith")
            throw new InvalidOperationException(owner);

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

        return JsonConvert.SerializeObject(new
        {
            rows = Object.FindObjectsOfType<UIBlacksmithHero>(true).Where(row => row.vm)
                .Select(row => ServiceRow(row, row.vm.heroId)),
            forge.selectedHero, forge.selectedEquipment,
            available = forge.IsAvailable(tasks),
            recipes = forge.GetRecipes(home.village),
            costs = Config.Excel.blacksmithCostConfig.Values
        });
    }

    /// <summary>Reads one bound original service row without selecting its view model.</summary>
    private static object ServiceRow(IWidget row, int heroId)
    {
        return new
        {
            heroId, instance = row.GetInstanceID(), active = row.gameObject.activeInHierarchy,
            buttons = row.GetComponentsInChildren<Button>(true).Select(button => Button(button)),
            images = row.GetComponentsInChildren<Image>(true).Select(item => new
            {
                item.name, active = item.gameObject.activeInHierarchy,
                sprite = item.sprite ? AssetDatabase.GetAssetPath(item.sprite) : null
            })
        };
    }

    /// <summary>Samples original live purchase-result stages without a business mutation.</summary>
    private static object PurchaseEvidence()
    {
        return Object.FindObjectsOfType<HomeEquipmentPurchaseView>().Select(view => new
        {
            instance = view.GetInstanceID(),
            visuals = ((IDictionary)Field(view, "visuals")).Keys.Cast<int>().ToArray(),
            results = DictionaryRows((IDictionary)Field(view, "results")).Select(entry =>
            {
                var type = entry.Value.GetType();
                var attributes = (Component)type.GetField("attributes").GetValue(entry.Value);
                var equipment = (Component)type.GetField("equipment").GetValue(entry.Value);
                var hero = (Transform)type.GetField("hero").GetValue(entry.Value);

                return new
                {
                    heroId = (int)entry.Key,
                    elapsed = (float)type.GetField("elapsed").GetValue(entry.Value),
                    attributesActive = attributes && attributes.gameObject.activeInHierarchy,
                    equipmentActive = equipment && equipment.gameObject.activeInHierarchy,
                    heroAnchor = hero ? hero.name : null,
                    heroPosition = hero ? new[] { hero.position.x, hero.position.y, hero.position.z } : null
                };
            })
        }).ToArray();
    }

    /// <summary>Enumerates the actual IDictionary contract rather than casting generic KeyValuePair values.</summary>
    private static IEnumerable<DictionaryEntry> DictionaryRows(IDictionary dictionary)
    {
        foreach (DictionaryEntry entry in dictionary)
            yield return entry;
    }

    /// <summary>Reads the actual hospital and inn floating captions without creating or advancing one.</summary>
    public static string ServiceFeedback()
    {
        return JsonConvert.SerializeObject(new { frame = Time.frameCount, utcTicks = DateTime.UtcNow.Ticks,
            views = ServiceFeedbackEvidence() });
    }

    /// <summary>Reads one exact private field or public property from original transient feedback types.</summary>
    private static object FeedbackMember(object value, string name)
    {
        var type = value.GetType();
        var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field != null)
            return field.GetValue(value);

        var property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (property == null)
            throw new MissingMemberException(type.FullName, name);

        return property.GetValue(value);
    }

    /// <summary>Projects original float owners, real mounted hero identity, caption glyphs and alpha to scalars.</summary>
    private static object[] ServiceFeedbackEvidence()
    {
        var hospital = Object.FindObjectsOfType<HomeHospitalWorldView>().Cast<Component>();
        var inn = Object.FindObjectsOfType<HomeInnWorldView>().Cast<Component>();

        return hospital.Concat(inn).Select(view =>
        {
            var ids = (int[])Field(view, "heroIds");
            var points = (Transform[])Field(view, "heroPoints");
            var values = ((IEnumerable)Field(view, "floats")).Cast<object>();

            return (object)new
            {
                owner = view.GetType().Name, instance = view.GetInstanceID(),
                floats = values.Select(value =>
                {
                    var caption = (HomeEquipmentPurchaseCaption)FeedbackMember(value, "caption");
                    var mount = (Transform)FeedbackMember(value, "mount");
                    var animation = (AnimationClip)FeedbackMember(value, "animation");
                    int index = Array.FindIndex(points, point => ReferenceEquals(point, mount));

                    return new
                    {
                        heroId = index < 0 ? 0 : ids[index],
                        elapsed = Convert.ToSingle(FeedbackMember(value, "elapsed")),
                        active = caption && caption.gameObject.activeInHierarchy,
                        mount = mount ? mount.name : null,
                        mountInstance = mount ? mount.GetInstanceID() : 0,
                        mountPosition = mount ? new[] { mount.position.x, mount.position.y, mount.position.z } : null,
                        clip = animation ? AssetDatabase.GetAssetPath(animation) : null,
                        duration = animation ? animation.length : 0,
                        texts = caption.GetComponentsInChildren<Text>(true).Select(text => new
                        {
                            text.name, text.text, active = text.gameObject.activeInHierarchy,
                            alpha = text.color.a, rendererAlpha = text.canvasRenderer.GetAlpha(),
                            culled = text.canvasRenderer.cull, bounds = Bounds(text.rectTransform),
                            groups = text.GetComponentsInParent<CanvasGroup>(true).Select(group =>
                                new { group.name, group.enabled, group.alpha })
                        })
                    };
                }).ToArray()
            };
        }).ToArray();
    }

    /// <summary>Begins passive samples of actual clocks, receipts, animation and renderers.</summary>
    /// <param name="path">Fresh evidence file within the ignored Library.</param>
    public static void BeginTrace(string path)
    {
        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(path).StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(path))
            throw new InvalidOperationException("Use a fresh Library trace.");

        EndTrace();
        trace = new StreamWriter(path, false, new System.Text.UTF8Encoding(false));
        trace.AutoFlush = true;
        nextTrace = 0;
        EditorApplication.update += Sample;
    }

    /// <summary>Releases only the independent passive observation callback.</summary>
    public static void EndTrace()
    {
        EditorApplication.update -= Sample;
        trace?.Dispose();
        trace = null;
    }

    /// <summary>Reads one actual private runtime field without invoking its producer.</summary>
    /// <param name="owner">Observed object.</param>
    /// <param name="name">Actual field.</param>
    /// <returns>Current value.</returns>
    private static object Field(object owner, string name)
    {
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    }

    /// <summary>Returns actual screen bounds using the owning Canvas camera.</summary>
    /// <param name="rect">Observed native rectangle.</param>
    /// <returns>Four screen corners.</returns>
    private static object Bounds(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        return corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner))
            .Select(point => new[] { point.x, point.y }).ToArray();
    }

    /// <summary>Resolves the actual material row by its bound product identity.</summary>
    /// <param name="owner">Actual Inn or Hospital page.</param>
    /// <param name="product">Recipe business identity.</param>
    /// <returns>The existing authored button.</returns>
    private static Button RecipeButton(string owner, int product)
    {
        if (owner == "Inn")
        {
            var page = Object.FindObjectOfType<UIInn>();
            var model = page.vm.Materials.Find(item => item.productId == product);
            return page.GetComponentsInChildren<UIInnItem>(true)
                .Single(item => ReferenceEquals(item.vm, model)).GetComponentsInChildren<Button>(true).Single();
        }
        if (owner == "Hospital")
        {
            var page = Object.FindObjectOfType<UIHospital>();
            var model = page.vm.Materials.Find(item => item.productId == product);
            return page.GetComponentsInChildren<UIHospitalItem>(true)
                .Single(item => ReferenceEquals(item.vm, model)).GetComponentsInChildren<Button>(true).Single();
        }
        throw new InvalidOperationException(owner);
    }

    /// <summary>Reads actual top-pointer ownership at a button's native centre.</summary>
    /// <param name="button">Observed control.</param>
    /// <returns>Pointer eligibility and current screen centre.</returns>
    private static JObject Button(Button button)
    {
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var rect = (RectTransform)button.transform;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return JObject.FromObject(new
        {
            button.name,
            active = button.IsActive(),
            interactable = button.IsInteractable(),
            point = new[] { point.x, point.y },
            ownsRaycast = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            topHit = hits.Count == 0 ? string.Empty : hits[0].gameObject.name,
            bounds = Bounds(rect)
        });
    }

    /// <summary>Delivers one actual pointer only when the expected authored button owns it.</summary>
    /// <param name="button">Actual page or recipe control.</param>
    /// <returns>Native delivery evidence.</returns>
    private static object Deliver(Button button)
    {
        var evidence = Button(button);
        bool accepted = evidence.Value<bool>("active") && evidence.Value<bool>("interactable")
            && evidence.Value<bool>("ownsRaycast");
        if (accepted)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = new Vector2((float)evidence["point"][0], (float)evidence["point"][1]),
                button = PointerEventData.InputButton.Left,
                eligibleForClick = true
            };

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            pointer.pointerPressRaycast = hits[0];
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return new { accepted, evidence };
    }

    /// <summary>Writes real advancing frames without changing business time, HP or target selection.</summary>
    private static void Sample()
    {
        if (trace == null || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < nextTrace)
            return;

        var rooms = Object.FindObjectsOfType<BattleLaneView>();
        bool serviceFloat = Object.FindObjectsOfType<HomeHospitalWorldView>()
            .Any(view => ((ICollection)Field(view, "floats")).Count > 0)
            || Object.FindObjectsOfType<HomeInnWorldView>()
            .Any(view => ((ICollection)Field(view, "floats")).Count > 0);
        nextTrace = EditorApplication.timeSinceStartup + (rooms.Length > 0 || serviceFloat ? .04 : .2);
        HomeVillageSave saved = null;
        if (XEntityManager.GetSingleton().TryGetEntity(nameof(HomeEntity), out var entity)
            && entity is HomeEntity home && home && home.IsInitialized())
            saved = home.village.Snapshot();

        trace.WriteLine(JsonConvert.SerializeObject(new
        {
            frame = Time.frameCount,
            utc = DateTime.UtcNow.Ticks,
            purchaseFeedback = PurchaseEvidence(),
            serviceFeedback = ServiceFeedbackEvidence(),
            save = saved == null ? null : new
            {
                saved.growth,
                saved.heroExperienceReceipts,
                saved.healthPoints,
                saved.items,
                saved.inn,
                saved.hospital,
                explore = new
                {
                    saved.explore.eventReceipts,
                    dispatches = saved.explore.dispatches?.ToDictionary(pair => pair.Key, pair => new
                    {
                        pair.Value.heroId,
                        pair.Value.dispatchId,
                        pair.Value.phase,
                        pair.Value.sequence,
                        pair.Value.stamina,
                        pair.Value.endTicks,
                        hunting = pair.Value.hunting == null ? null : new
                        {
                            pair.Value.hunting.receiptId,
                            pair.Value.hunting.eventId,
                            pair.Value.hunting.monsterId,
                            pair.Value.hunting.heroId,
                            pair.Value.hunting.experience,
                            pair.Value.hunting.experienceVersion,
                            pair.Value.hunting.healthAfter,
                            pair.Value.hunting.report.won
                        }
                    })
                }
            },
            rooms = rooms.Select(room => new
            {
                room.name,
                playing = Field(room, "playing"),
                actionTime = Field(room, "actionTime"),
                nextDamage = Field(room, "nextDamage"),
                actors = room.GetComponentsInChildren<SkeletonAnimation>(true).Select(actor => new
                {
                    actor.name,
                    source = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                    animation = actor.AnimationState.GetCurrent(0)?.Animation?.Name,
                    cursor = actor.AnimationState.GetCurrent(0)?.TrackTime,
                    active = actor.gameObject.activeInHierarchy,
                    visible = actor.GetComponent<MeshRenderer>().enabled
                }),
                effects = room.GetComponentsInChildren<ParticleSystem>().Select(item => new
                {
                    item.name,
                    item.time,
                    item.isPlaying,
                    item.particleCount,
                    position = new { item.transform.position.x, item.transform.position.y, item.transform.position.z },
                    scale = new { item.transform.localScale.x, item.transform.localScale.y,
                        item.transform.localScale.z },
                    rotation = new { item.transform.eulerAngles.x, item.transform.eulerAngles.y,
                        item.transform.eulerAngles.z }
                })
            }),
            audio = Object.FindObjectsOfType<AudioSource>().Where(source => source.isPlaying).Select(source => new
            {
                source.name,
                clip = source.clip ? source.clip.name : string.Empty,
                clipPath = source.clip ? AssetDatabase.GetAssetPath(source.clip) : string.Empty,
                source.time,
                source.timeSamples,
                source.isPlaying,
                source.volume
            })
        }));
    }
}
