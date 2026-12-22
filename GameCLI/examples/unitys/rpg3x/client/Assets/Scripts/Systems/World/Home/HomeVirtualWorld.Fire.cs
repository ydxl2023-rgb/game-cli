using System;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;

/// <summary>Fixed-time environmental skill targeting and fire completion.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>Optional ground point queued by an explicit skill action.</summary>
    private F64Vector3D? environmentTarget;

    /// <summary>Validated center for the next accepted cast.</summary>
    private F64Vector3D preparedEnvironmentCenter;

    /// <summary>Captured area center for the active channel.</summary>
    private F64Vector3D environmentCenter;

    /// <summary>Active environmental skill; cleared on interruption and completion.</summary>
    private SkillExecution environmentExecution;

    /// <summary>Task target captured when the channel begins.</summary>
    private int channelFacility;

    /// <summary>Current tutorial fire, or zero when no fire objective is active.</summary>
    private int fireFacility;

    /// <summary>Configured fire center captured from scene bindings.</summary>
    private F64Vector3D firePosition;

    /// <summary>Required extinguishing skill.</summary>
    private int fireSkill;

    /// <summary>Presentation notification emitted from a fixed-time skill start.</summary>
    public event Action<int, F64Vector3D> environmentStarted;

    /// <summary>Presentation notification emitted when a channel ends.</summary>
    public event Action<bool> environmentEnded;

    /// <summary>Successful logical area interaction, independent of particles.</summary>
    public event Action<int, int, f64> fireExtinguished;

    /// <summary>Consumable bound to the manual request until it ends or is rejected.</summary>
    private int castingItem;

    /// <summary>Consumable skill completed on a fixed-time hit.</summary>
    public event Action<int, int, f64, F64Vector3D, F64Vector3D> itemSkillHit;

    /// <summary>Cast a point consumable without granting the hero a permanent rank.</summary>
    public void RequestItemSkill(int itemId, int skillId, F64Vector3D point)
    {
        if (castingItem != 0 || actor.currentSkillExecution != null || EnvironmentSkill(skillId) == null
            || actor.input is not AIMaster manual || !SetEnvironmentTarget(skillId, point))
        {
            skillRequested?.Invoke(skillId, SkillCastResult.Unavailable);

            return;
        }

        var skill = CreateSkill(skillId, 1);
        if (skill == null || actor.TryGetSkill(skillId, out _))
        {
            environmentTarget = null;
            skillRequested?.Invoke(skillId, SkillCastResult.Unavailable);

            return;
        }

        castingItem = itemId;
        actor.AddSkill(skill);
        StopMove();
        manual.RequestSkill(skillId);
    }

    /// <summary>Remove a temporary rank on completion, interruption or failed activation.</summary>
    private void ReleaseItemSkill(int skillId)
    {
        if (castingItem == 0)
            return;

        // Shutdown can interrupt the cast after removing its owner.
        actor?.RemoveSkill(skillId);
        castingItem = 0;
    }

    /// <summary>Resolve a prepared environmental skill without reading client tables.</summary>
    /// <param name="id">Skill configuration identity.</param>
    /// <returns>Optional environmental operation.</returns>
    private HomeEnvironmentSkill EnvironmentSkill(int id)
    {
        ((PartyVirtualWorldConfigure)configure).environmentSkills.TryGetValue(id, out var effect);

        return effect;
    }

    /// <summary>Set the currently authorized task fire.</summary>
    /// <param name="facilityId">Active target, or zero to clear.</param>
    /// <param name="skillId">Required environmental skill.</param>
    /// <param name="point">World-space fire center.</param>
    public void SetFireTarget(int facilityId, int skillId, F64Vector3D point)
    {
        fireFacility = facilityId;
        fireSkill = skillId;
        firePosition = point;
    }

    /// <summary>Queue a ground target within the configured skill range.</summary>
    /// <param name="skillId">Requested area skill.</param>
    /// <param name="point">Requested fixed point center.</param>
    /// <returns>Whether the target lies within cast range.</returns>
    public bool SetEnvironmentTarget(int skillId, F64Vector3D point)
    {
        environmentTarget = null;
        if (!InEnvironmentRange(skillId, point))
            return false;

        environmentTarget = point;

        return true;
    }

    /// <summary>Keep automatic skills from consuming the staff while the mayor prepares to extinguish a fire.</summary>
    private bool PreparingFireCast()
    {
        return fireSkill != 0 && playerWeapon == SkillCastCondition.Staff && InEnvironmentRange(fireSkill, firePosition);
    }

    /// <summary>Check the horizontal cast radius without changing the queued target.</summary>
    private bool InEnvironmentRange(int skillId, F64Vector3D point)
    {
        var x = point.X - position.X;
        var z = point.Z - position.Z;
        var range = f64.FromFloat(EnvironmentSkill(skillId).range);

        return x * x + z * z <= range * range;
    }

    /// <summary>Consume and revalidate a queued area before accepting a cast.</summary>
    /// <param name="skillId">Requested skill.</param>
    /// <returns>Whether its target remains in range.</returns>
    private bool PrepareEnvironmentCast(int skillId)
    {
        var target = environmentTarget;
        environmentTarget = null;
        var effect = EnvironmentSkill(skillId);
        if (effect == null)
            return true;

        if (!target.HasValue)
            return false;

        preparedEnvironmentCenter = target.Value;

        var x = preparedEnvironmentCenter.X - position.X;
        var z = preparedEnvironmentCenter.Z - position.Z;
        var range = f64.FromFloat(effect.range);

        return x * x + z * z <= range * range;
    }

    /// <summary>Capture the cast area and notify its visual owner.</summary>
    /// <param name="execution">Accepted fixed-time execution.</param>
    private void BeginEnvironmentSkill(SkillExecution execution)
    {
        var effect = EnvironmentSkill(execution.skillId);
        if (effect == null)
            return;

        environmentExecution = execution;
        environmentCenter = preparedEnvironmentCenter;
        channelFacility = fireFacility;
        var direction = environmentCenter - position;
        var length = f64.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        if (length > f64.Zero)
        {
            facing = new F64Vector3D(direction.X / length, f64.Zero, direction.Z / length);
            EmitCommand(RenderCommand.CreatePose(actorId, position, facing));
        }
        environmentStarted?.Invoke(execution.skillId, environmentCenter);
    }

    /// <summary>Apply the area interaction only at the authored logical hit frame.</summary>
    /// <param name="executionId">Executing channel identity.</param>
    /// <param name="entry">Due logical frame.</param>
    private void ApplyEnvironmentSkillFrame(long executionId, SkillFrameEvent entry)
    {
        if (environmentExecution == null || environmentExecution.executionId != executionId
            || entry.kind != SkillEventKind.Hit)
            return;

        if (castingItem != 0)
        {
            itemSkillHit?.Invoke(castingItem, environmentExecution.skillId, environmentExecution.timeline.duration,
                position, environmentCenter);

            return;
        }

        if (fireFacility == 0 || channelFacility != fireFacility || environmentExecution.skillId != fireSkill)
            return;

        var effect = EnvironmentSkill(fireSkill);
        var x = firePosition.X - environmentCenter.X;
        var z = firePosition.Z - environmentCenter.Z;
        var radius = f64.FromFloat(effect.radius);
        if (effect.kind == HomeEnvironmentEffect.Extinguish && x * x + z * z <= radius * radius)
        {
            int facilityId = fireFacility;
            fireFacility = 0;
            fireExtinguished?.Invoke(facilityId, fireSkill, environmentExecution.timeline.duration);
        }
    }

    /// <summary>Cancel remaining environmental work with the skill execution.</summary>
    /// <param name="executionId">Completed execution.</param>
    /// <param name="interrupted">Whether the channel was interrupted.</param>
    private void EndEnvironmentSkill(long executionId, bool interrupted)
    {
        if (environmentExecution != null && environmentExecution.executionId == executionId)
        {
            ReleaseItemSkill(environmentExecution.skillId);
            environmentExecution = null;
            environmentEnded?.Invoke(interrupted);
        }
    }
}
