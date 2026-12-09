using System;
using System.Collections.Generic;

namespace Oathx.Battle
{
    /// <summary>Calendar recurrence of a configured event.</summary>
    public enum WorldEventRepeat
    {
        /// <summary>Consume the first matching occurrence.</summary>
        Once,
        /// <summary>Repeat on matching days.</summary>
        Daily,
        /// <summary>Repeat on one day of matching months.</summary>
        Monthly,
        /// <summary>Repeat on one date of matching years.</summary>
        Yearly
    }

    /// <summary>Immutable-by-convention event configuration supplied by the owner.</summary>
    public sealed class WorldEventConfigure
    {
        /// <summary>Stable event identity.</summary>
        public int id { get; set; }

        /// <summary>Owning world configuration identity.</summary>
        public int worldId { get; set; }

        /// <summary>Specific year, or zero for any.</summary>
        public long year { get; set; }

        /// <summary>Specific month, or zero for any.</summary>
        public int month { get; set; }

        /// <summary>Specific day, or zero for any.</summary>
        public int day { get; set; }

        /// <summary>One-based season, or zero for any.</summary>
        public int season { get; set; }

        /// <summary>Hour of occurrence.</summary>
        public int hour { get; set; }

        /// <summary>Minute of occurrence.</summary>
        public int minute { get; set; }

        /// <summary>Recurrence rule.</summary>
        public WorldEventRepeat repeat { get; set; }

        /// <summary>Condition interpreted by the logical owner.</summary>
        public string condition { get; set; }

        /// <summary>Registered action name.</summary>
        public string action { get; set; }

        /// <summary>Action arguments interpreted by the owner.</summary>
        public string args { get; set; }
    }

    /// <summary>Persisted occurrence progress, including skipped conditions.</summary>
    public sealed class WorldEventState
    {
        /// <summary>Stable configuration identity.</summary>
        public int eventId { get; set; }

        /// <summary>Last consumed occurrence minute.</summary>
        public long lastMinute { get; set; } = -1;

        /// <summary>Whether a one-time occurrence was consumed.</summary>
        public bool completed { get; set; }
    }

    /// <summary>Deterministic chronological queue of logical calendar events.</summary>
    public sealed class WorldEventScheduler
    {
        /// <summary>Private queue record.</summary>
        private sealed class Entry
        {
            /// <summary>Event definition.</summary>
            public WorldEventConfigure configure;

            /// <summary>Saved progress.</summary>
            public WorldEventState state;

            /// <summary>Next absolute occurrence minute.</summary>
            public long due;
        }

        /// <summary>Calendar boundaries.</summary>
        private readonly WorldTimeConfigure calendar;

        /// <summary>Entries ordered by next time and stable identity.</summary>
        private readonly SortedSet<Entry> queue = new SortedSet<Entry>(Comparer<Entry>.Create(Compare));

        /// <summary>All progress records, including completed entries.</summary>
        private readonly List<Entry> entries = new List<Entry>();

        /// <summary>Last accepted simulation minute.</summary>
        private long currentMinute;

        /// <summary>Build the next-occurrence queue from configuration and optional saved progress.</summary>
        /// <param name="configurations">World-filtered event definitions.</param>
        /// <param name="configuration">Calendar boundaries.</param>
        /// <param name="minute">Current authoritative minute.</param>
        /// <param name="restored">Saved occurrence states.</param>
        public WorldEventScheduler(IEnumerable<WorldEventConfigure> configurations,
            WorldTimeConfigure configuration, long minute, WorldEventState[] restored = null)
        {
            calendar = configuration;
            currentMinute = minute;
            var states = new Dictionary<int, WorldEventState>();
            if (restored != null)
            {
                foreach (var state in restored)
                    states.Add(state.eventId, state);
            }

            var identities = new HashSet<int>();
            foreach (var value in configurations)
            {
                Validate(value, calendar.daysPerMonth);
                if (!identities.Add(value.id))
                    throw new ArgumentException("Duplicate world event identity.");

                states.TryGetValue(value.id, out var saved);

                var entry = new Entry
                {
                    configure = value,
                    state = new WorldEventState
                    {
                        eventId = value.id,
                        lastMinute = saved == null ? -1 : saved.lastMinute,
                        completed = saved != null && saved.completed
                    }
                };

                entries.Add(entry);
                Schedule(entry, Math.Max(minute, entry.state.lastMinute));
            }
        }

