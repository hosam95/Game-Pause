using System;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>Turns the ten presets, and the choices that belong to them, into methods of the one calculator.</summary>
    internal static class PresetMethods
    {
        private const double UmmAlQuraIshaMinutes = 90, UmmAlQuraRamadanIshaMinutes = 120;

        public static bool IsShia(CalculationMethod preset) => preset == CalculationMethod.Tehran || preset == CalculationMethod.Qom;

        /// <summary>The Muslim World League has a decree of its own for short nights (1406 AH, decree 8). Owner's decision.</summary>
        public static HighLatitudeRule DefaultNightRule(CalculationMethod preset) => preset == CalculationMethod.MuslimWorldLeague
            ? HighLatitudeRule.NightFractionAt45
            : HighLatitudeRule.AngleBased;

        public static PrayerMethod Create(CalculationMethod preset, MethodParameters values, AsrJuristicMethod asr,
            HighLatitudeRule nightRule, bool nearestPlaceForMissingAngles)
        {
            var method = new PrayerMethod
            {
                FajrAngle = values.FajrAngle,
                IshaAngle = values.IshaAngle,
                IshaMinutes = values.IshaIntervalMinutes,
                MaghribAngle = values.MaghribAngle > 0 ? values.MaghribAngle : (double?)null,
                MaghribMinutes = values.MaghribMinutes,
                Asr = asr,
                MaghribIsNeverLimited = true,
                CombinesIshaPastFajr = true
            };
            // Not when the caller gave another Isha: that one counts in Ramadan too.
            if (preset == CalculationMethod.UmmAlQura && method.IshaMinutes == UmmAlQuraIshaMinutes)
            {
                method.Ramadan.Add(new RamadanChange { IshaMinutes = UmmAlQuraRamadanIshaMinutes });
            }
            method.Night = CreateNightRules(nightRule, method, nearestPlaceForMissingAngles);
            return method;
        }

        /// <summary>The same rule for Fajr and Isha; null is the default limit of angle/60 of the night.</summary>
        public static NightRules CreateNightRules(HighLatitudeRule rule, PrayerMethod method, bool nearestPlaceForMissingAngles = false)
        {
            if (rule == HighLatitudeRule.AngleBased) return null;
            NightRule For(double angle)
            {
                switch (rule)
                {
                    case HighLatitudeRule.MiddleOfNight:
                        return new NightRule { Kind = NightRuleKind.NightShare, Angle = angle, Value = 0.5 };
                    case HighLatitudeRule.SeventhOfNight:
                        return new NightRule { Kind = NightRuleKind.NightShare, Angle = angle, Value = 1.0 / 7 };
                    case HighLatitudeRule.NightFractionAt45:
                        return new NightRule { Kind = NightRuleKind.ReferenceShare, Angle = angle, Value = 45 };
                    case HighLatitudeRule.None:
                        return new NightRule { Kind = NightRuleKind.ReferenceShare, Angle = angle, Value = nearestPlaceForMissingAngles ? double.NaN : 45 };
                    default:
                        throw new ArgumentOutOfRangeException(nameof(rule), rule, null);
                }
            }
            var rules = new NightRules
            {
                Fajr = For(method.FajrAngle),
                Isha = method.IshaMinutes.HasValue || !method.IshaAngle.HasValue ? null : For(method.IshaAngle.Value)
            };
            // The method's own minutes stay. A rule counts back from sunrise, so there a later Fajr is a shorter gap.
            rules.Fajr.OffsetMinutes = -method.Offsets[(int)PrayerType.Fajr];
            if (rules.Isha != null) rules.Isha.OffsetMinutes = method.Offsets[(int)PrayerType.Isha];
            return rules;
        }

        /// <summary>The marjaʿ's rule for polar days: his own for the Shia presets.</summary>
        public static PolarRule Polar(ShiaMarja marja) => marja == ShiaMarja.Sistani
            ? new PolarRule { Times = PolarTimes.NearestDayAndNight }
            : new PolarRule();

        /// <summary>The name of a polar rule in the method file.</summary>
        public static string Name(PolarEstimationRule rule)
        {
            switch (rule)
            {
                case PolarEstimationRule.ReferenceLatitude: return "mwl";
                case PolarEstimationRule.ShortDays: return "short_days";
                case PolarEstimationRule.NearestNormalLatitude: return "nearest";
                case PolarEstimationRule.Egypt: return "egypt";
                case PolarEstimationRule.Diyanet: return "diyanet";
                default: throw new ArgumentOutOfRangeException(nameof(rule), rule, null);
            }
        }

        /// <summary>
        /// The rules' published numbers, for <see cref="PrayerTimeCalculator"/>, which works without the method file.
        /// A test checks that they equal the file's.
        /// </summary>
        public static PolarRule Polar(PolarEstimationRule rule)
        {
            switch (rule)
            {
                case PolarEstimationRule.ReferenceLatitude:
                    return new PolarRule { FromLatitude = 66 };
                case PolarEstimationRule.ShortDays:
                    return new PolarRule { When = PolarCondition.DayLength, FromLatitude = 66 };
                case PolarEstimationRule.NearestNormalLatitude:
                    return new PolarRule { Times = PolarTimes.NearestPlace };
                case PolarEstimationRule.Egypt:
                    return new PolarRule { When = PolarCondition.DayLength, Times = PolarTimes.MeccaIntervals };
                case PolarEstimationRule.Diyanet:
                    return new PolarRule { When = PolarCondition.Always, Times = PolarTimes.DiyanetCalendar, FromLatitude = 66 };
                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, null);
            }
        }
    }
}
