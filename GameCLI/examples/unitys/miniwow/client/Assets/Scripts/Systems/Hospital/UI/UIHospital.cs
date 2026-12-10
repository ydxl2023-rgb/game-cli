using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Commits construction after its cost-flight presentation.</summary>
public sealed class ReqHospitalRepair : UIRequestEvent { }

/// <summary>Requests navigation to the hospital interaction point.</summary>
public sealed class ReqHospitalVisit : UIRequestEvent { }

/// <summary>Requests one production batch from the displayed material.</summary>
public sealed class ReqHospitalCraft : UIRequestEvent
{
    /// <summary>Actual output identity; zero retains the historical first recipe.</summary>
    public int productId
    { get; set; }
}

/// <summary>Requests current entity inputs for a medicine detail selection.</summary>
public sealed class ReqHospitalRefresh : UIRequestEvent { }

/// <summary>Requests the persistent automatic production choice.</summary>
public sealed class ReqHospitalAuto : UIRequestEvent
{
    /// <summary>Desired automatic production switch.</summary>
    public bool enabled
    { get; set; }
}

/// <summary>Requests a return from the hospital to the village.</summary>
public sealed class ReqHospitalClose : UIRequestEvent { }

/// <summary>Requests the tracked task reward without performing its business action.</summary>
public sealed class ReqHospitalClaim : UIRequestEvent { }

