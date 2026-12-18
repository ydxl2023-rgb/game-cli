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

    /// <summary>Latest synchronized chief location.</summary>
    private Vector3 chiefGround;

    /// <summary>Player revision used for the collection objective lookup.</summary>
    private long woodRevision = -1;

    /// <summary>Collection availability until the next player update.</summary>
    private TaskStatus woodStatus;

    /// <summary>Early gathering is separate from the evening ignition gate.</summary>
    private bool collectingRepairWood;

    /// <summary>Space consecutive board flights apart.</summary>
    private float nextBoardPickup;

    /// <summary>Last sampled whole fuel amount for threshold notices.</summary>
    private int previousFuel;

    /// <summary>Prepare the visual pickup pool and request the persisted seed.</summary>
    /// <param name="hud">Current Home UI.</param>
    public void InstallCampfire(UIHome hud)
    {
        fireRules = CampfireRules.Load();
        presentation.PrepareCampfire(hud, fireRules, () => fuelRequested = true);
        presentation.ShowHerb(activity?.pickupRadius > 0 ? activity : null);
    }

    /// <summary>Accept a single committed state and animate only the confirmed change.</summary>
    /// <param name="code">Server result.</param>
    /// <param name="data">Stored supply and fuel snapshot.</param>
    /// <returns>Whether the operation was accepted.</returns>
    public bool ReceiveCampfire(int code, CampfireData data)
    {
        firePending = false;
        if (code != 0 || data == null || isClosing || isClosed)
            return false;

        if (data.action == CampfireAction.Ignite && hearth != null && data.version <= hearth.version)
            return false;

        hearth = data;
        if (!string.IsNullOrEmpty(data.error))
        {
            ShowTaskFeedback(data.error);

            return false;
        }

        if (data.action == CampfireAction.Pickup)
        {
            nextBoardPickup = Time.time + HomeDisplayWorld.flightTime;
            var point = fireRules.points[data.slot];
            presentation.FlyItem(new Vector3(point.x, 0.4f, point.z), chiefGround, true, fireRules.resource);
        }
        else if (data.action == CampfireAction.Ignite || data.action == CampfireAction.AddFuel)
        {
            presentation.FlyItem(chiefGround + Vector3.up * 1.15f, presentation.fireCenter, false, fireRules.resource);
            if (data.action == CampfireAction.Ignite && fireRules.raidGroupId != 0)
                StartRaid(fireRules.raidGroupId, "火光引来了怪物，快守住小镇！");
        }

        return true;
    }

    /// <summary>Start a configured invasion on the battle thread.</summary>
    /// <param name="group">Spawn group key.</param>
    /// <param name="message">Notice after successful deployment.</param>
    private void StartRaid(int group, string message)
    {
        var world = inputWorld;
        var runner = battleThread;

        runner.SendInput(() =>
        {
            if (world.SpawnInvasion(group))
                runner.Dispatch(() => ShowTaskFeedback(message));
        });
    }

    /// <summary>Route to the closest unclaimed pickup rather than the mill building.</summary>
    /// <returns>Whether a route or notice was issued.</returns>
    private bool GuideWood()
    {
        int index = ClosestBoard(out _);
        if (index < 0)
            return ShowTaskFeedback("木板将在清晨补充。");

        var point = fireRules.points[index];

        return RequestMove(new Vector3(point.x, 0f, point.z));
    }

    /// <summary>Approach the walkable side of the fire ring.</summary>
    /// <returns>Whether the player can interact or move.</returns>
    private bool GuideFire()
    {
        if (fireRules == null)
            return false;

        if (NearFire())
            return ShowTaskFeedback("点击火堆上方的按钮投入木材。");

        return RequestMove(new Vector3(fireRules.x, 0f, fireRules.z));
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
            collectingRepairWood = master.tasks.GetStatus(fireRules.repairCollectId) != TaskStatus.Locked;
            woodRevision = master.revision;
        }

        bool enabled = woodStatus == TaskStatus.Claimed;
        bool alive = logic.TryFindActor(fireRules.buildingId, out var building)
            && building.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        bool available = !menuVisible && departure == null
            && logic.actor.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero;
        int fuel = (fireRules.Remaining(hearth, minute) + 59) / 60;
        bool lit = alive && fireRules.Burning(hearth, minute);
        bool interact = available && enabled && alive && NearFire();
        int mask = enabled || collectingRepairWood || woodStatus == TaskStatus.Active ? hearth.boards : 0;
        presentation.SetCampfire(mask, fuel, lit, interact, firePending);
        if (lit && previousFuel > fireRules.warning && fuel <= fireRules.warning)
            ShowTaskFeedback("火堆燃料不足，请及时添柴。");
        else if (alive && previousFuel > 0 && fuel == 0)
            ShowTaskFeedback("火堆已熄灭，投入木材重新点燃。");

        previousFuel = fuel;
        if (firePending)
            return;

        bool clicked = fuelRequested;
        fuelRequested = false;
        if (!alive && hearth.fuel != 0)
            SendCampfire(CampfireAction.Destroyed, minute);
        else if (interact && clicked)
            SendCampfire(lit ? CampfireAction.AddFuel : CampfireAction.Ignite, minute);
        else if (available && mask != 0 && Time.time >= nextBoardPickup)
        {
            int slot = ClosestBoard(out float distance);
            if (slot >= 0 && distance <= fireRules.pickupRadius * fireRules.pickupRadius)
                SendCampfire(CampfireAction.Pickup, minute, slot);
        }
    }

    /// <summary>Queue an authenticated operation without referencing live actors from the server.</summary>
    /// <param name="action">Desired operation.</param>
    /// <param name="minute">Completed world minute.</param>
    /// <param name="slot">Optional board slot.</param>
    private void SendCampfire(CampfireAction action, long minute, int slot = 0)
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
            slot = slot
        });
    }
}
