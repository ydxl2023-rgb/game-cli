using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Records isolated opening playback without overwriting the user's current checkpoint.</summary>
public static class MiniwowPrebattleProbe
{
    /// <summary>Captures the construction presentation after its actual operation begins.</summary>
    public static void CaptureClearing()
    {
        var runtime = UnityEngine.Object.FindObjectOfType<HomeRuntime>();
        runtime.StartCoroutine(CaptureClearingFrame());
    }

    /// <summary>Reports actual login binding completion without starting the plugin or a session.</summary>
    /// <returns>Whether the normal entry button can be tested.</returns>
    public static bool IsLoginReady()
    {
        var login = UnityEngine.Object.FindObjectOfType<UILogin>();

        return login && login.vm && login.vm.EnterVisible;
    }

    /// <summary>Reports the actual asynchronous scene and opening-widget readiness.</summary>
    /// <returns>Whether the playback snapshot can read its required scene references.</returns>
    public static bool IsOpeningReady()
    {
        var runtime = UnityEngine.Object.FindObjectOfType<HomeRuntime>();
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();

        return runtime && runtime.IsReady() && widget && widget.vm;
    }

    /// <summary>Preserves current local progress before starting an isolated new-player replay.</summary>
    /// <param name="path">New immutable checkpoint path.</param>
    public static void PrepareReplay(string path)
    {
        var checkpointData = new MiniwowCheckpoint();
        if (UnityEngine.Object.FindObjectOfType<HomeRuntime>())
            throw new InvalidOperationException("Return to Login before preparing a replay.");

        if (File.Exists(path))
            throw new InvalidOperationException("The checkpoint already exists.");

        string opening = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);
        string village = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string tasks = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);

        var data = new JObject {
            [opening] = checkpointData.HasKey(opening) ? new JValue(checkpointData.GetInt(opening)) : JValue.CreateNull(),
            [village] = checkpointData.HasKey(village) ? new JValue(checkpointData.GetString(village)) : JValue.CreateNull(),
            [tasks] = checkpointData.HasKey(tasks) ? new JValue(checkpointData.GetString(tasks)) : JValue.CreateNull()
        };

        File.WriteAllText(path, data.ToString());
        foreach (var property in data.Properties())
            checkpointData.DeleteKey(property.Name);

        checkpointData.Save();
    }

    /// <summary>Restores the exact current-user checkpoint only after the replay session closes.</summary>
    /// <param name="path">Checkpoint created for this replay.</param>
    public static void RestoreUser(string path)
    {
        var checkpointData = new MiniwowCheckpoint();
        if (UnityEngine.Object.FindObjectOfType<HomeRuntime>())
            throw new InvalidOperationException("Return to Login before restoring progress.");

        var data = JObject.Parse(File.ReadAllText(path));
        foreach (var property in data.Properties())
        {
            if (property.Value.Type == JTokenType.Null)
                checkpointData.DeleteKey(property.Name);
            else if (property.Value.Type == JTokenType.Integer)
                checkpointData.SetInt(property.Name, (int)property.Value);
            else
                checkpointData.SetString(property.Name, (string)property.Value);
        }

        checkpointData.Save();
    }

    /// <summary>Checks real raycast routing before clicking an opening control.</summary>
    /// <param name="name">Visible authored button name.</param>
    public static void Click(string name)
    {
        var button = UnityEngine.Object.FindObjectsOfType<Button>().Single(item => item.name == name);
        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));

        var pointer = new PointerEventData(EventSystem.current) {
            position = point,
            button = PointerEventData.InputButton.Left
        };

        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0
            || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != button.gameObject)
            throw new InvalidOperationException("Opening control is obscured: " + name);

        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    /// <summary>Schedules evidence at the first actual water-effect emission, without changing its state.</summary>
    public static void CaptureWater()
    {
        XCoroutine.Run(ObserveWater());
    }

    /// <summary>Checks the original task number and authored bottom-screen placement.</summary>
    public static void ValidateTaskBar()
    {
        var home = UnityEngine.Object.FindObjectOfType<UIHome>();
        var chapter = home.GetComponentsInChildren<Text>().Single(text => text.name == "TaskChapter");
        var progress = home.GetComponentsInChildren<Text>().Single(text => text.name == "TaskProgress");
        var corners = new Vector3[4];
        progress.rectTransform.GetWorldCorners(corners);
        float top = RectTransformUtility.WorldToScreenPoint(null, corners[1]).y / Screen.height;
        if (chapter.text != "1-1" || top < 0.1f || top > 0.3f)
            throw new InvalidOperationException("The original task number or bottom-screen placement is incorrect.");
    }

    /// <summary>Reports nameplate visibility for map and interior presentation acceptance.</summary>
    /// <returns>The active original resident title count.</returns>
    public static int VisibleResidentTitles()
    {
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeBuildingEntries>();
        var binding = new UnityEditor.SerializedObject(widget);
        var hospital = (RectTransform)binding.FindProperty("buildingTitle").objectReferenceValue;
        int count = hospital.gameObject.activeInHierarchy ? 1 : 0;
        var titles = binding.FindProperty("residentTitles");
        for (int index = 0; index < titles.arraySize; index++)
        {
            var title = (RectTransform)titles.GetArrayElementAtIndex(index).objectReferenceValue;
            if (title.gameObject.activeInHierarchy)
                count++;
        }

        return count;
    }

    /// <summary>Exercises map presentation ownership without bypassing first-battle unlock data.</summary>
    /// <param name="visible">Whether the battle map presentation owns the scene.</param>
    public static void ShowMap(bool visible)
    {
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10011, visible = visible });
    }

    /// <summary>Exercises interior presentation ownership without forging building unlocks.</summary>
    /// <param name="visible">Whether the forge presentation owns the scene.</param>
    public static void ShowFacility(bool visible)
    {
        XPluginUtility.FireEvent(new HomeFacilityPresentationChanged { systemId = 10008, visible = visible });
    }

    /// <summary>Checks original particle renderers, including trail materials absent from the first port.</summary>
    public static void ValidateRecoveredEffects()
    {
        var nodes = UnityEngine.Object.FindObjectOfType<HomeScene>().gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

        string[] names = { "e_jiaoshui_1", "e_scene_xinshou_point_1", "e_guide1_initial_1_fire",
            "e_scene_jianzhu_fire_auction_1", "e_scene_jianzhu_fire_hotel_1", "e_scene_jianzhu_fire_priest_1" };

        foreach (string name in names)
        {
            var root = nodes.Single(node => node.name == name);
            foreach (var particles in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var renderer = particles.GetComponent<ParticleSystemRenderer>();
                if (!renderer.sharedMaterial || !renderer.sharedMaterial.shader.isSupported)
                    throw new InvalidOperationException("Missing original particle material: " + name);

                if (particles.trails.enabled && !renderer.trailMaterial)
                    throw new InvalidOperationException("Missing original trail material: " + name);

                var sheet = particles.textureSheetAnimation;
                if (sheet.enabled && sheet.mode == ParticleSystemAnimationMode.Sprites)
                    for (int index = 0; index < sheet.spriteCount; index++)
                        if (!sheet.GetSprite(index))
                            throw new InvalidOperationException("Missing original particle sprite: " + name);
            }
        }
    }

    /// <summary>Reports current logical movement and original carried-water animation evidence.</summary>
    /// <returns>Detached runtime presentation snapshot.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var actor = home.FindActor(4);
        var nodes = UnityEngine.Object.FindObjectOfType<HomeScene>().gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var visual = nodes.Single(node => node.name == "OriginalPlayerVisual")
            .GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();
        var texts = widget.GetComponentsInChildren<Text>(true);
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

        return JsonConvert.SerializeObject(new {
            phase = home.opening.phase.ToString(),
            water = home.opening.water,
            carrying = actor.carryingResource,
            speed = actor.moveSpeed,
            animation = visual.AnimationState.GetCurrent(0)?.Animation.Name,
            animations = visual.Skeleton.Data.Animations.Select(animation => animation.Name),
            waterText = texts.Single(text => text.name == "WaterCount").text,
            operation = texts.Single(text => text.name == "RescueLabel").text,
            cost = texts.Single(text => text.name == "RescueCost").text,
            buttons = widget.GetComponentsInChildren<Button>().Select(button => button.name),
            dialogueSkip = widget.vm.DialogueSkipVisible,
            taskVisible = UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Button>()
                .Any(button => button.name == "TaskClick"),
            hudVisible = UnityEngine.Object.FindObjectOfType<UIHome>().GetComponentsInChildren<Transform>(true)
                .Single(node => node.name == "Header").gameObject.activeInHierarchy,
            recruitmentComplete = home.village.initialRecruitmentComplete,
            perimeterVisible = nodes.Single(node => node.name == "e_guide1_initial_1_fire")
                .gameObject.activeInHierarchy,
            guideCorners = nodes.Single(node => node.name == "OpeningGuideRoute")
                .GetComponent<LineRenderer>().positionCount,
            task = tasks.GetTrackedTask().configuration.ID
        });
    }

    /// <summary>Observes hospital repair without changing its state.</summary>
    public static void CaptureHospitalRepair()
    {
        XCoroutine.Run(CaptureHospitalFrame());
    }

    /// <summary>Exercises a committed mixed reward in the isolated replay session.</summary>
    public static void VerifyTaskRewards()
    {
        XCoroutine.Run(ObserveTaskRewards());
    }

    /// <summary>Seeds one wounded patient in the separate replay fixture while Login is active.</summary>
    public static void PreparePatient()
    {
        var checkpointData = new MiniwowCheckpoint();
        MiniwowUiPolishProbe.UseFixture();
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        var data = JObject.Parse(checkpointData.GetString(key));
        data["heroId"] = 125;
        data["healthPercent"] = 20;
        data["heroGold"] = 500;
        data["recovery"] = 0;
        data["healingEndTicks"] = 0;
        data["innRestEndTicks"] = 0;
        data["items"]["77101"] = 10;
        checkpointData.SetString(key, data.ToString());
        checkpointData.Save();
    }

    /// <summary>Observes automatic hospital opening after real patient navigation.</summary>
    public static void VerifyPatient()
    {
        XCoroutine.Run(ObservePatient());
    }

    /// <summary>Seeds an unpurchased herb task in the isolated replay fixture.</summary>
    public static void PrepareShopNavigation()
    {
        var checkpointData = new MiniwowCheckpoint();
        MiniwowUiPolishProbe.UseFixture();
        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        var data = JObject.Parse(checkpointData.GetString(key));
        data["purchases"] = 0;
        data["shopPurchases"] = new JObject();
        checkpointData.SetString(key, data.ToString());
        checkpointData.Save();
    }

    /// <summary>Checks purchase navigation through the real task bar intention.</summary>
    public static void VerifyShopNavigation()
    {
        XCoroutine.Run(ObserveShopNavigation());
    }

    /// <summary>Requires actual movement and arrival before the shop becomes visible.</summary>
    /// <returns>The bounded shop navigation acceptance routine.</returns>
    private static IEnumerator ObserveShopNavigation()
    {
        MiniwowUiPolishProbe.SelectFixtureTask(60102);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var player = home.FindActor(scene.GetPlayerId());
        var route = scene.CalculateResidentRoute(60019);
        var start = player.position;
        var target = route.Last();
        XPluginUtility.FireEvent(new ReqHomeVillageAction());
        bool deferred = !UnityEngine.Object.FindObjectOfType<UIShop>();
        float deadline = Time.realtimeSinceStartup + 30f;
        while (!UnityEngine.Object.FindObjectOfType<UIShop>() && Time.realtimeSinceStartup < deadline)
            yield return null;

        bool opened = UnityEngine.Object.FindObjectOfType<UIShop>();
        float distance = Vector3.ProjectOnPlane(player.position - target, Vector3.up).magnitude;
        bool premature = opened && distance > 0.2f;
        float traveled = Vector3.Distance(start, player.position);
        ScreenCapture.CaptureScreenshot("../tools/prebattle-fidelity/shop-navigation.png");
        File.WriteAllText("../tools/prebattle-fidelity/shop-navigation-result.json",
            JsonConvert.SerializeObject(new {
                passed = deferred && opened && !premature && traveled > 1f,
                deferred,
                opened,
                premature,
                distance,
                traveled
            }));
    }

    /// <summary>Checks the page, countdown, duplicate arrival and noninterrupting close.</summary>
    /// <returns>The bounded treatment acceptance routine.</returns>
    private static IEnumerator ObservePatient()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        MiniwowUiPolishProbe.SelectFixtureTask(60104);
        float deadline = Time.realtimeSinceStartup + 20f;
        UIHospital hospital = null;
        while (!hospital && Time.realtimeSinceStartup < deadline)
        {
            hospital = UnityEngine.Object.FindObjectOfType<UIHospital>();
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.3f);
        var patient = hospital.GetComponentsInChildren<Transform>(true).Single(node => node.name == "Patient");
        var timer = hospital.GetComponentsInChildren<Text>(true).Single(node => node.name == "Treatment");
        bool showing = patient.gameObject.activeInHierarchy && timer.gameObject.activeInHierarchy;
        string time = timer.text;
        long medicine = home.village.Count(77101);
        long money = home.village.hero.gold;
        ScreenCapture.CaptureScreenshot("../tools/prebattle-fidelity/hospital-auto-patient.png");
        XPluginUtility.FireEvent(new HospitalHeroArrived());
        yield return new WaitForSecondsRealtime(0.2f);
        bool chargedOnce = home.village.Count(77101) == medicine && home.village.hero.gold == money;
        XPluginUtility.FireEvent(new ReqHospitalClose());
        yield return new WaitForSecondsRealtime(0.3f);
        bool closed = !UnityEngine.Object.FindObjectOfType<UIHospital>();
        yield return new WaitForSecondsRealtime(5f);
        bool healed = home.village.hero.healthPercent == 100;
        File.WriteAllText("../tools/prebattle-fidelity/hospital-auto-result.json",
            JsonConvert.SerializeObject(new {
                passed = showing && closed && healed && chargedOnce && medicine == 9,
                showing,
                time,
                medicine,
                money,
                chargedOnce,
                closed,
                healed
            }));
    }

    /// <summary>Records the active construction effect and countdown.</summary>
    /// <returns>A bounded observation of the real repair operation.</returns>
    private static IEnumerator CaptureHospitalFrame()
    {
        var opening = UnityEngine.Object.FindObjectOfType<HomeOpeningScene>();
        var effect = opening.transform.Find("HospitalConstruction");
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!effect.gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline)
            yield return null;

        yield return new WaitForSecondsRealtime(0.8f);
        var particles = effect.GetComponentsInChildren<ParticleSystem>();
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeBuildingEntries>();
        var timer = widget.GetComponentsInChildren<Text>(true).Single(item => item.name == "ConstructionTime");
        var evidence = new {
            active = effect.gameObject.activeInHierarchy,
            particles = particles.Sum(item => item.particleCount),
            countdown = timer.text,
            countdownVisible = timer.gameObject.activeInHierarchy
        };

        File.WriteAllText("../tools/prebattle-fidelity/hospital-construction-runtime.json",
            JsonConvert.SerializeObject(evidence));
        ScreenCapture.CaptureScreenshot("../tools/prebattle-fidelity/hospital-construction-runtime.png");
    }

    /// <summary>Checks receipt idempotency and captures the real reward presentation.</summary>
    /// <returns>A bounded reward integration check.</returns>
    private static IEnumerator ObserveTaskRewards()
    {
        const int taskId = 60102;
        const string output = "../tools/prebattle-fidelity/reward-runtime.json";
        const string images = "../tools/prebattle-fidelity/reward-frames";
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = tasks.GetTask(taskId);
        var widget = UnityEngine.Object.FindObjectOfType<UIHome>();
        var root = widget.GetComponentsInChildren<Transform>(true).Single(item => item.name == "TaskRewards");
        long gold = home.village.Count(70001);
        long flowers = home.village.Count(77001);
        task.Restore(1, TaskStatus.Completed);
        Directory.CreateDirectory(images);
        File.Delete(output);
        widget.CoverTaskRewards(true);
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = taskId });
        yield return new WaitForSecondsRealtime(0.3f);
        bool hidden = root.GetComponentsInChildren<Image>().Length == 0;
        widget.CoverTaskRewards(false);
        var frames = new List<object>();
        int peak = 0;
        for (int index = 0; index < 8; index++)
        {
            yield return new WaitForSecondsRealtime(0.15f);
            var icons = root.GetComponentsInChildren<Image>();
            peak = Mathf.Max(peak, icons.Length);
            frames.Add(new {
                frame = index,
                count = icons.Length,
                icons = icons.Select(icon => new {
                    sprite = icon.sprite ? icon.sprite.name : "MISSING",
                    position = new[] { icon.rectTransform.anchoredPosition.x, icon.rectTransform.anchoredPosition.y },
                    scale = icon.rectTransform.localScale.x
                }).ToArray()
            });
            ScreenCapture.CaptureScreenshot(images + "/" + index + ".png");
        }

        yield return new WaitForSecondsRealtime(2f);
        bool released = root.GetComponentsInChildren<Image>().Length == 0;
        long grantedGold = home.village.Count(70001);
        long grantedFlowers = home.village.Count(77001);
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = taskId });
        yield return new WaitForSecondsRealtime(0.3f);
        bool duplicate = root.GetComponentsInChildren<Image>().Length == 0
            && home.village.Count(70001) == grantedGold && home.village.Count(77001) == grantedFlowers;
        var result = new {
            passed = hidden && released && duplicate && peak == 12
                && grantedGold - gold == 10 && grantedFlowers - flowers == 50,
            hidden,
            released,
            duplicate,
            peak,
            gold = grantedGold - gold,
            flowers = grantedFlowers - flowers,
            frames
        };

        File.WriteAllText(output, JsonConvert.SerializeObject(result));
    }

    /// <summary>Waits for visible smoke before recording the tool and particle evidence.</summary>
    /// <returns>The bounded screenshot routine.</returns>
    private static IEnumerator CaptureClearingFrame()
    {
        var effect = Resources.FindObjectsOfTypeAll<ParticleSystem>().Single(item =>
            item.gameObject.scene.IsValid() && item.name == "e_jianzhu_jiesuo_priest_smoke_1");
        float deadline = Time.time + 10f;
        while (!effect.gameObject.activeSelf && Time.time < deadline)
            yield return null;

        yield return new WaitForSeconds(0.8f);
        var particles = effect.GetComponentsInChildren<ParticleSystem>();
        var sprites = effect.GetComponentsInChildren<SpriteRenderer>();
        var evidence = new {
            active = effect.gameObject.activeSelf,
            particles = particles.Sum(item => item.particleCount),
            tools = sprites.Count(item => item.enabled && item.color.a > 0f)
        };
        File.WriteAllText("../tools/prebattle-fidelity/clearing-effect-runtime.json",
            JsonConvert.SerializeObject(evidence));
        ScreenCapture.CaptureScreenshot("../tools/prebattle-fidelity/clearing-effect-runtime.png");
    }

    /// <summary>Captures rendered water and the live particle counts during the first rescue.</summary>
    /// <returns>A bounded observation of normal game execution.</returns>
    private static IEnumerator ObserveWater()
    {
        var effect = UnityEngine.Object.FindObjectOfType<HomeOpeningScene>()
            .GetComponentsInChildren<Transform>(true).Single(node => node.name == "e_jiaoshui_1");
        float deadline = Time.realtimeSinceStartup + 30f;
        while (!effect.gameObject.activeInHierarchy && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (!effect.gameObject.activeInHierarchy)
            throw new InvalidOperationException("The rescue never displayed its original water effect.");

        yield return new WaitForSeconds(0.8f);

        ScreenCapture.CaptureScreenshot("Library/OpeningQA/water-effect.png");
        var particles = effect.GetComponentsInChildren<ParticleSystem>().Select(item => new {
            item.name,
            item.particleCount,
            item.isPlaying,
            position = new[] { item.transform.position.x, item.transform.position.y, item.transform.position.z }
        });

        File.WriteAllText("../tools/prebattle-fidelity/water-effect-runtime.json",
            JsonConvert.SerializeObject(particles));
    }
}