        /// <summary>Consume all crossed occurrences, including conditions rejected by the callback.</summary>
        /// <param name="minute">Latest authoritative minute.</param>
        /// <param name="execute">Condition and action dispatcher; false consumes a skipped occurrence.</param>
        /// <returns>Number of consumed occurrences.</returns>
        public int Update(long minute, Func<WorldEventConfigure, WorldTime, bool> execute)
        {
            if (minute < currentMinute)
                throw new ArgumentOutOfRangeException(nameof(minute));

            int count = 0;
            while (queue.Count != 0 && queue.Min.due <= minute)
            {
                var entry = queue.Min;
                execute(entry.configure, new WorldTime(entry.due, calendar));
                queue.Remove(entry);
                entry.state.lastMinute = entry.due;
                entry.state.completed = entry.configure.repeat == WorldEventRepeat.Once;
                Schedule(entry, entry.due);
                count++;
            }

            currentMinute = minute;

            return count;
        }

        /// <summary>Capture independent progress records for persistence.</summary>
        /// <returns>Progress ordered by event identity.</returns>
        public WorldEventState[] Capture()
        {
            var result = new List<WorldEventState>();
            foreach (var entry in entries)
            {
                result.Add(new WorldEventState
                {
                    eventId = entry.state.eventId,
                    lastMinute = entry.state.lastMinute,
                    completed = entry.state.completed
                });
            }

            result.Sort((left, right) => left.eventId.CompareTo(right.eventId));

            return result.ToArray();
        }

        /// <summary>Reject ambiguous or unreachable calendar rules.</summary>
        /// <param name="value">Event definition.</param>
        /// <param name="daysPerMonth">Configured month length.</param>
        public static void Validate(WorldEventConfigure value, int daysPerMonth)
        {
            if (value.id <= 0 || value.worldId <= 0 || value.year < 0 || value.month < 0 || value.month > 12
                || value.day < 0 || value.day > daysPerMonth || value.season < 0 || value.season > 4
                || value.hour < 0 || value.hour > 23 || value.minute < 0 || value.minute > 59
                || !Enum.IsDefined(typeof(WorldEventRepeat), value.repeat))
                throw new ArgumentException("Invalid world event calendar fields.");

            if ((value.repeat == WorldEventRepeat.Daily && value.day != 0)
                || (value.repeat == WorldEventRepeat.Monthly && (value.day == 0 || value.month != 0))
                || (value.repeat == WorldEventRepeat.Yearly && (value.day == 0 || value.month == 0))
                || (value.month != 0 && value.season != 0 && (value.month - 1) / 3 + 1 != value.season))
                throw new ArgumentException("Conflicting world event recurrence fields.");
        }

        /// <summary>Find the next match with at most thirteen month candidates.</summary>
        /// <param name="entry">Event queue entry.</param>
        /// <param name="after">Exclusive lower minute bound.</param>
        private void Schedule(Entry entry, long after)
        {
            if (!entry.state.completed)
            {
                var value = entry.configure;
                long monthIndex = after / 1440 / calendar.daysPerMonth;
                if (value.year > 0)
                    monthIndex = Math.Max(monthIndex, (value.year - 1) * 12);

                for (int offset = 0; offset <= 12; offset++)
                {
                    long index = monthIndex + offset;
                    long year = index / 12 + 1;
                    int month = (int)(index % 12) + 1;
                    if (value.year != 0 && year != value.year)
                        continue;
                    if (value.month != 0 && month != value.month)
                        continue;
                    if (value.season != 0 && (month - 1) / 3 + 1 != value.season)
                        continue;

                    long first = index * calendar.daysPerMonth * 1440;
                    long day = value.day == 0 ? Math.Max(0, (after - first) / 1440) : value.day - 1;
                    long due = first + day * 1440 + value.hour * 60 + value.minute;
                    if (due <= after && value.day == 0)
                    {
                        day++;
                        due += 1440;
                    }

                    if (day < calendar.daysPerMonth && due > after)
                    {
                        entry.due = due;
                        queue.Add(entry);
                        break;
                    }
                }
            }
        }

        /// <summary>Stable occurrence ordering.</summary>
        /// <param name="left">First entry.</param>
        /// <param name="right">Second entry.</param>
        /// <returns>Time comparison followed by identity comparison.</returns>
        private static int Compare(Entry left, Entry right)
        {
            int result = left.due.CompareTo(right.due);

            return result == 0 ? left.configure.id.CompareTo(right.configure.id) : result;
        }
    }
}
