using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.UI
{
    public enum ChangeKind
    {
        Method,
        Minutes,
        Asr,
        FajrAngle,
        IshaAngle,
        IshaMinutes,
        NightRule,
        PolarRule,
        ShiaMarja,
        MosqueHabits,
        Ramadan,
        RamadanShift
    }

    /// <summary>One thing that the player changed, to be listed and undone alone.</summary>
    public readonly struct SettingsChange
    {
        public ChangeKind Kind { get; }

        /// <summary>The prayer whose minutes were moved. Only for <see cref="ChangeKind.Minutes"/>.</summary>
        public PrayerType Prayer { get; }

        public SettingsChange(ChangeKind kind, PrayerType prayer = PrayerType.Fajr)
        {
            Kind = kind;
            Prayer = prayer;
        }

        public override string ToString() => Kind == ChangeKind.Minutes ? $"{Kind} {Prayer}" : Kind.ToString();
    }

    /// <summary>How sure the times are, for the line under the city's name.</summary>
    public enum Sureness
    {
        /// <summary>Compared with a local timetable.</summary>
        Checked,

        /// <summary>From another source of the same country.</summary>
        SameCountry,

        /// <summary>From a local source, but not compared with a timetable.</summary>
        Stated,

        /// <summary>A regional estimate: nothing is known about the local mosques.</summary>
        Unverified,

        /// <summary>The nearest listed city is too far away to speak for this place.</summary>
        FarAway
    }

    /// <summary>Whether the sun rises and sets on the day shown.</summary>
    public enum SunToday
    {
        RisesAndSets,
        DoesNotRise,
        DoesNotSet
    }
}
