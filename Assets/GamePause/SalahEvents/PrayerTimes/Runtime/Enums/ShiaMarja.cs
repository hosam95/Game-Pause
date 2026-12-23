namespace GamePause.SalahEvents.PrayerTimes.Enums
{
    /// <summary>
    /// Whose rulings the Shia methods (<see cref="CalculationMethod.Tehran"/>, <see cref="CalculationMethod.Qom"/>)
    /// follow at high latitudes. For these methods Maghrib is the local astronomical time, never
    /// shortened by <see cref="HighLatitudeRule"/> (where the sun does not reach its angle: the share of the night at 45°,
    /// provisional), and polar days use the marjaʿ's reference
    /// instead of <see cref="PolarEstimationRule"/>. Only a rule set in <see cref="Data.PrayerSettings"/> wins over it;
    /// <see cref="PrayerTimeCalculator"/> ignores the polar rule for these methods.
    /// Where twilight never ends but the sun rises and sets, the general <see cref="HighLatitudeRule"/> is used for Fajr and
    /// Isha (provisional). Sistani's answers 9080 and 11604 (sistani.org) say for short nights: Maghrib and Isha after
    /// sunset, Fajr shortly before sunrise. Answer 23759, on fasting: where it never gets dark, from when the light grows again.
    /// They give no minutes for prayer. The default rule comes closer to sunset and sunrise as nights get shorter.
    /// </summary>
    public enum ShiaMarja
    {
        /// <summary>
        /// Follow the local horizon (Ajwibat al-Istiftaʾāt, q. 357).
        /// The ruling does not address polar day or night; 45° on the same meridian is used there (provisional).
        /// </summary>
        Khamenei = 0,

        /// <summary>
        /// Obligatory precaution: follow the nearest place that has a day and night within 24 hours
        /// (Minhaj al-Ṣāliḥīn 1/469, m. 88). Implemented as the nearest such latitude on the same meridian.
        /// </summary>
        Sistani = 1,

        /// <summary>
        /// Follow the day and night lengths of temperate regions on the same meridian
        /// (Istiftāʾāt Jadīd 2/73, q. 139; after al-ʿUrwa al-Wuthqā). "Temperate" is taken as 45° (provisional).
        /// </summary>
        Makarem = 2
    }
}
