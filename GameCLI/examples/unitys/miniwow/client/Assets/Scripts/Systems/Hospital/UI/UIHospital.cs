using System.Collections;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Commits construction after its cost-flight presentation.</summary>
public sealed class ReqHospitalRepair : UIRequestEvent { }

/// <summary>Requests navigation to the hospital interaction point.</summary>
public sealed class ReqHospitalVisit : UIRequestEvent { }

/// <summary>Requests one production batch from the displayed material.</summary>
public sealed class ReqHospitalCraft : UIRequestEvent { }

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

/// <summary>Presents the first hospital service using the original production interaction.</summary>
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

    /// <summary>Authored patient display hidden when no hero is in treatment.</summary>
    [SerializeField]
    private GameObject patient;

    /// <summary>Authored patient countdown shown only during treatment.</summary>
    [SerializeField]
    private GameObject treatmentProgress;

    /// <summary>Remaining treatment fraction below the patient.</summary>
    [SerializeField]
    private Image treatmentFill;

    /// <summary>Current presentation operation, released when this page closes.</summary>
    private Coroutine production;

    /// <summary>Releases page-owned animation before unbinding.</summary>
    public override void Deactive()
    {
        if (production != null)
            StopCoroutine(production);

        production = null;

        base.Deactive();
    }

    /// <summary>Releases page-owned intentions only when the currently bound model is detached.</summary>
    /// <param name="value">Model being detached by the widget lifecycle.</param>
    public override void Unref(VM value)
    {
        if (vm && ReferenceEquals(vm, value))
        {
            presentation.BindActions(null, null);
            base.Unref(value);
        }
    }

    /// <summary>Projects committed inventory, service attributes and the current task.</summary>
    /// <param name="village">Authoritative village state.</param>
    /// <param name="tasks">Current tracked task and upgrade prerequisites.</param>
    /// <param name="gems">Current Home gem balance.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks, long gems)
    {
        var service = village.service;
        int levelNumber = village.buildings.Level(service.buildingId);
        var level = Config.Excel.homeBuildingLevelConfig[service.buildingId * 1000 + levelNumber];
        var item = Config.Excel.homeBuildingItemConfig[service.productId];
        var material = Config.Excel.homeBuildingItemConfig[service.materialId];
        vm.Title = string.Format(CommonText.Get(Config.Excel.TEXT_HOSPITAL_LEVEL_LABEL), levelNumber);
        vm.ProductName = CommonText.Get(item.NameTextID);
        vm.ProductIcon = item.IconPath;
        vm.MaterialIcon = material.IconPath;
        vm.ProductStock = village.Count(service.productId).ToString();
        vm.MaterialStock = village.Count(service.materialId).ToString();
        vm.Gem = gems.ToString();
        vm.PriceBonus = "+" + level.PricePercent + "%";
        vm.TimeBonus = "-" + level.CutSeconds + "s";
        vm.CapacityBonus = level.Capacity.ToString();
        vm.ProductsVisible = village.Count(service.productId) > 0;
        vm.EmptyVisible = !vm.ProductsVisible;
        vm.Detail = string.Format(CommonText.Get(Config.Excel.TEXT_HOSPITAL_DETAIL),
            service.recoveryPercent, service.seconds, service.price);
        vm.Gold = village.Count(village.configuration.GoldID).ToString();
        presentation.Invalidate(level.ID, village.Count(service.productId), service.price);
        presentation.InvalidateUpgrade(village, tasks, level);
        var task = tasks.GetTrackedTask();
        bool relevant = task != null && task.configuration.TaskBuildingType == Config.ETaskBuildingType.Hospital;
        vm.TaskVisible = relevant;
        vm.TaskText = relevant
            ? string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_TASK),
                Config.Excel.propLanguageById(int.Parse(task.configuration.Description)),
                task.progress, task.configuration.FinishValue) : string.Empty;
        vm.ClaimVisible = relevant && task.status == TaskStatus.Completed;
        ShowTreatment(village);
    }

    /// <summary>Updates the actual patient without resetting input or production.</summary>
    /// <param name="village">Current recovery data.</param>
    public void ShowTreatment(HomeVillageEntity village)
    {
        patient.SetActive(village.recovery == HeroRecoveryPhase.Healing);
        treatmentProgress.SetActive(village.recovery == HeroRecoveryPhase.Healing);
        if (village.recovery == HeroRecoveryPhase.Healing)
        {
            vm.Treatment = string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_OPERATION_SECONDS),
                Mathf.CeilToInt(village.remainingSeconds));
            treatmentFill.fillAmount = village.remainingSeconds / village.service.seconds;
        }
        else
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

    /// <summary>Starts the original post-success production presentation.</summary>
    /// <param name="buildingId">Hospital presentation configuration identity.</param>
    public void PlayProduction(int buildingId)
    {
        if (production != null)
            StopCoroutine(production);

        production = StartCoroutine(AnimateProduction(Config.Excel.homeHospitalSettingConfig[buildingId]));
    }

    /// <summary>Binds named input intentions and localized labels.</summary>
    /// <returns>Whether all intentions are bound.</returns>
    protected override bool Bind()
    {
        vm.CraftClick = Send<ReqHospitalCraft>;
        vm.CloseClick = Send<ReqHospitalClose>;
        vm.ClaimClick = Send<ReqHospitalClaim>;
        presentation.BindActions(OnUpgradeGo, OnUpgrade);
        flyingMaterial.gameObject.SetActive(false);

        return true;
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

    /// <summary>Animates the material independently of the already committed recipe.</summary>
    /// <param name="setting">Original presentation durations.</param>
    /// <returns>The page-owned presentation operation.</returns>
    private IEnumerator AnimateProduction(Config.HomeHospitalSetting setting)
    {
        materialButton.interactable = false;
        vm.Feedback = string.Empty;
        flyingMaterial.gameObject.SetActive(true);
        Vector3 start = materialButton.transform.position;
        Vector3 target = productionTarget.position;
        float elapsed = 0f;
        while (elapsed < setting.CraftSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            presentation.ShowProgress(1f - elapsed / setting.CraftSeconds);
            flyingMaterial.position = Vector3.Lerp(start, target, elapsed / setting.FlightSeconds);
            flyingMaterial.gameObject.SetActive(elapsed < setting.FlightSeconds);

            yield return null;
        }

        vm.Feedback = string.Empty;
        presentation.ShowProgress(0f);
        materialButton.interactable = true;
        production = null;
    }
}
