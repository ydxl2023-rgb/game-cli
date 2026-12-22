using System;
using System.IO;
using System.Linq;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Isolated pre-battle fixtures and read-only observations for the editor playthrough.</summary>
public static class MiniwowFirstBattleProbe
{
    private const string backup = "Library/MW024-player-backup.json";
    private static readonly string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
    private static readonly string openingKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);
    private static readonly string taskKey = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);

    public static string GatherGraphics()
    {
        var images = UnityEngine.Object.FindObjectsOfType<Graphic>().Where(g => g.isActiveAndEnabled)
            .Select(g => new { name=g.name, parent=g.transform.parent.name, size=g.rectTransform.rect.size.ToString(),
                kind=g.GetType().Name, color=g.color.ToString(), alpha=g.canvasRenderer.GetInheritedAlpha(),
                pos=g.transform.position.ToString(), scale=g.transform.lossyScale.ToString() });
        var cameras = Camera.allCameras.Select(c=> new {c.name, c.depth, pos=c.transform.position.ToString()});
        return JsonConvert.SerializeObject(new {images,cameras});
    }

    public static string Diagnose()
    {
        return JsonConvert.SerializeObject(new {
            playing = Application.isPlaying,
            paused = UnityEditor.EditorApplication.isPaused,
            scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
            launch = XApp.GetSingleton() != null,
            chapters = Excel.taskChapterConfig?.Count,
            roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(o => o.name)
        });
    }

    /// <summary>Preserves an immutable original and returns its same-call fingerprint.</summary>
    /// <returns>Archive path and the exact fingerprint captured with the backup.</returns>
    public static string Backup()
    {
        var data = ReadPlayerPreferences();
        string text = data.ToString();
        using (var writer = new StreamWriter(new FileStream(backup, FileMode.CreateNew)))
            writer.Write(text);
        string folder = "Library/MW024PlayerBackups/" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(folder);
        string archive = folder + "/original.json";
        using (var writer = new StreamWriter(new FileStream(archive, FileMode.CreateNew)))
            writer.Write(text);
        string fingerprint = JsonConvert.SerializeObject(new[] { villageKey, taskKey, openingKey }.Select(key => new {
            key,
            present = data[key] != null,
            sha = Hash128.Compute(key == openingKey ? ((int?)data[key] ?? 0).ToString()
                : (string)data[key] ?? string.Empty).ToString()
        }));
        File.WriteAllText(folder + "/fingerprint.json", fingerprint);

        return JsonConvert.SerializeObject(new { archive, fingerprint });
    }

    /// <summary>Freezes the live fixture before restoring and retaining the exact original.</summary>
    public static void Restore()
    {
        var checkpointData = new MiniwowCheckpoint();
        UnityEditor.EditorApplication.isPaused = true;
        var data = JObject.Parse(File.ReadAllText(backup));
        foreach (string key in new[] { villageKey, taskKey, openingKey })
        {
            if (data[key] == null)
                checkpointData.DeleteKey(key);
            else if (key == openingKey)
                checkpointData.SetInt(key, (int)data[key]);
            else
                checkpointData.SetString(key, (string)data[key]);
        }

        checkpointData.Save();
        if (!JToken.DeepEquals(data, ReadPlayerPreferences()))
            throw new InvalidOperationException("Original player preferences did not restore; backup retained.");

        string folder = "Library/MW024PlayerBackups/" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(folder);
        File.Move(backup, folder + "/restored-original.json");
    }

    /// <summary>Stages only preconditions before login. Battle and reward state start empty.</summary>
    public static void Prepare(bool healthy)
    {
        var checkpointData = new MiniwowCheckpoint();
        if (!File.Exists(backup))
            throw new InvalidOperationException("Preserve the current player before staging a fixture.");
        var save = new HomeVillageSave {
            heroId = 125,
            healthPercent = healthy ? 100 : 15,
            recruitmentAcknowledged = true,
            recovery = HeroRecoveryPhase.Complete,
            innEnergyInitialized = true
        };
        save.buildings[60018] = 1;
        save.recruit.heroes.UnionWith(new[] { 129, 133 });
        save.recruit.health[129] = healthy ? 100 : 40;
        save.items[70001] = 19000;
        var entryDefinition = Config.Excel.battleEntryConfig.Values.Single();
        save.items[entryDefinition.MapResourceItemID] = entryDefinition.MapResourceLimit;
        var tasks = new TaskCollectionSave { chapterId = 1 };
        foreach (int id in Excel.taskChapterConfig[1].TaskIDs)
        {
            bool claimed = id != 60111;
            tasks.tasks.Add(new TaskReceipt {
                id = id,
                status = claimed ? TaskStatus.Claimed : TaskStatus.Active,
                progress = claimed ? 1 : 0
            });
            if (claimed)
                save.receipts.Add(id);
        }

        checkpointData.SetString(villageKey, JsonConvert.SerializeObject(save));
        checkpointData.SetString(taskKey, JsonConvert.SerializeObject(tasks));
        checkpointData.SetInt(openingKey, (int)HomeOpeningPhase.AwaitRecruit);
        checkpointData.Save();
    }

    /// <summary>Captures actual roster and ordered battle data from the committed village.</summary>
    public static string Report()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var roster = home.village.heroes;
        return JsonConvert.SerializeObject(new {
            heroes = roster.GetHeroIds().Select(id => new { id, hp = roster.Find(id).healthPercent }),
            battle = home.village.Snapshot().lastFight
        });
    }

    public static string Snapshot()
    {
        var village = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot();
        var task = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>().GetTask(60111);
        var page = UnityEngine.Object.FindObjectOfType<UIFight>();
        return JsonConvert.SerializeObject(new {
            stage = village.lastFight?.stageId,
            wins = village.lastFight?.wins,
            won = village.lastFight?.won,
            passed = village.passedStages.Contains(101001),
            gold = village.items[70001],
            receipt = village.receipts.Contains(60111),
            task = task.status.ToString(),
            fightRuntime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>() != null,
            homeReady = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>().IsReady(),
            actors = UnityEngine.Object.FindObjectsOfType<ActorShape>().Length,
            homePage = UnityEngine.Object.FindObjectOfType<UIHome>() != null,
            text = page ? page.GetComponentsInChildren<Text>().Select(label => label.text).ToArray() : Array.Empty<string>()
        });
    }

    /// <summary>Counts loaded battle scenes and live rooms across session teardown.</summary>
    /// <returns>Battle scene and lane counts.</returns>
    public static string BattleObjects()
    {
        int scenes = Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
            .Count(index => UnityEngine.SceneManagement.SceneManager.GetSceneAt(index).name.StartsWith("GroupBattle_"));
        int rooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Length;

        return JsonConvert.SerializeObject(new { scenes, rooms });
    }

    /// <summary>Records real Game View frames at a fixed cadence for visual review.</summary>
    public static void Record()
    {
        XCoroutine.Run(RecordFrames());
    }

    /// <summary>Repeats the real task claim intention without fabricating a reward.</summary>
    public static void RepeatClaim()
    {
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = 60111 });
    }

    /// <summary>Reads one main-thread snapshot without waiting for another editor frame.</summary>
    /// <returns>Exact present values for the three player preference fields.</returns>
    private static JObject ReadPlayerPreferences()
    {
        var checkpointData = new MiniwowCheckpoint();
        var data = new JObject();
        foreach (string key in new[] { villageKey, taskKey })
            if (checkpointData.HasKey(key))
                data[key] = checkpointData.GetString(key);
        if (checkpointData.HasKey(openingKey))
            data[openingKey] = checkpointData.GetInt(openingKey);

        return data;
    }

    private static System.Collections.IEnumerator RecordFrames()
    {
        string path = "Library/MW024/frames";
        Directory.CreateDirectory(path);
        var screen = RenderTexture.GetTemporary(Screen.width, Screen.height);
        var reduced = RenderTexture.GetTemporary(432, 768);
        var frame = new Texture2D(432, 768, TextureFormat.RGB24, false);
        int index = 0;
        float end = Time.realtimeSinceStartup + 22f;
        try
        {
            while (Time.realtimeSinceStartup < end)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
                var previous = RenderTexture.active;
                Graphics.Blit(screen, reduced);
                RenderTexture.active = reduced;
                frame.ReadPixels(new Rect(0, 0, 432, 768), 0, 0);
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(path, index.ToString("D4") + ".jpg"), frame.EncodeToJPG(87));
                index++;
                yield return new WaitForSecondsRealtime(.075f);
            }
        }
        finally
        {
            RenderTexture.ReleaseTemporary(reduced);
            RenderTexture.ReleaseTemporary(screen);
            UnityEngine.Object.Destroy(frame);
            File.WriteAllText(Path.Combine(path,"count.txt"),index.ToString());
        }
    }


}
