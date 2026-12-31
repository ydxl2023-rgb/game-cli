using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Battle.Maths;
using Oathx.Sql;
using Oathx.Rpc;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Editor-only regression runner. Install temporarily in Assets/Editor, never in a build.</summary>
[InitializeOnLoad]
public static class BuildingUnlockProbe
{
    private const string folder = "Library/BuildingUnlockTests/";
    private const string marker = folder + "request";
    private const string output = "../runs/20261230-migration-building-unlocks/";
    private const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static string log;
    private static LocalServer server;
    private static string account => XEntityManager.GetSingleton().QueryEntity<LoginEntity>().accountId;
    private static Func<MasterData> factory => (Func<MasterData>)Delegate.CreateDelegate(typeof(Func<MasterData>),
        typeof(LocalServer).GetMethod("CreateInitialMaster", hidden));

    static BuildingUnlockProbe()
    {
        EditorApplication.update += Check;
    }

    private static void Check()
    {
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        string action = File.ReadAllText(marker).Trim();
        if (action == "remove" && !EditorApplication.isPlaying)
        {
            File.Delete(marker);
            AssetDatabase.DeleteAsset("Assets/Editor/BuildingUnlockProbe.cs");

            return;
        }

        if (action != "icons" && (!EditorApplication.isPlaying || !UnityEngine.Object.FindObjectOfType<UILogin>()))
            return;

        File.Delete(marker);
        log = output + action + ".txt";
        File.WriteAllText(log, "RUNNING\n");
        try
        {
            if (action == "icons")
                Icons();
            else if (action == "verify")
                Verify();
            else
            {
                XCoroutine.Run(Guard(action == "prologue" ? Prologue() : Play(action)));

                return;
            }

            Note("DONE");
        }
        catch (Exception e)
        {
            Note("FAIL " + e);
        }
    }

    private static IEnumerator Guard(IEnumerator run)
    {
        while (true)
        {
            bool next;
            try
            {
                next = run.MoveNext();
            }
            catch (Exception e)
            {
                Note("FAIL " + e);

                yield break;
            }

            if (!next)
                break;

            yield return run.Current;
        }

        Note("DONE");
    }

    private static void Note(string message)
    {
        File.AppendAllText(log, message + "\n");
    }

    private static void Require(bool ok, string message)
    {
        if (!ok)
            throw new Exception(message);

        Note("PASS " + message);
    }

    private static void Icons()
    {
        for (int id = 78202; id <= 78209; ++id)
        {
            string path = $"Assets/Data/Widgets/Common/Icons/Construction/{id}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 256;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Require(AssetDatabase.LoadAssetAtPath<Sprite>(path) != null, "Sprite " + id);
        }
    }

    private static ISqlDatabase Storage(DataBaseService db)
    {
        return (ISqlDatabase)typeof(DataBaseService).GetField("database", hidden).GetValue(db);
    }

    private static DataBaseService Open(string seed)
    {
        string path = folder + Guid.NewGuid().ToString("N") + ".sqlite3";
        if (seed != null)
            File.Copy(folder + seed + ".sqlite3", path);

        return new DataBaseService(Path.GetFullPath(path));
    }

    private static int Focus(List<TaskData> tasks)
    {
        return DirectorSystem.Current(tasks.ToDictionary(task => task.taskId))?.taskId ?? 0;
    }

    private static void CheckFocus(List<TaskData> tasks, int expected)
    {
        int id = Focus(tasks);
        Require(id == expected, "foreground " + id + " expected " + expected);
    }

    private static MasterData Read(DataBaseService db)
    {
        return db.Login(account, 1, factory).data;
    }

    private static ReqTaskInteract Site(int id)
    {
        var step = TaskParameters.Definition(id);
        var site = Config.Excel.facilityConfig[step.facilityId];

        return new ReqTaskInteract
        {
            taskId = id,
            facilityId = site.ID,
            xRaw = f64.FromFloat(site.X).Raw,
            zRaw = f64.FromFloat(site.Z).Raw,
            durationRaw = f64.FromInt(step.clearSeconds + step.duration).Raw
        };
    }

