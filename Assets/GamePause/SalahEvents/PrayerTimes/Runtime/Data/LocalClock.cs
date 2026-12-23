using System;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>
    /// The clock offset of a place on a date. The offset at 12:00 local time counts for the whole date, as in
    /// printed timetables. The method file carries offsets for every IANA zone name, because Unity does not find
    /// those names on every platform and old devices miss recent changes. After 2045 the last offset stays.
    /// </summary>
    public sealed class LocalClock
    {
        private readonly Func<DateTime, double> _minutesAtNoon;

        /// <summary>IANA name such as "Europe/Istanbul", or a description of a fixed offset.</summary>
        public string Name { get; }

        private LocalClock(string name, Func<DateTime, double> minutesAtNoon)
        {
            Name = name;
            _minutesAtNoon = minutesAtNoon;
        }

        public static LocalClock Fixed(TimeSpan offset) => new LocalClock($"UTC{offset.TotalHours:+0.##;-0.##;+0}", _ => offset.TotalMinutes);

        /// <summary>Uses the device's own time zone data.</summary>
        public static LocalClock FromTimeZone(TimeZoneInfo zone)
        {
            if (zone == null) throw new ArgumentNullException(nameof(zone));
            return new LocalClock(zone.Id, date => zone.GetUtcOffset(Noon(date)).TotalMinutes);
        }

        /// <param name="from">First dates of each offset, ascending.</param>
        internal static LocalClock FromTable(string name, DateTime[] from, double[] minutes) => new LocalClock(name, date =>
        {
            int i = Array.BinarySearch(from, date.Date);
            return minutes[Math.Max(0, i >= 0 ? i : ~i - 1)];
        });

        /// <summary>Minutes that local clocks are ahead of UTC at noon of the date.</summary>
        public double MinutesAtNoon(DateTime date) => _minutesAtNoon(date);

        /// <summary>Clocks are ahead of the year's winter time.</summary>
        internal bool IsSummerTime(DateTime date) =>
            MinutesAtNoon(date) > Math.Min(MinutesAtNoon(new DateTime(date.Year, 1, 1)), MinutesAtNoon(new DateTime(date.Year, 7, 1)));

        private static DateTime Noon(DateTime date) => new DateTime(date.Year, date.Month, date.Day, 12, 0, 0, DateTimeKind.Unspecified);

        public override string ToString() => Name;
    }
}
