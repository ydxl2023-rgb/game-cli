using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using Unity.Profiling;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using Object = UnityEngine.Object;

/// <summary>Isolated, wall-clock frame logger. Each action is scheduled from a local TSV.</summary>
public sealed class AuditProbe : MonoBehaviour
{
#if AUDIT_ALLOC
    [System.Runtime.InteropServices.DllImport("AuditAlloc")]
    private static extern long Bytes();
    [System.Runtime.InteropServices.DllImport("AuditAlloc",EntryPoint="Install")]
    private static extern int InstallCounter();
#endif
    private string root;
    private BinaryWriter writer;
    private StreamWriter notes;
    private string[] commands;
    private int step;
    private double next, start, last;
#if UNITY_EDITOR
    private int updates;
    private void OnEnable() { UnityEditor.EditorApplication.update+=OnEditorTick; }
    private void OnDisable() { UnityEditor.EditorApplication.update-=OnEditorTick; }
    private void OnEditorTick() { updates++; }
#endif
    private HomeRuntime runtime;
    private Vector3 direction;
    private int accepted, rejected;
    private ProfilerRecorder[] counters;
    private readonly FrameTiming[] timings = new FrameTiming[1];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (Application.companyName!="MWPhase123a" || !MiniwowStore.isolated)
            throw new Exception("Require isolated run");
        var go = new GameObject("AuditProbe");
        DontDestroyOnLoad(go);
        go.AddComponent<AuditProbe>();
    }

    private void Awake()
    {
        root = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR") + "/";
        start = last = Time.realtimeSinceStartupAsDouble;
        commands = File.ReadAllLines(root+"steps.tsv");
        notes = new StreamWriter(root+"notes.tsv") { AutoFlush=true };
        writer = new BinaryWriter(new BufferedStream(File.Create(root+"frames.bin"),262144));
        Application.runInBackground = true;
        var names = new[]{"Main Thread","Render Thread","GC Allocated In Frame","Draw Calls Count",
            "Batches Count","SetPass Calls Count","Triangles Count","Vertices Count","Gfx Used Memory",
            "Texture Memory","Mesh Memory","Audio Used Memory","Animation Memory","AssetBundle Memory",
            "Canvas.BuildBatch","GC.Collect","Gfx.WaitForPresentOnGfxThread","PlayerLoop","EditorLoop",
            "BehaviourUpdate","WaitForTargetFPS","Canvas.SendWillRenderCanvases","ScriptsRunBehaviourUpdate"};
        counters = new ProfilerRecorder[names.Length];
        for (int i=0;i<names.Length;i++)
        {
            counters[i] = ProfilerRecorder.StartNew(i==2 || (i>=8 && i<=13)?ProfilerCategory.Memory:i>=3 && i<=7?ProfilerCategory.Render:ProfilerCategory.Internal,names[i],1,
                ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame);
            notes.WriteLine("counter\t"+names[i]+"\t"+counters[i].Valid);
        }
        notes.WriteLine("setup\t"+Application.unityVersion+"\t"+SystemInfo.graphicsDeviceName+"\t"+
            SystemInfo.graphicsDeviceType+"\t"+Screen.width+"x"+Screen.height+"\t"+QualitySettings.GetQualityLevel()+
            "\t"+QualitySettings.vSyncCount+"\t"+Debug.isDebugBuild+"\t"+Profiler.enabled);
#if AUDIT_ALLOC
        int result=InstallCounter();
        long before=Bytes();
        var sample=new byte[4096];
        notes.WriteLine("allocTest "+result+" "+(Bytes()-before));
        GC.KeepAlive(sample);
#endif
        next = start;
    }

    private void Update()
    {
        if (runtime && direction!=Vector3.zero)
        {
            if (runtime.SetPlayerInput(direction)) accepted++;
            else rejected++;
        }
    }

    private void LateUpdate()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        writer.Write(Time.frameCount);
        writer.Write(step);
        writer.Write(now-start);
        writer.Write((now-last)*1000);
        last=now;
        writer.Write(Application.isFocused?1:0);
        writer.Write(GC.CollectionCount(0));
#if AUDIT_ALLOC
        writer.Write(Bytes());
#else
        writer.Write(GC.GetAllocatedBytesForCurrentThread());
