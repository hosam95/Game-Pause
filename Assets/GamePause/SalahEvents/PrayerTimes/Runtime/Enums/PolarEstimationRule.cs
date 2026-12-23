namespace GamePause.SalahEvents.PrayerTimes.Enums
{
    /// <summary>
    /// Which times to use around the midnight sun and the polar night. These are positions of religious bodies;
    /// README.md names their sources. The numbers can be changed with <see cref="Data.PolarRule"/>.
    /// </summary>
    public enum PolarEstimationRule
    {
        /// <summary>
        /// Default. Latitude 45° on the same longitude, only on days without sunrise or sunset; local times on other days.
        /// Islamic Fiqh Council (Muslim World League), 9th session, 1406 AH.
        /// </summary>
        ReferenceLatitude = 0,

        /// <summary>
        /// Local times as long as the sun rises and sets, else the nearest whole latitude (not below 45°) where
        /// dawn, sunrise, sunset and nightfall all exist. Saudi Council of Senior Scholars, decision 61.
        /// </summary>
        NearestNormalLatitude = 1,

        // 2 was Mecca's latitude, a minority view; replaced by Egypt's rule.

        /// <summary>
        /// Also on days under 6 or over 18 hours, at any latitude: the local Fajr, then the intervals between
        /// Mecca's prayers of that date. Dar al-Ifta of Egypt, fatwa 2347 (2013).
        /// </summary>
        Egypt = 3,

        /// <summary>
        /// Latitude 45° also on days under 6 or over 18 hours, from latitude 66°. A combination of ours, no body's rule;
        /// it fits Murmansk's timetable best (provisional).
        /// </summary>
        ShortDays = 4,

        /// <summary>
        /// Diyanet's calendar all year from latitude 66°, and further south on days without sunrise or sunset; no day or night is
        /// shorter than five hours. Values and a night rule set in <see cref="Data.PrayerSettings"/> stay where
        /// the sun rises and sets; <see cref="PrayerTimeCalculator"/> takes all six times from the calendar.
        /// Diyanet and the European Council for Fatwa and Research.
        /// </summary>
        Diyanet = 5
    }
}
