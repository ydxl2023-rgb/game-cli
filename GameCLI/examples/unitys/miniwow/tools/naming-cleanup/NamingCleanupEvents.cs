using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using UnityEngine;
using UnityEditor;

/// <summary>Read-only observations of real production event consumers during naming regression.</summary>
public sealed class NamingCleanupEvents : XEventModule
{
    private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

    public override bool OnActive()
    {
        Subscribe<HomeSessionAvailable>(OnAvailable);
        Subscribe<HomeSessionClosing>(OnClosing);
        Subscribe<HomeFacilityOpened>(OnOpened);
        Subscribe<HomeFacilityPresentationChanged>(OnPresentation);
        Subscribe<HomeResidentNavigationFinished>(OnNavigation);
        Subscribe<HospitalNavigationRequested>(OnHospitalNavigation);
        Subscribe<HospitalPatientArrived>(OnPatient);
        Subscribe<HospitalRepairPresentationRequested>(OnRepair);
        Subscribe<BattleGatheringStarted>(OnGathering);
        Subscribe<BattleGatheringReady>(OnReady);
        Subscribe<BattleGatheringSceneAvailable>(OnScene);
        return true;
    }

    public override void OnDetive() { UnsubscribeAll(); }
    private static void Count(object value)
    {
        string name = value.GetType().Name;
        counts.TryGetValue(name, out int count);
        counts[name] = count + 1;
    }
    private void OnAvailable(HomeSessionAvailable value) { Count(value); }
    private void OnClosing(HomeSessionClosing value) { Count(value); }
    private void OnOpened(HomeFacilityOpened value) { Count(value); }
    private void OnPresentation(HomeFacilityPresentationChanged value) { Count(value); }
    private void OnNavigation(HomeResidentNavigationFinished value) { Count(value); }
    private void OnHospitalNavigation(HospitalNavigationRequested value) { Count(value); }
    private void OnPatient(HospitalPatientArrived value) { Count(value); }
    private void OnRepair(HospitalRepairPresentationRequested value) { Count(value); }
    private void OnGathering(BattleGatheringStarted value) { Count(value); }
    private void OnReady(BattleGatheringReady value) { Count(value); }
    private void OnScene(BattleGatheringSceneAvailable value) { Count(value); }

    public static void Attach()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        plugin.Query<HomeSystem>().GetDispatcher().Load(typeof(NamingCleanupEvents));
    }

    public static string Inspect()
    {
        var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        return JsonConvert.SerializeObject(new { counts, hospitalActive = plugin.Query<HospitalSystem>().IsActive(),
            taxActive = plugin.Query<TaxSystem>().IsActive(), homeActive = plugin.Query<HomeSystem>().IsActive(),
            fight = runtime ? runtime.GetInstanceID() : 0,
            gatheringSceneBound = runtime && typeof(FightRuntime).GetField("gatheringScene", flags).GetValue(runtime) != null,
            gatheringViewBound = passage && typeof(BattlePassageView).GetField("gatheringScene", flags).GetValue(passage) != null,
            actualCamera = Camera.main ? Camera.main.transform.position.ToString() : null });
    }

    public static string Bindings()
    {
        const string path = "Assets/Data/Widgets/Hospital/UIHospital.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Selection.activeObject = prefab;
        var metadata = prefab.GetComponent<Metadata>();
        var hospital = prefab.GetComponent<UIHospital>();
        var fields = typeof(VMHospital).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(value => value.GetCustomAttribute<BindingAttribute>() != null).Select(value => value.Name).ToArray();
        return JsonConvert.SerializeObject(new { path, native = prefab.GetInstanceID(),
            guid = AssetDatabase.AssetPathToGUID(path), metadata.className, metadata.classGuid,
            bindingCount = metadata.metadatas.Count, fields, widgetVm = hospital.GetVMType().FullName,
            missing = prefab.GetComponentsInChildren<Transform>(true).Sum(value =>
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(value.gameObject)) });
    }

    public static void Navigate(int id)
    {
        XPluginUtility.FireEvent(new HomeResidentNavigationRequested { buildingId = id });
    }
}
