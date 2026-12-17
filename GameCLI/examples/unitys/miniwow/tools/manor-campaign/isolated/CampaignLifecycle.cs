using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Config;
using Newtonsoft.Json;
using Oathx.Entity;
using static CampaignControl;

/// <summary>In-process substitute for unqualified PlayerPrefs, compiled only into the offline test exe.</summary>
internal static class PlayerPrefs
{
    internal static Dictionary<string,string> values;
    internal static int writes;
    internal static bool fail;
    public static bool HasKey(string key) => values.ContainsKey(key);
    public static string GetString(string key, string other="") => values.TryGetValue(key,out var value) ? value : other;
    public static int GetInt(string key, int other=0) => values.TryGetValue(key,out var value) ? int.Parse(value) : other;
    public static void SetInt(string key, int value) => SetString(key, value.ToString());
    public static void SetString(string key, string value)
    {
        if (fail)
            throw new IOException("isolated pre-write failure");

        values[key]=value;
        writes++;
    }

    public static void Save() {}
}

/// <summary>Reopen actual snapshots and exercise production commands, with no scene or disk persistence.</summary>
internal static class CampaignLifecycle
{
    private static HomeVillageEntity village;
    private static TaskCollectionEntity tasks;
    private static int[] party;
    private static int checks;
    private static string folder;
    private static long now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    private static readonly FieldInfo stateField = typeof(HomeVillageEntity).GetField("state",
        BindingFlags.Instance | BindingFlags.NonPublic);
    private static HomeVillageSave State => (HomeVillageSave)stateField.GetValue(village);
    private static CampaignSave Ledger => State.campaign;
    private static TaskEntity MainTask => tasks.GetTask(62811);

    private static void Check(bool value, string message)
    {
        if (!value)
            throw new InvalidOperationException(message);
        checks++;
    }