/// <summary>Requests an upgrade using the level displayed when the control was clicked.</summary>
public sealed class ReqHospitalUpgrade : UIRequestEvent
{
    /// <summary>Displayed building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Displayed level to recheck at the transaction boundary.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Requests the contextual guide shown by the current hospital page.</summary>
public sealed class ReqHospitalUpgradeGo : UIRequestEvent
{
    /// <summary>Guide configured by the displayed building level.</summary>
    public int guideId
    { get; set; }
}

/// <summary>Closes only the original material information bubble.</summary>
public sealed class ReqHospitalMaterialBubbleClose : UIRequestEvent { }

/// <summary>Requests the original source guide after actual availability is rechecked.</summary>
public sealed class ReqHospitalMaterialSource : UIRequestEvent
{
    /// <summary>Actual material whose configured source must be revalidated.</summary>
    public int materialId
    { get; set; }
}

/// <summary>Projects original hospital lists, production and actual per-hero paid services.</summary>
[Config("Assets/Data/Widgets/Hospital/UIHospital.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIHospital : UIWidget<VMHospital>
{
    /// <summary>Original transient refusal bar, owned and cancelled with this actual page.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Original shared product and progress presentation.</summary>
    [SerializeField]
    private ConsumablePagePresentation presentation;

    /// <summary>Authored material button disabled during its production presentation.</summary>
    [SerializeField]
    private Button materialButton;

    /// <summary>Authored flying material presentation.</summary>
    [SerializeField]
    private RectTransform flyingMaterial;

    /// <summary>Authored priest production point, separate from the patient's position.</summary>
    [SerializeField]
    private RectTransform productionTarget;

    /// <summary>Current presentation operation, released when this page closes.</summary>
    private Coroutine production;

    /// <summary>Independent page-owned material flights keyed by their actual display instances.</summary>
    private readonly Dictionary<UIHospitalMaterialFlight, Coroutine> materialFlights
        = new Dictionary<UIHospitalMaterialFlight, Coroutine>();

    /// <summary>Display-only medicine selection.</summary>
    private int selectedProductId;

    /// <summary>Foreground material cooldowns belonging only to this visible page.</summary>
    private readonly Dictionary<int, float> manualCooldowns = new Dictionary<int, float>();

    /// <summary>Latest committed switch projection used to construct a UI intention.</summary>
    private bool automatic;

    /// <summary>Releases page-owned animation before unbinding.</summary>
    public override void Deactive()
    {
        ClearProduction();
        base.Deactive();
    }

    /// <summary>Releases page-owned intentions only when the currently bound model is detached.</summary>
    /// <param name="value">Model being detached by the widget lifecycle.</param>
    public override void Unref(VM value)
    {
        if (vm && ReferenceEquals(vm, value))
        {
            ClearProduction();
            for (int index = vm.Products.Count - 1; index >= 0; index--)
                vm.Products.RemoveAt(index);
            for (int index = vm.Materials.Count - 1; index >= 0; index--)
                vm.Materials.RemoveAt(index);
            for (int index = vm.Patients.Count - 1; index >= 0; index--)
                vm.Patients.RemoveAt(index);

            presentation.BindActions(null, null);
            base.Unref(value);
        }
    }

    /// <summary>Projects committed inventory, service attributes and the current task.</summary>
    /// <param name="hospital">Authoritative hospital rules.</param>
    /// <param name="home">Existing village aggregate and Home profile.</param>
    /// <param name="tasks">Current tracked task and upgrade prerequisites.</param>
    public void Invalidate(HospitalEntity hospital, HomeEntity home, TaskCollectionEntity tasks)
    {
        if (!vm)
            return;

        var village = home.village;
        var state = village.Snapshot();
        var services = hospital.CaptureServices(village);
        int levelNumber = village.buildings.Level(hospital.buildingId);
        var level = Config.Excel.homeBuildingLevelConfig[hospital.buildingId * 1000 + Math.Max(1, levelNumber)];
        if (!services.Any(service => service.productId == selectedProductId))
            selectedProductId = services.Last().productId;

        var selected = services.Single(service => service.productId == selectedProductId);
        vm.Title = string.Format(CommonText.Get(Config.Excel.TEXT_HOSPITAL_LEVEL_LABEL), levelNumber);
        vm.Gem = home.Snapshot().profile.gem.ToString();
        vm.PriceBonus = "+" + level.PricePercent + "%";
        vm.TimeBonus = "-" + level.CutSeconds + "s";
        vm.CapacityBonus = level.Capacity.ToString();
        vm.Gold = village.Count(village.configuration.GoldID).ToString();
        presentation.Invalidate(level.ID, services.Sum(service => village.Count(service.productId)), selected.price);
        presentation.InvalidateUpgrade(village, tasks, level);
        automatic = state.hospital.automatic;
        vm.AutoSelected = automatic;
        vm.Automatic = CommonText.Get(automatic
            ? Config.Excel.TEXT_HOSPITAL_AUTO_ON : Config.Excel.TEXT_HOSPITAL_AUTO_OFF);
        var task = tasks.GetTrackedTask();
        bool relevant = task != null && task.configuration.TaskBuildingType == Config.ETaskBuildingType.Hospital;
        vm.TaskVisible = relevant;
        vm.TaskText = relevant
            ? string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
                Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
                task.progress, task.configuration.FinishValue) : string.Empty;
        vm.ClaimVisible = relevant && task.status == TaskStatus.Completed;
        RefreshRecipes(services, village);
        RefreshPatients(state);
        RefreshDetail(selected, village);
        ShowTreatment(village);
    }

    /// <summary>Updates the actual patient without resetting input or production.</summary>
    /// <param name="village">Current recovery data.</param>
    public void ShowTreatment(HomeVillageEntity village)
    {
        if (!vm)
            return;

        long now = DateTime.UtcNow.Ticks;
        foreach (VMHospitalPatient patient in vm.Patients)
        {
            if (!village.TryGetHospitalVisitTiming(patient.heroId, out _, out long startTicks, out long endTicks))
                continue;

            double seconds = Math.Max(0, (endTicks - now) / (double)TimeSpan.TicksPerSecond);
            patient.Countdown = Mathf.CeilToInt((float)seconds) + "s";
            patient.Progress = endTicks <= startTicks ? 1
                : Mathf.Clamp01((float)((now - startTicks) / (double)(endTicks - startTicks)));
        }
        foreach (VMHospitalItem material in vm.Materials)
        {
            if (!manualCooldowns.TryGetValue(material.productId, out float endTime)
                || endTime > Time.unscaledTime)
                continue;

            manualCooldowns.Remove(material.productId);
            material.SelectInteractable = true;
        }
        vm.Treatment = string.Empty;
    }

    /// <summary>Projects a committed upgrade or plays the original transient rejection.</summary>
    /// <param name="succeeded">Whether the unique village owner committed the upgrade.</param>
    public void ShowUpgrade(bool succeeded)
    {
        if (!vm)
            return;

        if (succeeded)
        {
            vm.Feedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_SUCCESS);
            presentation.PlayUpgrade();
        }
        else
        {
            vm.Feedback = string.Empty;
            vm.TransientFeedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
            feedbackMotion.Play();
        }
    }

    /// <summary>Displays a real transaction rejection.</summary>
    public void ShowMissingMaterial()
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_HOSPITAL_NO_MATERIAL);
    }

    /// <summary>Starts one independent material flight after a committed batch and restarts the shared progress.</summary>
    /// <param name="productId">Actual committed output, or zero for the historical first recipe.</param>
    /// <param name="manual">Whether to apply the clicked-material foreground cooldown.</param>
    public void PlayProduction(int productId = 0, bool manual = false)
    {
        if (!vm)
            return;

        int actualProductId = productId == 0 ? vm.Materials[0].productId : productId;
        var material = vm.Materials.Find(item => item.productId == actualProductId);
        var setting = Config.Excel.homeHospitalSettingConfig[60018];
        if (manual)
        {
            manualCooldowns[actualProductId] = Time.unscaledTime + setting.CraftSeconds;
            material.SelectInteractable = false;
        }

        if (production != null)
            StopCoroutine(production);

        production = StartCoroutine(AnimateProduction(setting));
        var clone = Instantiate(flyingMaterial, flyingMaterial.parent, false);
        clone.name = "HospitalMaterialFlight";
        clone.sizeDelta = material.sourceSize;
        clone.position = material.sourcePosition;
        var flight = clone.GetComponent<UIHospitalMaterialFlight>();

        var model = new VMHospitalMaterialFlight
        {
            Icon = material.Icon
        };

        flight.Ref(model);
        clone.gameObject.SetActive(true);
        materialFlights.Add(flight, StartCoroutine(AnimateMaterialFlight(flight,
            material.sourcePosition, productionTarget.position, setting.FlightSeconds)));
    }

    /// <summary>Reads the original bubble offset on the actual current material card.</summary>
    /// <param name="productId">Actual rejected recipe; zero selects the first material.</param>
    /// <returns>Actual screen-space position of the original material information anchor.</returns>
    public Vector2 ReadMaterialAnchor(int productId)
    {
        var material = productId == 0 ? vm.Materials[0]
            : vm.Materials.Find(item => item.productId == productId);
        var canvas = GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        return RectTransformUtility.WorldToScreenPoint(camera, material.sourceBubblePosition);
    }

    /// <summary>Binds named input intentions and localized labels.</summary>
    /// <returns>Whether all intentions are bound.</returns>
    protected override bool Bind()
    {
        vm.CraftClick = OnLegacyCraft;
        vm.CloseClick = Send<ReqHospitalClose>;
        vm.ClaimClick = Send<ReqHospitalClaim>;
        vm.AutoClick = OnAutomatic;
        vm.Products = new VList<VMHospitalItem>();
        vm.Materials = new VList<VMHospitalItem>();
        vm.Patients = new VList<VMHospitalPatient>();
        presentation.BindActions(OnUpgradeGo, OnUpgrade);
        flyingMaterial.gameObject.SetActive(false);

        return true;
    }

    /// <summary>Stops only this page's progress and releases every independently bound material flight.</summary>
    private void ClearProduction()
    {
        if (production != null)
            StopCoroutine(production);

        production = null;
        foreach (var flight in materialFlights.ToArray())
        {
            StopCoroutine(flight.Value);
            ReleaseMaterialFlight(flight.Key);
        }
        manualCooldowns.Clear();
        flyingMaterial.gameObject.SetActive(false);
        presentation.ShowProgress(0);
    }

    /// <summary>Sends the contextual guide identity supplied by the displayed upgrade control.</summary>
    /// <param name="guideId">Guide configured by the displayed building level.</param>
    private void OnUpgradeGo(int guideId)
    {
        Send(new ReqHospitalUpgradeGo { guideId = guideId });
    }

    /// <summary>Sends the displayed transaction expectation through this page's request entry.</summary>
    /// <param name="buildingId">Displayed building identity.</param>
    /// <param name="expectedLevel">Displayed level to recheck before committing.</param>
    private void OnUpgrade(int buildingId, int expectedLevel)
    {
        Send(new ReqHospitalUpgrade {
            buildingId = buildingId,
            expectedLevel = expectedLevel
        });
    }

    /// <summary>Refreshes original-order cards while retaining bound models between stock changes.</summary>
    /// <param name="services">Actual available medicine recipes.</param>
    /// <param name="village">Committed inventory.</param>
    private void RefreshRecipes(BuildingService[] services, HomeVillageEntity village)
    {
        bool changed = vm.Products.Count != services.Length;
        for (int index = 0; !changed && index < services.Length; index++)
            changed = vm.Products[index].productId != services[index].productId;
        if (changed)
        {
            for (int index = vm.Products.Count - 1; index >= 0; index--)
            {
                vm.Products.RemoveAt(index);
                vm.Materials.RemoveAt(index);
            }
            foreach (var service in services)
            {
                var product = new VMHospitalItem
                {
                    productId = service.productId,
                    selected = OnProduct
                };

                var material = new VMHospitalItem
                {
                    productId = service.productId,
                    selected = OnMaterial
                };

                vm.Products.Add(product);
                vm.Materials.Add(material);
            }
        }
        foreach (var service in services)
        {
            var product = vm.Products.Find(item => item.productId == service.productId);
            product.Icon = Config.Excel.homeBuildingItemConfig[service.productId].IconPath;
            product.Stock = village.Count(service.productId).ToString();
            product.Price = service.price.ToString();
            product.Selection = selectedProductId == service.productId;
            product.SelectInteractable = true;
            var material = vm.Materials.Find(item => item.productId == service.productId);
            material.Icon = Config.Excel.homeBuildingItemConfig[service.materialId].IconPath;
            material.Stock = village.Count(service.materialId).ToString();
            material.Price = string.Empty;
            material.Selection = false;
            material.Shortage = service == services.Last() && village.Count(service.materialId) == 0;
            material.isGuideTarget = service == services[0];
            material.SelectInteractable = !manualCooldowns.ContainsKey(service.productId);
        }
    }

    /// <summary>Projects actual paid patients and named waiting reasons without changing services.</summary>
    /// <param name="state">One committed village snapshot.</param>
    private void RefreshPatients(HomeVillageSave state)
    {
        for (int index = vm.Patients.Count - 1; index >= 0; index--)
            if (!state.hospital.visits.TryGetValue(vm.Patients[index].heroId, out var visit)
                || visit.phase != HospitalVisitPhase.Healing)
                vm.Patients.RemoveAt(index);
        foreach (var visit in state.hospital.visits.Values.Where(item => item.phase == HospitalVisitPhase.Healing))
            if (!vm.Patients.Exists(item => item.heroId == visit.heroId))
                vm.Patients.Add(new VMHospitalPatient { heroId = visit.heroId });

        foreach (VMHospitalPatient patient in vm.Patients)
            patient.Body = Config.Excel.blacksmithHeroConfig[patient.heroId].BodyIconPath;
        vm.WaitingStatus = string.Join("\n", state.hospital.visits.Values
            .Where(visit => visit.phase == HospitalVisitPhase.Waiting && visit.waitReason != HospitalWaitReason.None)
            .Select(visit => string.Format(CommonText.Get(Config.Excel.TEXT_HOSPITAL_WAIT_HERO),
                CommonText.Get(Config.Excel.blacksmithHeroConfig[visit.heroId].NameTextID),
                CommonText.Get(WaitText(visit.waitReason)))));
    }

    /// <summary>Chooses the localized reason from the authoritative service decision.</summary>
    /// <param name="reason">Current waiting reason.</param>
    /// <returns>Stable common-language identity.</returns>
    private static int WaitText(HospitalWaitReason reason)
    {
        switch (reason)
        {
            case HospitalWaitReason.Full:
                return Config.Excel.TEXT_HOSPITAL_WAIT_FULL;
            case HospitalWaitReason.NoMedicine:
                return Config.Excel.TEXT_HOSPITAL_WAIT_MEDICINE;
            case HospitalWaitReason.NoGold:
                return Config.Excel.TEXT_HOSPITAL_WAIT_GOLD;
            case HospitalWaitReason.Busy:
                return Config.Excel.TEXT_HOSPITAL_WAIT_BUSY;
            default:
                return Config.Excel.TEXT_HOSPITAL_WAIT_LOCKED;
        }
    }

    /// <summary>Projects the selected original medicine detail.</summary>
    /// <param name="service">Actual selected medicine.</param>
    /// <param name="village">Committed inventory.</param>
    private void RefreshDetail(BuildingService service, HomeVillageEntity village)
    {
        var item = Config.Excel.homeBuildingItemConfig[service.productId];
        vm.ProductName = CommonText.Get(item.NameTextID);
        vm.ProductIcon = item.IconPath;
        vm.MaterialIcon = Config.Excel.homeBuildingItemConfig[service.materialId].IconPath;
        vm.ProductStock = village.Count(service.productId).ToString();
        vm.MaterialStock = village.Count(service.materialId).ToString();
        vm.ProductsVisible = vm.Products.FindAll(item => village.Count(item.productId) > 0).Count > 0;
        vm.EmptyVisible = !vm.ProductsVisible;
        vm.Detail = string.Format(CommonText.Get(Config.Excel.TEXT_HOSPITAL_DETAIL),
            service.recoveryPercent, service.seconds, service.price);
    }

    /// <summary>Selects one original medicine card and requests current entity inputs.</summary>
    /// <param name="productId">Actual selected product.</param>
    /// <param name="button">Clicked original card.</param>
    /// <returns>Whether the refresh intention was sent.</returns>
    private bool OnProduct(int productId, Button button)
    {
        selectedProductId = productId;

        bool sent = Send(new ReqHospitalRefresh());
        presentation.SelectProduct();

        return sent;
    }

    /// <summary>Requests only the clicked recipe identity.</summary>
    /// <param name="productId">Actual output.</param>
    /// <param name="button">Clicked original material card.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnMaterial(int productId, Button button)
    {
        return Send(new ReqHospitalCraft { productId = productId });
    }

    /// <summary>Retains the historical contextual guide's first-material adapter.</summary>
    /// <param name="button">Actual guide control.</param>
    /// <returns>Whether the recipe intention was sent.</returns>
    private bool OnLegacyCraft(Button button)
    {
        return vm.Materials.Count > 0 && OnMaterial(vm.Materials[0].productId, materialButton);
    }

    /// <summary>Requests the opposite of the latest committed switch projection.</summary>
    /// <param name="button">Original automatic-production control.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnAutomatic(Button button)
    {
        return Send(new ReqHospitalAuto { enabled = !automatic });
    }

    /// <summary>Runs the shared original three-second progress without owning any material flight.</summary>
    /// <param name="setting">Original hospital presentation durations.</param>
    /// <returns>The page-owned progress operation.</returns>
    private IEnumerator AnimateProduction(Config.HomeHospitalSetting setting)
    {
        vm.Feedback = string.Empty;
        float elapsed = 0;
        while (elapsed < setting.CraftSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            presentation.ShowProgress(Mathf.Clamp01(elapsed / setting.CraftSeconds));

            yield return null;
        }

        presentation.ShowProgress(0);
        production = null;
    }

    /// <summary>Moves only this batch's original material image for the independent half-second flight.</summary>
    /// <param name="flight">Actual page-owned visual instance.</param>
    /// <param name="origin">Clicked material's actual center.</param>
    /// <param name="destination">Original priest production mount.</param>
    /// <param name="seconds">Original flight duration.</param>
    /// <returns>This one visual's operation without any economic commit.</returns>
    private IEnumerator AnimateMaterialFlight(UIHospitalMaterialFlight flight, Vector3 origin,
        Vector3 destination, float seconds)
    {
        float elapsed = 0;
        while (elapsed < seconds)
        {
            flight.transform.position = Vector3.Lerp(origin, destination, elapsed / seconds);
            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        ReleaseMaterialFlight(flight);
    }

    /// <summary>Releases only one finished or cancelled material image and its native binding.</summary>
    /// <param name="flight">Exact page-owned visual being retired.</param>
    private void ReleaseMaterialFlight(UIHospitalMaterialFlight flight)
    {
        materialFlights.Remove(flight);
        var model = flight.GetVM();
        if (model)
            flight.Unref(model);

        Destroy(flight.gameObject);
    }
}
