using System;
using System.Collections;
using Oathx.Pathfinder;
using Oathx.Bundle.Assets;
using Oathx.Widget;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Render;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns configured facility NPC appearances independently from attackable building actors.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Preloaded NPCs indexed by facility identity.</summary>
    private readonly Dictionary<int, ActorShape> facilityNpcs = new Dictionary<int, ActorShape>();

    /// <summary>Hide daytime NPCs together without changing their unlock and arrival states.</summary>
    private GameObject daytimeNpcs;

    /// <summary>Captions following the configured facility NPCs.</summary>
    private readonly Dictionary<int, NpcNameView> npcNames = new Dictionary<int, NpcNameView>();

    /// <summary>One-shot NPC and monster arrival effects currently playing.</summary>
    private readonly List<NpcArrivalView> npcArrivals = new List<NpcArrivalView>();

    /// <summary>Shared arrival effect loaded with the world.</summary>
    private GameObject npcArrivalTemplate;

    /// <summary>Shared noninteractive name prefab.</summary>
    private GameObject npcNameTemplate;

    /// <summary>Home camera projecting NPC captions.</summary>
    private Camera npcCamera;

    /// <summary>Heroes receiving surgery independently of story patients.</summary>
    private readonly HashSet<int> surgeryPatients = new HashSet<int>();

    /// <summary>Elapsed presentation time for the occupied tent's breathing light.</summary>
    private float clinicLightTime;

    /// <summary>Whether a guest is still thanking the chief.</summary>
    internal bool guestSpeaking => speeches.Any(speech => speech.id == -rescueSite);

    /// <summary>Share the recovery balloon with unregistered guests.</summary>
    internal void ShowGuestSpeech(int rescueId, string message)
    {
        ShowRecoverySpeech(-rescueId, CommonText.GetConfigured(message));
    }

    /// <summary>Brief world-space messages rendered below the main HUD.</summary>
    private readonly List<(int id, RectTransform panel, float end, Transform speaker)> speeches =
        new List<(int id, RectTransform panel, float end, Transform speaker)>();

    /// <summary>Shared rounded speech panel with a downward pointer.</summary>
    private Sprite speechPanel;

    /// <summary>Scene building bounds used by pointer interaction.</summary>
    private readonly Dictionary<int, Bounds> facilityBounds = new Dictionary<int, Bounds>();

    /// <summary>Construction views sharing the existing building renderers.</summary>
    private readonly Dictionary<int, FacilityRepairView> facilityRepairs = new Dictionary<int, FacilityRepairView>();

    /// <summary>The spring uses its intact and ruined meshes without a resident NPC.</summary>
    private Config.Facility springFacility;

    /// <summary>Preloaded reusable repair-button prefab.</summary>
    private GameObject repairWidgetTemplate;

    /// <summary>Vertical clearance in canvas units authored on RoundRepair.</summary>
    private float repairOffsetY;

    /// <summary>World-owned overlay instance parented under the Home HUD.</summary>
    private GameObject repairWidget;

    /// <summary>Round repair action shared with destroyed buildings.</summary>
    private Button repairButton;

    /// <summary>Label showing the configured building and resource costs.</summary>
    private Text repairLabel;

    /// <summary>Last action rendered on the shared facility button.</summary>
    private string displayedAction;

    /// <summary>Facility currently represented by the button.</summary>
    private int repairTarget;

    /// <summary>Keep the unlock countdown anchored after the task advances.</summary>
    private int constructingFacility;

    /// <summary>Work site whose moving worker replaces a stationary vendor.</summary>
    private Config.Facility mineFacility;

    /// <summary>Worker attached to the intact mill.</summary>
    public HomeLumberView lumberMill { get; private set; }

    /// <summary>Worker-only facility with built-in intact and damaged variants.</summary>
    private Config.Facility millFacility;

    /// <summary>World input boundary for clicking the repair button.</summary>
    public Func<int, bool> repairRequested;

    /// <summary>Send a healer interaction through the same path as tapping the NPC.</summary>
    public Func<int, bool> reviveRequested;

    /// <summary>Configured healer station in the active village.</summary>
    private int healerId;

    /// <summary>Shared resurrection action above the healer.</summary>
    private Button reviveButton;

    /// <summary>Show NPCs only after the server has committed their facility unlock.</summary>
    /// <param name="animate">Play construction for newly committed repairs.</param>
    public void RefreshFacilities(bool animate = true)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        springLocked = !sceneBindings.springBuilding.gameObject.activeSelf || !master.IsFacilityUnlocked(springFacility.ID);
        bool millOpen = master.IsFacilityUnlocked(millFacility.ID);
        if (animate && millOpen && !lumberMill.unlocked)
        {
            var repair = facilityRepairs[GetConstruction(millFacility.BuildingId).ID];
            var effect = repair.CreateConstruction(facilityBounds[millFacility.ID], millFacility.ScenePath);
            UnityEngine.Object.Destroy(effect, millFacility.RepairDuration);
        }

        lumberMill.SetOpen(millOpen);
        timberYard.SetActive(true);
        counterDesk.SetActive(cashierHire != 0 && master.IsFacilityUnlocked(cashier.ID));
        RefreshGrid(occupiedPosts);

        foreach (var pair in facilityNpcs)
        {
            bool unlocked = pair.Key == cashier.ID
                ? cashierHire != 0 && !pendingHires.Contains(cashierHire)
                    && master.tasks.GetStatus(cashierHire) == TaskStatus.Claimed
                : master.IsFacilityUnlocked(pair.Key);
            if (unlocked && facilityRepairs.TryGetValue(pair.Key, out var repair))
            {
                if (!repair.isComplete && !repair.isRepairing)
                {
                    if (animate)
                    {
                        constructingFacility = pair.Key;
                        repair.Begin();
                        repair.SetPaused(state != DisplayWorldState.Running);
                    }
                    else
                    {
                        repair.Complete();
                    }
                }

                unlocked = repair.isComplete;
            }

            var npc = pair.Value.transform.gameObject;
            if (unlocked && (!IsWorkplaceIntact(pair.Key) || npcArrivals.Any(arrival => arrival.IsWaitingFor(npc))))
                unlocked = false;

            if (animate && unlocked && (pair.Key == healerId || pair.Key == cashier.ID) && !npc.activeSelf)
                PlayArrival(npc);
            else
                npc.SetActive(unlocked);
        }

        RefreshWindowLights();
    }

    /// <summary>Start the shared appearance burst at a prepared character.</summary>
    /// <param name="target">NPC or monster whose position has been applied.</param>
    private void PlayArrival(GameObject target)
    {
        var effect = EffectPool.GetSingleton().Rent(npcArrivalTemplate, root.transform);
        var arrival = effect.GetComponent<NpcArrivalView>();
        effect.SetActive(true);
        arrival.Begin(target);
        arrival.SetPaused(state != DisplayWorldState.Running);
        npcArrivals.Add(arrival);
    }

    /// <summary>Standalone NPCs have no destructible workplace.</summary>
    private bool IsWorkplaceIntact(int id)
    {
        return !buildingRepairs.ContainsKey(Config.Excel.facilityConfig[id].BuildingId);
    }

    /// <summary>Apply destruction and completed repairs without changing the permanent unlock.</summary>
    private void RefreshBuildingState(int buildingId)
    {
        RefreshWindowLights();
        if (!repairSites.TryGetValue(buildingId, out var site) || !facilityNpcs.TryGetValue(site.ID, out var shape))
            return;

        var npc = shape.transform.gameObject;
        if (!IsWorkplaceIntact(site.ID))
        {
            CancelArrival(npc);
            npc.SetActive(false);
        }
        else
        {
            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            npc.SetActive(master.IsFacilityUnlocked(site.ID)
                && (!facilityRepairs.TryGetValue(site.ID, out var repair) || repair.isComplete));
        }
    }

    /// <summary>Resume NPC animation with the presentation clock.</summary>
    public override void Run()
    {
        base.Run();
        PauseFireEffects(false);
        daylight?.SetPaused(false);
        foreach (var arrival in npcArrivals)
            arrival.SetPaused(false);

        foreach (var repair in facilityRepairs.Values)
            repair.SetPaused(false);

        foreach (var effect in constructionEffects.Values)
            FacilityRepairView.PauseConstruction(effect, false);

        foreach (var npc in facilityNpcs.Values)
            npc.EnableAnimator(true);
        if (rescueSite != 0)
            patients[rescueSite].EnableAnimator(true);
    }

    /// <summary>Freeze NPC animators while preserving their scene instances.</summary>
    public override void Pause()
    {
        base.Pause();
        PauseFireEffects(true);
        daylight?.SetPaused(true);
        foreach (var arrival in npcArrivals)
            arrival.SetPaused(true);

        if (repairWidget)
            repairWidget.SetActive(false);
        foreach (var repair in facilityRepairs.Values)
            repair.SetPaused(true);

        foreach (var effect in constructionEffects.Values)
            FacilityRepairView.PauseConstruction(effect, true);

        foreach (var npc in facilityNpcs.Values)
            npc.EnableAnimator(false);
        if (rescueSite != 0)
            patients[rescueSite].EnableAnimator(false);
    }

    /// <summary>Resolve the nearest configured building or visible NPC under a pointer ray.</summary>
    /// <param name="ray">World-space pointer ray.</param>
    /// <param name="facilityId">Nearest facility identity.</param>
    /// <returns>Whether the ray intersects a configured interaction target.</returns>
    public bool TryGetFacility(Ray ray, out int facilityId)
    {
        facilityId = 0;
        float nearest = float.MaxValue;
        foreach (var pair in facilityBounds)
        {
            if (pair.Value.IntersectRay(ray, out var distance) && distance < nearest)
            {
                facilityId = pair.Key;
                nearest = distance;
            }

            if (!facilityNpcs.TryGetValue(pair.Key, out var shape))
                continue;

            var npc = shape.transform;
            var bounds = new Bounds(npc.position + Vector3.up, new Vector3(1.2f, 2f, 1.2f));
            if (npc.gameObject.activeInHierarchy && bounds.IntersectRay(ray, out distance) && distance < nearest)
            {
                facilityId = pair.Key;
                nearest = distance;
            }
        }

        if (rescueSite != 0)
        {
            var patient = patients[rescueSite].transform;
            var area = new Bounds(patient.position + Vector3.up * 0.7f, new Vector3(1.6f, 1.8f, 1.6f));
            if (patient.gameObject.activeInHierarchy && area.IntersectRay(ray, out var distance) && distance < nearest)
            {
                var rescue = TaskParameters.Read(rescueSite);
                var tasks = XEntityManager.GetSingleton().QueryEntity<MasterEntity>().tasks;
                facilityId = tasks.GetStatus(rescue.careTaskId) == TaskStatus.Claimed
                    ? TaskParameters.Read(rescue.recruitTaskId).facilityId : rescue.facilityId;
            }
        }

        return facilityId != 0;
    }

    /// <summary>Project the reusable action above a nearby building.</summary>
    /// <param name="facilityId">Nearby repair target, or zero to hide.</param>
    /// <param name="available">Whether a protocol request can be submitted.</param>
    /// <param name="camera">Current world camera.</param>
    /// <param name="action">Task condition or current interaction stage.</param>
    /// <param name="caption">Optional task action replacing the repair label.</param>
    public void ShowRepairPrompt(int facilityId, bool available, Camera camera, string action, string caption)
    {
        if (constructingFacility != 0 && !formationOpen)
        {
            facilityId = constructingFacility;
            caption = null;
            action = "RepairFacility";
        }

        if (action == "RepairFacility" && facilityId != 0 && !CanRepair(Config.Excel.facilityConfig[facilityId]))
            facilityId = 0;

        if (payment != null && action == "ReceiveFreeHero")
            facilityId = 0;

        repairTarget = facilityId;
        if (facilityId == 0)
        {
            if (repairWidget)
                repairWidget.SetActive(false);
        }
        else if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            if (!repairWidget)
            {
                repairWidget = UnityEngine.Object.Instantiate(repairWidgetTemplate, hud.transform, false);
                repairWidget.name = "FacilityRepairWidget";
                repairButton = repairWidget.transform.Find("RoundRepair").GetComponent<Button>();
                repairButton.gameObject.SetActive(true);
                repairLabel = ActionLabel(repairButton);
                repairLabel.font = hud.GetComponentInChildren<Text>(true).font;
                repairWidget.transform.SetAsFirstSibling();
                repairButton.onClick.AddListener(OnRepairClicked);
                displayedAction = null;
            }

            var facility = Config.Excel.facilityConfig[facilityId];
            var bounds = facilityBounds[facilityId];
            var anchor = new Vector3(bounds.center.x, bounds.max.y + facility.RepairButtonHeight, bounds.center.z);
            if (action == "StockOrder")
                anchor = yard + Vector3.up * 1.3f;

            float offset = repairOffsetY;
            if (rescueSite != 0 && (action == "RescueHero" || action == "ReceiveFreeHero" || action == "Clear"))
            {
                anchor = patientCaption?.headPosition ?? PatientPosition(rescueSite) + Vector3.up * 1.65f;
                offset = ((RectTransform)repairButton.transform).rect.height * 1.3f;
            }

            var screen = camera.WorldToScreenPoint(anchor);
            repairWidget.SetActive(screen.z > 0f && state == DisplayWorldState.Running);

            if (displayedAction != action)
            {
                ShowActionIcon(repairButton, action);
                var tool = repairButton.transform.Find("Icon").GetComponent<Image>();
                string source = action == "Awaken" ? "RoundRevive/Icon" : "RoundRepair/Icon";
                tool.sprite = repairWidgetTemplate.transform.Find(source).GetComponent<Image>().sprite;
                displayedAction = action;
            }

            PositionFacilityButton(hud, repairButton, screen, offset);
            if (constructingFacility != 0)
            {
                var repair = facilityRepairs[constructingFacility];
                ShowRepairCountdown(repairButton, repair.remaining, repair.remaining / repair.duration);

                return;
            }

            if (bandage != null && action == "RescueHero")
            {
                var left = Mathf.Max(0f, environmentDuration - environmentAge);
                ShowRepairCountdown(repairButton, left, left / environmentDuration);

                return;
            }

            repairButton.transform.Find("RepairMask").GetComponent<Image>().enabled = false;
            repairButton.interactable = available;
            repairLabel.text = caption ?? "修复";

            var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
            var task = master.tasks.GetCurrentTask();
            if (task != null && master.tasks.GetStatus(task.taskId) == TaskStatus.Active)
            {
                var terms = TaskParameters.Definition(task.taskId);
                var missing = terms.costs.Find(cost => master.GetResourceValue(cost.id) < cost.number);
                if (missing != null)
                    repairLabel.text += "\n" + missing.Shortage(master);
            }
        }
    }

    /// <summary>Keep the clinic lit until its last patient leaves.</summary>
    internal void SetSurgery(int actorId, bool active)
    {
        if (active)
            surgeryPatients.Add(actorId);
        else
            surgeryPatients.Remove(actorId);

        RefreshWindowLights();
    }

    /// <summary>Remove a superseded line before a hero speaks again or dies.</summary>
    /// <param name="id">Speaking hero.</param>
    private void ClearRecoverySpeech(int id)
    {
        for (int i = speeches.Count - 1; i >= 0; i--)
        {
            if (speeches[i].id == id)
            {
                UnityEngine.Object.Destroy(speeches[i].panel.gameObject);
                speeches.RemoveAt(i);
            }
        }
    }

    /// <summary>Send the confirmed purchase to its buyer, then return payment to the seller.</summary>
    internal void ShowPurchase(int actorId, int facilityId, int itemId, int currencyId, bool clinicFee = false)
    {
        if (!TryGetView(actorId, out var buyer) || !facilityNpcs.TryGetValue(facilityId, out var merchant))
            return;

        var seller = merchant.transform;
        if (pickupHud.Delivery(itemId) == null)
        {
            if (currencyId > 0)
                FlyItem(buyer.position + Vector3.up, seller.position + Vector3.up, false, currencyId, clinicFee);

            return;
        }

        var flight = LaunchItem(seller.position + Vector3.up, buyer.position + Vector3.up, false, itemId);
        if (currencyId > 0)
            flight.ReturnFee(buyer, seller, currencyId);

        if (clinicFee)
            payment = flight;
    }

    /// <summary>Pin a balloon to the walking attendant instead of the guest.</summary>
    internal void ShowFacilitySpeech(int facilityId, string message)
    {
        ShowRecoverySpeech(-facilityId, message, facilityNpcs[facilityId].transform);
    }

    /// <summary>Show a non-interactive message above the hero who just revived.</summary>
    /// <param name="id">Speaking actor.</param>
    /// <param name="message">Configured line of dialogue.</param>
    /// <param name="speaker">Optional attendant outside the battle actor registry.</param>
    internal void ShowRecoverySpeech(int id, string message, Transform speaker = null)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
            return;

        ClearRecoverySpeech(id);
        if (!speechPanel)
            speechPanel = CreateSpeechPanel();

        var font = hud.GetComponentInChildren<Text>(true).font;
        var panel = new GameObject("RecoverySpeech", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(hud.transform, false);
        panel.transform.SetAsFirstSibling();
        panel.raycastTarget = false;
        panel.sprite = speechPanel;
        panel.rectTransform.sizeDelta = new Vector2(354f, 94f);
        var label = new GameObject("Message", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(panel.transform, false);
        label.rectTransform.sizeDelta = new Vector2(334f, 70f);
        label.rectTransform.anchoredPosition = Vector2.up * 8f;
        label.raycastTarget = false;
        label.font = font;
        label.fontSize = 32;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color32(65, 38, 23, 255);
        label.text = message;
        speeches.Add((id, panel.rectTransform, Time.time + (id < 0 && !speaker ? 1.8f : 3.5f), speaker));
    }

    /// <summary>Build the cream speech balloon once per village visit.</summary>
    /// <returns>Shared bubble sprite.</returns>
    private static Sprite CreateSpeechPanel()
    {
        var texture = new Texture2D(177, 47, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < texture.height; y++)
        {
            for (int x = 0; x < texture.width; x++)
            {
                float dx = Mathf.Abs(x - 88f);
                float dy = Mathf.Abs(y - 27f);
                var corner = new Vector2(Mathf.Max(0f, dx - 78f), Mathf.Max(0f, dy - 9f));
                float edge = 10f - corner.magnitude;
                if (y < 13)
                    edge = Mathf.Max(edge, (y - dx) * 0.72f);

                Color color = Color.Lerp(new Color32(70, 42, 24, 255), new Color32(255, 246, 218, 255), edge - 1f);
                color.a = Mathf.Clamp01(edge);
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply(false, true);

        return Sprite.Create(texture, new Rect(0, 0, 177, 47), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
    }

    /// <summary>Track speakers and stack nearby messages without intercepting touch input.</summary>
    private void UpdateRecoverySpeech()
    {
        for (int i = speeches.Count - 1; i >= 0; i--)
        {
            var speech = speeches[i];
            if (Time.time >= speech.end || !speech.panel)
            {
                if (speech.panel)
                    UnityEngine.Object.Destroy(speech.panel.gameObject);

                speeches.RemoveAt(i);
                continue;
            }

            Transform view;
            if (speech.speaker)
                view = speech.speaker;
            else if (speech.id < 0 && patients.TryGetValue(-speech.id, out var guest))
                view = guest.transform;
            else
                TryGetView(speech.id, out view);

            if (!view || !view.gameObject.activeInHierarchy)
            {
                speech.panel.gameObject.SetActive(false);
                continue;
            }

            var screen = npcCamera.WorldToScreenPoint(view.position + Vector3.up * 2.3f);
            var canvas = speech.panel.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)speech.panel.parent, screen,
                camera, out var point);
            point.y += 52f;
            for (int j = speeches.Count - 1; j > i; j--)
            {
                var other = speeches[j].panel;
                if (Mathf.Abs(point.x - other.localPosition.x) < 354f && Mathf.Abs(point.y - other.localPosition.y) < 94f)
                    point.y = other.localPosition.y + 94f;
            }

            speech.panel.localPosition = point;
            speech.panel.gameObject.SetActive(screen.z > 0f && npcCamera.pixelRect.Contains(screen));
        }
    }

    /// <summary>Refresh the repaired models on daylight and building state changes.</summary>
    private void RefreshWindowLights()
    {
        bool night = worldTime.phase == Oathx.Battle.WorldDayPhase.Night;
        foreach (var pair in facilityRepairs)
        {
            int id = Config.Excel.facilityConfig[pair.Key].BuildingId;
            bool lit = clinics.Contains(pair.Key) ? occupiedClinic == pair.Key || surgeryPatients.Count > 0 : night;
            pair.Value.SetWindowLight(lit && !buildingRepairs.ContainsKey(id));
        }
    }

    /// <summary>Bind the current activity to its cell in the three-column facility atlas.</summary>
    /// <param name="button">Shared circular action template.</param>
    /// <param name="action">Task condition or presentation stage, independent of localized text.</param>
    private static void ShowActionIcon(Button button, string action)
    {
        int cell = action switch
        {
            "Clear" => 0,
            "RescueHero" => 1,
            "ReceiveFreeHero" or "RecruitWorker" or "Companion" => 2,
            "PurchaseItem" => 3,
            "StockOrder" or "ProduceItem" or "BrewMedicine" or "UnlockFacility" => 4,
            "TreatHero" or "GatherHerb" => 5,
            "Expedition" => 6,
            "UseFood" => 7,
            "CallGryphon" => 8,
            _ => -1
        };

        var root = button.transform;
        root.Find("Icon").gameObject.SetActive(action == "RepairFacility" || action == "Awaken");
        root.Find("StaffIcon").gameObject.SetActive(action == "SwitchStaff");
        root.Find("HailIcon").gameObject.SetActive(action == "CastHail");
        var glyph = root.Find("ActionIcon").GetComponent<Text>();
        glyph.gameObject.SetActive(cell < 0 && action != "RepairFacility" && action != "Awaken"
            && action != "SwitchStaff" && action != "CastHail");
        glyph.rectTransform.localScale = action == "DouseFire" ? Vector3.one * 0.65f : Vector3.one;
        glyph.text = action == "DouseFire" ? "水" : action == "Dismiss" ? "×" : "»";

        var icon = root.Find("ActivityIcon").GetComponent<RawImage>();
        icon.gameObject.SetActive(cell >= 0);
        if (cell >= 0)
            icon.uvRect = new Rect(cell % 3 / 3f, (2 - cell / 3) / 3f, 1f / 3f, 1f / 3f);
    }

    /// <summary>Resolve the caption independently of the action glyph.</summary>
    /// <param name="button">Round facility action.</param>
    /// <returns>Caption below the icon.</returns>
    private static Text ActionLabel(Button button)
    {
        return button.transform.Find("RepairLabel").GetComponent<Text>();
    }

    /// <summary>Drain the green radial mask while keeping the hammer visible.</summary>
    /// <param name="button">Projected repair button.</param>
    /// <param name="remaining">Seconds before completion.</param>
    /// <param name="fraction">Remaining fraction of the configured duration.</param>
    private static void ShowRepairCountdown(Button button, float remaining, float fraction)
    {
        button.interactable = false;
        var mask = button.transform.Find("RepairMask").GetComponent<Image>();
        mask.enabled = true;
        mask.fillAmount = fraction;
        ActionLabel(button).text = Mathf.Max(1, Mathf.CeilToInt(remaining)) + "s";
    }

    /// <summary>Preload NPCs before Home becomes interactive and bind their authored locations.</summary>
    /// <returns>World-owned preparation sequence.</returns>
    /// <param name="camera">Loaded Home view camera.</param>
    /// <param name="map">Static map excluding removable debris.</param>
    private IEnumerator PrepareFacilities(Camera camera, GridMap map)
    {
        npcCamera = camera;
        combatHud.camera = camera;
        daytimeNpcs = new GameObject("DaytimeNpcs");
        daytimeNpcs.transform.SetParent(root.transform, false);

        var namePath = Config.Excel.propConstById(Config.Excel.CONST_FACILITY_NPC_NAME_WIDGET).Value;
        yield return XRes.LoadAsync<GameObject>(namePath, value => npcNameTemplate = (GameObject)value);
        if (state != DisplayWorldState.Loading)
            yield break;

        var arrivalPath = Config.Excel.propConstById(Config.Excel.CONST_FACILITY_NPC_ARRIVAL_EFFECT).Value;
        yield return XRes.LoadAsync<GameObject>(arrivalPath, value => npcArrivalTemplate = (GameObject)value);
        EffectPool.GetSingleton().Warm(npcArrivalTemplate, 3);
        if (state != DisplayWorldState.Loading)
            yield break;

        var widgetPath = Config.Excel.propConstById(Config.Excel.CONST_FACILITY_REPAIR_WIDGET).Value;
        yield return XRes.LoadAsync<GameObject>(widgetPath, value => repairWidgetTemplate = (GameObject)value);
        if (state != DisplayWorldState.Loading)
            yield break;

        var round = (RectTransform)repairWidgetTemplate.transform.Find("RoundRepair");
        repairOffsetY = round.anchoredPosition.y;

        var scene = SceneManager.GetSceneByPath(scenePath);
        yield return PrepareTrade(scene, map);
        if (state != DisplayWorldState.Loading)
            yield break;

        foreach (var facility in Config.Excel.facilityConfig.Values)
        {
            var parts = facility.ScenePath.Split(new[] { '/' }, 2);
            var sceneRoot = scene.GetRootGameObjects().Single(value => value.name == parts[0]).transform;
            var target = sceneRoot.Find(parts[1]);
            if (facility.Function == "LifeSpring")
            {
                springFacility = facility;
                facilityBounds.Add(facility.ID, target.Find("Ruined").GetComponent<MeshRenderer>().bounds);
                continue;
            }

            var renderers = target.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            facilityBounds.Add(facility.ID, bounds);
            if (!string.IsNullOrEmpty(facility.RepairModel))
            {
                UnityEngine.Object[] assets = null;
                yield return XRes.LoadMutliAsync(new[] { facility.RepairModel, facility.RepairEffect },
                    values => assets = values);
                if (state != DisplayWorldState.Loading)
                    yield break;

                if (!assets[0] || !assets[1])
                {
                    Fail(new InvalidOperationException("Missing facility repair resource: " + facility.ID));
                    yield break;
                }

                var remnants = facility.RepairHidePaths.Select(path =>
                {
                    var nodes = path.Split(new[] { '/' }, 2);
                    var owner = scene.GetRootGameObjects().Single(value => value.name == nodes[0]);

                    return owner.transform.Find(nodes[1]).gameObject;
                }).ToArray();

                if (remnants.Length > 0)
                    repairObstacles.Add(facility.ID, GetDebrisCells(map, remnants));

                facilityRepairs.Add(facility.ID, new FacilityRepairView(target,
                    (GameObject)assets[0], (GameObject)assets[1], root.transform, bounds,
                    facility.RepairDuration, remnants));
            }
            if (facility.NpcCharacterId == 0)
            {
                if (facility.Function == "GoldMine")
                    mineFacility = facility;
                else if (facility.Function == "LumberMill")
                {
                    var rule = CampfireRules.Load().logging;
                    UnityEngine.Object[] tools = null;
                    yield return XRes.LoadMutliAsync(new[] { rule.axe, rule.controller, rule.icon }, values => tools = values);
                    if (state != DisplayWorldState.Loading)
                        yield break;

                    axeIcon = tools[2] is Sprite sprite ? sprite.texture : (Texture)tools[2];
                    var controller = (RuntimeAnimatorController)tools[1];
                    var strike = controller.animationClips.First(clip => clip.name == rule.animation);
                    var trees = rule.sites.Select(site => sceneBindings.harvestPoints.Single(anchor =>
                        (anchor.position - new Vector3(site.x, 0f, site.z)).sqrMagnitude < 0.01f)).ToArray();
                    lumberMill = new HomeLumberView(target.Find("Intact/Lumberjack"), trees,
                        yard, (GameObject)tools[0], strike, rule);
                    millFacility = facility;
                }

                continue;
            }

            if (facility.Function == "SpiritHealer")
                healerId = facility.ID;

            var appearance = WorldEventConfiguration.BuildAvatar(facility.NpcCharacterId);
            appearance.attachments.Clear();
            appearance.overrideController = Config.Excel.characterConfig[facility.NpcCharacterId].OverrideController;
            appearance.armed = false;
            appearance.dissolve = null;
            var parent = DirectorSystem.WorksAtNight(facility) ? root.transform : daytimeNpcs.transform;
            yield return ActorShapeFactory.LoadAsync(appearance, parent, shape =>
            {
                if (state != DisplayWorldState.Loading)
                    return false;

                shape.transform.name = "FacilityNpc_" + facility.ID;
                shape.SetPosition(new Vector3(facility.X, facility.Y, facility.Z));
                shape.SetEulerAngles(new Vector3(0f, facility.Yaw, 0f));
                shape.transform.gameObject.SetActive(false);
                facilityNpcs.Add(facility.ID, shape);

                return true;
            }, Fail);
            if (state != DisplayWorldState.Loading)
                yield break;
        }

        yield return PrepareFireEffects();
        RefreshFacilities(false);
    }

    /// <summary>Temporary blockers owned by each repairable facility.</summary>
    public Dictionary<int, GridCell[]> repairObstacles { get; } = new Dictionary<int, GridCell[]>();

    /// <summary>Rasterize the damaged parts using the same bounds and origin as HomeGrid.</summary>
    private static GridCell[] GetDebrisCells(GridMap map, GameObject[] remnants)
    {
        var cells = new HashSet<GridCell>();

        foreach (var part in remnants)
        {
            var bounds = part.GetComponent<Renderer>().bounds;
            int left = Mathf.FloorToInt((bounds.min.x - map.origin.X.Float) / map.cellSize.Float);
            int right = Mathf.FloorToInt((bounds.max.x - map.origin.X.Float) / map.cellSize.Float);
            int bottom = Mathf.FloorToInt((bounds.min.z - map.origin.Z.Float) / map.cellSize.Float);
            int top = Mathf.FloorToInt((bounds.max.z - map.origin.Z.Float) / map.cellSize.Float);

            for (int z = bottom; z <= top; z++)
            {
                for (int x = left; x <= right; x++)
                {
                    if (map.IsWalkable(x, z))
                        cells.Add(new GridCell(x, z));
                }
            }
        }

        return cells.OrderBy(cell => cell.z).ThenBy(cell => cell.x).ToArray();
    }

    /// <summary>Forward the visible button's target to the world input boundary.</summary>
    private void OnRepairClicked()
    {
        repairRequested?.Invoke(repairTarget);
    }

    /// <summary>Include the construction interval so the approach stays clear during the reveal.</summary>
    internal bool OccupiesPost(int id)
    {
        return IsWorkplaceIntact(id) && facilityNpcs.TryGetValue(id, out var npc) && npc.transform.parent.gameObject.activeInHierarchy
            && (npc.transform.gameObject.activeSelf || constructingFacility == id
                || facilityRepairs.TryGetValue(id, out var repair) && repair.isComplete);
    }

    /// <summary>Live post cells retained when only building debris changes.</summary>
    private IEnumerable<GridCell> occupiedPosts;

    /// <summary>Draw the same temporary blockers as the simulation.</summary>
    internal void RefreshGrid(IEnumerable<GridCell> posts)
    {
        occupiedPosts = posts;
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var cells = repairObstacles.Where(pair => !master.IsFacilityUnlocked(pair.Key)).SelectMany(pair => pair.Value);
        gridView.SetDebris(posts == null ? cells : cells.Concat(posts));
    }

    /// <summary>Finish construction before exposing its NPC.</summary>
    /// <param name="deltaTime">Running presentation duration.</param>
    private void UpdateFacilityRepairs(float deltaTime)
    {
        bool treating = occupiedClinic != 0 || surgeryPatients.Count > 0;
        clinicLightTime = treating ? clinicLightTime + deltaTime : 0f;

        foreach (var pair in facilityRepairs)
        {
            if (treating && clinics.Contains(pair.Key) && (occupiedClinic == pair.Key || surgeryPatients.Count > 0)
                && !buildingRepairs.ContainsKey(Config.Excel.facilityConfig[pair.Key].BuildingId))
            {
                float intensity = 0.65f + 0.35f * Mathf.Cos(clinicLightTime * (2f * Mathf.PI / 3f));
                pair.Value.SetWindowLight(true, intensity);
            }

            if (pair.Value.isRepairing)
            {
                pair.Value.Update(deltaTime);
                if (pair.Value.isComplete)
                {
                    if (constructingFacility == pair.Key)
                    {
                        constructingFacility = 0;
                        if (repairWidget)
                        {
                            repairButton.transform.Find("RepairMask").GetComponent<Image>().enabled = false;
                            repairWidget.SetActive(false);
                        }
                    }

                    RefreshWindowLights();
                    if (!IsWorkplaceIntact(pair.Key))
                        continue;

                    var npc = facilityNpcs[pair.Key].transform;
                    if (npc.parent.gameObject.activeInHierarchy)
                        PlayArrival(npc.gameObject);
                    else
                        npc.gameObject.SetActive(true);
                }
            }
        }
    }

    /// <summary>Reveal NPCs and release finished arrival effects.</summary>
    /// <param name="deltaTime">Running presentation duration.</param>
    private void UpdateNpcArrivals(float deltaTime)
    {
        for (int index = npcArrivals.Count - 1; index >= 0; index--)
        {
            var arrival = npcArrivals[index];
            if (!arrival.Advance(deltaTime))
            {
                EffectPool.GetSingleton().Release(arrival.gameObject);
                npcArrivals.RemoveAt(index);
            }
        }
    }

    /// <summary>Keep the revival action attached to the visible spirit healer.</summary>
    private void UpdateRevivalButton()
    {
        if (!npcNames.TryGetValue(healerId, out var name) || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
            return;

        if (!reviveButton)
        {
            var template = repairWidgetTemplate.transform.Find("RoundRevive").GetComponent<Button>();
            reviveButton = UnityEngine.Object.Instantiate(template, hud.transform, false);
            reviveButton.name = "SpiritRevive";
            reviveButton.GetComponentInChildren<Text>(true).font = hud.GetComponentInChildren<Text>(true).font;
            reviveButton.transform.SetAsFirstSibling();
            reviveButton.onClick.AddListener(() => reviveRequested(healerId));
        }

        if (nearbyNpc == healerId || visit || !facilityNpcs[healerId].transform.gameObject.activeInHierarchy)
        {
            reviveButton.gameObject.SetActive(false);
        }
        else
        {
            var screen = npcCamera.WorldToScreenPoint(name.headPosition);
            PositionFacilityButton(hud, reviveButton, screen, ((RectTransform)reviveButton.transform).rect.height);
        }
    }

    /// <summary>Create captions after the HUD is ready and follow visible NPCs.</summary>
    private void UpdateNpcNames()
    {
        if (UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            if (mineFacility != null)
                BindWorkerName(hud, mineFacility, goldMine.workerView);

            if (millFacility != null)
                BindWorkerName(hud, millFacility, lumberMill.worker);

            foreach (var pair in facilityNpcs)
            {
                if (!npcNames.TryGetValue(pair.Key, out var name))
                {
                    name = new NpcNameView(npcNameTemplate, hud.transform, pair.Value.transform, npcCamera,
                        CommonText.GetConfigured(Config.Excel.facilityConfig[pair.Key].NpcName));
                    npcNames.Add(pair.Key, name);
                }
            }
        }
    }

    /// <summary>Keep a single caption attached to each hired worker across shifts.</summary>
    /// <param name="hud">Owner of projected captions.</param>
    /// <param name="facility">Employer and configured occupation name.</param>
    /// <param name="worker">Moving worker root.</param>
    private void BindWorkerName(UIHome hud, Config.Facility facility, Transform worker)
    {
        if (worker.gameObject.activeInHierarchy && !npcNames.ContainsKey(facility.ID))
        {
            npcNames.Add(facility.ID, new NpcNameView(npcNameTemplate, hud.transform, worker, npcCamera,
                CommonText.GetConfigured(facility.NpcName)));
        }
    }
}
