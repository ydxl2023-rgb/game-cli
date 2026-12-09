using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using Oathx.Widget;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Independent external observations of the real multiple-member runtime; compiled only after freeze.</summary>
public static class PartyReviewObserver
{
    /// <summary>Existing concrete runtime fields inspected without replacing their owners.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Result of a finite ordinary pointer gesture; never a synthetic arrival.</summary>
    private static string gestureResult = "null";

    /// <summary>Actual committed attempt retained only for the explicit A/B/late-A regression.</summary>
    private static FightReport retainedAttempt;

    /// <summary>Actual runtime retained only for the declared retired-owner callback regression.</summary>
    private static FightRuntime retiredRuntime;

    /// <summary>Retains the actual in-progress runtime before a real session exit, without changing it.</summary>
    /// <returns>The retained current attempt identity.</returns>
    public static string RetainCurrentRuntimeBoundary()
    {
        retiredRuntime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!retiredRuntime)
            throw new InvalidOperationException("No real current runtime can be retained.");
        retainedAttempt = Read<FightReport>(retiredRuntime, "report").Capture();

        return retainedAttempt.attemptId;
    }

    /// <summary>Delivers explicit obsolete callbacks from a real retired runtime to test current ownership gates.</summary>
    /// <returns>Actual current runtime and durable before/after state; this never manufactures a victory.</returns>
    public static string DeliverRetiredCallbacksBoundary()
    {
        if (ReferenceEquals(retiredRuntime, null) || retainedAttempt == null)
            throw new InvalidOperationException("Retain an actual prior runtime first.");
        var current = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        int currentId = current ? current.GetInstanceID() : 0;
        XPluginUtility.FireEvent(new FightClosed { owner = retiredRuntime });
        XPluginUtility.FireEvent(new FightFinished { report = retainedAttempt });
        typeof(FightRuntime).GetMethod("OnOpened", fields).Invoke(retiredRuntime, new object[] { null });
        var after = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();

        return JsonConvert.SerializeObject(new {
            kind = "explicit obsolete callback injection using the real retired owner; not a battle outcome",
            oldAttempt = retainedAttempt.attemptId, beforeRuntime = currentId,
            afterRuntime = after ? after.GetInstanceID() : 0,
            currentAttempt = after ? Read<FightReport>(after, "report").attemptId : null,
            before, after = home.village.Snapshot()
        });
    }

    /// <summary>Reads the actual result page's native cards independently of the last persistent report.</summary>
    /// <returns>Actual ownership, sprites, quantities and visibility for archived duplicate-receipt playback.</returns>
    public static string ResultCards()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var cards = Read<GameObject[]>(passage, "rewardCards");
        var icons = Read<Image[]>(passage, "rewardIcons");
        var quantities = Read<Text[]>(passage, "rewardQuantities");

        return JsonConvert.SerializeObject(new {
            outcome = Read<GameObject>(passage, "outcome").activeInHierarchy,
            cards = cards.Select((card, index) => new {
                index, active = card.activeSelf, iconActive = icons[index].gameObject.activeSelf,
                quantityActive = quantities[index].gameObject.activeSelf,
                owned = icons[index].transform.IsChildOf(card.transform) && quantities[index].transform.IsChildOf(card.transform),
                sprite = icons[index].sprite ? AssetDatabase.GetAssetPath(icons[index].sprite) : null,
                quantity = quantities[index].text
            })
        });
    }

    /// <summary>Replays an explicitly declared task claim for rejection/idempotence evidence through its normal owner.</summary>
    /// <param name="taskId">Actual issued task, including an already claimed construction receipt.</param>
    /// <param name="disconnectReceiver">Whether this isolated failure case temporarily disconnects the real receiver.</param>
    /// <returns>Actual task and economic states; this is not a player click or reward grant.</returns>
    public static string RetryTaskClaimBoundary(int taskId, bool disconnectReceiver)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var task = tasks.GetTask(taskId);
        var before = home.village.Snapshot();
        string previousStatus = task.status.ToString();
        try
        {
            if (disconnectReceiver)
                XPluginUtility.FireEvent(new TaskRewardsRegistered { receiver = null });
            XPluginUtility.FireEvent(new TaskClaimRequested { taskId = taskId });
        }
        finally
        {
            if (disconnectReceiver)
                XPluginUtility.FireEvent(new TaskRewardsRegistered { receiver = home.village });
        }

        return JsonConvert.SerializeObject(new {
            kind = "explicit real task claim retry/failure boundary; no direct task/economy edits",
            taskId, disconnectReceiver, previousStatus, actualStatus = task.status.ToString(),
            before, after = home.village.Snapshot()
        });
    }

    /// <summary>Replays the normal committed-village observation to test construction issuance idempotence.</summary>
    /// <returns>Actual authoritative state after the existing event route.</returns>
    public static string RepeatVillageObservationBoundary()
    {
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return Snapshot();
    }

    /// <summary>Opens the already unlocked normal-call page at an explicit capability boundary, without ownership edits.</summary>
    /// <returns>Whether an ordinary repeat-call page has been requested.</returns>
    public static bool OpenRepeatRecruitBoundary()
    {
        XPluginUtility.FireEvent(new RecruitOpenRequested { buildingId = 60004 });

        return true;
    }

    /// <summary>Submits only deliberately malformed copies of the actual frozen formation to the aggregate save boundary.</summary>
    /// <param name="kind">Explicit duplicate, nonowned, invalid lane or invalid slot input.</param>
    /// <returns>Actual rejection and unchanged authoritative before/after state.</returns>
    public static string RejectMalformedFormationBoundary(string kind)
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = Read<FightReport>(runtime, "report").Capture();
        var members = report.formation.SelectMany(lane => lane.members).ToArray();
        if (kind == "duplicate") members[1].ownedHeroId = members[0].ownedHeroId;
        else if (kind == "nonowned") members[0].ownedHeroId = int.MaxValue;
        else if (kind == "lane") report.formation[0].number = 0;
        else if (kind == "slot") members[0].slot = 6;
        else throw new InvalidOperationException("Unsupported malformed formation case.");
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var before = home.village.Snapshot();
        bool accepted = home.village.SaveDeployment(entry, report);

        return JsonConvert.SerializeObject(new { kind = "explicit malformed aggregate intention: " + kind,
            accepted, payload = report.formation, before, after = home.village.Snapshot() });
    }

    /// <summary>Reads an original resident target/path and real free pointer positions without moving anyone.</summary>
    /// <param name="buildingId">Existing original resident identity.</param>
    /// <returns>Actual navigation geometry for bounded ordinary pointer walking.</returns>
    public static string Navigation(int buildingId)
    {
        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var camera = Read<Camera>(scene, "sceneCamera");
        var player = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().FindActor(4);
        var serialized = new SerializedObject(scene);
        var residents = serialized.FindProperty("npcSelections");
        Vector3 destination = Vector3.zero;
        bool found = false;
        for (int index = 0; index < residents.arraySize; index++)
        {
            var resident = residents.GetArrayElementAtIndex(index);
            if (resident.FindPropertyRelative("buildingId").intValue != buildingId)
                continue;

            var entrance = (Transform)resident.FindPropertyRelative("entrance").objectReferenceValue;
            destination = entrance.TransformPoint(resident.FindPropertyRelative("center").vector3Value);
            found = true;
            break;
        }
        if (!found || !NavMesh.SamplePosition(destination, out var ground, 3f, NavMesh.AllAreas))
            throw new InvalidOperationException("The original resident has no reachable native ground.");

        var free = new List<float[]>();
        foreach (float x in new[] { .15f, .35f, .55f, .8f })
            foreach (float y in new[] { .3f, .5f, .7f, .85f })
            {
                var position = new Vector2(x * Screen.width, y * Screen.height);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
                if (hits.Count == 0)
                    free.Add(new[] { position.x, position.y });
            }
        var config = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);

        return JsonConvert.SerializeObject(new {
            buildingId, player = Vector(player.position), target = Vector(ground.position),
            targetScreen = Vector(camera.WorldToScreenPoint(destination)),
            route = scene.CalculateRoute(ground.position).Select(Vector),
            right = Vector(Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized),
            forward = Vector(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized),
            horizontalScale = config.HorizontalScale, moveSpeed = config.MoveSpeed,
            freePointers = free, input = scene.GetComponent<HomeSceneInput>().AcceptsInput()
        });
    }

    /// <summary>Submits an explicitly declared invalid or boundary membership request through the normal event owner.</summary>
    /// <param name="heroId">Requested identity, including deliberate unowned test keys.</param>
    /// <param name="deploy">Requested immediate membership.</param>
    /// <returns>Actual page/aggregate state; this is boundary injection, never a player click.</returns>
    public static string RequestDeploymentBoundary(int heroId, bool deploy)
    {
        XPluginUtility.FireEvent(new ReqBattleDeploymentToggle { heroId = heroId, deploy = deploy });

        return Deployment();
    }

    /// <summary>Changes the real outside aggregate only for the explicitly declared frozen-input isolation case.</summary>
    /// <param name="heroId">Existing actual owned hero.</param>
    /// <param name="deploy">Desired outside membership.</param>
    /// <returns>Actual transaction outcome and independent current attempt report.</returns>
    public static string ExternalDeploymentBoundary(int heroId, bool deploy)
    {
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var before = home.village.Snapshot();
        var result = home.village.ExecuteDeployment(entry, heroId, deploy);

        return JsonConvert.SerializeObject(new {
            kind = "explicit external aggregate mutation for P05 only; not a UI or final I01 operation",
            result = result.ToString(), before, after = home.village.Snapshot(), report = JsonConvert.DeserializeObject(Report())
        });
    }

    /// <summary>Retains a detached actual committed A result for a later stale delivery after real B.</summary>
    /// <returns>The retained real attempt identity.</returns>
    public static string RetainCommittedAttempt()
    {
        retainedAttempt = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot().lastFight?.Capture();
        if (retainedAttempt == null)
            throw new InvalidOperationException("No actual committed attempt is available to retain.");

        return retainedAttempt.attemptId;
    }

    /// <summary>Replays the retained actual A after B via the existing notification and aggregate receipt boundaries.</summary>
    /// <returns>Actual stale-delivery rejection and durable before/after evidence.</returns>
    public static string DeliverRetainedAttemptBoundary()
    {
        if (retainedAttempt == null)
            throw new InvalidOperationException("Retain an actual committed A before the B/late-A test.");

        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        XPluginUtility.FireEvent(new FightFinished { report = retainedAttempt });
        bool accepted = home.village.SettleFight(retainedAttempt);

        return JsonConvert.SerializeObject(new {
            kind = "explicit late actual attempt injection; never fake battle completion",
            attempt = retainedAttempt.attemptId, accepted, before, after = home.village.Snapshot()
        });
    }

    /// <summary>Starts via the real Gather control, then injects one explicit new-members model fault before loading advances.</summary>
    /// <param name="laneNumber">One-based actual lane to fault.</param>
    /// <param name="slot">Zero-based member slot to fault.</param>
    /// <returns>Actual attempt, original/invalid model and unchanged durable before/after state.</returns>
    public static string GatherWithModelFaultBoundary(int laneNumber, int slot)
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        if (!MiniwowHospitalProbe.Click("GatherClick"))
            throw new InvalidOperationException("The actual Gather control did not own its pointer raycast.");

        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime)
            throw new InvalidOperationException("The real Gather click did not create an attempt.");

        var report = Read<FightReport>(runtime, "report");
        var member = report.formation.Single(lane => lane.number == laneNumber).GetMembers()[slot];
        int original = member.modelId;
        member.modelId = int.MaxValue;

        return JsonConvert.SerializeObject(new {
            kind = "authorized isolated I02 resource fault; not natural I01",
            report.attemptId, laneNumber, slot, member.instanceId, member.ownedHeroId,
            originalModelId = original, invalidModelId = member.modelId,
            before, after = home.village.Snapshot()
        });
    }

    /// <summary>Replays an archived real report after a real Gather click for the explicitly isolated speed/legacy test.</summary>
    /// <param name="path">Preserved original report JSON; its hash and provenance are recorded by the runner.</param>
    /// <returns>Discarded new-attempt identity and exact replay data; no outcomes or actions are synthesized.</returns>
    public static string GatherArchivedReportBoundary(string path)
    {
        var archived = JsonConvert.DeserializeObject<FightReport>(File.ReadAllText(path));
        if (archived == null || archived.formation.Count != 3)
            throw new InvalidOperationException("A real archived three-lane report is required.");
        if (!MiniwowHospitalProbe.Click("GatherClick"))
            throw new InvalidOperationException("The actual Gather control did not own its pointer raycast.");

        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        if (!runtime || Read<bool>(runtime, "assembling"))
            throw new InvalidOperationException("Archived playback must be prepared before the first loading tick.");
        var calculated = Read<FightReport>(runtime, "report");
        if (calculated.stageId != archived.stageId)
            throw new InvalidOperationException("The real selected stage differs from the archived report.");

        string discardedAttempt = calculated.attemptId;
        runtime.Prepare(archived);

        return JsonConvert.SerializeObject(new {
            kind = "explicit archived-report boundary for actual playback; never natural I01 or a new calculated outcome",
            source = path, discardedAttempt, replay = Read<FightReport>(runtime, "report").Capture()
        });
    }

    /// <summary>Reads explicit/default deployment, actual virtual-cell identities and raycast ownership.</summary>
    /// <returns>Detached source-page evidence without committing a default arrangement.</returns>
    public static string Deployment()
    {
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var entry = entities.QueryEntity<BattleEntryEntity>();
        var blacksmith = entities.QueryEntity<BlacksmithEntity>();
        var saved = home.village.Snapshot();
        var pages = UnityEngine.Object.FindObjectsOfType<UIBattleDeployment>();

        return JsonConvert.SerializeObject(new {
            savedDeployment = saved.deployment,
            projectedDeployment = entry.CaptureDeployment(saved, home.village.heroes),
            capacity = BattleDeploymentEntity.Capacity(saved),
            equippedHeroes = blacksmith.CountEquippedHeroes(home.village),
            owned = home.village.heroes.GetHeroIds().Select(id => new {
                heroId = id,
                healthPercent = home.village.heroes.Find(id).healthPercent,
                eligible = BattleDeploymentEntity.IsEligible(saved, home.village.heroes.Find(id)),
                equippedPieces = blacksmith.CountEquippedPieces(home.village, id),
                equippedSlots = blacksmith.GetEquippedSlots(home.village, id)
            }),
            pages = pages.Select(page => {
                var vm = (VMBattleDeployment)page.GetVM();
                return new {
                    instance = page.GetInstanceID(),
                    vm.DeploymentCount, vm.EquipmentCount, vm.Feedback,
                    vm.TankCount, vm.CaptainCount, vm.RangerCount, vm.MageCount, vm.HealerCount,
                    filters = page.GetComponentsInChildren<Button>().Select(ButtonObservation),
                    projectedCards = Enumerable.Range(0, vm.Heroes.Count).Select(index => new {
                        index, vm.Heroes[index].heroId, vm.Heroes[index].Selected
                    }),
                    projectedSlots = Enumerable.Range(0, vm.Slots.Count).Select(index => new {
                        index, vm.Slots[index].heroId, vm.Slots[index].Occupied, vm.Slots[index].Empty,
                        vm.Slots[index].Locked, vm.Slots[index].NextUnlock, vm.Slots[index].UnlockText
                    })
                };
            }),
            visibleCards = UnityEngine.Object.FindObjectsOfType<UIBattleDeploymentHero>().Select(card => {
                var vm = (VMBattleDeploymentHero)card.GetVM();
                var cell = card.GetComponent<FancyGridScrollViewCell>();
                var parent = card.GetComponentInParent<UIBattleDeployment>();
                var owner = parent ? (VMBattleDeployment)parent.GetVM() : null;
                return new {
                    heroId = vm.heroId,
                    vm.Selected,
                    instance = card.GetInstanceID(),
                    cellIndex = cell ? cell.Index : -1,
                    indexOwnsIdentity = owner != null && cell && cell.Index >= 0 && cell.Index < owner.Heroes.Count
                        && owner.Heroes[cell.Index].heroId == vm.heroId,
                    button = ButtonObservation(card.GetComponent<Button>()),
                    images = card.GetComponentsInChildren<Image>().Select(image => new {
                        image.name, source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null }),
                    texts = card.GetComponentsInChildren<Text>().Select(text => new { text.name, text.text })
                };
            }),
            visibleSlots = UnityEngine.Object.FindObjectsOfType<UIBattleDeploymentSlot>().Select(slot => {
                var vm = (VMBattleDeploymentSlot)slot.GetVM();
                return new {
                    vm.heroId, vm.Occupied, vm.Empty, vm.Locked, vm.NextUnlock, vm.UnlockText,
                    instance = slot.GetInstanceID(),
                    buttons = slot.GetComponentsInChildren<Button>().Select(ButtonObservation)
                };
            })
        });
    }

    /// <summary>Clicks the actual visible FancyGrid cell after verifying its current VM/index identity.</summary>
    /// <param name="heroId">Actually owned card identity to click.</param>
    /// <returns>Pointer delivery evidence, never an injected deployment event.</returns>
    public static string ClickDeploymentHero(int heroId)
    {
        var card = UnityEngine.Object.FindObjectsOfType<UIBattleDeploymentHero>()
            .Single(row => ((VMBattleDeploymentHero)row.GetVM()).heroId == heroId);
        var cell = card.GetComponent<FancyGridScrollViewCell>();
        var page = card.GetComponentInParent<UIBattleDeployment>();
        var vm = (VMBattleDeployment)page.GetVM();
        if (!cell || cell.Index < 0 || cell.Index >= vm.Heroes.Count || vm.Heroes[cell.Index].heroId != heroId)
            throw new InvalidOperationException("The visible virtual card does not own its current index.");

        return JsonConvert.SerializeObject(new {
            heroId, cellIndex = cell.Index, pointer = Deliver(card.GetComponent<Button>())
        });
    }

    /// <summary>Clicks only the occupied top slot representing the requested owned hero.</summary>
    /// <param name="heroId">Actual identity displayed in an occupied slot.</param>
    /// <returns>Real RemoveClick pointer evidence.</returns>
    public static string ClickDeploymentRemove(int heroId)
    {
        var slot = UnityEngine.Object.FindObjectsOfType<UIBattleDeploymentSlot>()
            .Single(row => ((VMBattleDeploymentSlot)row.GetVM()).heroId == heroId);
        var button = slot.GetComponentsInChildren<Button>().Single(control => control.name == "RemoveClick");

        return JsonConvert.SerializeObject(new { heroId, pointer = Deliver(button) });
    }

    /// <summary>Reads actual pre-departure participants, route arrivals, control ownership and model identity.</summary>
    /// <returns>Detached gathering evidence or null when the real page is absent.</returns>
    public static string Gathering()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        if (!passage)
            return "null";

        var roster = Read<FightParticipant[]>(passage, "gatheringRoster");
        var actors = Read<SkeletonAnimation[]>(passage, "marchers");
        var arrived = Read<bool[]>(passage, "arrived");
        var lanes = Read<int[]>(passage, "gatheringLanes");

        return JsonConvert.SerializeObject(new {
            ready = Read<bool>(passage, "ready"),
            departing = Read<bool>(passage, "departing"),
            departureFinished = Read<bool>(passage, "departureFinished"),
            partyActions = Read<int>(passage, "partyActions"),
            depart = ButtonObservation(Read<Button>(passage, "depart")),
            back = ButtonObservation(Read<Button>(passage, "back")),
            swap = ButtonObservation(Read<Button>(passage, "heroSwap")),
            report = Read<FightReport>(passage, "deployedReport"),
            members = roster.Select((member, index) => new {
                member.instanceId, member.ownedHeroId, member.modelId, member.slot,
                laneIndex = lanes[index], arrived = arrived[index],
                actorInstance = actors[index] ? actors[index].GetInstanceID() : 0,
                source = actors[index] ? AssetDatabase.GetAssetPath(actors[index].skeletonDataAsset) : null,
                position = actors[index] ? Vector(actors[index].transform.position) : null,
                animation = actors[index] ? actors[index].AnimationState.GetCurrent(0)?.Animation.Name : null
            })
        });
    }

    /// <summary>Clicks the real ready departure control after the native raycast check.</summary>
    /// <returns>Actual pointer evidence; does not call a departure completion callback.</returns>
    public static string ClickDeparture()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();

        return JsonConvert.SerializeObject(Deliver(Read<Button>(passage, "depart")));
    }

    /// <summary>Clicks the actual gathering Back button without invoking its cancellation callback directly.</summary>
    /// <returns>Native top-raycast pointer delivery.</returns>
    public static string ClickGatheringBack()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();

        return JsonConvert.SerializeObject(Deliver(Read<Button>(passage, "back")));
    }

    /// <summary>Clicks the actual original battle-detail toggle through its foremost graphic raycast.</summary>
    /// <returns>Native pointer evidence, without setting drawer visibility directly.</returns>
    public static string ClickMemberDetails()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();

        return JsonConvert.SerializeObject(Deliver(Read<Button>(passage, "detailToggle")));
    }

    /// <summary>Reads all original member HUD items and their owning playback HP atomically in one frame.</summary>
    /// <returns>Actual identity, artwork, HP tween, source nodes and physical bounds; no UI state is changed.</returns>
    public static string MemberHud()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        if (!passage)
            return "null";
        var cards = Read<BattleMemberHud[]>(passage, "routeMembers");
        var details = Read<GameObject[]>(passage, "routeDetails");

        return JsonConvert.SerializeObject(new {
            frame = Time.frameCount, uiTime = Time.unscaledTimeAsDouble,
            detailManual = Read<bool>(passage, "detailManual"),
            detailTime = Read<float>(passage, "detailTime"),
            toggle = ButtonObservation(Read<Button>(passage, "detailToggle")),
            details = details.Select(value => new { value.name, active = value.activeInHierarchy,
                bounds = ScreenBounds((RectTransform)value.transform) }),
            cards = cards.Select((card, index) => {
                var portrait = Read<Image>(card, "portrait");
                var label = Read<Text>(card, "memberName");
                var health = Read<Image>(card, "health");
                var title = Read<Text>(card, "healthTitle");
                return new {
                    displayLane = index / 5, slot = index % 5, card = card.GetInstanceID(),
                    occupied = Read<bool>(card, "occupied"), active = card.gameObject.activeInHierarchy,
                    instanceId = Read<int>(card, "instanceId"), ownedHeroId = Read<int>(card, "ownedHeroId"),
                    modelId = Read<int>(card, "modelId"), maximum = Read<int>(card, "maximum"),
                    observed = Read<int>(card, "observed"), previous = Read<float>(card, "previous"),
                    healthTime = Read<float>(card, "healthTime"), entranceTime = Read<float>(card, "entranceTime"),
                    alpha = Read<CanvasGroup>(card, "visibility").alpha,
                    portrait = portrait.sprite ? AssetDatabase.GetAssetPath(portrait.sprite) : null,
                    name = label.text, level = Read<Text>(card, "level").text,
                    captain = Read<GameObject>(card, "captain").activeSelf,
                    healthFill = health.fillAmount, healthTitle = title.text,
                    healthVisible = Read<RectTransform>(card, "healthRoot").gameObject.activeSelf,
                    dead = Read<GameObject>(card, "dead").activeSelf,
                    bounds = ScreenBounds((RectTransform)card.transform),
                    nameBounds = ScreenBounds(label.rectTransform),
                    textPreferredWidth = label.preferredWidth, textWidth = label.rectTransform.rect.width,
                    images = card.GetComponentsInChildren<Image>(true).Select(image => new {
                        image.name, active = image.gameObject.activeInHierarchy,
                        source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null })
                };
            }),
            rooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>().Select(room => new {
                lane = Read<FightLane>(room, "formation").id,
                health = Read<Dictionary<int, int>>(room, "alliedHealth")
            })
        });
    }

    /// <summary>Records screen-space geometry for a real current UI rectangle.</summary>
    /// <param name="rectangle">Existing authored or runtime rectangle.</param>
    /// <returns>Physical corners without changing anchors or layout.</returns>
    private static object ScreenBounds(RectTransform rectangle)
    {
        var canvas = rectangle.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var points = corners.Select(point => RectTransformUtility.WorldToScreenPoint(camera, point)).ToArray();

        return new { minimum = new[] { points.Min(point => point.x), points.Min(point => point.y) },
            maximum = new[] { points.Max(point => point.x), points.Max(point => point.y) } };
    }

    /// <summary>Clicks the actual occupied original gathering head by its frozen owned identity.</summary>
    /// <param name="heroId">Member to inspect in the current ready party.</param>
    /// <returns>Frozen lane/slot identity and the real head pointer delivery.</returns>
    public static string ClickGatheringMember(int heroId)
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var report = Read<FightReport>(passage, "deployedReport");
        var ordered = report.formation.OrderBy(lane => lane.displayOrder).ToArray();
        var positions = ordered.SelectMany((lane, index) => lane.GetMembers().Select((member, slot) =>
            new { lane = index, slot, member })).ToArray();
        var position = positions.Single(item => item.member.ownedHeroId == heroId);
        var controls = Read<Button[]>(passage, "partyControls");

        return JsonConvert.SerializeObject(new {
            heroId, position.member.instanceId, laneIndex = position.lane, slot = position.slot,
            pointer = Deliver(controls[position.lane * 5 + position.slot])
        });
    }

    /// <summary>Clicks the actual native swap button for the already selected frozen member.</summary>
    /// <returns>Selected owned identity and ordinary pointer evidence.</returns>
    public static string ClickGatheringSwap()
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();

        return JsonConvert.SerializeObject(new {
            selectedHero = Read<int>(passage, "operatedHero"),
            pointer = Deliver(Read<Button>(passage, "heroSwap"))
        });
    }

    /// <summary>Starts a bounded normal mouse gesture through HomeScene's real input and blocker checks.</summary>
    /// <param name="x">Pointer-down screen x.</param>
    /// <param name="y">Pointer-down screen y.</param>
    /// <param name="dx">Screen-space horizontal drag.</param>
    /// <param name="dy">Screen-space vertical drag.</param>
    /// <param name="seconds">At most one second of ordinary frame-driven movement.</param>
    /// <returns>Whether the real scene accepted this gesture.</returns>
    public static bool BeginWalkPointer(float x, float y, float dx, float dy, float seconds)
    {
        if (seconds <= 0 || seconds > 1f)
            throw new ArgumentOutOfRangeException(nameof(seconds));

        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var start = new Vector2(x, y);
        if (!scene || !scene.GetComponent<HomeSceneInput>().BeginPointer(start, -1))
            return false;

        gestureResult = "null";
        XCoroutine.Run(WalkPointer(scene, start, start + new Vector2(dx, dy), seconds));

        return true;
    }

    /// <summary>Reads a finite gesture's actual before/after position; no arrival is asserted.</summary>
    /// <returns>Pending null or the completed ordinary-input evidence.</returns>
    public static string WalkPointerResult()
    {
        return gestureResult;
    }

    /// <summary>Bounds an ordinary pointer drag and always releases its input.</summary>
    /// <param name="scene">Current actual Home scene.</param>
    /// <param name="start">Accepted pointer-down point.</param>
    /// <param name="end">Normal dragged point.</param>
    /// <param name="seconds">Maximum realtime duration.</param>
    /// <returns>A frame-driven finite pointer gesture.</returns>
    private static IEnumerator WalkPointer(HomeScene scene, Vector2 start, Vector2 end, float seconds)
    {
        var player = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().FindActor(4);
        var before = player.position;
        int firstFrame = Time.frameCount;
        double began = Time.realtimeSinceStartupAsDouble;
        try
        {
            while (scene && Time.realtimeSinceStartupAsDouble - began < seconds)
            {
                scene.GetComponent<HomeSceneInput>().MovePointer(end);
                yield return null;
            }
        }
        finally
        {
            if (scene)
                scene.GetComponent<HomeSceneInput>().EndPointer(end, -1);

            gestureResult = JsonConvert.SerializeObject(new {
                kind = "real HomeScene pointer input; no teleport, navigation completion or save edit",
                start = new[] { start.x, start.y }, end = new[] { end.x, end.y },
                before = Vector(before), after = Vector(player.position),
                firstFrame, finalFrame = Time.frameCount,
                elapsed = Time.realtimeSinceStartupAsDouble - began
            });
        }
    }

    /// <summary>Reads physical bounds and the foremost actual click owner.</summary>
    /// <param name="button">Real current native control.</param>
    /// <returns>Detached geometry and pointer ownership.</returns>
    private static object ButtonObservation(Button button)
    {
        if (!button)
            return null;

        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var corners = new Vector3[4];
        rectangle.GetWorldCorners(corners);
        var screen = corners.Select(corner => RectTransformUtility.WorldToScreenPoint(camera, corner)).ToArray();
        var pointer = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);

        return new {
            button.name,
            active = button.gameObject.activeInHierarchy,
            interactable = button.IsInteractable(),
            minimum = new[] { screen.Min(value => value.x), screen.Min(value => value.y) },
            maximum = new[] { screen.Max(value => value.x), screen.Max(value => value.y) },
            center = new[] { point.x, point.y },
            hitOwnsCenter = hits.Count > 0
                && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject
        };
    }

    /// <summary>Delivers only ordinary pointer events to the verified top raycast handler.</summary>
    /// <param name="button">Actual visible cell or occupied-slot button.</param>
    /// <returns>Pointer target and delivery result.</returns>
    private static object Deliver(Button button)
    {
        if (!button || !button.IsInteractable() || !button.gameObject.activeInHierarchy)
            throw new InvalidOperationException("The requested real control is unavailable.");

        var rectangle = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var point = RectTransformUtility.WorldToScreenPoint(camera, rectangle.TransformPoint(rectangle.rect.center));
        var pointer = new PointerEventData(EventSystem.current) {
            position = point, button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        bool accepted = hits.Count > 0
            && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject;
        if (accepted)
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        return new { accepted, button.name, point = new[] { point.x, point.y },
            foremost = hits.Count > 0 ? hits[0].gameObject.name : null };
    }

    /// <summary>Reads actual home, attempt, individual actors, health displays and scene resources.</summary>
    /// <returns>A detached observation; no game state is modified.</returns>
    public static string Snapshot()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? Read<FightReport>(runtime, "report") : null;
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var homeScene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var rooms = UnityEngine.Object.FindObjectsOfType<BattleLaneView>();
        var save = home.village.Snapshot();

        return JsonConvert.SerializeObject(new {
            width = Screen.width,
            height = Screen.height,
            frame = Time.frameCount,
            uiTime = Time.unscaledTimeAsDouble,
            save,
            trackedTask = tasks.GetTrackedTask()?.configuration.ID,
            tasks = tasks.GetTasks().Select(task => new { id = task.configuration.ID, task.progress,
                status = task.status.ToString() }),
            homeHud = UnityEngine.Object.FindObjectsOfType<UIHome>().Select(page => new {
                instance = page.GetInstanceID(),
                texts = page.GetComponentsInChildren<Text>(true).Select(text => new {
                    text.name, text.text, active = text.gameObject.activeInHierarchy })
            }),
            input = homeScene && homeScene.AcceptsInput(),
            attempt = report?.attemptId,
            stage = report?.stageId,
            format = report?.formatVersion,
            rule = report?.ruleVersion,
            runtime = runtime ? new {
                id = runtime.GetInstanceID(),
                ready = runtime.IsReady(),
                finished = Read<bool>(runtime, "finished"),
                assembling = Read<bool>(runtime, "assembling"),
                gathered = Read<bool>(runtime, "gathered"),
                returning = Read<bool>(runtime, "returning"),
                speed = Read<int>(runtime, "speed"),
                hasCompletionNotice = Read<FightReport>(runtime, "completionNotice") != null
            } : null,
            frozenRoster = report?.formation.Select(lane => new {
                lane.id, lane.number, lane.displayOrder,
                members = lane.GetMembers(), lane.won,
                final = lane.GetMembers().Select(member => new {
                    member.instanceId, member.ownedHeroId, health = lane.FinalHealth(member.instanceId) })
            }),
            grants = report?.grantedRewards,
            rooms = rooms.Select(Room),
            scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(index => {
                var scene = SceneManager.GetSceneAt(index);
                return new { scene.name, scene.path, scene.isLoaded, roots = scene.rootCount };
            }),
            cameras = UnityEngine.Object.FindObjectsOfType<Camera>().Select(camera => new {
                camera.name, camera.enabled, depth = camera.depth,
                target = camera.targetTexture ? camera.targetTexture.GetInstanceID() : 0 }),
            rawImages = UnityEngine.Object.FindObjectsOfType<RawImage>().Select(raw => new {
                raw.name, texture = raw.texture ? raw.texture.GetInstanceID() : 0 }),
            resources = new {
                rooms = rooms.Length,
                healthBars = UnityEngine.Object.FindObjectsOfType<BattleHealthIndicator>().Length,
                particleSystems = UnityEngine.Object.FindObjectsOfType<ParticleSystem>().Length,
                effects = UnityEngine.Object.FindObjectsOfType<BattleEffectView>().Length,
                actors = UnityEngine.Object.FindObjectsOfType<ActorShape>().Length,
                skeletons = UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>().Length
            }
        });
    }

    /// <summary>Reads actual task-reward artwork, captions and ownership during its natural playback.</summary>
    /// <returns>Current native instances and source identities without advancing or clearing the queue.</returns>
    public static string TaskRewardPresentation()
    {
        return JsonConvert.SerializeObject(UnityEngine.Object.FindObjectsOfType<UIHomeOpening>(true).Select(page => {
            var root = Read<RectTransform>(page, "rewardRoot");
            var ids = Read<int[]>(page, "rewardItemIds");
            var sprites = Read<Sprite[]>(page, "rewardSprites");

            return new {
                page = page.GetInstanceID(), active = page.gameObject.activeInHierarchy,
                covered = Read<bool>(page, "rewardsCovered"),
                pending = Read<Queue<Config.Task>>(page, "pendingRewards").Select(task => task.ID),
                playing = Read<Coroutine>(page, "rewardPlayback") != null,
                bindings = ids.Select((id, index) => new { id,
                    source = index < sprites.Length && sprites[index] ? AssetDatabase.GetAssetPath(sprites[index]) : null,
                    guid = index < sprites.Length && sprites[index]
                        ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprites[index])) : null }),
                instances = Read<List<GameObject>>(page, "rewardInstances").Where(value => value).Select(value => new {
                    instance = value.GetInstanceID(), value.name, active = value.activeInHierarchy,
                    ownedByRoot = value.transform.IsChildOf(root),
                    images = value.GetComponentsInChildren<Image>(true).Select(image => new {
                        image.name, active = image.gameObject.activeInHierarchy,
                        source = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null,
                        alpha = image.color.a, inheritedAlpha = image.canvasRenderer.GetInheritedAlpha() }),
                    texts = value.GetComponentsInChildren<Text>(true).Select(text => new {
                        text.name, text.text, active = text.gameObject.activeInHierarchy, alpha = text.color.a })
                })
            };
        }));
    }

    /// <summary>Exports the real current attempt report, or the last committed report after return.</summary>
    /// <returns>Detached report JSON; it never resolves or settles a battle.</returns>
    public static string Report()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? Read<FightReport>(runtime, "report")
            : XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot().lastFight;

        return JsonConvert.SerializeObject(report?.Capture());
    }

    /// <summary>Reads actual owned health and original-unit equipment input before entry.</summary>
    /// <returns>Independent opening inputs suitable for the external report ledger auditor.</returns>
    public static string OpeningInputs()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var village = home.village;

        return JsonConvert.SerializeObject(new {
            heroes = village.heroes.GetHeroIds().Select(id => new {
                heroId = id,
                healthPercent = village.heroes.Find(id).healthPercent,
                attributes = forge.CaptureAttributes(village, id)
            }),
            saved = village.Snapshot()
        });
    }

    /// <summary>Exports the already frozen private inputs without querying live configuration.</summary>
    /// <returns>The actual captured rules/models/plays/attributes or null outside an attempt.</returns>
    public static string FrozenInputs()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? Read<FightReport>(runtime, "report") : null;
        var inputField = typeof(FightReport).GetField("inputs", fields | BindingFlags.Public);
        var inputProperty = typeof(FightReport).GetProperty("inputs", fields | BindingFlags.Public);
        var inputs = report != null ? (inputField != null ? inputField.GetValue(report)
            : inputProperty?.GetValue(report)) : null;
        if (inputs == null)
            return "null";

        var values = new Dictionary<string, object>();
        foreach (string name in new[] { "rule", "lanes", "waves", "models", "plays", "attributes" })
            values.Add(name, inputs.GetType().GetProperty(name, fields | BindingFlags.Public)?.GetValue(inputs));

        return JsonConvert.SerializeObject(values);
    }

    /// <summary>Reads every real allied actor and current cursor in one room.</summary>
    /// <param name="room">Actual runtime room.</param>
    /// <returns>Read-only identity, model, animation, HP, mount and effect evidence.</returns>
    private static object Room(BattleLaneView room)
    {
        var lane = Read<FightLane>(room, "formation");
        var actors = Read<Dictionary<int, SkeletonAnimation>>(room, "alliedActors");
        var health = Read<Dictionary<int, int>>(room, "alliedHealth");
        var bars = Read<Dictionary<int, BattleHealthIndicator>>(room, "alliedBars");
        var positions = Read<Dictionary<int, Vector3>>(room, "alliedPositions");
        var playing = Read<FightAction>(room, "playing");
        int sourceIndex = Read<int>(room, "sourceEffectIndex");
        var hits = Read<GameObject[]>(room, "sourceHitEffects");
        var cast = Read<GameObject[]>(room, "sourceCastEffects");
        var projectiles = Read<GameObject[]>(room, "sourceProjectileEffects");

        return new {
            instance = room.GetInstanceID(),
            lane = lane?.id,
            displayOrder = lane?.displayOrder,
            progress = room.Progress(),
            encounter = room.EncounterIndex(),
            finished = room.IsFinished(),
            cursor = Read<int>(room, "cursor"),
            actionTime = Read<float>(room, "actionTime"),
            nextImpact = Read<int>(room, "nextImpact"),
            nextDamage = Read<int>(room, "nextDamage"),
            playing,
            members = actors.Select(pair => {
                var actor = pair.Value;
                var member = lane.GetMembers().Single(value => value.instanceId == pair.Key);
                var renderer = actor.GetComponent<MeshRenderer>();
                bars.TryGetValue(pair.Key, out var bar);
                return new {
                    member.instanceId, member.ownedHeroId, member.modelId, member.slot, member.equipmentIds,
                    currentHp = health[pair.Key], member.maxHealth,
                    actorInstance = actor.GetInstanceID(),
                    source = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                    sourceGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(actor.skeletonDataAsset)),
                    skeleton = actor.skeletonDataAsset.skeletonJSON.name,
                    animation = actor.AnimationState.GetCurrent(0)?.Animation.Name,
                    animationTime = actor.AnimationState.GetCurrent(0)?.TrackTime,
                    active = actor.gameObject.activeInHierarchy,
                    rendererEnabled = renderer && renderer.enabled,
                    position = Vector(actor.transform.position),
                    localPosition = Vector(actor.transform.localPosition),
                    scale = Vector(actor.transform.localScale),
                    standing = positions.TryGetValue(pair.Key, out var standing) ? Vector(standing) : null,
                    bar = bar ? new {
                        instance = bar.GetInstanceID(),
                        active = bar.gameObject.activeInHierarchy,
                        displayedHealth = Read<float>(bar, "displayedHealth"),
                        maximum = Read<int>(bar, "maximum"),
                        fill = Read<Image>(bar, "health").fillAmount,
                        opacity = Read<CanvasGroup>(bar, "opacity").alpha,
                        inheritedOpacity = Read<Image>(bar, "health").canvasRenderer.GetInheritedAlpha(),
                        screenPosition = Vector(bar.transform.position),
                        attached = Read<bool>(bar, "attached")
                    } : null
                };
            }),
            sourceEffects = sourceIndex >= 0 ? new {
                index = sourceIndex,
                cast = cast[sourceIndex] ? AssetDatabase.GetAssetPath(cast[sourceIndex]) : null,
                hit = hits[sourceIndex] ? AssetDatabase.GetAssetPath(hits[sourceIndex]) : null,
                projectile = projectiles[sourceIndex] ? AssetDatabase.GetAssetPath(projectiles[sourceIndex]) : null
            } : null,
            liveEffects = Read<List<BattleEffectView>>(room, "liveEffects").Where(effect => effect).Select(effect => new {
                effect.name,
                position = Vector(effect.transform.position),
                rotation = Vector(effect.transform.eulerAngles),
                elapsed = Read<float>(effect, "elapsed"),
                lifetime = Read<float>(effect, "lifetime"),
                particles = effect.GetComponentsInChildren<ParticleSystem>(true).Select(particle => new {
                    particle.name, particle.time, particle.isPlaying, particle.particleCount, loop = particle.main.loop
                })
            })
        };
    }

    /// <summary>Reads the exact current private field or fails loudly instead of substituting data.</summary>
    /// <typeparam name="T">Actual field type.</typeparam>
    /// <param name="owner">Actual runtime object.</param>
    /// <param name="name">Recorded source field name.</param>
    /// <returns>The existing field value.</returns>
    private static T Read<T>(object owner, string name)
    {
        var field = owner.GetType().GetField(name, fields);
        if (field == null)
            throw new InvalidOperationException("Independent observer field changed: " + owner.GetType().Name + "." + name);

        return (T)field.GetValue(owner);
    }

    /// <summary>Detaches a vector into explicit numeric components.</summary>
    /// <param name="value">Actual current vector.</param>
    /// <returns>Plain numeric coordinates.</returns>
    private static float[] Vector(Vector3 value)
    {
        return new[] { value.x, value.y, value.z };
    }
}
