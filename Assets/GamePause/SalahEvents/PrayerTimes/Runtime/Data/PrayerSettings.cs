using System;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Validation;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    public enum RamadanMode { Automatic, On, Off }

    /// <summary>What the user changed. Null or default means the city's own method.</summary>
    public sealed class PrayerSettings
    {
        public string MethodCityId;
        public CalculationMethod? Preset;
        public ShiaMarja ShiaMarja = ShiaMarja.Khamenei;
        public double? FajrAngle;
        public double? IshaAngle;
        public double? IshaMinutes;
        public AsrJuristicMethod? Asr;
        public HighLatitudeRule? NightRule;
        public PolarEstimationRule? PolarRule;
        public PolarRule CustomPolarRule;
        public bool UseMosqueHabits = true;
        public PrayerTimeAdjustments Minutes;
        public RamadanMode Ramadan = RamadanMode.Automatic;
        public int RamadanShiftDays;

        public bool IsRamadan(DateTime date) => throw new NotImplementedException();
        public PrayerSettings Copy() => throw new NotImplementedException();
        public ValidationResult Validate() => throw new NotImplementedException();
        public string ToJson() => throw new NotImplementedException();
        public static PrayerSettings FromJson(string json) => throw new NotImplementedException();
    }
}
