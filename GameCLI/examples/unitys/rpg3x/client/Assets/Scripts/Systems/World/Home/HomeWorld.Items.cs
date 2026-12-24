using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Use a consumable's skill without learning or equipping it.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Dedicated approach for rescue and the follow-up conversation.</summary>
    private TaskParameters rescuePoint;

    /// <summary>Prevent the same speaker from repeating the introductory bubble.</summary>
    private bool speechShown;

    /// <summary>Use a configured item on a guest who needs its skill.</summary>
    public bool UseItem(int itemId, int guestId)
    {
        if (state != PlayWorldState.Fight || activity?.useItemId != itemId || guestId != storyId
            || requestedRepair != 0 || logic.actor.currentSkillExecution != null
            || !ItemUtility.TryGetSkill(itemId, out int skillId))
            return false;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        if (master.GetResourceValue(itemId) < 1)
            return ShowTaskFeedback(CommonText.GetLegacy(Config.Excel.itemConfig[itemId].Name) + "不足");

        if (!IsNearFacility(Config.Excel.facilityConfig[activity.facilityId]))
            return GuideTask(guestId);

        var point = presentation.PatientPosition(guestId);
        var target = F64Vector3D.FromFloat(point.x, 0f, point.z);
        var world = inputWorld;
        battleThread.SendInput(() => world.RequestItemSkill(itemId, skillId, target));

        return true;
    }

    /// <summary>Only the successful logical hit may request consumption and rescue settlement.</summary>
    private void OnItemSkillHit(int itemId, int skillId, f64 duration, F64Vector3D source, F64Vector3D target)
    {
        if (activity?.useItemId != itemId || activity.rescueTaskId != storyId
            || target.X != f64.FromFloat(activity.patientX) || target.Z != f64.FromFloat(activity.patientZ))
            return;

        requestedRepair = activity.facilityId;
        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            taskId = storyId,
            facilityId = activity.facilityId,
            itemId = itemId,
            skillId = skillId,
            durationRaw = duration.Raw,
            xRaw = source.X.Raw,
            zRaw = source.Z.Raw
        });
    }
}
