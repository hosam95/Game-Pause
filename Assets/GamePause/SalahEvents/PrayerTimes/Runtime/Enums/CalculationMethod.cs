namespace GamePause.SalahEvents.PrayerTimes.Enums
{
    /// <summary>
    /// Available prayer time calculation method presets.
    /// </summary>
    public enum CalculationMethod
    {
        /// <summary>
        /// Egyptian General Authority of Survey.
        /// Fajr: 19.5°, Isha: 17.5°
        /// Used in: Egypt, Lebanon, parts of Nigeria
        /// </summary>
        EgyptianAuthority = 0,
        
        /// <summary>
        /// Umm Al-Qura University, Mecca.
        /// Fajr: 18.5°, Isha: 90 min after Maghrib (120 min during Ramadan)
        /// Used in: Saudi Arabia
        /// </summary>
        UmmAlQura = 1,
        
        /// <summary>
        /// Muslim World League.
        /// Fajr: 18°, Isha: 17°
        /// Used in: Europe, Far East, parts of USA. On short nights its own decree applies (<see cref="HighLatitudeRule.NightFractionAt45"/>).
        /// </summary>
        MuslimWorldLeague = 2,
        
        /// <summary>
        /// Islamic Society of North America.
        /// Fajr: 15°, Isha: 15°
        /// Used in: USA. For Canada the Fiqh Council of North America suggests 13° for both
        /// (https://fiqhcouncil.org/the-suggested-calculation-method-for-fajr-and-isha/).
        /// </summary>
        ISNA = 3,
        
        /// <summary>
        /// University of Islamic Sciences, Karachi.
        /// Fajr: 18°, Isha: 18°
        /// Used in: Pakistan, Bangladesh, India, Afghanistan. Its own timetable has the Hanafi Asr, which the caller must choose.
        /// </summary>
        Karachi = 4,
        
        /// <summary>
        /// Institute of Geophysics, University of Tehran.
        /// Fajr: 17.7°, Isha: 14°, Maghrib: 4.5°. The institute prints no Isha; 14° comes from PrayTimes.org.
        /// Used in: Iran
        /// </summary>
        Tehran = 5,
        
        /// <summary>
        /// Shia Ithna-Ashari, Leva Institute, Qom.
        /// Fajr: 16°, Isha: 14°, Maghrib: 4°
        /// Used in: Shia communities
        /// </summary>
        Qom = 6,
        
        /// <summary>
        /// Muslims of France (formerly UOIF). The Grand Mosque of Paris does not use these angles.
        /// Fajr: 12°, Isha: 12°
        /// Used in: France
        /// </summary>
        MuslimsOfFrance = 7,
        
        /// <summary>
        /// Spiritual Administration of Muslims of Russia.
        /// Fajr: 16°, Isha: 15°
        /// Used in: calculators. The Muslim Administration of the Moscow Region printed these angles for 2020
        /// (dummo.ru/files/praytime2020.pdf), but the 2026 Moscow tables of the board named here fit about 18° and 15°, so in
        /// Russia the city's own method is closer.
        /// </summary>
        Russia = 8,
        
        /// <summary>
        /// Majlis Ugama Islam Singapura.
        /// Fajr: 20°, Isha: 18°
        /// Used in: Singapore
        /// </summary>
        Singapore = 9
    }
}