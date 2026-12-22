// Staged only inside the disposable Editor project.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Profiling;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using Newtonsoft.Json;

[InitializeOnLoad]
public static class FrameRun
{
    private struct Frame
    {
        public int number, phase, gc;
        public double ms;
        public long allocated, main, memory;
    }

    private static readonly List<Frame> frames = new List<Frame>(12000);
    private static ProfilerRecorder main, allocated;
    private static int step, lastFrame;
    private static double last, boundary;
    private static HomeVillageEntity village;
    private static HomeRuntime runtime;
    private static string root;
    private static bool finished;
    private static bool trade = Environment.GetEnvironmentVariable("MW_LATE") == "2";
    private static bool late = Environment.GetEnvironmentVariable("MW_LATE") == "1";

    static FrameRun()
    {
        if (SessionState.GetBool("MWFrames", false))
            EditorApplication.update += Tick;
    }

    public static void Begin()
    {
        if (Application.companyName != "MWStorageIsolated" || !Application.dataPath.StartsWith("D:/MWBuild-20261222/"))
            throw new InvalidOperationException("Disposable project required.");

        string dir = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        if (!File.Exists(Path.Combine(dir, "home.homeentity.village.json")))
            throw new InvalidOperationException("No isolated input.");

        if (typeof(HomeEntity).Assembly.GetType("MiniwowStore") == null)
        {
            foreach (string key in new[] { "home.homeentity.village", "task.taskcollectionentity.chapterid" })
                PlayerPrefs.SetString(key, File.ReadAllText(Path.Combine(dir, key + ".json")));

            PlayerPrefs.SetInt("home.homeentity.opening",
                int.Parse(File.ReadAllText(Path.Combine(dir, "home.homeentity.opening.txt"))));
            PlayerPrefs.Save();
        }

        SessionState.SetBool("MWFrames", true);
        EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            if (SessionState.GetBool("MWDone",false))
                EditorApplication.Exit(0);
            return;
        }

        if (finished || Time.frameCount == lastFrame)
            return;

