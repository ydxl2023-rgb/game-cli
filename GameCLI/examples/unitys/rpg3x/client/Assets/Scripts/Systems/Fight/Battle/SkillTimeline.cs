using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Simulation-authored skill event categories.</summary>
    public enum SkillEventKind
    {
        /// <summary>Evaluate a configured hit.</summary>
        Hit,

        /// <summary>Play a visual effect.</summary>
        Effect,

        /// <summary>Play a sound.</summary>
        Sound,

        /// <summary>Show a targeting warning.</summary>
        WarningStart,

        /// <summary>Remove a targeting warning.</summary>
        WarningEnd,

        /// <summary>Change whether the current motion permits skill input.</summary>
        AttackWindow
    }

    /// <summary>Authored attack frame dispatch, independent of configured skill effects.</summary>
    public enum SkillAttackCheckType
    {
        /// <summary>Resolve targets directly on the attack frame.</summary>
        Normal,

        /// <summary>Resolve impact through the authored projectile.</summary>
        Bullet
    }

    /// <summary>Immutable event at a fixed skill-local time.</summary>
    public readonly struct SkillFrameEvent
    {
        /// <summary>Seconds from execution start before speed scaling.</summary>
        public f64 time
        { get; }

        /// <summary>Event category.</summary>
        public SkillEventKind kind
        { get; }

        /// <summary>Configuration entry interpreted by the event consumer.</summary>
        public int dataId
        { get; }

        /// <summary>Original attack frame dispatch type.</summary>
        public SkillAttackCheckType checkType
        { get; }

        /// <summary>Boolean payload of an AttackWindow marker.</summary>
        public bool open => dataId != 0;

        /// <summary>Use the existing numeric frame payload for serialized boolean values.</summary>
        public static SkillFrameEvent AttackWindow(f64 time, bool open)
        {
            return new SkillFrameEvent(time, SkillEventKind.AttackWindow, open ? 1 : 0);
        }

        /// <summary>Capture one authored event.</summary>
        /// <param name="eventTime">Nonnegative local time.</param>
        /// <param name="eventKind">Event category.</param>
        /// <param name="entryId">Consumer configuration identity.</param>
        /// <param name="attackCheckType">Original attack frame dispatch type.</param>
        public SkillFrameEvent(f64 eventTime, SkillEventKind eventKind, int entryId,
            SkillAttackCheckType attackCheckType = SkillAttackCheckType.Normal)
        {
            time = eventTime;
            kind = eventKind;
            dataId = entryId;
            checkType = attackCheckType;
        }
    }

    /// <summary>Validated immutable simulation timeline.</summary>
    public sealed class SkillTimeline
    {
        /// <summary>Local duration in fixed seconds.</summary>
        public f64 duration
        { get; }

        /// <summary>Events ordered by time, preserving author order at equal timestamps.</summary>
        public IReadOnlyList<SkillFrameEvent> events
        { get; }

        /// <summary>Copy and order the authored sequence.</summary>
        /// <param name="length">Nonnegative local duration.</param>
        /// <param name="entries">Events within the duration.</param>
        public SkillTimeline(f64 length, IEnumerable<SkillFrameEvent> entries)
        {
            if (length < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(length));

            var ordered = entries.OrderBy(value => value.time).ToArray();
            foreach (var entry in ordered)
            {
                if (entry.time < f64.Zero || entry.time > length)
                    throw new ArgumentOutOfRangeException(nameof(entries));
            }

            duration = length;
            events = Array.AsReadOnly(ordered);
        }
    }

    /// <summary>Actor-owned progress for one skill execution.</summary>
    public sealed class SkillExecution
    {
        /// <summary>Monotonic identity within the owning actor.</summary>
        public long executionId
        { get; internal set; }

        /// <summary>Executing skill configuration.</summary>
        public int skillId
        { get; internal set; }

        /// <summary>Animation captured for this execution.</summary>
        public string animation
        { get; internal set; }

        /// <summary>Elapsed skill-local time.</summary>
        public f64 elapsed
        { get; internal set; }

        /// <summary>Positive local time multiplier.</summary>
        public f64 speed
        { get; internal set; }

        /// <summary>Extra simulation time allowed for a pending contact after the final frame.</summary>
        public f64 contactGrace { get; set; }

        /// <summary>Next event index.</summary>
        public int nextIndex
        { get; internal set; }

        /// <summary>Immutable sequence captured at start.</summary>
        public SkillTimeline timeline
        { get; internal set; }
    }
}