    private static ReqTaskInteract Room(int id)
    {
        var rule = TaskParameters.Definition(id);
        var route = LevelRoute.Load(rule.levelChapter);
        var stage = route.stages[rule.levelNumber - 1];

        return new ReqTaskInteract
        {
            taskId = id,
            operation = TaskOperation.LevelCargo,
            facilityId = rule.facilityId,
            heroIds = new[] { 6, 7 },
            routeSeed = route.terrain.seed,
            levelNumber = stage.number,
            expeditionId = Guid.NewGuid().ToString("N"),
            defeatedCount = stage.EnemyCount(),
            xRaw = f64.FromInt(34).Raw,
            zRaw = f64.FromInt(24).Raw
        };
    }

    private static void Dispatch(DataBaseService db, MasterData data)
    {
        Storage(db).Transaction(session =>
        {
            typeof(DataBaseService).GetMethod("DispatchTasks", hidden).Invoke(db,
                new object[] { session, data.homeWorld, false, new SaveWorldResponse(), false });
        });
    }

    private static TaskResponse RunRoom(DataBaseService db, int id, bool replacement = false)
    {
        var request = Room(id);
        var rule = TaskParameters.Definition(id);
        var before = Read(db);
        CheckFocus(before.tasks, id);
        Require(before.tasks.Single(t => t.taskId == id).cargoOnly == replacement, "preview receipt " + id);
        request.operation = TaskOperation.LevelClear;
        request.collectedMaterialId = rule.materialId;
        Require(db.InteractTask(request) == null, "no pickup before kill receipt " + id);
        request.operation = TaskOperation.LevelCargo;
        request.collectedMaterialId = 0;
        --request.defeatedCount;
        Require(db.InteractTask(request) == null, "incomplete room refused " + id);
        ++request.defeatedCount;
        var saved = db.InteractTask(request);
        Require(saved != null, "pending on clear " + id);
        var restored = Read(db);
        var pending = restored.tasks.Single(t => t.taskId == id);
        Require(!pending.claimed && pending.cargoSeed == request.routeSeed && pending.cargoVisit == request.expeditionId
            && pending.cargoXRaw == request.xRaw && pending.cargoZRaw == request.zRaw && pending.cargoOnly == replacement,
            "login restores seed, visit, position " + id);
        request.operation = TaskOperation.LevelClear;
        request.collectedMaterialId = -1;
        Require(db.InteractTask(request) == null, "wrong item refused " + id);
        request.collectedMaterialId = rule.materialId;
        var result = db.InteractTask(request);
        Require(result != null && result.taskId == id && result.cargoOnly == replacement
            && result.levelLoot[rule.materialId] == 1 && result.resources[rule.materialId] == 1,
            "pickup grants part and closes mission " + id);
        Require(db.InteractTask(request) == null && Read(db).resources[rule.materialId] == 1,
            "duplicate pickup refused " + id);

        return result;
    }

    private static void Build(DataBaseService db, int id)
    {
        var before = Read(db);
        CheckFocus(before.tasks, id);
        var recipe = TaskParameters.Definition(id);
        var request = Site(id);
        var result = db.InteractTask(request);
        Require(result != null && result.unlockedFacilities.Contains(recipe.facilityId),
            "built " + id);
        foreach (var cost in recipe.costs)
            Require(before.resources[cost.id] - result.resources[cost.id] +
                Config.Excel.taskConfig[id].Rewards.Where(r => r.Id == cost.id).Sum(r => r.Num) == cost.number, "debit " + cost.id);

        if (recipe.repairWood > 0)
            Require(before.resources[70002] - result.resources[70002] == recipe.repairWood, "debit wood " + id);

        db.InteractTask(request);
        Require(Read(db).resources[70002] == result.resources[70002], "repeat click does not debit " + id);
    }

