using System;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>
    /// Stateless skill and buff operations. Lifecycle updates remain on actors.
    /// </summary>
    public static class ActorUtility
    {
        /// <summary>Start a learned runtime skill.</summary>
        /// <param name="actor">Owning actor.</param>
        /// <param name="skillId">Skill configuration identity.</param>
        /// <param name="speed">Positive simulation multiplier.</param>
        /// <param name="execution">Accepted execution.</param>
        /// <returns>Whether the execution started.</returns>
        public static bool TryStartSkill(this IActor actor, int skillId, f64 speed, out SkillExecution execution)
        {
            execution = null;
            if (!actor.TryGetSkill(skillId, out var skill) || !(skill is ActorSkill runtimeSkill))
                return false;

            return actor.StartSkillExecution(runtimeSkill, speed, out execution);
        }

        /// <summary>Stop the active skill without dispatching remaining events.</summary>
        /// <param name="actor">Owning actor.</param>
        /// <returns>Whether a skill was interrupted.</returns>
        public static bool InterruptSkill(this IActor actor)
        {
            return actor.InterruptSkillExecution();
        }

        /// <summary>
        /// Set a positive skill level; configuration limits are checked by the caller.
        /// </summary>
        /// <param name="actor">Owning actor.</param>
        /// <param name="skillId">Skill configuration identifier.</param>
        /// <param name="level">Positive new level.</param>
        /// <returns>Whether the skill exists.</returns>
        public static bool SetSkillLevel(this IActor actor, int skillId, int level)
        {
            if (level <= 0)
                throw new ArgumentOutOfRangeException(nameof(level));

            if (!actor.TryGetSkill(skillId, out var skill))
                return false;

            skill.level = level;

            return true;
        }

        /// <summary>
        /// Clear the remaining cooldown of an owned skill.
        /// </summary>
        /// <param name="actor">Owning actor.</param>
        /// <param name="skillId">Skill identifier.</param>
        /// <returns>Whether the skill exists.</returns>
        public static bool ResetSkillCooldown(this IActor actor, int skillId)
        {
            if (!actor.TryGetSkill(skillId, out var skill))
                return false;

            skill.remainingCooldown = f64.Zero;

            return true;
        }

        /// <summary>
        /// Remove a buff and revoke its property contributions.
        /// </summary>
        /// <param name="actor">Receiving actor.</param>
        /// <param name="instanceId">Buff instance and property source identifier.</param>
        /// <returns>Whether the buff existed.</returns>
        public static bool RemoveBuffEffects(this IActor actor, long instanceId)
        {
            if (actor.TryGetBuff(instanceId, out var buff) && buff is EffectBuff effectBuff)
                return effectBuff.runtime.RemoveBuff(effectBuff);

            if (!actor.RemoveBuff(instanceId))
                return false;

            actor.RemovePropertyModifiersBySource(instanceId);

            return true;
        }

        /// <summary>
        /// Dispel removable buffs in stable instance order.
        /// </summary>
        /// <param name="actor">Receiving actor.</param>
        /// <param name="maxCount">Maximum number to remove.</param>
        /// <returns>Number of removed buffs.</returns>
        public static int DispelBuffs(this IActor actor, int maxCount)
        {
            if (maxCount < 0)
                throw new ArgumentOutOfRangeException(nameof(maxCount));

            int removed = 0;
            foreach (var buff in actor.GetBuffs())
            {
                if (removed == maxCount)
                    break;
                if (buff.isDispellable && actor.RemoveBuffEffects(buff.instanceId))
                    removed++;
            }

            return removed;
        }
    }
}
