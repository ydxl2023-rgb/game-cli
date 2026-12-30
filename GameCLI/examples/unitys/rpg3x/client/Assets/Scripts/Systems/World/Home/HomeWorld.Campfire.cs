using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Entity;
using UnityEngine;

/// <summary>Sample survival interactions only when a completed Home step is available.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Authoritative shared survival settings.</summary>
    private CampfireRules fireRules;

    /// <summary>Latest committed fuel and daily supply.</summary>
    private CampfireData hearth;

    /// <summary>One serialized interaction at a time.</summary>
    private bool firePending;

    /// <summary>Consume the on-screen button at the next synchronization point.</summary>
    private bool fuelRequested;

    /// <summary>Combat blocks ignition, but an existing fire can still be fed.</summary>
    private bool ignitionBlocked;

    /// <summary>Latest synchronized chief location.</summary>
    private Vector3 chiefGround;

    /// <summary>Player revision used for the collection objective lookup.</summary>
    private long woodRevision = -1;

    /// <summary>Collection availability until the next player update.</summary>
    private TaskStatus woodStatus;

    /// <summary>Current inventory used to guide unpaid repairs.</summary>
    private long woodBalance;

    /// <summary>Player intent survives short interruptions and depleted trees.</summary>
    private bool loggingRequested;
    private int nextTree = -1;
    private f64 nextTreeCheck;

    private bool partnerCutting;
    private int partnerActor;
    private int partnerHero;
    private int partnerRecruit;
    private int partnerSite = -1;
    private f64 partnerStarted;

    /// <summary>Route a recruited helper as soon as the mayor chooses the grove.</summary>
    private void InviteLogger(int chiefSite)
    {
        int recruit = objective?.helperRecruitId ?? 0;
        if (!recruits.TryGetValue(recruit, out int heroId) || !logic.TryGetDefender(heroId, out var unit)
            || partnerSite >= 0)
            return;

        var origin = TreePoint(chiefSite);
        int site = -1;
        float best = float.MaxValue;
        for (int i = 0; i < fireRules.logging.sites.Length; i++)
        {
            if (i == chiefSite || !grove.Available(i))
                continue;

            float distance = (TreePoint(i) - origin).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                site = i;
            }
        }

        if (site < 0)
            return;

        grove.partner = site;
        partnerHero = heroId;
        partnerRecruit = recruit;
        partnerActor = unit.actorId;
        partnerSite = site;
        logic.AssignLogging(partnerActor, site);
    }

    private void EndPartnerCut()
    {
        if (!partnerCutting)
            return;

        presentation.lumberMill.StopPartner();
        partnerCutting = false;
        if (civilians.TryGetValue(partnerHero, out var person))
            person.animator = null;
    }

    private void ReleaseLogger()
    {
        EndPartnerCut();
        if (partnerSite >= 0)
        {
            logic.AssignLogging(partnerActor, -1);
            grove.partner = partnerSite = -1;
        }
    }

    /// <summary>Credit a second log only after the companion completes a full cycle in range.</summary>
    private bool SamplePartner()
    {
        if (partnerSite < 0 || !logic.TryGetDefender(partnerHero, out var unit)
            || logic.NeedsWeapon(unit) || !presentation.TryGetView(unit.actorId, out var view)
            || (view.position - TreePoint(partnerSite)).sqrMagnitude > 1f)
        {
            EndPartnerCut();
            return false;
        }

        if (!partnerCutting)
        {
            partnerCutting = true;
            partnerStarted = logic.clock.elapsedSeconds;
            presentation.lumberMill.StartPartner(view, partnerSite);
        }

        float swings = (logic.clock.elapsedSeconds - partnerStarted).Float / fireRules.logging.secondsPerSwing;
        presentation.lumberMill.PartnerSwing(swings);
        return swings >= fireRules.logging.swings;
    }


    private HomeGrove grove;

    private Vector3 TreePoint(int slot)
    {
        var site = fireRules.logging.sites[slot];
        return new Vector3(site.x, 0f, site.z);
    }

    /// <summary>Tree being worked, or minus one when idle.</summary>
    private int cutting = -1;

    /// <summary>Simulation time at the first swing.</summary>
    private f64 cutStarted;

    /// <summary>Space consecutive board flights apart.</summary>
    private float nextBoardPickup;

    /// <summary>Last sampled whole fuel amount for threshold notices.</summary>
    private int previousFuel;

    /// <summary>Prepare the visual pickup pool and request the persisted seed.</summary>
    /// <param name="hud">Current Home UI.</param>
    public void InstallCampfire(UIHome hud)
    {
        fireRules = CampfireRules.Load();
        DispatchEarlyLetter(XEntityManager.GetSingleton().QueryEntity<MasterEntity>().tasks.GetCurrentTask());
        taskGuide = new HomeTaskGuide(actorView.parent);
        presentation.PrepareCampfire(hud, fireRules, () => fuelRequested = true);
        pendingLoot = XEntityManager.GetSingleton().QueryEntity<MasterEntity>().homeWorld?.groundLoot;
        presentation.ShowPickup(storyId, activity);
    }

    /// <summary>Accept a single committed state and animate only the confirmed change.</summary>
    /// <param name="code">Server result.</param>
    /// <param name="data">Stored supply and fuel snapshot.</param>
    /// <returns>Whether the operation was accepted.</returns>
    public bool ReceiveCampfire(int code, CampfireData data)
    {
        firePending = false;
        if (isClosing || isClosed)
            return false;

        if (code != 0 || data == null)
        {
            StopLogging();

            return false;
        }

        if (data.action == CampfireAction.Ignite && hearth != null && data.version <= hearth.version)
            return false;

        if (data.action == CampfireAction.Ignite || data.action == CampfireAction.AddFuel)
            checkpointHour = -1;

        hearth = data;
        var simulation = logic;
        var snapshot = new CampfireData { minute = data.minute, fuel = data.fuel, lit = data.lit };
        battleThread.SendInput(() => simulation.SyncHearth(snapshot));
        if (!string.IsNullOrEmpty(data.error))
        {
            StopLogging();
            ShowTaskFeedback(data.error);

            return false;
        }

        if (data.action == CampfireAction.PickSeed)
        {
            var rule = fireRules.logging;
            ShowTaskFeedback(CommonText.GetLegacy(Config.Excel.itemConfig[rule.seedId].Name) + " ×" + rule.seedCount);
        }
        else if (data.action == CampfireAction.ChopWood)
            presentation.DropTimber(data.slot, chiefGround);
        else if (data.action == CampfireAction.Pickup)
        {
            nextBoardPickup = Time.time + HomeDisplayWorld.flightTime;
            var point = fireRules.points[data.slot];
            presentation.FlyItem(new Vector3(point.x, 0.4f, point.z), chiefGround, true, fireRules.resource);
        }
        else if (data.action == CampfireAction.Ignite || data.action == CampfireAction.AddFuel)
        {
            presentation.FlyItem(chiefGround + Vector3.up * 1.15f, presentation.fireCenter, false, fireRules.resource);
            if (data.action == CampfireAction.Ignite && fireRules.raidGroupId != 0)
                StartRaid(fireRules.raidGroupId, fireRules.raidMessage);
        }

        return true;
    }

    /// <summary>Start a configured invasion on the battle thread.</summary>
    /// <param name="group">Spawn group key.</param>
    /// <param name="message">Notice after successful deployment.</param>
    private void StartRaid(int group, string message, int taskId = 0)
    {
        // Active story defenses are rechecked by AdvanceStory after the party returns.
        if (departure != null)
            return;

        var world = inputWorld;
        var runner = battleThread;

        runner.SendInput(() =>
        {
            if (world.SpawnInvasion(group, taskId) && !string.IsNullOrEmpty(message))
                runner.Dispatch(() => ShowTaskFeedback(message));
        });
    }

    /// <summary>Use the same range as the server.</summary>
    /// <returns>Whether the chief is in reach.</returns>
    private bool NearFire()
    {
        float x = chiefGround.x - fireRules.x;
        float z = chiefGround.z - fireRules.z;

        return x * x + z * z <= fireRules.radius * fireRules.radius;
    }

    /// <summary>Resolve a board by its persistent location bit.</summary>
    /// <param name="best">Squared distance to nearest board.</param>
    /// <returns>Slot index, or minus one.</returns>
    private int ClosestBoard(out float best)
    {
        best = float.MaxValue;
        int index = -1;
        if (hearth == null)
            return index;

        for (int i = 0; i < fireRules.points.Length; i++)
        {
            if ((hearth.boards & (1 << i)) == 0)
                continue;

            var point = fireRules.points[i];
            float x = point.x - chiefGround.x;
            float z = point.z - chiefGround.z;
            float distance = x * x + z * z;
            if (distance < best)
            {
                best = distance;
                index = i;
            }
        }

        return index;
    }

    /// <summary>Use logical time for fuel and the completed actor sample for proximity.</summary>
    private void UpdateCampfire()
    {
        if (fireRules == null)
            return;

        long minute = logic.clock.time.totalMinutes;
        chiefGround = new Vector3(logic.position.X.Float, 0f, logic.position.Z.Float);
        if (hearth == null || fireRules.Day(minute) > fireRules.Day(hearth.minute))
        {
            if (!firePending)
                SendCampfire(CampfireAction.Sync, minute);

            return;
        }

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (woodRevision != master.revision)
        {
            woodStatus = master.tasks.GetStatus(fireRules.collectId);
            woodRevision = master.revision;
        }

        woodBalance = master.GetResourceValue(fireRules.resource);
        bool enabled = woodStatus == TaskStatus.Claimed;
        bool alive = logic.TryFindActor(fireRules.buildingId, out var building)
            && building.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        bool available = !menuVisible && departure == null
            && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        int fuel = (fireRules.Remaining(hearth, minute) + 59) / 60;
        bool lit = alive && fireRules.Burning(hearth, minute);
        ignitionBlocked = !lit && logic.chiefInRange;
        bool canFuel = !lit || fuel + fireRules.refill * fireRules.perWood <= fireRules.capacity;
        bool interact = available && enabled && alive && canFuel && NearFire() && !ignitionBlocked;
        bool collecting = objective != null && (objective.guide == "Board" || objective.shortageGuide == "Board")
            && TaskGuideKind() == "Board";
        if (!collecting && woodBalance < fireRules.repairWood)
            collecting = logic.NeedsRepairWood(fireRules.buildingId);
        presentation.SetCampfire(hearth.boards, fuel, lit, interact, firePending, collecting);
        UpdateLogging(available, !logic.chiefInRange && !joystick.pressed && !keyboardMoving
            && weaponLoading == null && logic.actor.currentSkillExecution == null, minute);
        if (lit && previousFuel > fireRules.warning && fuel <= fireRules.warning)
            ShowTaskFeedback("火堆燃料不足，请及时添柴。");
        else if (alive && previousFuel > 0 && fuel == 0 && logic.clock.time.phase != WorldDayPhase.Day)
            ShowTaskFeedback("火堆已熄灭，投入木材重新点燃。");

        if (previousFuel > fireRules.warning && fuel <= fireRules.warning || previousFuel > 0 && fuel == 0)
            checkpointHour = -1;

        previousFuel = fuel;
        bool clicked = fuelRequested;
        fuelRequested = false;

        if (firePending)
            return;

        if (!alive && hearth.fuel != 0)
            SendCampfire(CampfireAction.Destroyed, minute);
        else if (interact && clicked)
            SendCampfire(lit ? CampfireAction.AddFuel : CampfireAction.Ignite, minute);
        else if (collecting && available && cutting < 0 && Time.time >= nextBoardPickup)
        {
            if (hearth.boards == 0)
            {
                nextBoardPickup = Time.time + 1f;
                SendCampfire(CampfireAction.Sync, minute);

                return;
            }

            int slot = ClosestBoard(out float distance);
            if (slot >= 0 && distance <= fireRules.pickupRadius * fireRules.pickupRadius)
            {
                nextBoardPickup = Time.time + HomeDisplayWorld.flightTime;
                SendCampfire(CampfireAction.Pickup, minute, slot);
            }
        }
    }

    private bool InTreeReach(int slot)
    {
        var rule = fireRules.logging;

        return rule.sites[slot].InReach(chiefGround.x, chiefGround.z, rule.reach);
    }

    /// <summary>Use the same harvest sites for navigation, interaction and settlement.</summary>
    /// <param name="slot">Nearest authored location.</param>
    /// <returns>Standing position beside the trunk.</returns>
    private Vector3 NearestTree(out int slot)
    {
        var sites = fireRules.logging.sites;
        float best = float.MaxValue;
        bool inReach = false;
        var point = Vector3.zero;
        slot = -1;
        for (int i = 0; i < sites.Length; i++)
        {
            if (grove == null || (i == cutting ? grove.Empty(i) : !grove.Available(i)))
                continue;

            var location = TreePoint(i);
            var site = sites[i];
            float dx = chiefGround.x - site.trunkX;
            float dz = chiefGround.z - site.trunkZ;
            float distance = dx * dx + dz * dz;
            bool near = InTreeReach(i);

            if (near == inReach ? distance < best : near)
            {
                inReach = near;
                best = distance;
                point = location;
                slot = i;
            }
        }

        return point;
    }

    /// <summary>Count swings on the completed battle clock and cancel when the chief moves.</summary>
    /// <param name="available">Can the chief work this tick?</param>
    /// <param name="canSwing">The actor is free to use the axe.</param>
    /// <param name="minute">Current world minute.</param>
    private void UpdateLogging(bool available, bool canSwing, long minute)
    {
        if (grove == null)
        {
            grove = new HomeGrove(fireRules.logging.sites);
            logic.lumberjack.grove = grove;
        }

        grove.Merge(hearth.trees);
        logic.SyncTrees(grove);
        int seed = presentation.lumberMill.ground.Update(grove, chiefGround, !firePending && available);
        if (seed >= 0)
            SendCampfire(CampfireAction.PickSeed, minute, seed);

        if (partnerSite >= 0 && (objective?.helperRecruitId != partnerRecruit || grove.Empty(partnerSite)))
            ReleaseLogger();

        var rule = fireRules.logging;
        if (loggingRequested && (departure != null || logic.actor.GetPropertyValue((int)UnitProperty.Hp) <= f64.Zero))
            StopLogging();

        if (cutting >= 0 && (!canSwing || grove.Empty(cutting) || !InTreeReach(cutting)))
            ReleaseTree();

        int slot = -1;
        var point = Vector3.zero;
        if (available && !logic.chiefInRange && cutting < 0)
        {
            NearestTree(out slot);
            if (slot >= 0 && InTreeReach(slot))
            {
                var tree = rule.sites[slot];
                point = new Vector3(tree.trunkX, 0f, tree.trunkZ);
            }
            else
                slot = -1;
        }

        if (presentation.ShowHarvest("ChopWood", slot >= 0 && canHarvest ? point : null, 135f))
        {
            CancelTaskRoute();
            loggingRequested = true;
        }

        if (loggingRequested && cutting < 0 && available && canSwing)
        {
            if (slot < 0)
            {
                ApproachNextTree();
                return;
            }

            StopMove();
            nextTree = -1;
            grove.chief = cutting = slot;
            cutStarted = logic.clock.elapsedSeconds;
            presentation.lumberMill.StartCut(actorView, slot, point - chiefGround);
        }

        if (cutting >= 0)
        {
            if (partnerSite < 0 && objective?.helperRecruitId > 0)
                InviteLogger(cutting);

            bool helped = SamplePartner();
            float swing = (logic.clock.elapsedSeconds - cutStarted).Float / rule.secondsPerSwing;
            if (swing >= rule.swings && !firePending)
            {
                cutStarted = logic.clock.elapsedSeconds;
                swing = 0f;
                if (helped)
                    partnerStarted = logic.clock.elapsedSeconds;

                SendCampfire(CampfireAction.ChopWood, minute, cutting, helped);
            }

            presentation.lumberMill.Swing(swing);
        }
    }

    /// <summary>Continue at a reachable free stand after a tree runs out.</summary>
    private void ApproachNextTree()
    {
        var now = logic.clock.elapsedSeconds;
        if (nextTree >= 0 && grove.Available(nextTree) && now < nextTreeCheck)
            return;

        nextTree = logic.FindTimberStand(grove);
        if (nextTree < 0 || !QueueMove(TreePoint(nextTree), fireRules.logging.reach))
        {
            StopLogging();
            ShowTaskFeedback("暂时没有可到达的空闲树木。");

            return;
        }

        nextTreeCheck = now + f64.FromInt(2);
    }

    /// <summary>Explicit movement or a task click ends the whole harvesting session.</summary>
    internal void StopLogging()
    {
        if (nextTree >= 0 && inputWorld != null)
            StopMove();

        nextTree = -1;
        loggingRequested = false;
        ReleaseTree();
    }

    private void ReleaseTree()
    {
        ReleaseLogger();
        if (cutting >= 0)
        {
            grove.chief = cutting = -1;
            presentation.lumberMill.StopCut();
        }
    }

    /// <summary>Queue an authenticated operation without referencing live actors from the server.</summary>
    /// <param name="action">Desired operation.</param>
    /// <param name="minute">Completed world minute.</param>
    /// <param name="slot">Optional board slot.</param>
    private void SendCampfire(CampfireAction action, long minute, int slot = 0, bool helped = false)
    {
        firePending = true;
        var login = XEntityManager.GetSingleton().QueryEntity<LoginEntity>();

        Rpc.Campfire(new ReqCampfire
        {
            sessionToken = login.sessionToken,
            action = action,
            version = hearth?.version ?? 0,
            minute = minute,
            x = chiefGround.x,
            z = chiefGround.z,
            helperSlot = helped ? partnerSite : -1,
            helperId = helped ? partnerHero : 0,
            slot = slot
        });
    }
}
