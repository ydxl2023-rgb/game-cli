using System;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Connects skill learning and explicit staff casting to fire tasks.</summary>
public sealed partial class HomeWorld
{
    /// <summary>Queue a learned area skill at a fixed world position.</summary>
    /// <param name="skillId">Learned point skill identity.</param>
    /// <param name="point">Area center, independent of any actor or building.</param>
    /// <returns>Whether the manual cast was queued.</returns>
    public bool RequestSkillAtPoint(int skillId, Vector3 point)
    {
        if (HomeEnvironmentSkill.Read(skillId) == null)
            return false;

        return RequestLearnedSkill(skillId, point);
    }

    /// <summary>Resolve the active equipped controller into a logical weapon form.</summary>
    /// <returns>Current weapon class.</returns>
    private SkillCastCondition GetWeaponCondition()
    {
        return GetWeaponCondition(weaponPreviews[weaponIndex]);
    }

    /// <summary>Translate authored controller names at the presentation boundary.</summary>
    /// <param name="preview">Configured weapon appearance.</param>
    /// <returns>Logical weapon class used by skill conditions.</returns>
    private static SkillCastCondition GetWeaponCondition(HomeWeaponPreview preview)
    {
        return WorldEventConfiguration.ResolveWeaponCondition(preview.avatar.overrideController);
    }

    /// <summary>Synchronize the current fire objective from committed tasks.</summary>
    private void RefreshFireTask()
    {
        presentation?.RefreshFireEffects();
        if (logic == null)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        int facilityId = 0;
        int skillId = 0;
        var point = F64Vector3D.Zero;
        if (task != null && master.tasks.GetStatus(task.taskId) == TaskStatus.Active
            && Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire")
        {
            var parameters = TaskParameters.Read(task.taskId);
            facilityId = parameters.useBucket ? 0 : parameters.facilityId;
            skillId = parameters.skillId;
            var center = presentation.GetFirePosition(parameters.facilityId);
            point = new F64Vector3D(ToFixed(center.x), ToFixed(center.y), ToFixed(center.z));
        }

        logic.SetFireTarget(facilityId, skillId, point);
    }

    /// <summary>Request persistent completion after the fixed-time area check succeeds.</summary>
    /// <param name="facilityId">Fire covered by the area.</param>
    /// <param name="skillId">Completed skill.</param>
    /// <param name="duration">Completed logical channel.</param>
    private void OnFireExtinguished(int facilityId, int skillId, f64 duration)
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task == null || Config.Excel.taskConfig[task.taskId].Condition != "ExtinguishFire")
            return;

        XPluginUtility.FireEvent(new TaskInteractRequested
        {
            taskId = task.taskId,
            facilityId = facilityId,
            skillId = skillId,
            durationRaw = duration.Raw,
            xRaw = logic.position.X.Raw,
            zRaw = logic.position.Z.Raw
        });
    }

    /// <summary>Pour the carried water only while standing at the current fire.</summary>
    private bool DouseFire(int facilityId, MasterEntity master)
    {
        if (facilityId != objective.facilityId || !CanUsePrompt()
            || !IsNearFacility(Config.Excel.facilityConfig[facilityId]))
            return false;

        if (master.GetResourceValue(farmRules.waterId) == 0)
            return VisitWell(master);

        StopMove();
        pouringTask = storyId;
        var position = logic.position;
        BeginWater(fireStop, new Vector3(position.X.Float, 0f, position.Z.Float),
            presentation.FireSplashPoint(facilityId));

        return true;
    }

    /// <summary>Switch explicitly to a staff, then let the player cast at the building.</summary>
    /// <param name="facilityId">Current fire target.</param>
    /// <returns>Whether the requested action was accepted.</returns>
    private bool CastAtFire(int facilityId)
    {
        if (weaponLoading != null)
            return false;

        if (GetWeaponCondition() != SkillCastCondition.Staff)
        {
            requestedWeaponIndex = Enumerable.Range(0, weaponPreviews.Count)
                .First(index => GetWeaponCondition(weaponPreviews[index]) == SkillCastCondition.Staff);
            weaponLoading = presentation.LoadAppearance(weaponPreviews[requestedWeaponIndex].avatar,
                OnWeaponLoaded, OnWeaponLoadFailed);

            return true;
        }

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        var parameters = TaskParameters.Read(task.taskId);
        if (parameters.facilityId != facilityId || !IsNearFacility(Config.Excel.facilityConfig[facilityId]))
            return false;

        RefreshFireTask();

        return RequestSkillAtPoint(parameters.skillId, presentation.GetFirePosition(facilityId));
    }

    /// <summary>Project the keyboard cast onto the ground beneath the pointer.</summary>
    /// <param name="skillId">Requested point skill.</param>
    /// <returns>Whether a ground cast was queued.</returns>
    private bool RequestSkillAtPointer(int skillId)
    {
        var plane = new Plane(Vector3.up, new Vector3(0f, sampleHeight, 0f));
        var ray = cameraView.ScreenPointToRay(Input.mousePosition);

        return plane.Raycast(ray, out var distance) && RequestSkillAtPoint(skillId, ray.GetPoint(distance));
    }

    /// <summary>Install and queue a persistent skill independently of the weapon preview catalog.</summary>
    /// <param name="skillId">Learned skill identity.</param>
    /// <param name="point">Fixed world-space cast center.</param>
    /// <returns>Whether the manual input accepted it.</returns>
    private bool RequestLearnedSkill(int skillId, Vector3 point)
    {
        if (weaponLoading != null || previousInput is not AIMaster)
            return false;

        if (!hero.TryGetSkill(skillId, out var learned) || learned.level <= 0)
        {
            OnSkillRequested(skillId, SkillCastResult.NotLearned);

            return false;
        }

        var world = inputWorld;
        var level = learned.level;
        var target = new F64Vector3D(ToFixed(point.x), ToFixed(point.y), ToFixed(point.z));
        battleThread.SendInput(() => world.RequestManualSkill(skillId, level, target));

        return true;
    }
}