        try
        {
            double now = Time.realtimeSinceStartupAsDouble;
            lastFrame = Time.frameCount;
            if (step == 0)
            {
                root = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
                main = ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread");
                allocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
                Debug.Log("MW_COUNTERS " + main.Valid + " " + allocated.Valid);
                boundary = now + 7;
                last = now;
                step = 1;
                return;
            }

            frames.Add(new Frame { number = lastFrame, phase = step, ms = (now-last)*1000,
                allocated = allocated.LastValue, main = main.LastValue, gc = GC.CollectionCount(0),
                memory = GC.GetTotalMemory(false) });
            last = now;
            if (step == 4)
                runtime.SetPlayerInput(now%2 < 1 ? Vector3.left : Vector3.right);
            if (now < boundary)
                return;

            Debug.Log("MW_FRAME_PHASE " + step);
            boundary = now + 3;
            switch (step++)
            {
                case 1:
                    XPluginUtility.FireEvent(new ReqLoginEnterGame());
                    boundary = now + 10;
                    break;
                case 2:
                    var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                    village = home.village;
                    if (village == null)
                        throw new InvalidOperationException("Home is unavailable.");
                    runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
                    Debug.Log("MW_HOME " + village.settlementLevel);
                    if (Environment.GetEnvironmentVariable("MW_LATE") == "3")
                        step = 31;
                    if (Environment.GetEnvironmentVariable("MW_LATE") == "4")
                        step = 34;
                    if (trade)
                        step = 26;
                    if (late)
                        step = 15;
                    boundary = now + 6;
                    break;
                case 3:
                    boundary = now + 6;
                    break;
                case 4:
                    runtime.SetPlayerInput(Vector3.zero);
                    XPluginUtility.FireEvent(new HomeEntryRequested { route = HomeEntryRoute.Heroes });
                    break;
                case 5:
                    Debug.Log("MW_HERO " + UISystem.GetSingleton().TryGetWidget<UIHero>(out var hero));
                    XPluginUtility.FireEvent(new ReqHeroDeploy());
                    break;
                case 6:
                    Debug.Log("MW_DEPLOY " + UISystem.GetSingleton().TryGetWidget<UIBattleDeployment>(out var deploy));
                    if (deploy)
                    {
                        var filter = typeof(UIBattleDeployment).GetMethod("SelectFilter",
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        foreach (var value in Enum.GetValues(typeof(BattleDeploymentTradeFilter)))
                            Debug.Log("MW_FILTER " + value + " " + filter.Invoke(deploy, new[] { value }));
                    }
                    XPluginUtility.FireEvent(new ReqBattleDeploymentClose());
                    XPluginUtility.FireEvent(new ReqHeroClose());
                    break;
                case 7:
                    XPluginUtility.FireEvent(new InnOpenRequested());
                    break;
                case 8:
                    Debug.Log("MW_INN " + UISystem.GetSingleton().TryGetWidget<UIInn>(out var inn));
                    XPluginUtility.FireEvent(new ReqInnClose());
                    break;
                case 9:
                    XPluginUtility.FireEvent(new ShopOpenRequested());
                    break;
                case 10:
                    Debug.Log("MW_SHOP " + UISystem.GetSingleton().TryGetWidget<UIShop>(out var shop));
                    XPluginUtility.FireEvent(new ReqShopClose());
                    break;
                case 11:
                    var entities = XEntityManager.GetSingleton();
                    var hospital = entities.QueryEntity<HospitalEntity>();
                    var restaurant = entities.QueryEntity<InnEntity>();
                    var tasks = entities.QueryEntity<TaskCollectionEntity>();
                    Debug.Log("MW_HOSPITAL_AUTO " + village.SetHospitalAutomatic(hospital, true, tasks));
                    Debug.Log("MW_INN_AUTO " + village.SetInnAutomatic(restaurant, true, tasks));
                    boundary = now + 12;
                    break;
                case 12:
                    Debug.Log("MW_REPORT " + (village.Snapshot().lastFight != null));
                    break;
                case 13:
                    var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
                    var level = explore.ReadLevel(village.Snapshot(), 1);
                    if (level != null)
                    {
                        Debug.Log("MW_LEVEL " + level.ID + " " + village.Count(level.CostItemID));
                        Debug.Log("MW_UPGRADE " + village.UpgradeExploreLevel(explore, 1, level.ID));
                        Debug.Log("MW_RETRY " + village.UpgradeExploreLevel(explore, 1, level.ID));
                    }
                    break;
                case 15:
                    XPluginUtility.FireEvent(new ReqHospitalVisit());
                    boundary = now + 7;
                    break;
                case 16:
                    Debug.Log("MW_HOSPITAL " + UISystem.GetSingleton().TryGetWidget<UIHospital>(out var clinic));
                    XPluginUtility.FireEvent(new ReqHospitalClose());
                    break;
                case 17:
                    XPluginUtility.FireEvent(new HomeEntryRequested { route = HomeEntryRoute.World });
                    break;
                case 18:
                    Debug.Log("MW_MANOR " + UISystem.GetSingleton().TryGetWidget<UIManor>(out var manor));
                    XPluginUtility.FireEvent(new ReqManorClose());
                    break;
                case 19:
                    XPluginUtility.FireEvent(new HomeEntryRequested { route = HomeEntryRoute.PlayMode });
                    break;
                case 20:
                    Debug.Log("MW_ARENA " + UISystem.GetSingleton().TryGetWidget<UIArena>(out var arena));
                    XPluginUtility.FireEvent(new ReqTowerOpen());
                    break;
                case 21:
                    Debug.Log("MW_TOWER " + UISystem.GetSingleton().TryGetWidget<UITower>(out var tower));
                    var entry = village.ReadTower();
                    if (tower && entry != null && entry.pending == null && entry.team.Length > 0)
                    {
                        Debug.Log("MW_CHALLENGE " + entry.currentId + " " + entry.revision);
                        XPluginUtility.FireEvent(new ReqTower { command = TowerCommand.Challenge,
                            revision = entry.revision, team = entry.team });
                        Debug.Log("MW_PENDING " + (village.ReadTower().pending != null));
                    }
                    boundary = now + 22;
                    break;
                case 22:
                    var end = village.ReadTower();
                    Debug.Log("MW_TOWER_RESULT " + end.currentId + " " + end.revision + " " + (end.pending != null));
                    XPluginUtility.FireEvent(new ReqTower { command = TowerCommand.Close });
                    break;
                case 23:
                    Debug.Log("MW_PAY " + village.Count(83101));
                    var areas = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
                    Debug.Log("MW_UPGRADE " + village.UpgradeExploreLevel(areas, 6, 53));
                    Debug.Log("MW_RETRY " + village.UpgradeExploreLevel(areas, 6, 53));
                    Debug.Log("MW_BALANCE " + village.Count(83101));
                    break;
                case 24:
                    Debug.Log("MW_CLAIM_BEFORE " + village.HasTaskReceipt(63826));
                    XPluginUtility.FireEvent(new TaskClaimRequested { taskId = 63826 });
                    Debug.Log("MW_CLAIM_AFTER " + village.HasTaskReceipt(63826));
                    XPluginUtility.FireEvent(new TaskClaimRequested { taskId = 63826 });
                    Debug.Log("MW_CLAIM_REPEAT " + village.HasTaskReceipt(63826));
                    break;
                case 26:
                    foreach (var owner in village.CaptureDispatches())
                        Debug.Log("MW_DISPATCH_BEFORE " + owner.heroId + " " + owner.phase);
                    Debug.Log("MW_GOLD_BEFORE " + village.ReadHeroGold(133));
                    XPluginUtility.FireEvent(new SystemActive { id = 10008, complete = new BlacksmithOpenRequested {buildingId=60002,heroId=133} });
                    break;
                case 27:
                    Debug.Log("MW_FORGE " + UISystem.GetSingleton().TryGetWidget<UIBlacksmith>(out var forge));
                    if (forge)
                    {
                        XPluginUtility.FireEvent(new ReqBlacksmithSelectHero { heroId = 133 });
                        XPluginUtility.FireEvent(new ReqBlacksmithSelect { shelf=true, identity=2, trade=true });
                    }
                    Debug.Log("MW_RESERVE_BALANCE " + village.ReadHeroGold(133));
                    boundary = now + 20;
                    break;
                case 28:
                    Debug.Log("MW_BUYER_BALANCE " + village.ReadHeroGold(133));
                    XPluginUtility.FireEvent(new ReqBlacksmithClose());
                    boundary = now + 15;
                    break;
                case 29:
                    foreach (var owner in village.CaptureDispatches())
                        Debug.Log("MW_DISPATCH_AFTER " + owner.heroId + " " + owner.phase);
                    var equipped = village.Snapshot().blacksmith.equipped[133];
                    Debug.Log("MW_EQUIPPED " + equipped.id + " " + equipped.recipeId);
                    break;
                case 31:
                case 32:
                    foreach (var route in village.CaptureDispatches())
                        Debug.Log("MW_ROUTE " + route.heroId + " " + route.phase + " " + route.stamina);
                    foreach (var visit in village.CaptureHospitalVisits())
                        if (visit.heroId == 129)
                            Debug.Log("MW_RECOVERY " + visit.phase + " " + visit.paidGold + " " + visit.recoveredHealth);
                    Debug.Log("MW_WALLET " + village.ReadHeroGold(129));
                    if (step == 32)
                        boundary = now + 15;
                    break;
                case 34:
                    var result = village.Snapshot().recruit;
                    string receipt = result.pendingCallReceipt;
                    bool visible = UISystem.GetSingleton().TryGetWidget<UIRecruitCall>(out var call);
                    Debug.Log("MW_PAID " + visible + " " + result.pendingCall + " " + result.callReceipts.Count);
                    if (!visible || result.pendingCall != 137 || string.IsNullOrEmpty(receipt))
                        throw new Exception("Missing paid result");
                    XPluginUtility.FireEvent(new ReqRecruitCallResultClose { transactionId = receipt });
                    if (village.AcknowledgeRecruitCall(receipt))
                        throw new Exception("Repeat accepted");
                    Debug.Log("MW_PAID_REPEAT_REJECTED");
                    break;
                case 35:
                    var acknowledged = village.Snapshot().recruit;
                    Debug.Log("MW_ACK " + acknowledged.pendingCall + " " + acknowledged.callReceipts.Count);
                    if (acknowledged.pendingCall != 0)
                        throw new Exception("Paid result not acknowledged");
                    goto case 33;
                case 33:
                case 30:
                case 25:
                case 14:
                    finished = true;
                    main.Dispose();
                    allocated.Dispose();
                    File.WriteAllText(Path.Combine(root,"frames.json"), JsonConvert.SerializeObject(new
                    {
                        Screen.width, Screen.height, Application.targetFrameRate, quality = QualitySettings.GetQualityLevel(), frames
                    }));
                    SessionState.SetBool("MWDone", true);
                    EditorApplication.ExitPlaymode();
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(4);
        }
    }
}
