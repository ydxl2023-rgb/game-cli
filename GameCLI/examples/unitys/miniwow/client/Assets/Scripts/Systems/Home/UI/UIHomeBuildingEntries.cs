using System.Collections;
using System.Linq;
using Oathx.Core;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Requests the interface belonging to a restored resident.</summary>
public sealed class ReqHomeResidentVisit : UIRequestEvent
{
    /// <summary>Original building configuration identity.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Projects the original repair or enter bubble onto its authored scene anchor.</summary>
[Config("Assets/Data/Widgets/Home/UIHomeBuildingEntries.prefab", WidgetLayer.background, cacheWidget: false)]
[DefaultExecutionOrder(60)]
public sealed class UIHomeBuildingEntries : UIWidget<VMHomeBuildingEntries>
{
    /// <summary>Original enter and talk states sharing the same physical shop button.</summary>
    [System.Serializable]
    private sealed class ShopEntrance
    {
        /// <summary>Original equipment shop.</summary>
        [SerializeField]
        private int buildingId;

        /// <summary>Existing button graphic with its normal enter sprite.</summary>
        [SerializeField]
        private Image button;

        /// <summary>Original talk graphic.</summary>
        [SerializeField]
        private Sprite talk;

        /// <summary>Original static talk caption.</summary>
        [SerializeField]
        private GameObject caption;

        /// <summary>Recovered navigation effect.</summary>
        [SerializeField]
        private GameObject arrow;

        /// <summary>Switches the physical entrance without replacing its Metadata binding.</summary>
        /// <param name="village">Current committed village.</param>
        /// <param name="recruit">Resident conversation rules.</param>
        /// <param name="tasks">Current chapter state.</param>
        public void Refresh(HomeVillageEntity village, RecruitEntity recruit, TaskCollectionEntity tasks)
        {
            bool visible = village.HasResidentConversation(recruit, buildingId, tasks);
            button.overrideSprite = visible ? talk : null;
            button.rectTransform.sizeDelta = visible ? new Vector2(117f, 115.5f) : new Vector2(96f, 102f);
            button.rectTransform.anchoredPosition = visible ? new Vector2(0f, 15.75f) : Vector2.zero;
            caption.SetActive(visible);
            if (!visible)
                arrow.SetActive(false);
        }

        /// <summary>Highlights the actual talk button once the walking action arrives.</summary>
        /// <param name="id">Requested resident.</param>
        /// <param name="action">Current navigation intention.</param>
        /// <returns>Whether this entrance can accept the talk click.</returns>
        public bool Guide(int id, TaskPresentationAction action)
        {
            if (id != buildingId || !caption.activeSelf || action.status != TaskActionStatus.Running)
                return false;

            arrow.SetActive(true);

            return true;
        }

        /// <summary>Applies the original talk presentation before dispatching the visit.</summary>
        /// <param name="id">Clicked shop.</param>
        /// <param name="world">Scene owning the player and entrance anchor.</param>
        public void BeginTalk(int id, HomeScene world)
        {
            if (id != buildingId || !caption.activeSelf)
                return;

            world.FaceResident(id);
            arrow.SetActive(false);
        }

        /// <summary>Retires the arrival arrow when the resident entrance leaves interaction range.</summary>
        public void RefreshArrow()
        {
            if (arrow.activeSelf && !button.gameObject.activeInHierarchy)
                arrow.SetActive(false);
        }
    }

    /// <summary>Authored equipment entrances with original conversation states.</summary>
    [SerializeField]
    private ShopEntrance[] shopEntrances;

    /// <summary>Original per-building countdown projected from its actual world smoke operation.</summary>
    [System.Serializable]
    private sealed class BuildingConstructionPresentation
    {
        /// <summary>Original building whose PeopleBubble owns this countdown.</summary>
        [SerializeField]
        private int buildingId;

        /// <summary>Native clone of the original source construction-countdown component.</summary>
        [SerializeField]
        private RectTransform root;

        /// <summary>Original remaining-seconds caption.</summary>
        [SerializeField]
        private Text time;