#endif
        writer.Write(Profiler.GetMonoUsedSizeLong());
        writer.Write(Profiler.GetMonoHeapSizeLong());
        writer.Write(Profiler.GetTotalAllocatedMemoryLong());
        writer.Write(Profiler.GetTotalReservedMemoryLong());
        foreach (var counter in counters) writer.Write(counter.Valid ? counter.LastValue : -1L);
        FrameTimingManager.CaptureFrameTimings();
        bool valid=FrameTimingManager.GetLatestTimings(1,timings)>0;
        writer.Write(valid?timings[0].gpuFrameTime:-1d);
        writer.Write(valid?timings[0].cpuRenderThreadFrameTime:-1d);
        if (now<next || step>=commands.Length) return;
        string[] line=commands[step++].Split('\t');
        next=now+double.Parse(line[0],System.Globalization.CultureInfo.InvariantCulture);
        notes.WriteLine("action\t"+step+"\t"+(now-start)+"\t"+Time.frameCount+"\t"+line[1]+"\t"+
            Application.targetFrameRate+"\t"+QualitySettings.vSyncCount+"\t"+Application.isFocused+"\t"+accepted+"\t"+rejected);
        #if UNITY_EDITOR
        notes.WriteLine("window "+UnityEditor.EditorWindow.focusedWindow+" updates="+updates+" profiler="+Profiler.enabled+" size="+Screen.width+"x"+Screen.height);
