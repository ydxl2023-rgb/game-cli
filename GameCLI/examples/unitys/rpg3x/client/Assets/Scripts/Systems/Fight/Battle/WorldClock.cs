using System;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Ordered seasons in the simplified world calendar.</summary>
    public enum WorldSeason
    {
        /// <summary>First three months.</summary>
        Spring,

        /// <summary>Second three months.</summary>
        Summer,

        /// <summary>Third three months.</summary>
        Autumn,

        /// <summary>Last three months.</summary>
        Winter
    }

    /// <summary>Logical daylight phase.</summary>
    public enum WorldDayPhase
    {
        /// <summary>Daylight preparation time.</summary>
        Day,

        /// <summary>Evening preparation time.</summary>
        Dusk,

        /// <summary>Night before the next sunrise.</summary>
        Night
    }

    /// <summary>Calendar configuration independent of Unity and wall clocks.</summary>
    public sealed class WorldTimeConfigure
    {
        /// <summary>Unpaused real minutes required for one game day.</summary>
        public f64 realMinutesPerDay
        { get; set; } = f64.FromInt(8);

        /// <summary>Equal length of each of the twelve game months.</summary>
        public int daysPerMonth
        { get; set; } = 3;

        /// <summary>New worlds begin on the first day of this season.</summary>
        public WorldSeason startSeason
        { get; set; }

        /// <summary>Starting hour on the first day.</summary>
        public int startHour
        { get; set; } = 6;

        /// <summary>First hour of daylight.</summary>
        public int dayStartHour
        { get; set; } = 6;

        /// <summary>First hour of dusk.</summary>
        public int duskStartHour
        { get; set; } = 18;

        /// <summary>First hour of night.</summary>
        public int nightStartHour
        { get; set; } = 20;
    }

    /// <summary>Immutable minute-resolution world calendar sample.</summary>
    public readonly struct WorldTime
    {
        /// <summary>Minutes since the calendar epoch.</summary>
        public long totalMinutes
        { get; }

        /// <summary>One-based year.</summary>
        public long year
        { get; }

        /// <summary>One-based month.</summary>
        public int month
        { get; }

        /// <summary>One-based day of month.</summary>
        public int day
        { get; }

        /// <summary>Hour from zero to twenty-three.</summary>
        public int hour
        { get; }

        /// <summary>Minute from zero to fifty-nine.</summary>
        public int minute
        { get; }

        /// <summary>Calendar days remaining until the final day of the season.</summary>
        public int daysToSeasonEnd { get; }

        /// <summary>Season derived from the month.</summary>
        public WorldSeason season
        { get; }

        /// <summary>Phase derived from the time of day.</summary>
        public WorldDayPhase phase
        { get; }

        /// <summary>Resolve one calendar sample.</summary>
        /// <param name="minutes">Absolute game minutes.</param>
        /// <param name="configuration">Calendar boundaries.</param>
        public WorldTime(long minutes, WorldTimeConfigure configuration)
        {
            totalMinutes = minutes;
            long days = minutes / 1440;
            long months = days / configuration.daysPerMonth;
            year = months / 12 + 1;
            month = (int)(months % 12) + 1;
            day = (int)(days % configuration.daysPerMonth) + 1;
            hour = (int)(minutes / 60 % 24);
            minute = (int)(minutes % 60);
            daysToSeasonEnd = (3 - (month - 1) % 3) * configuration.daysPerMonth - day;
            season = (WorldSeason)((month - 1) / 3);
            phase = hour < configuration.dayStartHour || hour >= configuration.nightStartHour
                ? WorldDayPhase.Night : hour >= configuration.duskStartHour
                    ? WorldDayPhase.Dusk : WorldDayPhase.Day;
        }
    }

    /// <summary>Fixed-point clock advanced only by the owning logical world.</summary>
    public sealed class WorldClock
    {
        /// <summary>Private copy of calendar settings.</summary>
        private readonly WorldTimeConfigure configure;

        /// <summary>Physical seconds represented by one game day.</summary>
        private readonly f64 dayDuration;

        /// <summary>Elapsed unpaused simulation seconds; preserve Raw for an exact checkpoint.</summary>
        public f64 elapsedSeconds
        { get; private set; }

        /// <summary>Latest immutable calendar sample.</summary>
        public WorldTime time
        { get; private set; }

        /// <summary>Every crossed game minute, in chronological order.</summary>
        public event Action<WorldTime> minuteChanged;

        /// <summary>Start or restore a deterministic calendar.</summary>
        /// <param name="configuration">Calendar settings.</param>
        /// <param name="elapsed">Saved calendar seconds, including the initial season offset. Null starts a new world.</param>
        public WorldClock(WorldTimeConfigure configuration, f64? elapsed = null)
        {
            if (configuration.realMinutesPerDay <= f64.Zero || configuration.daysPerMonth <= 0
                || configuration.startHour < 0 || configuration.startHour >= 24
                || configuration.dayStartHour < 0 || configuration.dayStartHour >= configuration.duskStartHour
                || configuration.duskStartHour >= configuration.nightStartHour || configuration.nightStartHour >= 24
                || elapsed < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(configuration));

            configure = new WorldTimeConfigure
            {
                realMinutesPerDay = configuration.realMinutesPerDay,
                daysPerMonth = configuration.daysPerMonth,
                startSeason = configuration.startSeason,
                startHour = configuration.startHour,
                dayStartHour = configuration.dayStartHour,
                duskStartHour = configuration.duskStartHour,
                nightStartHour = configuration.nightStartHour
            };
            dayDuration = configure.realMinutesPerDay * f64.FromInt(60);
            int startDays = (int)configure.startSeason * 3 * configure.daysPerMonth;
            elapsedSeconds = elapsed ?? dayDuration * f64.FromInt(startDays);
            time = new WorldTime(GetTotalMinutes(), configure);
        }

        /// <summary>Advance calendar time without changing actor or skill time.</summary>
        /// <param name="deltaTime">Unpaused simulation duration in physical seconds.</param>
        /// <returns>Whether at least one game minute elapsed.</returns>
        public bool Update(f64 deltaTime)
        {
            if (deltaTime < f64.Zero)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            elapsedSeconds += deltaTime;
            long minutes = GetTotalMinutes();
            bool changed = minutes != time.totalMinutes;
            while (time.totalMinutes < minutes)
            {
                time = new WorldTime(time.totalMinutes + 1, configure);
                minuteChanged?.Invoke(time);
            }

            return changed;
        }

        /// <summary>Derive minutes from accumulated seconds without per-frame calendar rounding.</summary>
        /// <returns>Absolute game minute.</returns>
        private long GetTotalMinutes()
        {
            long days = elapsedSeconds.Raw / dayDuration.Raw;
            var remainder = f64.FromRaw(elapsedSeconds.Raw % dayDuration.Raw);
            var minutes = remainder * f64.FromInt(1440) / dayDuration;

            return configure.startHour * 60L + days * 1440 + minutes.Raw / f64.One.Raw;
        }
    }
}
