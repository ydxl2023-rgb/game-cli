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
        if (UnityEngine.Object.FindObjectOfType<HomeRuntime>())
            throw new InvalidOperationException("Return to Login before preparing a replay.");

        if (File.Exists(path))
            throw new InvalidOperationException("The checkpoint already exists.");

        string opening = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);
        string village = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        string tasks = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);

        var data = new JObject {
            [opening] = PlayerPrefs.HasKey(opening) ? new JValue(PlayerPrefs.GetInt(opening)) : JValue.CreateNull(),
            [village] = PlayerPrefs.HasKey(village) ? new JValue(PlayerPrefs.GetString(village)) : JValue.CreateNull(),
            [tasks] = PlayerPrefs.HasKey(tasks) ? new JValue(PlayerPrefs.GetString(tasks)) : JValue.CreateNull()
        };

        File.WriteAllText(path, data.ToString());
        foreach (var property in data.Properties())
            PlayerPrefs.DeleteKey(property.Name);

        PlayerPrefs.Save();
    }

    /// <summary>Restores the exact current-user checkpoint only after the replay session closes.</summary>
    /// <param name="path">Checkpoint created for this replay.</param>
    public static void RestoreUser(string path)
    {
        if (UnityEngine.Object.FindObjectOfType<HomeRuntime>())
            throw new InvalidOperationException("Return to Login before restoring progress.");

        var data = JObject.Parse(File.ReadAllText(path));
        foreach (var property in data.Properties())
        {
            if (property.Value.Type == JTokenType.Null)
                PlayerPrefs.DeleteKey(property.Name);
            else if (property.Value.Type == JTokenType.Integer)
                PlayerPrefs.SetInt(property.Name, (int)property.Value);
            else
                PlayerPrefs.SetString(property.Name, (string)property.Value);
        }

        PlayerPrefs.Save();
    }

    /// <summary>Checks real raycast routing before clicking an opening control.</summary>
    /// <param name="name">Visible authored button name.</param>
    public static void Click(string name)
    {
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeOpening>();
        var button = widget.GetComponentsInChildren<Button>().Single(item => item.name == name);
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
        var widget = UnityEngine.Object.FindObjectOfType<UIHomeHospitalEntry>();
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
