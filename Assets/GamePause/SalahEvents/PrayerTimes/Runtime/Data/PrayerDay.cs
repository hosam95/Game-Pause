using System;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>The times of one date at one place, in whole minutes as the local timetable rounds them.</summary>
    public sealed class PrayerDay
    {
        /// <summary>When the mosque calls. Use these for events.</summary>
        public DailyPrayerTimes Adhan { get; }

        /// <summary>
        /// When each prayer's time begins, before mosque habits and the user's minutes. Fajr's adhan can be later, but not in
        /// Ramadan; in Port Louis it is then ten minutes earlier, at the printed end of eating (the dataset's decision D-148).
        /// </summary>
        public DailyPrayerTimes Start { get; }

        public PrayerPlace Place { get; }
        public bool IsRamadan { get; }

        /// <summary>A polar rule gave the day, or a time that does not exist here came from another latitude.</summary>
        public bool FollowsAnotherPlace { get; }

        /// <summary>What the place's clocks are ahead of UTC on this date.</summary>
        public TimeSpan UtcOffset { get; }

        internal PrayerDay(DailyPrayerTimes adhan, DailyPrayerTimes start, PrayerPlace place, bool isRamadan,
            bool followsAnotherPlace, TimeSpan utcOffset)
        {
            Adhan = adhan;
            Start = start;
            Place = place;
            IsRamadan = isRamadan;
            FollowsAnotherPlace = followsAnotherPlace;
            UtcOffset = utcOffset;
        }

        /// <summary>
        /// The adhan on the place's clock, whatever time zones the device knows. On the day the clocks change, a time
        /// before the change is an hour off, as in printed timetables; the UTC time is right.
        /// </summary>
        public DateTime GetLocalAdhan(PrayerType prayer) => ToLocal(Adhan.Get(prayer));

        /// <summary>The start of the prayer's time on the place's clock.</summary>
        public DateTime GetLocalStart(PrayerType prayer) => ToLocal(Start.Get(prayer));

        private DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc + UtcOffset, DateTimeKind.Unspecified);
    }
}