    private static void Verify()
    {
        using (var db = Open(null))
        {
            var created = Read(db);
            CheckFocus(created.tasks, 59052);
            Require(created.tasks.Any(t => t.taskId == 59052 && !t.claimed), "new profile includes solo encounter");
            Require(db.FinishTaskTalk(59052) == null, "must win actual prologue encounter");
            var result = db.AdvanceTask(59052, Config.Excel.taskConfig[59052].Target);
            Require(new[] { 78211, 78212, 78213 }.All(id => result.resources[id] == 1), "three prologue pieces");
            CheckFocus(result.tasks, 59002);
        }

        using (var db = Open("overnight"))
        {
            var migrated = Read(db);
            Require(migrated.resources[78214] == 1 && Read(db).resources[78214] == 1,
                "completed prologue grants missing inn frame once");
        }

        using (var db = Open("baseline"))
        {
            var migrated = Read(db);
            Require(migrated.unlockedFacilities.Contains(11) && migrated.tasks.Any(t => t.taskId == 59018 && t.claimed),
                "kept existing sawmill and worker");
            Require(migrated.tasks.Where(t => t.taskId == 64007 || t.taskId == 64009).Count(t => t.claimed) == 2,
                "no sawmill replay");
            Note("Before dispatch " + Focus(migrated.tasks));
            Dispatch(db, migrated);
            CheckFocus(Read(db).tasks, 64010);
        }

        using (var db = Open("afterOrder"))
        {
            var start = Read(db);
            CheckFocus(start.tasks, 64007);
            Require(db.InteractTask(Site(62010)) == null && db.InteractTask(Site(64007)) == null,
                "cannot build or finish room by talking");
            var first = RunRoom(db, 64007);
            CheckFocus(first.tasks, 64009);
            Require(db.InteractTask(Site(62010)) == null, "one part cannot build sawmill");
            var end = RunRoom(db, 64009);
            Require(end.resources[78102] - start.resources.GetValueOrDefault(78102) >= 16
                && end.resources[70001] - start.resources[70001] >= 23, "original room rewards retained");
            Build(db, 62010);
            Storage(db).Transaction(session =>
            {
                session.Execute("UPDATE master_resources SET number=0 WHERE prop_id=70001");
                session.Execute("UPDATE village_order SET stage=?,next_visit=0", (int)CustomerStage.Away);
            });

            db.VillageMail(new ReqVillageMail { action = MailAction.Sync, villageMinute = 32000 });
            Storage(db).Transaction(session =>
            {
                Require((long)session.Scalar("SELECT stage FROM village_order") == (int)CustomerStage.Arriving,
                    "insufficient wage allows repeat customer before worker");
                session.Execute("UPDATE master_resources SET number=5 WHERE prop_id=70001");
            });

            var hire = db.InteractTask(Site(59018));
            Require(hire != null && Focus(hire.tasks) == 62028, "worker hired and first load pending");
        }

        using (var db = Open("replacement"))
        {
            var migrated = Read(db);
            Dispatch(db, migrated);
            var room = RunRoom(db, 64011, true);
            Require(room.levelLoot.Count == 1 && room.resources[70001] == migrated.resources[70001],
                "old completion gives no duplicate equipment or gold");
            Build(db, 62005);
        }

        CheckLaterSites();
    }

