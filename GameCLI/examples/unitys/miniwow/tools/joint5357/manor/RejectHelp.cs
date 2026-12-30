using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Entity;

/// <summary>Runs only rejected requests against isolated real village and task snapshots.</summary>
internal static class RejectHelp
{
    /// <summary>Instance methods of the production assembly in this detached process.</summary>
    private const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Stop when a real precondition or a rejection cannot be proven.</summary>
    /// <param name="condition">Required condition.</param>
    /// <param name="message">Failed check.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException(message);
    }

    /// <summary>Read the stored document without invoking persistence or advance.</summary>
    /// <param name="path">Captured file name.</param>
    /// <returns>The detached village, including the original resource and worker ledgers.</returns>
    private static HomeVillageSave Read(string path)
    {
        var doc = JObject.Parse(File.ReadAllText(path));
        return JsonConvert.DeserializeObject<HomeVillageSave>((string)doc["home.homeentity.village"]);
    }

    /// <summary>Find the resource instance that was actually clicked.</summary>
    /// <param name="village">Captured village.</param>
    /// <param name="id">Resource identifier.</param>
    /// <returns>Original resource.</returns>
    private static ManorPoint Point(HomeVillageSave village, long id)
    {
        return village.manor.rivals.SelectMany(r => r.points).Single(p => p.id == id);
    }

    /// <summary>Count invitations returned by the actual production eligibility query.</summary>
    /// <param name="village">Unchanged snapshot.</param>
    /// <param name="point">Target of the invitation.</param>
    /// <param name="now">Pure query boundary in milliseconds.</param>
    /// <returns>Number of valid invitations for the exact point.</returns>
    private static int Offers(HomeVillageSave village, ManorPoint point, long now)
    {
        var method = typeof(HomeVillageEntity).GetMethod("ManorInvitations", BindingFlags.NonPublic | BindingFlags.Static);
        var list = (IEnumerable<ManorInvitation>)method.Invoke(null, new object[] { village.manor, now });
        return list.Count(i => i.playerId == point.owner && i.resId == point.id);
    }

    /// <summary>Attempt only an invalid command and verify that neither the archive nor its tasks changed.</summary>
    /// <param name="path">Unaltered captured frame.</param>
    /// <param name="request">Invalid client input.</param>
    /// <param name="now">Eligibility evaluation timestamp.</param>
    /// <param name="name">Rejection reason being exercised.</param>
    private static void Reject(string path, ReqManor request, long now, string name)
    {
        var village = Read(path);
        var doc = JObject.Parse(File.ReadAllText(path));
        var snapshot = JsonConvert.DeserializeObject<TaskCollectionSave>((string)doc["task.taskcollectionentity.chapterid"]);
        var tasks = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", instance).Invoke(tasks, new object[] { snapshot });
        Require(snapshot.chapterId == 114 && tasks.IsActive(64224), "Real active task required");
        var entities = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", instance)
            .GetValue(XEntityManager.GetSingleton());
        entities["TaskCollectionEntity"] = tasks;
        var home = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        typeof(HomeVillageEntity).GetField("state", instance).SetValue(home, village);
        Require(home.manorUnlocked && village.manor.level >= Excel.manorPlunderConfig[1].LootOpenLevelLimit, "Locked");
        Require(now >= village.manor.now, "Clock behind archive");
        var original = JsonConvert.SerializeObject(village);
        var accepted = (bool)typeof(HomeVillageEntity).GetMethod("ApplyManor", instance)
            .Invoke(home, new object[] { request, now, 0L });
        Require(!accepted, name + " was accepted");
        Require(JsonConvert.SerializeObject(village) == original && ReferenceEquals(village,
            typeof(HomeVillageEntity).GetField("state", instance).GetValue(home)), "Village drift");
        foreach (var task in tasks.GetTasks())
        {
            var row = snapshot.tasks.Single(t => t.id == task.configuration.ID);
            Require(row.progress == task.progress && row.status == task.status && row.forgeBaseline == task.forgeBaseline,
                "Task drift");
        }

        Console.WriteLine("PASS {0} point={1} target={2} expectedRevision={3} actualRevision={4} now={5} count={6}",
            name, request.resourceId, request.helpTarget, request.revision, village.manor.revision, now, tasks.GetTask(64224).progress);
    }

    /// <summary>Read production tables and exercise invalid inputs without generating an outcome.</summary>
    /// <param name="args">Preview, dispatch, settlement, recall preview, withdrawn and tied snapshots.</param>
    public static void Main(string[] args)
    {
        Console.WriteLine("Production MVID " + typeof(HomeVillageEntity).Assembly.ManifestModule.ModuleVersionId);
        foreach (var name in new[] { "Task", "TaskGuide", "TaskChapter", "DailySetting", "ManorGlobal", "ManorLevel", "ManorResource", "ManorPlunder" })
        {
            var type = typeof(Excel).Assembly.GetType("Config." + name + "Config");
            var text = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + "Config.bytes");
            var config = (IConfigData)JsonConvert.DeserializeObject(text, type);
            typeof(Excel).GetField(config.GetName()).SetValue(null, config.GetData());
        }

        var preview = Read(args[0]);
        var sent = Read(args[1]);
        var paid = Read(args[2]);
        var job = Point(sent, 63);
        var displayed = Point(preview, job.id);
        Require(Offers(preview, displayed, preview.manor.now) == 2 && job.helpTarget == displayed.owner, "Wrong input");
        var request = new ReqManor
        {
            command = ManorCommand.Dispatch,
            revision = preview.manor.revision,
            uid = job.owner,
            index = job.index,
            resourceId = job.id,
            workers = job.workers.ToList(),
            helpTarget = job.helpTarget,
            shareTime = displayed.invitedAt
        };

        Reject(args[1], request, sent.manor.now, "replayed dispatch");
        Reject(args[2], request, paid.manor.now, "replayed after settlement");
        request.revision = sent.manor.revision;
        Reject(args[1], request, sent.manor.now, "already assigned even with current revision");
        request.revision = paid.manor.revision;
        Reject(args[2], request, paid.manor.now, "consumed point even with current revision");
        request.revision = preview.manor.revision;
        request.helpTarget = 1;
        Reject(args[0], request, preview.manor.now, "self as beneficiary");
        request.helpTarget = preview.manor.rivals.First(r => r.uid != job.owner && r.uid != job.attacker).uid;
        Reject(args[0], request, preview.manor.now, "unrelated beneficiary");
        request.helpTarget = job.helpTarget;
        Reject(args[0], request, displayed.endTime, "endpoint reached");
        request.shareTime = Point(Read(args[3]),35).invitedAt;
        Reject(args[0], request, preview.manor.now, "another invitation timestamp");
        var recalled = Read(args[4]);
        var original = Point(Read(args[3]),35);
        request.revision = recalled.manor.revision;
        request.uid = original.owner;
        request.index = original.index;
        request.resourceId = original.id;
        request.helpTarget = original.owner;
        Require(Offers(recalled, Point(recalled,35), recalled.manor.now) == 0, "Invitation still valid after recall");
        Reject(args[4], request, recalled.manor.now, "reusing withdrawn invitation");
        var tied = Read(args[5]);
        var point = Point(tied,69);
        long expires = point.invitedAt + Excel.manorPlunderConfig[1].HelpLimitTime * 1000L;
        Require(point.endTime == 0 && Offers(tied, point, expires) == 2 && Offers(tied, point, expires + 1) == 0,
            "Invitation expiry did not match the configured window");
        request.revision = tied.manor.revision;
        request.uid = point.owner;
        request.index = point.index;
        request.resourceId = point.id;
        request.helpTarget = point.owner;
        request.shareTime = point.invitedAt;
        Reject(args[5], request, expires + 1, "expired invitation on an undecided point");
    }
}