    private static void Restart()
    {
        // Bypass editor-only entity registration logging, which accesses Unity Time.frameCount.
        var registry = (Dictionary<string,XEntity>)typeof(XEntityManager)
            .GetField("entitys", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(XEntityManager.GetSingleton());
        registry.Clear();
        registry[nameof(ExploreEntity)] = new ExploreEntity();
        tasks = new TaskCollectionEntity();
        registry[nameof(TaskCollectionEntity)] = tasks;
        tasks.Restore();
        Check(!tasks.AdvanceCompletedChapter(), "chapter 28 has no successor");
        if (tasks.DispatchCapabilities(Excel.taskSettingConfig[TaskConfigurationIds.settings]))
            tasks.Save();
        village = new HomeVillageEntity(0);
        if (tasks.ReconcileRewards(village))
            tasks.Save();
        Check(village.manorUnlocked && village.campaignRevision == Ledger.revision,"unlocked");
    }

    private static void Open(int checkpoint, TaskStatus expected)
    {
        string path = Path.Combine(folder,checkpoint.ToString("D5")+".json");
        using (var hash = SHA256.Create())
            Console.WriteLine("source " + checkpoint + " " + BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-",""));
        PlayerPrefs.values = JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(path));
        var initial = JsonConvert.DeserializeObject<TaskCollectionSave>(PlayerPrefs.GetString("task.taskcollectionentity.chapterid"));
        Check(!initial.tasks.Any(task=>task.id==62811),"old endpoint");
        var oldVillage = JsonConvert.DeserializeObject<HomeVillageSave>(PlayerPrefs.GetString("home.homeentity.village"));
        Restart();
        Restart();
        Check(tasks.GetTask(62810).status==expected && MainTask.status==TaskStatus.Active && MainTask.progress==0,"initial statuses");
        Check(tasks.GetChapterTasks().Count(t=>t.configuration.ID==62811)==1 && !tasks.IsChapterTask(62812),"chapter subset");
        Check(tasks.GetTrackedTask().configuration.ID==(expected==TaskStatus.Claimed?62811:62810),"selection");
        Check(State.receipts.SequenceEqual(oldVillage.receipts) && oldVillage.items.OrderBy(p=>p.Key).SequenceEqual(State.items.OrderBy(p=>p.Key)), "old rewards unchanged");
        foreach(var row in initial.tasks)
        {
            var task=tasks.GetTask(row.id);
            Check(task.status==row.status && task.progress==row.progress && task.forgeBaseline==row.forgeBaseline
                && task.forgeCarry==row.forgeCarry,"retained task "+row.id);
        }
        party=State.deployment.slots.Select(x=>x.ownedHeroId).Where(id=>HeroEntity.ReadHealth(State,id)>0).Take(5).ToArray();
        Console.WriteLine("62810="+expected+" tracked="+tasks.GetTrackedTask().configuration.ID+" oldTasks="+initial.tasks.Count+" team="+string.Join(",",party));
    }

    private static int Do(CampaignControl action, long id=0, int[] heroes=null, long? revision=null, long? instant=null)
    {
        return village.ChangeCampaign(action, revision??village.campaignRevision, instant??now, id, heroes);
    }

    private static void Accept(CampaignControl action, long id=0, int[] heroes=null)
    {
        long before=Ledger.revision;
        int result=Do(action,id,heroes);
        Check(result==0 && Ledger.revision==before+1,"accept "+action+" "+id+" err="+result);
    }

    /// <summary>Inspect an existing party without issuing another team or committing a village revision.</summary>
    private static void InspectParty(int stage)
    {
        long team=Ledger.team;
        long revision=Ledger.revision;
        int writes=PlayerPrefs.writes;
        string before=JsonConvert.SerializeObject(Ledger);
        Check(team!=0,"existing party");
        Check(Do(Party,stage)==0 && Do(Party,stage)==0,"reopen existing party");
        Check(Ledger.revision==revision && Ledger.team==team && PlayerPrefs.writes==writes
            && JsonConvert.SerializeObject(Ledger)==before,"read-only party");
        Deny(Party,stage+1);
        Deny(Party,stage,revision:revision-1);
        Console.WriteLine($"party stage={stage} team={team} revision={revision} reopened twice without writes");
    }

    private static void Deny(CampaignControl action, long id=0, int[] heroes=null, long? revision=null, long? instant=null)
    {
        int writes=PlayerPrefs.writes;
        string before=JsonConvert.SerializeObject(Ledger);
        Check(Do(action,id,heroes,revision,instant)!=0 && writes==PlayerPrefs.writes
            && JsonConvert.SerializeObject(Ledger)==before,"deny "+action+" "+id);
    }

    private static long Item(int id) => State.items.TryGetValue(id,out var value)?value:0;

    private static void Observe()
    {
        var row=MainTask.configuration;
        var observed=new TaskProgressReported {
            taskId=row.ID, condition=row.TaskConditionType, param1=row.Param1, param2=row.Param2,
            value=village.ManorProgressFor(row)
        };
        if(MainTask.Apply(observed))
            tasks.Save();
    }

    private static void Early()
    {
        Accept(Party,1);
        Accept(CampaignControl.Save,0,party);
        Accept(Challenge);
        Accept(Confirm);
        Accept(Finish,Ledger.pending);
        Check(MainTask.status==TaskStatus.Active && Ledger.victories.ContainsKey(1),"commit before observation");
        Restart();
        Observe();
        Observe();
        Check(MainTask.status==TaskStatus.Completed && !Ledger.claimed.Contains(1),"recovered early win");
        Console.WriteLine("early win recovered while 62810="+tasks.GetTask(62810).status+" tracked="+tasks.GetTrackedTask().configuration.ID);
    }

    private static string Unrelated()
    {
        return JsonConvert.SerializeObject(new {
            State.mysticRealm, State.manor.points, State.manor.gathered, State.manor.auraLevel,
            State.deployment, State.healthPoints, State.fightReceipts, State.lastFight,
            State.tower, State.arena, State.blacksmith, State.totems
        });
    }

    private static void RejectAndExpire()
    {
        Check(MainTask.Claim(village)==TaskClaimResult.NotCompleted,"early main claim");
        Deny(Claim,1);
        Deny(Party,2);
        Deny(Challenge);
        Accept(Party,1);
        Deny(Challenge);
        Deny(CampaignControl.Save,0,Array.Empty<int>());
        Deny(CampaignControl.Save,0,new[]{party[0],party[0]});
        Deny(CampaignControl.Save,0,new[]{-1});
        Deny(CampaignControl.Save,0,State.deployment.slots.Take(6).Select(hero=>hero.ownedHeroId).ToArray());
        Accept(CampaignControl.Save,0,party);
        long team=Ledger.team;
        Accept(Leave);
        Deny(Challenge);
        Accept(Party,1);
        Check(team!=Ledger.team && Ledger.heroes.SequenceEqual(party),"leave and rejoin");
        InspectParty(1);
        Deny(Confirm);
        long prior=Ledger.revision;
        Accept(Challenge);
        Deny(Challenge,revision:prior);
        Deny(Challenge);
        Deny(CampaignControl.Save,0,party);
        Accept(Close);
        Deny(Confirm);
        Check(Ledger.deadline==0 && Ledger.records.Count==0 && Ledger.pending==0,"decline");
        Accept(Challenge);
        long deadline=Ledger.deadline;
        Restart();
        Check(deadline==Ledger.deadline && Ledger.heroes.SequenceEqual(party),"confirm roundtrip");
        Console.WriteLine("rejected invalid command, missing team, empty/duplicate/ineligible/six heroes, stale, repeated, canceled. Waiting for actual timeout.");
        while (now < deadline)
            System.Threading.Thread.Sleep((int)Math.Max(1,Math.Min(1000,deadline-now)));
        Check(Do(Confirm)==Excel.TEXT_CAMPAIGN_TIMEOUT,"expired");
        Accept(Close);
        Check(Ledger.records.Count==0 && Ledger.pending==0 && Ledger.victories.Count==0,"expiry no battle");
        Console.WriteLine("expired at "+deadline+", actual "+now+", no report");
    }

    private static long Begin(int stage)
    {
        Accept(Challenge);
        long revision=Ledger.revision;
        Accept(Confirm);
        Deny(Confirm,revision:revision);
        Deny(Confirm);
        Deny(Finish,Ledger.pending+1);
        Deny(Claim,stage);
        Deny(Challenge);
        var record=Ledger.records[0];
        Check(Ledger.pending==record.id && record.stageId==stage && !Ledger.victories.ContainsKey(stage),"pending only");
        return record.id;
    }

    private static void Failures()
    {
        Accept(CampaignControl.Save,0,new[]{party[0]});
        long oldest=0;
        int limit=Excel.manorCampaignGlobalConfig[1].BattleRecordLimit;
        var receipts=new HashSet<string>();
        for(int i=0;i<=limit;i++)
        {
            Accept(Challenge);
            Accept(Confirm);
            var report=Ledger.records[0];
            if (i==0)
                oldest=report.id;
            Check(!report.won && report.kills<50 && receipts.Add(report.Read().attemptId),"unique loss");
            Accept(Finish,report.id);
            Check(Ledger.records.Count==Math.Min(i+1,limit) && Ledger.victories.Count==0 && Ledger.claimed.Count==0,"history limit");
            if(i==0)
            {
                Deny(Finish,report.id);
                Deny(Claim,1);
                Observe();
                Check(MainTask.status==TaskStatus.Active && MainTask.progress==0,"failure not progress");
                Console.WriteLine("single hero "+party[0]+" actual kills "+report.kills+", no victory or task");
            }
        }
        Restart();
        var expired=village.ReadCampaign(CampaignPage.Battle,oldest,now);
        Check(expired.battle==null && expired.result==null && expired.reports.Length==limit,"expired replay");
        Deny(Finish,oldest);
        Check(Ledger.records.Select(record=>record.id).SequenceEqual(Ledger.records.Select(record=>record.id).OrderByDescending(id=>id)),"history order");
        Console.WriteLine("actual defeats "+receipts.Count+", retained "+Ledger.records.Count+", oldest expired");
    }

    private static void Interruption()
    {
        Accept(CampaignControl.Save,0,party);
        long id=Begin(1);
        var record=Ledger.records[0];
        string archive=JsonConvert.SerializeObject(record.Read());
        Check(record.won && record.kills==50 && village.ManorProgressFor(MainTask.configuration)==0,"unsettled");
        Restart();
        Check(village.campaignPending==id && archive==JsonConvert.SerializeObject(Ledger.records[0].Read()),"battle interruption");
        Accept(Speed);
        Check(Ledger.records[0].id==id && !Ledger.victories.Any(),"speed only");
        Deny(Finish,id+1);
        Accept(Finish,id);
        Deny(Finish,id);
        Deny(Party,1);
        Check(Ledger.victories[1]==record.Read().attemptId && Ledger.pending==0 && Ledger.claimed.Count==0,"once");
        Restart();
        Check(Ledger.victories.ContainsKey(1) && !Ledger.claimed.Contains(1),"unclaimed on restart");
        Deny(Claim,2);
        var replay=village.ReadCampaign(CampaignPage.Battle,id,now);
        Check(archive==JsonConvert.SerializeObject(replay.battle),"same replay");
        replay.battle.formation.Clear();
        Check(archive==JsonConvert.SerializeObject(Ledger.records[0].Read()),"detached replay");
        Deny(Finish,id);
        Check(!MainTask.Apply(new TaskProgressReported {
            taskId=62811,condition=ETaskConditionType.CampaignCompleteStage,param1=2,value=1
        }),"wrong observed stage");
        Observe();
        Check(MainTask.status==TaskStatus.Completed && !village.HasTaskReceipt(62811),"main pending");
        long gold=Item(70001);
        long water=Item(70062);
        long meat=Item(70064);
        long gem=Item(70008);
        PlayerPrefs.fail=true;
        try
        {
            Do(Claim,1);
            throw new InvalidOperationException("unexpected save success");
        }
        catch(IOException)
        {
            Check(!Ledger.claimed.Any() && water==Item(70062),"write failure rollback");
        }
        finally
        {
            PlayerPrefs.fail=false;
        }
        Accept(Claim,1);
        Deny(Claim,1);
        Restart();
        Deny(Claim,1);
        Check(Item(70062)==water+5 && Item(70064)==meat+1 && Item(70008)==gem+4 && Item(70001)==gold,"stage rewards");
        Check(MainTask.status==TaskStatus.Completed && MainTask.Claim(village)==TaskClaimResult.Claimed,"main hand claim");
        // Simulate process loss between economy durability and saving the new task status.
        Restart();
        Check(MainTask.status==TaskStatus.Claimed && MainTask.Claim(village)==TaskClaimResult.AlreadyClaimed,"reconciled");
        Check(Item(70001)==gold+10 && village.HasTaskReceipt(62811) && !tasks.IsChapterTask(62812),"one task reward");
        Check(village.ReadCampaign(CampaignPage.Main,0,now).currentId==2,"next stage");
        Console.WriteLine("battle interrupted, unclaimed restart, immutable replay, wrong stage, injected prewrite failure, stage +5/+1/+4, interrupted task +10 once");
    }

    private static void Workers()
    {
        int population=State.manor.population;
        int workers=State.manor.workers.Count;
        long serial=State.manor.serial;
        long power=Item(83023);
        long card=Item(83030);
        long token=Item(110100001);
        for (int stage=2;stage<=5;stage++)
        {
            InspectParty(stage);
            long id=Begin(stage);
            Check(Ledger.records[0].won,"winner "+stage);
            Accept(Finish,id);
            Deny(Finish,id);
            Check(village.ReadCampaign(CampaignPage.Main,0,now).currentId==stage+1,"advance "+stage);
        }
        Check(State.manor.population==population+2 && State.manor.workers.Count==workers,"victory population");
        Accept(Claim,5);
        Restart();
        Deny(Claim,5);
        var worker=State.manor.workers.Single(w=>w.id==serial+1);
        Check(State.manor.workers.Count==workers+1 && worker.defId==110100001 && worker.level==1
            && worker.talent>=3 && worker.talent<=6 && worker.power>0,"auto worker");
        Check(Item(83023)==power+2 && Item(83030)==card+2 && Item(110100001)==token,"worker items");
        Check(Ledger.claimed.SetEquals(new[]{1,5}) && Ledger.victories.Count==5,"independent stage receipts");
        Console.WriteLine("stage 5 population +2, worker "+worker.defId+" talent="+worker.talent+" power="+worker.power+", items +2/+2; 2-4 remain unclaimed");
    }

    public static void Main(string[] args)
    {
        folder=args[0];
        foreach(var path in Directory.GetFiles("Assets/Data/Jsons/Excels","*.bytes"))
        {
            var type=typeof(Excel).Assembly.GetType("Config."+Path.GetFileNameWithoutExtension(path));
            if(type==null)
                continue;
            var cfg=(IConfigData)JsonConvert.DeserializeObject(File.ReadAllText(path),type);
            typeof(Excel).GetField(cfg.GetName()).SetValue(null,cfg.GetData());
        }

        Open(7,TaskStatus.Active);
        Early();
        Open(8,TaskStatus.Completed);
        Open(12,TaskStatus.Claimed);
        string unrelated=Unrelated();
        RejectAndExpire();
        Failures();
        Interruption();
        Workers();
        Check(unrelated==Unrelated(),"unrelated progress");
        Console.WriteLine("PASS campaign lifecycle assertions="+checks);
    }
}