    private static void CheckLaterSites()
    {
        using (var db = Open("baseline"))
        {
            Read(db);
            Storage(db).Transaction(session =>
            {
                session.Execute("UPDATE master_resources SET number=100 WHERE prop_id=70002");
            });

            foreach (int id in new[] { 64010, 64011, 62005, 64012, 64013, 64015, 62007, 64024,
                64016, 64017, 62008, 59017, 64026, 64027, 64018, 64019, 62006, 64028, 64020, 64021, 62009, 64025, 64029 })
            {
                var data = Read(db);
                if (Focus(data.tasks) == 0)
                {
                    Dispatch(db, data);
                    data = Read(db);
                }

                CheckFocus(data.tasks, id);
                var config = Config.Excel.taskConfig[id];
                switch (config.Condition)
                {
                    case "CollectMail":
                        db.VillageMail(new ReqVillageMail { action = MailAction.PostLetter, id = (VillageLetter)id });
                        db.VillageMail(new ReqVillageMail { action = MailAction.Collect });
                        Require(db.FinishTaskTalk(id) != null, "letter collected " + id);
                        break;

                    case "Expedition":
                        RunRoom(db, id);
                        break;

                    case "DefendVillage":
                        Require(db.AdvanceTask(id, config.Target) != null, "advance after simulated defense " + id);
                        break;

                    case "RecruitWorker":
                        Require(db.InteractTask(Site(id)) != null, "mine worker hired");
                        break;

                    default:
                        Build(db, id);
                        break;
                }
            }

            CheckFocus(Read(db).tasks, 64022);
        }
    }


    private static IEnumerator Prologue()
    {
        var path = Path.GetFullPath(folder + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        server = new LocalServer(path, Application.version);
        var db = (DataBaseService)typeof(LocalServer).GetField("database", hidden).GetValue(server);
        CheckFocus(Read(db).tasks, 59052);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        var button = UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentsInChildren<Button>()
            .Single(b => b.name == "Enter");
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        float deadline = Time.realtimeSinceStartup + 65;
        while (!UnityEngine.Object.FindObjectOfType<UIHome>() && Time.realtimeSinceStartup < deadline)
            yield return null;

        yield return new WaitForSecondsRealtime(3);
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", hidden).GetValue(plugin.Query<HomeSystem>());
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        Require(world != null && master != null, "new village running");
        if (master.tasks.GetCurrentTask()?.taskId == 59052)
            Note("guide=" + world.GuideTask(59052, true));

        ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "prologue.png"));
        deadline = Time.realtimeSinceStartup + 48;
        while (Time.realtimeSinceStartup < deadline && master.tasks.GetCurrentTask()?.taskId == 59052)
            yield return null;