        /// <summary>Original normalized progress graphic.</summary>
        [SerializeField]
        private Image fill;

        /// <summary>Projects the world owner's actual presentation progress without starting another timer.</summary>
        /// <param name="owner">The initialized world-marker Widget.</param>
        /// <param name="world">The current serialized Home scene.</param>
        public void Refresh(UIHomeBuildingEntries owner, HomeScene world)
        {
            bool visible = world.TryGetBuildingConstruction(buildingId, out float remaining, out float progress);
            root.gameObject.SetActive(visible);
            if (visible)
            {
                time.text = string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_OPERATION_SECONDS),
                    Mathf.CeilToInt(remaining));
                fill.fillAmount = progress;
                root.anchoredPosition = owner.ToLocal(world.GetBuildingConstructionScreenPoint(buildingId));
            }
        }

        /// <summary>Releases only this source countdown when its Widget closes.</summary>
        public void Hide()
        {
            root.gameObject.SetActive(false);
        }
    }

    /// <summary>Original construction countdowns for the four facilities outside the initial hospital flow.</summary>
    [SerializeField]
    private BuildingConstructionPresentation[] growthConstructions;

    /// <summary>Authored bubble root positioned in the page coordinate system.</summary>
    [SerializeField]
    private RectTransform bubble;

    /// <summary>Independent original NPC title projection.</summary>
    [SerializeField]
    private RectTransform buildingTitle;

    /// <summary>Passive patient indicator projected onto the original hospital mount.</summary>
    [SerializeField]
    private RectTransform hospitalPeople;

    /// <summary>Passive stored-income indicator, independent of entrance input.</summary>
    [SerializeField]
    private RectTransform hospitalRevenue;

    /// <summary>Original inn people indicator on its own scene mount.</summary>
    [SerializeField]
    private RectTransform innPeople;

    /// <summary>Original inn stored-income indicator.</summary>
    [SerializeField]
    private RectTransform innRevenue;

    /// <summary>Whether the actual inn is available and constructed.</summary>
    private bool innAvailable;

    /// <summary>Whether the actual inn ledger is nonempty.</summary>
    private bool innRevenueAvailable;

    /// <summary>Resident titles ordered by the shared scene binding manifest.</summary>
    [SerializeField]
    private RectTransform[] residentTitles;

    /// <summary>Original merchant entrance button projected independently of its title.</summary>
    [SerializeField]
    private RectTransform merchantEntry;

    /// <summary>Original forge entrance projected onto its scene mount.</summary>
    [SerializeField]
    private RectTransform forgeEntry;

    /// <summary>Original accessories-store entrance projected onto its scene mount.</summary>
    [SerializeField]
    private RectTransform accessoriesEntry;

    /// <summary>Original armor-store entrance projected onto its scene mount.</summary>
    [SerializeField]
    private RectTransform armorEntry;

    /// <summary>Original hotel entrance projected onto its scene mount.</summary>
    [SerializeField]
    private RectTransform hotelEntry;

    /// <summary>Original tax entrance projected onto its scene-authored mount.</summary>
    [SerializeField]
    private RectTransform taxEntry;

    /// <summary>Whether the original tax feature prerequisite has actually been claimed.</summary>
    private bool taxAvailable;

    /// <summary>Built and unlocked equipment entrances from the latest authoritative village refresh.</summary>
    private readonly System.Collections.Generic.HashSet<int> equipmentEntries
        = new System.Collections.Generic.HashSet<int>();

    /// <summary>Authored currency flight display.</summary>
    [SerializeField]
    private RectTransform coin;

    /// <summary>Authored interaction button.</summary>
    [SerializeField]
    private Button entryButton;

    /// <summary>Original model construction countdown.</summary>
    [SerializeField]
    private GameObject construction;

    /// <summary>Remaining whole seconds of the construction display.</summary>
    [SerializeField]
    private Text constructionTime;

    /// <summary>Original progress fill.</summary>
    [SerializeField]
    private Image constructionFill;

    /// <summary>Original wounded hero speech balloon.</summary>
    [SerializeField]
    private RectTransform patientBubble;

    /// <summary>Localized request to repair the hospital.</summary>
    [SerializeField]
    private Text patientText;

    /// <summary>Whether the wounded opening hero still needs the hospital to be repaired.</summary>
    private bool patientWaiting;

    /// <summary>Scene projection adapter supplied by the Home owner.</summary>
    private HomeScene scene;

    /// <summary>Whether the latest entity state permits showing this entry.</summary>
    private bool available;

    /// <summary>Whether construction has committed.</summary>
    private bool built;

    /// <summary>Whether the committed hospital ledger has uncollected income.</summary>
    private bool revenueAvailable;

    /// <summary>Whether the map covers resident nameplates.</summary>
    private bool mapVisible;

    /// <summary>Whether an interior page owns the scene presentation.</summary>
    private bool facilityVisible;

    /// <summary>Owned cost-flight presentation.</summary>
    private Coroutine flight;

    /// <summary>Original collection presentation independent of construction.</summary>
    private Coroutine incomeFlight;

    /// <summary>Exact hospital request owning this source presentation.</summary>
    private HospitalIncomePresentationRequested incomeRequest;

    /// <summary>Exact inn request using the same original world collection presentation.</summary>
    private InnIncomePresentationRequested innIncomeRequest;

    /// <summary>Five temporary original coin graphics released with this Widget.</summary>
    private readonly System.Collections.Generic.List<RectTransform> incomeCoins
        = new System.Collections.Generic.List<RectTransform>();

    /// <summary>Payment coins owned only by the current hospital repair flight.</summary>
    private readonly System.Collections.Generic.List<RectTransform> repairCoins
        = new System.Collections.Generic.List<RectTransform>();

    /// <summary>Cancels the uncommitted presentation when Home closes.</summary>
    public override void Deactive()
    {
        foreach (var presentation in growthConstructions)
            presentation.Hide();

        if (incomeFlight != null)
            StopCoroutine(incomeFlight);

        incomeFlight = null;
        foreach (var graphic in incomeCoins)
            Destroy(graphic.gameObject);

        incomeCoins.Clear();
        if (incomeRequest != null)
            XPluginUtility.FireEvent(new HospitalIncomePresentationFinished {
                request = incomeRequest,
                succeeded = false
            });

        incomeRequest = null;
        if (innIncomeRequest != null)
            XPluginUtility.FireEvent(new InnIncomePresentationFinished
            {
                request = innIncomeRequest,
                succeeded = false
            });

        innIncomeRequest = null;
        if (flight != null)
            StopCoroutine(flight);

        flight = null;
        ClearRepairCoins();
        if (scene)
        {
            scene.ShowHospitalSelection(false);
            scene.ShowHospitalConstruction(false);
        }

        scene = null;

        base.Deactive();
    }

    /// <summary>Receives the existing scene projection without searching its hierarchy.</summary>
    /// <param name="context">Scene owned by HomeRuntime.</param>
    public void BindScene(HomeScene context)
    {
        scene = context;
    }

    /// <summary>Hides resident titles while the map page is shown.</summary>
    /// <param name="visible">Whether the map is open.</param>
    public void ShowMap(bool visible)
    {
        mapVisible = visible;
    }

    /// <summary>Hides resident titles while an interior page is shown.</summary>
    /// <param name="visible">Whether any facility page is open.</param>
    public void ShowFacility(bool visible)
    {
        facilityVisible = visible;
    }

    /// <summary>Displays the actual construction state and configured cost.</summary>
    /// <param name="village">Authoritative village state.</param>
    /// <param name="tasks">Feature prerequisite data.</param>
    public void Invalidate(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        int id = village.configuration.BuildingID;
        available = village.buildings.IsAvailable(id, tasks);
        built = village.buildings.Level(id) > 0;
        patientWaiting = !built && village.initialRecruitmentComplete && village.hero.health > 0
            && village.hero.health < village.hero.maxHealth;
        patientText.text = CommonText.Get(Config.Excel.homeOpeningConfig[1].PatientBubbleTextID);
        vm.BuildingName = CommonText.Get(Config.Excel.homeBuildingConfig[id].NpcNameTextID);
        vm.BuiltVisible = built;
        vm.RepairVisible = !built;
        vm.Cost = built ? string.Empty : village.buildings.GetRepairCosts(id)[0].Amount.ToString();
        vm.HospitalPeopleCount = string.Format(CommonText.Get(Config.Excel.TEXT_HOME_PATIENT_COUNT),
            village.hospitalPatientCount);
        vm.HospitalRevenueCount = village.hospitalStoredRevenue.ToString();
        revenueAvailable = village.hospitalStoredRevenue > 0;
        innAvailable = village.buildings.Level(60017) > 0 && village.buildings.IsAvailable(60017, tasks);
        var visits = village.CaptureInnVisits();
        vm.InnPeopleCount = string.Format(CommonText.Get(Config.Excel.TEXT_HOME_PATIENT_COUNT),
            visits.Count(visit => visit.phase == InnVisitPhase.GoingToRest || visit.phase == InnVisitPhase.Dining));
        long innIncome = village.innStoredRevenue;
        vm.InnRevenueCount = innIncome.ToString();
        innRevenueAvailable = innIncome > 0;
        taxAvailable = tasks.IsClaimed(Config.Excel.homeTaxSettingConfig[60020].RequiredTaskID);
        equipmentEntries.Clear();
        foreach (int buildingId in new[] { 60002, 60003, 60016 })
        {
            if (village.buildings.Level(buildingId) > 0 && village.buildings.IsAvailable(buildingId, tasks))
                equipmentEntries.Add(buildingId);
        }
    }

    /// <summary>Refreshes the original enter or talk presentation from committed task state.</summary>
    /// <param name="village">Current village and visible shops.</param>
    /// <param name="recruit">Conversation owner.</param>
    /// <param name="tasks">Current chapter tasks.</param>
    public void InvalidateShopConversations(HomeVillageEntity village, RecruitEntity recruit,
        TaskCollectionEntity tasks)
    {
        foreach (var entrance in shopEntrances)
            entrance.Refresh(village, recruit, tasks);
    }

    /// <summary>Shows a guide arrow on the selected equipment shop after actual arrival.</summary>
    /// <param name="buildingId">Requested resident.</param>
    /// <param name="action">Navigation awaiting the actual conversation button.</param>
    /// <returns>Whether the target talk button is ready.</returns>
    public bool GuideShopConversation(int buildingId, TaskPresentationAction action)
    {
        foreach (var entrance in shopEntrances)
            if (entrance.Guide(buildingId, action))
                return true;

        return false;
    }

    /// <summary>Shows a failed affordability check without changing the building.</summary>
    public void ShowMissingGold()
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_HOSPITAL_NO_GOLD);
    }

    /// <summary>Plays the cost flight once before requesting the transaction.</summary>
    /// <param name="buildingId">Hospital presentation setting identity.</param>
    public void PlayRepair(int buildingId)
    {
        if (flight == null)
            flight = StartCoroutine(FlyCost(buildingId));
    }

    /// <summary>Plays the original five staggered coins without committing business data in the Widget.</summary>
    /// <param name="request">Exact collection owner and captured ledger.</param>
    /// <returns>Whether the actual scene presentation was started.</returns>
    public bool PlayIncome(HospitalIncomePresentationRequested request)
    {
        if (!scene || incomeFlight != null || incomeRequest != null || innIncomeRequest != null)
            return false;

        incomeRequest = request;
        incomeFlight = StartCoroutine(FlyIncome());

        return true;
    }

    /// <summary>Reuses the original five-coin presentation for an exact inn ledger collection.</summary>
    /// <param name="request">Frozen inn ledger and transaction identity.</param>
    /// <returns>Whether the existing scene presentation accepted ownership.</returns>
    public bool PlayIncome(InnIncomePresentationRequested request)
    {
        if (!scene || incomeFlight != null || incomeRequest != null || innIncomeRequest != null)
            return false;

        innIncomeRequest = request;
        incomeFlight = StartCoroutine(FlyIncome());

        return true;
    }

    /// <summary>Finds a visible shop button intersecting the original transaction artwork.</summary>
    /// <param name="art">Current overlay bounds including the actual caption width.</param>
    /// <returns>The intersecting shop button or an empty rectangle.</returns>
    internal Rect ShopOverlap(Rect art)
    {
        if (!isActiveAndEnabled)
            return default;

        Rect entry = ShopBounds(accessoriesEntry);
        if (entry.width > 0 && art.Overlaps(entry))
            return entry;
        entry = ShopBounds(forgeEntry);
        if (entry.width > 0 && art.Overlaps(entry))
            return entry;
        entry = ShopBounds(armorEntry);

        return entry.width > 0 && art.Overlaps(entry) ? entry : default;
    }

    /// <summary>Finds the closest visible entrance or service marker crossing a projected ChatCom.</summary>
    /// <param name="bounds">One speaker's current screen rectangle.</param>
    /// <returns>Extents of the intersecting native controls only.</returns>
    internal Rect WaitingOverlap(Rect bounds)
    {
        Rect obstacle = ShopOverlap(bounds);
        IncludeMarker(bubble, bounds, ref obstacle);
        IncludeMarker(hotelEntry, bounds, ref obstacle);
        IncludeMarker(hospitalPeople, bounds, ref obstacle);
        IncludeMarker(hospitalRevenue, bounds, ref obstacle);
        IncludeMarker(innPeople, bounds, ref obstacle);
        IncludeMarker(innRevenue, bounds, ref obstacle);

        return obstacle;
    }

    /// <summary>Binds the world entry intention.</summary>
    /// <returns>Whether the binding completed.</returns>
    protected override bool Bind()
    {
        vm.EnterClick = Send<ReqHospitalVisit>;
        vm.RepairClick = Send<ReqHospitalVisit>;
        vm.MerchantClick = OnMerchantClick;
        vm.ForgeClick = OnForgeClick;
        vm.AccessoriesClick = OnAccessoriesClick;
        vm.ArmorClick = OnArmorClick;
        vm.HotelClick = OnHotelClick;
        vm.TaxClick = OnTaxClick;
        coin.gameObject.SetActive(false);

        return true;
    }

    /// <summary>Tracks the original world anchor while the camera follows the player.</summary>
    private void LateUpdate()
    {
        if (!vm || !scene)
            return;

        Vector3 screen = built ? scene.GetHospitalScreenPoint()
            : scene.GetBuildingRepairBubbleScreenPoint(60018);
        bool nearby = scene.AcceptsInput() && scene.IsPlayerAtHospital();
        bool visible = available && scene.CanContinueBuildingRepair() && screen.z > 0f;
        bubble.anchoredPosition = ToLocal(screen);
        var root = (RectTransform)transform;
        bubble.localScale = Vector3.one * Mathf.Min(root.rect.width / 1080f, root.rect.height / 2340f);
        vm.EntryVisible = visible && (!built || nearby)
            && scene.PlaceBuildingRepair(bubble, built ? bubble : (RectTransform)entryButton.transform);
        scene.ShowHospitalSelection(visible && nearby);
        foreach (var presentation in growthConstructions)
            presentation.Refresh(this, scene);

        RefreshResidentEntry(merchantEntry, 60019);
        RefreshResidentEntry(forgeEntry, 60002, equipmentEntries.Contains(60002));
        RefreshResidentEntry(accessoriesEntry, 60003, equipmentEntries.Contains(60003));
        RefreshResidentEntry(armorEntry, 60016, equipmentEntries.Contains(60016));
        foreach (var entrance in shopEntrances)
            entrance.RefreshArrow();

        RefreshResidentEntry(hotelEntry, 60017, innAvailable);
        if (taxAvailable)
            RefreshResidentEntry(taxEntry, 60020);
        else
            taxEntry.gameObject.SetActive(false);

        // Passive markers follow their own world mounts independently of the current entrance.
        RefreshHospitalMarkers();
        RefreshInnMarkers();
        RefreshResidentTitles();

        if (!scene.CanContinueBuildingRepair() && flight != null)
        {
            StopCoroutine(flight);
            flight = null;
            ClearRepairCoins();
            scene.ShowHospitalConstruction(false);
            construction.SetActive(false);
            coin.gameObject.SetActive(false);
            entryButton.interactable = true;
        }

        var progress = (RectTransform)construction.transform;
        progress.localScale = bubble.localScale;
        progress.anchoredPosition = ToLocal(scene.GetBuildingConstructionScreenPoint(60018));
        patientBubble.localScale = bubble.localScale;
        patientBubble.anchoredPosition = ToLocal(scene.ProjectOpeningPoint(
            scene.GetOpeningHeroPosition() + Vector3.up * 2.5f));
        patientBubble.gameObject.SetActive(patientWaiting && !mapVisible && !facilityVisible);
    }

    /// <summary>Projects untouchable world information while interactive entrances remain disabled.</summary>
    private void RefreshHospitalMarkers()
    {
        Vector3 peopleScreen = scene.GetHospitalPeopleScreenPoint(false);
        Vector3 revenueScreen = scene.GetHospitalPeopleScreenPoint(true);
        bool visible = available && built && !construction.activeSelf && !mapVisible && !facilityVisible;
        hospitalPeople.anchoredPosition = ToLocal(peopleScreen);
        hospitalRevenue.anchoredPosition = ToLocal(revenueScreen);
        hospitalPeople.gameObject.SetActive(visible && peopleScreen.z > 0f);
        hospitalRevenue.gameObject.SetActive(visible && revenueAvailable && revenueScreen.z > 0f);
    }

    /// <summary>Projects the original inn occupancy and pending-income markers.</summary>
    private void RefreshInnMarkers()
    {
        Vector3 peopleScreen = scene.GetInnPeopleScreenPoint(false);
        Vector3 revenueScreen = scene.GetInnPeopleScreenPoint(true);
        bool visible = innAvailable && !mapVisible && !facilityVisible;
        innPeople.anchoredPosition = ToLocal(peopleScreen);
        innRevenue.anchoredPosition = ToLocal(revenueScreen);
        innPeople.gameObject.SetActive(visible && peopleScreen.z > 0);
        innRevenue.gameObject.SetActive(visible && innRevenueAvailable && revenueScreen.z > 0);
    }

    /// <summary>Tracks resident titles independently of hospital availability and proximity.</summary>
    private void RefreshResidentTitles()
    {
        bool visible = !mapVisible && !facilityVisible;
        Vector3 hospital = scene.GetHospitalTitleScreenPoint();
        buildingTitle.anchoredPosition = ToLocal(hospital);
        buildingTitle.gameObject.SetActive(visible && hospital.z > 0f);

        for (int index = 0; index < residentTitles.Length; index++)
        {
            var title = residentTitles[index];
            // Several authored slots share a single title. Apply only its final projected position.
            if (System.Array.LastIndexOf(residentTitles, title) != index)
                continue;

            Vector3 screen = scene.GetNpcTitleScreenPoint(index);
            title.anchoredPosition = ToLocal(screen);
            title.gameObject.SetActive(visible && scene.IsNpcTitleVisible(index) && screen.z > 0f);
        }
    }

    /// <summary>Requests the merchant interface without executing a purchase.</summary>
    /// <param name="button">The clicked entrance.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnMerchantClick(Button button)
    {
        return Send(new ReqHomeResidentVisit { buildingId = 60019 });
    }

    /// <summary>Requests the forge interface.</summary>
    /// <param name="button">The clicked entrance.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnForgeClick(Button button)
    {
        return VisitShop(60002);
    }

    /// <summary>Requests the original accessories-store building page.</summary>
    /// <param name="button">The clicked entrance.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnAccessoriesClick(Button button)
    {
        return VisitShop(60003);
    }

    /// <summary>Requests the original armor-store building page.</summary>
    /// <param name="button">The clicked entrance.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnArmorClick(Button button)
    {
        return VisitShop(60016);
    }

    /// <summary>Shows the immediate click response before opening a shop or its dialogue.</summary>
    /// <param name="buildingId">Selected equipment shop.</param>
    /// <returns>Whether the visit request was dispatched.</returns>
    private bool VisitShop(int buildingId)
    {
        foreach (var entrance in shopEntrances)
            entrance.BeginTalk(buildingId, scene);

        return Send(new ReqHomeResidentVisit { buildingId = buildingId });
    }

    /// <summary>Requests the hotel interface.</summary>
    /// <param name="button">The clicked entrance.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnHotelClick(Button button)
    {
        return Send(new ReqHomeResidentVisit { buildingId = 60017 });
    }

    /// <summary>Requests the original village tax income interface.</summary>
    /// <param name="button">The actual tax entrance button.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnTaxClick(Button button)
    {
        return Send(new ReqHomeResidentVisit { buildingId = 60020 });
    }

    /// <summary>Projects a resident entry using the shared original proximity rule.</summary>
    /// <param name="entry">Authored entrance presentation.</param>
    /// <param name="buildingId">Original building configuration identity.</param>
    /// <param name="constructed">Whether the latest state permits the built entrance.</param>
    private void RefreshResidentEntry(RectTransform entry, int buildingId, bool constructed = true)
    {
        Vector3 screen = scene.GetNpcEntryScreenPoint(buildingId);
        entry.anchoredPosition = ToLocal(screen);
        entry.gameObject.SetActive(constructed && scene.IsNpcEntryVisible(buildingId) && screen.z > 0f);
    }

    /// <summary>Converts a screen point into the full-stretch root's local coordinates.</summary>
    /// <param name="screen">Projected screen coordinates.</param>
    /// <returns>The root-relative position.</returns>
    private Vector2 ToLocal(Vector3 screen)
    {
        var root = (RectTransform)transform;

        return new Vector2((screen.x / Screen.width - 0.5f) * root.rect.width,
            (screen.y / Screen.height - 0.5f) * root.rect.height);
    }

    /// <summary>Replays BuildingPlayer.ReceiveResAnim's five 0.1-second starts and 0.25-second arcs.</summary>
    /// <returns>The Widget-owned collection presentation.</returns>
    private IEnumerator FlyIncome()
    {
        const float interval = .1f;
        const float duration = .25f;
        const int count = 5;
        for (int index = 0; index < count; index++)
        {
            var graphic = Instantiate(coin, coin.parent);
            graphic.gameObject.SetActive(false);
            graphic.GetComponent<Image>().raycastTarget = false;
            incomeCoins.Add(graphic);
        }

        float elapsed = 0;
        bool reported = false;
        while (elapsed < interval * count + duration)
        {
            elapsed += Time.unscaledDeltaTime;
            for (int index = 0; index < incomeCoins.Count; index++)
            {
                float progress = (elapsed - interval * (index + 1)) / duration;
                var graphic = incomeCoins[index];
                graphic.gameObject.SetActive(progress >= 0 && progress < 1);
                float value = Mathf.Clamp01(progress);
                graphic.anchoredPosition = ToLocal(innIncomeRequest != null
                    ? scene.GetInnIncomeFlightScreenPoint(value) : scene.GetHospitalIncomeFlightScreenPoint(value));
            }

            if (!reported && elapsed >= interval * count)
            {
                reported = true;
                if (innIncomeRequest != null)
                {
                    var request = innIncomeRequest;
                    XPluginUtility.FireEvent(new InnIncomePresentationFinished
                    {
                        request = request,
                        succeeded = true
                    });
                }
                else
                {
                    var request = incomeRequest;
                    XPluginUtility.FireEvent(new HospitalIncomePresentationFinished
                    {
                        request = request,
                        succeeded = true
                    });
                }
            }

            yield return null;
        }

        foreach (var graphic in incomeCoins)
            Destroy(graphic.gameObject);

        incomeCoins.Clear();
        incomeRequest = null;
        innIncomeRequest = null;
        incomeFlight = null;
    }

    /// <summary>Replays the original payment starts and world arcs before the hospital construction request.</summary>
    /// <param name="buildingId">Actual hospital whose configured first-level payment is being presented.</param>
    /// <returns>The widget-owned flight operation.</returns>
    private IEnumerator FlyCost(int buildingId)
    {
        const float interval = 0.1f;
        const float coinSeconds = 0.25f;
        long amount = Config.Excel.homeBuildingCostConfig.Values
            .Where(cost => cost.LevelID == buildingId * 1000 + 1).Sum(cost => (long)cost.Amount);
        int count = (int)System.Math.Min(amount, 5);
        Vector3 start = scene.GetBuildingRepairFlightStart();
        scene.FaceBuildingRepair(buildingId);
        entryButton.interactable = false;
        vm.Feedback = string.Empty;
        for (int index = 0; index < count; index++)
        {
            var graphic = Instantiate(coin, coin.parent);
            graphic.gameObject.SetActive(false);
            graphic.GetComponent<Image>().raycastTarget = false;
            repairCoins.Add(graphic);
        }

        if (count > 0)
            scene.SetRepairInputEnabled(false);
        float elapsed = 0f;
        while (elapsed < interval * count + coinSeconds)
        {
            elapsed += Time.deltaTime;
            for (int index = 0; index < repairCoins.Count; index++)
            {
                float progress = (elapsed - interval * (index + 1)) / coinSeconds;
                var graphic = repairCoins[index];
                graphic.gameObject.SetActive(progress >= 0 && progress < 1);
                graphic.anchoredPosition = ToLocal(scene.GetBuildingRepairFlightScreenPoint(
                    buildingId, start, Mathf.Clamp01(progress)));
            }

            yield return null;
        }

        ClearRepairCoins();
        entryButton.interactable = true;
        Send(new ReqHospitalRepair());
        if (built)
        {
            construction.SetActive(true);
            scene.ShowHospitalConstruction(true);
            float duration = Config.Excel.openingRescueConfig[4].DurationSeconds;
            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                constructionTime.text = string.Format(CommonText.Get(Config.Excel.TEXT_OPENING_OPERATION_SECONDS),
                    Mathf.CeilToInt(duration - elapsed));
                constructionFill.fillAmount = elapsed / duration;
                yield return null;
            }

            scene.ShowHospitalConstruction(false);
            construction.SetActive(false);
        }

        flight = null;
    }

    /// <summary>Releases only this payment's temporary graphics and its actual movement ownership.</summary>
    private void ClearRepairCoins()
    {
        if (repairCoins.Count > 0 && scene)
            scene.SetRepairInputEnabled(true);

        foreach (var graphic in repairCoins)
            Destroy(graphic.gameObject);

        repairCoins.Clear();
    }

    /// <summary>Reads the currently projected native button after proximity and construction refresh.</summary>
    /// <param name="entry">Authored shop entrance.</param>
    /// <returns>Visible screen bounds.</returns>
    private static Rect ShopBounds(RectTransform entry)
    {
        if (!entry.gameObject.activeInHierarchy)
            return default;

        Vector2 min = entry.TransformPoint(entry.rect.min);
        Vector2 max = entry.TransformPoint(entry.rect.max);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>Extends the crossing region only with markers intersecting this row.</summary>
    /// <param name="marker">Bound live entrance or marker.</param>
    /// <param name="bounds">Projected row.</param>
    /// <param name="obstacle">Accumulated collision bounds.</param>
    private static void IncludeMarker(RectTransform marker, Rect bounds, ref Rect obstacle)
    {
        Rect current = ShopBounds(marker);
        if (current.width <= 0 || !current.Overlaps(bounds))
            return;

        obstacle = obstacle.width <= 0 ? current : Rect.MinMaxRect(Mathf.Min(obstacle.xMin, current.xMin),
            Mathf.Min(obstacle.yMin, current.yMin), Mathf.Max(obstacle.xMax, current.xMax),
            Mathf.Max(obstacle.yMax, current.yMax));
    }
}