#endif
        writer.Flush();
        try { Act(line[1]); }
        catch(Exception e) { notes.WriteLine("FAIL "+e); }
    }

    private static IDictionary Map(object value,Type type,string name)
    {
        return (IDictionary)type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(value);
    }

    private void Census(bool full)
    {
        var all=Resources.FindObjectsOfTypeAll<Object>();
        var counts=new Dictionary<string,int>();
        using(var output=new StreamWriter(root+"objects"+step+".tsv"))
        {
            foreach(var obj in all)
            {
                if (!obj) continue;
                string type=obj.GetType().FullName;
                counts.TryGetValue(type,out int count);
                counts[type]=count+1;
                if (full && !(obj is GameObject) && !(obj is Component))
                    output.WriteLine(type+"\t"+obj.GetInstanceID()+"\t"+Profiler.GetRuntimeMemorySizeLong(obj)+"\t"+
                        obj.name.Replace('\t',' ').Replace('\n',' ').Replace('\r',' '));
            }
            foreach(var item in counts) output.WriteLine("COUNT\t"+item.Key+"\t"+item.Value);
        }
        int subscriptions=0,active=0;
        foreach(XPlugin plugin in Map(XPluginManager.GetSingleton(),typeof(XPluginManager),"plugins").Values)
            foreach(XEventModule module in Map(plugin,typeof(XEventDispatcher),"modules").Values)
            {
                subscriptions+=Map(module,typeof(XEventModule),"registerListeners").Count;
                foreach(XEventModule.XTriggerListener listener in Map(module,typeof(XEventModule),"listeners").Values)
                    active+=listener.events.Count;
            }
            notes.WriteLine("active\t"+step+"\t"+active);
        notes.WriteLine("objects\t"+step+"\t"+all.Length+"\t"+Resources.FindObjectsOfTypeAll<Component>().Length+
            "\t"+subscriptions+"\t"+Profiler.GetAllocatedMemoryForGraphicsDriver());
        var cache=typeof(UIResourceManager).GetField("cacher",BindingFlags.Instance|BindingFlags.NonPublic)
            .GetValue(UIResourceManager.GetSingleton());
        if(cache is UIDefaultCacher)
        {
            var assets=Map(cache,cache.GetType(),"assets");
            using(var log=new StreamWriter(root+"cache"+step+".tsv"))
            {
                foreach(DictionaryEntry pair in assets)
                {
                    var value=pair.Value;
                    var obj=(Object)value.GetType().GetField("obj").GetValue(value);
                    log.WriteLine(pair.Key+"\t"+value.GetType().GetProperty("refcount").GetValue(value)+"\t"+
                        (obj?obj.GetType().Name:"null")+"\t"+(obj?obj.GetInstanceID():0));
                }
            }

            var manager = UIResourceManager.GetSingleton();
            int pending = Map(manager, typeof(UIResourceManager), "loading").Count;
            notes.WriteLine("pending\t" + step + "\t" + pending);
            using (var warm = new StreamWriter(root + "warm" + step + ".tsv"))
            {
                var flag = typeof(UIAsset).GetField("preloaded", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (DictionaryEntry pair in assets)
                {
                    if ((bool)flag.GetValue(pair.Value))
                        warm.WriteLine(pair.Key);
                }
            }

            using (var instances = new StreamWriter(root + "owners" + step + ".tsv"))
            {
                foreach (var item in all)
                {
                    if (item is Component component && component && (item is UIHero || item is UIBattleDeployment
                        || item is UnityEngine.UI.Image) && component.gameObject.scene.IsValid())
                    {
                        var page = component.GetComponentInParent<UIHero>(true);
                        var deploy = component.GetComponentInParent<UIBattleDeployment>(true);
                        if (component is UIHero || component is UIBattleDeployment)
                            instances.WriteLine("page\t" + component.GetType().Name + "\t" + component.GetInstanceID()
                                + "\t" + component.gameObject.activeInHierarchy);

                        if ((page || deploy) && component is UnityEngine.UI.Image image && image.sprite)
                            instances.WriteLine("image\t" + (deploy ? deploy.GetInstanceID() : page.GetInstanceID())
                                + "\t" + image.GetInstanceID() + "\t" + image.gameObject.activeInHierarchy
                                + "\t" + image.sprite.GetInstanceID());
                    }
                }
            }
            int refs=0;
            foreach(var value in assets.Values)
                refs+=(int)value.GetType().GetProperty("refcount").GetValue(value);
            notes.WriteLine("cache\t"+step+"\t"+assets.Count+"\t"+refs);
        }
    }


    /// <summary>Checks one frozen selection against the previous full scan, without executing Apply.</summary>
    /// <param name="collection">Live collection resolved for this command only.</param>
    /// <param name="all">One reference snapshot in the original order.</param>
    /// <param name="observation">Identity and condition to test.</param>
    /// <param name="log">Machine-readable per-query evidence.</param>
    private static void CheckTaskSelection(TaskCollectionEntity collection, IReadOnlyList<TaskEntity> all,
        TaskProgressReported observation, StreamWriter log)
    {
        var expected = new List<TaskEntity>();
        foreach (var task in all)
        {
            if (task.status == TaskStatus.Active && task.configuration.TaskConditionType == observation.condition
                && (observation.taskId == 0 || observation.taskId == task.configuration.ID))
                expected.Add(task);
        }

        int matched = 0;
        int scanned = 0;
        foreach (var task in collection.GetTasks())
        {
            scanned++;
            if (task.status != TaskStatus.Active || task.configuration.TaskConditionType != observation.condition
                || (observation.taskId != 0 && observation.taskId != task.configuration.ID))
                continue;

            if (matched >= expected.Count || !ReferenceEquals(task, expected[matched]))
                throw new InvalidOperationException("Unexpected task candidate or order.");

            matched++;
        }

        if (matched != expected.Count)
            throw new InvalidOperationException("Missing task candidate.");

        log.WriteLine(observation.taskId + "\t" + (int)observation.condition + "\t" + scanned
            + "\t" + matched + "\t" + string.Join(",", expected.ConvertAll(task => task.configuration.ID)));
    }

#if AUDIT_ALLOC
    /// <summary>Measures the selection and leading Apply predicates with a warmed Mono counter.</summary>
    /// <param name="collection">Live owner of issued tasks.</param>
    /// <param name="observation">Read-only routing input.</param>
    /// <param name="iterations">Number of independent selections.</param>
    /// <param name="log">Output for one aggregate sample.</param>
    private static void MeasureTaskSelection(TaskCollectionEntity collection, TaskProgressReported observation,
        int iterations, StreamWriter log)
    {
        int scanned = 0;
        int matched = 0;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        long startBytes = Bytes();
        for (int i = 0; i < iterations; i++)
        {
            foreach (var task in collection.GetTasks())
            {
                scanned++;
                if (task.status == TaskStatus.Active && task.configuration.TaskConditionType == observation.condition
                    && (observation.taskId == 0 || observation.taskId == task.configuration.ID))
                    matched++;
            }
        }

        long allocated = Bytes() - startBytes;
        long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        log.WriteLine(observation.taskId + "\t" + (int)observation.condition + "\t" + iterations
            + "\t" + scanned + "\t" + matched + "\t" + allocated + "\t" + elapsed
            + "\t" + System.Diagnostics.Stopwatch.Frequency);
    }
#endif

    /// <summary>Checks real issued identities and all broadcast conditions without changing a receipt.</summary>
    private void ProbeTasks()
    {
        var collection = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var all = collection.GetTasks();
        var observation = new TaskProgressReported();
        TaskEntity activeTask = null;
        using (var log = new StreamWriter(root + "taskprobe" + step + ".tsv"))
        {
            log.WriteLine("target\tcondition\tscanned\tmatched\torderedIds");
            foreach (Config.ETaskConditionType condition in Enum.GetValues(typeof(Config.ETaskConditionType)))
            {
                observation.condition = condition;
                CheckTaskSelection(collection, all, observation, log);
            }

            foreach (var task in all)
            {
                observation.condition = task.configuration.TaskConditionType;
                observation.taskId = task.configuration.ID;
                CheckTaskSelection(collection, all, observation, log);
                observation.condition = (Config.ETaskConditionType)(-1);
                CheckTaskSelection(collection, all, observation, log);
                if (task.status == TaskStatus.Active)
                    activeTask = task;
            }

            observation.taskId = -1;
            observation.condition = Config.ETaskConditionType.Login;
            CheckTaskSelection(collection, all, observation, log);
        }

        notes.WriteLine("taskprobe\t" + step + "\t" + collection.chapterId + "\t" + all.Count + "\tscan");
#if AUDIT_ALLOC
        using (var log = new StreamWriter(root + "taskbench" + step + ".tsv"))
        {
            log.WriteLine("target\tcondition\titerations\tscanned\tmatched\tbytes\tticks\tfrequency");
            if (activeTask != null)
                observation.condition = activeTask.configuration.TaskConditionType;

            int[] targets = activeTask == null ? new[] { -1, 0 } : new[] { -1, 0, activeTask.configuration.ID };
            foreach (int target in targets)
            {
                observation.taskId = target;
                MeasureTaskSelection(collection, observation, 10, log);
                MeasureTaskSelection(collection, observation, 10000, log);
            }
        }
#endif
    }

    private void Act(string cmd)
    {
        switch(cmd)
        {
                        case "signoff":
                if(UISystem.GetSingleton().TryGetWidget<UISevenDaySign>(out _))
                    XPluginUtility.FireEvent(new ReqSevenDaySignClose());
                return;
            case "collect":GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();return;
            case "snap":
                Unity.Profiling.Memory.MemoryProfiler.TakeSnapshot(root+step+".snap",(path,ok)=>notes.WriteLine("snapshot "+path+" "+ok),
                    Unity.Profiling.Memory.CaptureFlags.ManagedObjects|Unity.Profiling.Memory.CaptureFlags.NativeObjects);
                return;
            case "attach":Profiler.enabled=true;return;
            case "detach":Profiler.enabled=false;return;
#if UNITY_EDITOR
            case "game":UnityEditor.EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();return;
            case "scene":UnityEditor.EditorWindow.GetWindow<UnityEditor.SceneView>().Focus();return;
#endif
            case "map":XPluginUtility.FireEvent(new BattleEntryOpenRequested());return;
            case "mapclose":XPluginUtility.FireEvent(new ReqBattleEntryClose());return;
            case "level":XPluginUtility.FireEvent(new ReqExploreLevelOpen {areaId=1});return;
            case "levelclose":XPluginUtility.FireEvent(new ReqExploreLevelClose());return;
            case "taskprobe":ProbeTasks();return;
            case "wait":return;
            case "full":Census(true);return;
            case "count":Census(false);return;
            case "login":XPluginUtility.FireEvent(new ReqLoginEnterGame());return;
            case "home":
                runtime=RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
                var h=XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                notes.WriteLine("home\t"+h.village.settlementLevel+"\t"+runtime.IsReady());
                foreach(var e in h.Snapshot().entries) notes.WriteLine("entry\t"+e.id+"\t"+e.route);
                return;
            case "popup":
                if(UISystem.GetSingleton().TryGetWidget<UIFirstRecharge>(out var popup))
                {
                    var data=new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*.04f,Screen.height*.04f)};
                    var hits=new List<RaycastResult>();
                    EventSystem.current.RaycastAll(data,hits);
                    if(hits.Count>0)
                    {
                        var go=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                        notes.WriteLine("popup "+go);
                        if(go && go.name.Contains("Close")) ExecuteEvents.Execute(go,data,ExecuteEvents.pointerClickHandler);
                    }
                }
                return;
            case "left":direction=Vector3.left;return;
            case "right":direction=Vector3.right;return;
            case "stop":direction=Vector3.zero;runtime.SetPlayerInput(direction);return;
            case "exit":
                writer.Close();
                notes.Close();
                enabled=false;
#if UNITY_EDITOR
                UnityEditor.SessionState.SetBool("auditExit",true);
                UnityEditor.EditorApplication.ExitPlaymode();
#else
                Application.Quit();
#endif
                return;
        }
        ActionExtra(cmd);
    }

    private void ActionExtra(string cmd)
    {
        var ui=UISystem.GetSingleton();
        var h=XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if(cmd.StartsWith("route "))
        {
            foreach(var entry in h.Snapshot().entries)
                if(entry.route.ToString()==cmd.Substring(6) && entry.visible)
                {
                    XPluginUtility.FireEvent(new ReqHomeEntry {entryId=entry.id});
                    return;
                }
            throw new Exception("Unavailable "+cmd);
        }
        if(cmd.StartsWith("check "))
        {
            bool found=false;
            switch(cmd.Substring(6))
            {
                case "BattleEntry":found=ui.TryGetWidget<UIBattleEntry>(out _);break;
                case "Home":found=ui.TryGetWidget<UIHome>(out _);break;
                case "Hero":found=ui.TryGetWidget<UIHero>(out _);break;
                case "BattleDeployment":found=ui.TryGetWidget<UIBattleDeployment>(out _);break;
                case "Inn":found=ui.TryGetWidget<UIInn>(out _);break;
                case "Shop":found=ui.TryGetWidget<UIShop>(out _);break;
                case "RecruitCall":found=ui.TryGetWidget<UIRecruitCall>(out _);break;
                case "Recruit":found=ui.TryGetWidget<UIRecruit>(out _);break;
                case "Hospital":found=ui.TryGetWidget<UIHospital>(out _);break;
                case "Blacksmith":found=ui.TryGetWidget<UIBlacksmith>(out _);break;
                case "ChapterTask":found=ui.TryGetWidget<UIChapterTask>(out _);break;
                case "DailyTask":found=ui.TryGetWidget<UIDailyTask>(out _);break;
                case "GrowthTrial":found=ui.TryGetWidget<UIGrowthTrial>(out _);break;
                case "SevenDaySign":found=ui.TryGetWidget<UISevenDaySign>(out _);break;
                case "ExploreBigMap":found=ui.TryGetWidget<UIExploreBigMap>(out _);break;
                case "ExploreLevel":found=ui.TryGetWidget<UIExploreLevel>(out _);break;
                case "ManorDungeonStart":found=ui.TryGetWidget<UIManorDungeonStart>(out _);break;
                case "Manor":found=ui.TryGetWidget<UIManor>(out _);break;
                case "Arena":found=ui.TryGetWidget<UIArena>(out _);break;
                case "Tower":found=ui.TryGetWidget<UITower>(out _);break;
                case "FirstRecharge":found=ui.TryGetWidget<UIFirstRecharge>(out _);break;
                case "Login":found=ui.TryGetWidget<UILogin>(out _);break;
            }
            notes.WriteLine("check\t"+step+"\t"+cmd+"\t"+found);
            return;
        }
        switch(cmd)
        {
            case "ReturnToLogin":runtime=null;XPluginUtility.FireEvent(new ReturnToLogin());break;
            case "ReqHeroDeploy":XPluginUtility.FireEvent(new ReqHeroDeploy());break;
            case "ReqHeroClose":XPluginUtility.FireEvent(new ReqHeroClose());break;
            case "ReqBattleDeploymentClose":XPluginUtility.FireEvent(new ReqBattleDeploymentClose());break;
            case "InnOpenRequested":XPluginUtility.FireEvent(new InnOpenRequested());break;
            case "ReqInnClose":XPluginUtility.FireEvent(new ReqInnClose());break;
            case "ShopOpenRequested":XPluginUtility.FireEvent(new ShopOpenRequested());break;
            case "ReqShopClose":XPluginUtility.FireEvent(new ReqShopClose());break;
            case "RecruitOpenRequested":XPluginUtility.FireEvent(new RecruitOpenRequested {buildingId=60004});break;
            case "callclose":XPluginUtility.FireEvent(new ReqRecruitCallClose());break;
            case "ReqRecruitClose":XPluginUtility.FireEvent(new ReqRecruitClose());break;
            case "ReqHospitalVisit":XPluginUtility.FireEvent(new ReqHospitalVisit());break;
            case "ReqHospitalClose":XPluginUtility.FireEvent(new ReqHospitalClose());break;
            case "ReqBlacksmithClose":XPluginUtility.FireEvent(new ReqBlacksmithClose());break;
            case "ReqChapterTaskOpen":XPluginUtility.FireEvent(new ReqChapterTaskOpen());break;
            case "ReqChapterTaskClose":XPluginUtility.FireEvent(new ReqChapterTaskClose());break;
            case "ReqDailyClose":XPluginUtility.FireEvent(new ReqDailyClose());break;
            case "ReqGrowthTrialClose":XPluginUtility.FireEvent(new ReqGrowthTrialClose());break;
            case "ReqSevenDaySignClose":XPluginUtility.FireEvent(new ReqSevenDaySignClose());break;
            case "ReqExploreAreaOpen":XPluginUtility.FireEvent(new ReqExploreAreaOpen());break;
            case "ReqExploreAreaClose":XPluginUtility.FireEvent(new ReqExploreAreaClose());break;
            case "ReqManorClose":XPluginUtility.FireEvent(new ReqManorClose());break;
            case "ReqTowerOpen":XPluginUtility.FireEvent(new ReqTowerOpen());break;
            case "SystemActive":XPluginUtility.FireEvent(new SystemActive() { id=10008,complete=new BlacksmithOpenRequested {buildingId=60002,heroId=133} });break;
            case "ReqArena":XPluginUtility.FireEvent(new ReqArena() {command=ArenaCommand.Close});break;
            case "ReqTower":XPluginUtility.FireEvent(new ReqTower() {command=TowerCommand.Close});break;
            case "production":
                notes.WriteLine("production "+h.village.idleStage+" "+h.village.idleDuration+" "+h.village.idleGold+" "+h.village.idleFull);
                break;
            case "tax":
                var open=new TaxOpenRequested();
                XPluginUtility.FireEvent(open);
                notes.WriteLine("tax "+open.accepted);
                break;
            case "collectTax":
                if(ui.TryGetWidget<UIHomeTax>(out var tax))
                    notes.WriteLine("tax receive "+typeof(UIHomeTax).GetMethod("OnReceive",BindingFlags.Instance|BindingFlags.NonPublic)
                        .Invoke(tax,new object[]{null}));
                break;
            case "taxclose":
                XPluginUtility.FireEvent(new ReqIncomeRewardClose());
                XPluginUtility.FireEvent(new ReqHomeTaxClose());
                break;
            case "search":
                if(ui.TryGetWidget<UIBattleEntry>(out var search))search.Search();
                break;
            case "random":
                if(ui.TryGetWidget<UIBattleEntry>(out var map))
                {
                    var explore=XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
                    foreach(var item in h.village.CaptureRandomEvents())
                    {
                        if(item.areaId!=map.DisplayedArea() || item.IsExpired(DateTime.UtcNow.Ticks)
                            || explore.ReadRandomEventConsumer(item)!=ExploreRandomEventConsumerStatus.Available)continue;
                        notes.WriteLine("random selected "+item.defId+" "+item.status);
                        XPluginUtility.FireEvent(new ReqBattleRandomEvent {eventId=item.eventId});
                        return;
                    }
                    notes.WriteLine("no eligible random event");
                }
                break;
            case "trial":
                notes.WriteLine("trial receipt before "+h.village.HasTaskReceipt(61422));
                XPluginUtility.FireEvent(new TaskClaimRequested {taskId=61422});
                notes.WriteLine("trial receipt after "+h.village.HasTaskReceipt(61422));
                break;
            case "skip":
                if(ui.TryGetWidget<UITower>(out var page))
                    foreach(var button in page.GetComponentsInChildren<UnityEngine.UI.Button>())
                        if(button.name=="Skip" && button.IsInteractable())
                        {
                            button.onClick.Invoke();
                            notes.WriteLine("skip accepted");
                            break;
                        }
                break;
            case "replay":
                if(ui.TryGetWidget<UIArena>(out var arena))
                {
                    var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                    var state=(ArenaSave)typeof(UIArena).GetField("state",flags).GetValue(arena);
                    foreach(var record in state.records)
                    {
                        bool ok=(bool)typeof(UIArena).GetMethod("Play",flags).Invoke(arena,new object[]{record,true});
                        notes.WriteLine("replay "+ok);
                        break;
                    }
                }
                break;
            case "dungeon":
                XPluginUtility.FireEvent(new ReqManorExplore {page=MysticPage.Manor,control=MysticControl.Hunt});
                break;
            case "dungeonclose":
                if(ui.TryGetWidget<UIManorDungeonStart>(out var view))
                    typeof(UIManorDungeonStart).GetMethod("Submit",BindingFlags.Instance|BindingFlags.NonPublic)
                        .Invoke(view,new object[]{MysticControl.CloseBtn});
                break;
            case "status":
                foreach(var hero in h.village.CaptureDispatches())
                    notes.WriteLine("dispatch "+hero.heroId+" "+hero.phase+" "+hero.stamina);
                foreach(var visitor in h.village.CaptureHospitalVisits())
                    notes.WriteLine("hospital "+visitor.heroId+" "+visitor.phase+" "+visitor.paidGold+" "+visitor.recoveredHealth);
                break;
            case "enhance":
            case "equipment":
                var shop=h.village.CaptureEquipment();
                foreach(var pair in shop.equipped)
                {
                    var item=pair.Value;
                    if(item==null)continue;
                    notes.WriteLine("equipped "+pair.Key+" "+item.id+" "+item.recipeId+" "+item.level);
                    if(cmd!="enhance" || !ui.TryGetWidget<UIHero>(out _))continue;
                    XPluginUtility.FireEvent(new ReqEquipmentOperation {
                        action=BlacksmithAction.Enhance,ids=new[]{item.id},level=item.level});
                    var latest=h.village.CaptureEquipment().equipped[pair.Key];
                    notes.WriteLine("enhance "+pair.Key+" "+item.id+" "+item.level+" "+latest.level);
                    if(latest.level>item.level)break;
                }
                break;
            case "trade":
                XPluginUtility.FireEvent(new ReqBlacksmithSelectHero { heroId = 133 });
                XPluginUtility.FireEvent(new ReqBlacksmithSelect { shelf=true, identity=2, trade=true });
                break;
            case "wallet":notes.WriteLine("wallet "+h.village.ReadHeroGold(133));break;
            case "challenge":
                var t=h.village.ReadTower();
                notes.WriteLine("tower "+t.currentId+" "+t.revision+" "+(t.pending!=null));
                if(ui.TryGetWidget<UITower>(out _) && t.pending==null && t.team.Length>0)
                    XPluginUtility.FireEvent(new ReqTower {command=TowerCommand.Challenge,revision=t.revision,team=t.team});
                break;
            case "tower":
                var end=h.village.ReadTower();
                notes.WriteLine("tower "+end.currentId+" "+end.revision+" "+(end.pending!=null));
                break;
            case "upgrade":
                notes.WriteLine("upgrade "+h.village.UpgradeExploreLevel(XEntityManager.GetSingleton().QueryEntity<ExploreEntity>(),6,53));
                break;
            case "claim":
                notes.WriteLine("before "+h.village.HasTaskReceipt(63826));
                XPluginUtility.FireEvent(new TaskClaimRequested {taskId=63826});
                notes.WriteLine("after "+h.village.HasTaskReceipt(63826));
                break;
            case "filters":
                if(ui.TryGetWidget<UIBattleDeployment>(out var deploy))
                    foreach(var value in Enum.GetValues(typeof(BattleDeploymentTradeFilter)))
                        notes.WriteLine("filter "+value+" "+typeof(UIBattleDeployment).GetMethod("SelectFilter",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(deploy,new[]{value}));
                break;
            default:throw new Exception(cmd);
        }
    }
}