        Note("After battle " + master.tasks.GetCurrentTask()?.taskId);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "prologue-after.png"));
        Require(master.tasks.GetCurrentTask()?.taskId == 59002 && master.GetResourceValue(78211) == 1
            && master.GetResourceValue(78212) == 1 && master.GetResourceValue(78213) == 1,
            "solo battle grants 3 parts and returns to rescue");
    }

    private static IEnumerator Play(string action)
    {
        var path = Path.GetFullPath(folder + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        File.Copy(folder + "live.sqlite3", Path.Combine(path, "home.homeentity.hero.sqlite3"));
        server = new LocalServer(path, Application.version);
        var db = (DataBaseService)typeof(LocalServer).GetField("database", hidden).GetValue(server);
        var start = Read(db);
        CheckFocus(start.tasks, 64007);
        bool story = action == "story";
        if (story)
        {
            Storage(db).Transaction(session =>
            {
                session.Execute("UPDATE master_tasks SET progress=0,claimed=0 WHERE task_id=62017");
            });
        }

        var request = Room(64007);
        var point = LevelRoute.Load(1).stages[1].SpawnPoint();
        request.xRaw = f64.FromFloat(point.x * .5f + .25f).Raw;
        request.zRaw = f64.FromFloat(point.z * .5f + .25f).Raw;
        if (action == "build")
        {
            RunRoom(db, 64007);
            RunRoom(db, 64009);
        }
        else if (!story)
        {
            Require(db.InteractTask(request) != null, "saved room before login");
        }
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        var button = UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentsInChildren<Button>()
            .Single(b => b.name == "Enter");
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        float deadline = Time.realtimeSinceStartup + 65;
        while (!UnityEngine.Object.FindObjectOfType<UIHome>() && Time.realtimeSinceStartup < deadline)
            yield return null;

        yield return new WaitForSecondsRealtime(3);
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", hidden).GetValue(plugin.Query<HomeSystem>());
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (action == "build")
        {
            Require(master.tasks.GetCurrentTask()?.taskId == 62010, "both parts received before entering Home");
            var wood = master.GetResourceValue(70002);
            Require(world.GuideTask(62010, true), "navigate to repair");
            deadline = Time.realtimeSinceStartup + 17;
            while (!master.IsFacilityUnlocked(11) && Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(1.8f);
                if (master.tasks.GetCurrentTask()?.taskId == 62010)
                    world.GuideTask(62010, true);
            }

            yield return new WaitForSecondsRealtime(.22f);
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "installation.png"));
            Require(master.IsFacilityUnlocked(11) && master.GetResourceValue(78202) == 0
                && master.GetResourceValue(78203) == 0 && master.GetResourceValue(70002) == wood - 5,
                "construction consumes two parts and five wood");
            yield return new WaitForSecondsRealtime(4);
            Require(master.tasks.GetCurrentTask()?.taskId == 59018, "next worker hire after repair");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "mill.png"));

            yield break;
        }

        if (story)
        {
            Require(master.tasks.GetCurrentTask()?.taskId == 62017, "merchant story at sawmill");
            Require(world.GuideTask(62017, true), "navigate to sawmill");
            deadline = Time.realtimeSinceStartup + 22;
            while (!GameObject.Find("NpcVisit_Dialogue") && Time.realtimeSinceStartup < deadline)
                yield return null;

            yield return new WaitForSecondsRealtime(1);
            var talk = GameObject.Find("NpcVisit_Dialogue");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "merchant.png"));
            Require(talk != null, "traveling merchant opens conversation");
            yield return new WaitForSecondsRealtime(.7f);
            var advance = talk.transform.Find("Window").GetComponent<Button>();
            for (int i = 0; i < 4; ++i)
            {
                advance.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.2f);
            }

            yield return new WaitForSecondsRealtime(1);
            Require(master.tasks.GetCurrentTask()?.taskId == 64007, "mission starts after conversation");

            yield break;
        }

        Require(world != null && master.tasks.GetCurrentTask()?.taskId == 64007, "village entered with sawmill mission");
        Require((bool)typeof(HomeWorld).GetMethod("OpenExpedition", hidden).Invoke(world, null), "open formation");
        yield return new WaitForSecondsRealtime(.7f);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "formation.png"));
        yield return new WaitForSecondsRealtime(.6f);
        Require((bool)typeof(HomeWorld).GetMethod("Depart", hidden).Invoke(world, new object[] { 2, request.heroIds }),
            "enter second room");
        deadline = Time.realtimeSinceStartup + 40;
        while (master.GetResourceValue(78202) == 0 && Time.realtimeSinceStartup < deadline)
            yield return null;

        yield return new WaitForSecondsRealtime(1.2f);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "settlement.png"));
        Require(master.GetResourceValue(78202) == 1 && master.tasks.GetCurrentTask()?.taskId == 64009,
            "saved cargo picked up and next task activated");
        yield return new WaitForSecondsRealtime(.6f);
        var go = UnityEngine.Object.FindObjectsOfType<Text>().First(t => t.text.Contains("继续追击"));
        var next = go.GetComponentInParent<Button>();
        ExecuteEvents.Execute(next.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        yield return new WaitForSecondsRealtime(2f);
        var current = (int)typeof(HomeWorld).GetField("room", hidden).GetValue(world);
        var step = (TaskInteractRequested)typeof(HomeWorld).GetField("departure", hidden).GetValue(world);
        Require(current == 3 && step.taskId == 64009 && step.heroIds.SequenceEqual(request.heroIds),
            "continue in same party to 3");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(output + "sawmill.png"));
    }
}
