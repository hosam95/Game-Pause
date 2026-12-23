using System;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Methods;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>
    /// Makes the method that the user's settings describe. The changed values follow customise() in methods/events.py
    /// of the World Prayer Methods dataset.
    /// </summary>
    internal static class SettingsApplier
    {
        /// <param name="placeCity">The city of the place. Never changed.</param>
        /// <param name="settings">Valid settings (<see cref="PrayerSettings.Validate"/>). Never changed.</param>
        /// <exception cref="ArgumentException">Thrown when the chosen city is not in the method file.</exception>
        public static PrayerMethod Apply(PrayerCity placeCity, PrayerSettings settings, PrayerMethodDatabase database)
        {
            PrayerMethod method = ChooseMethod(placeCity, settings, database);

            if (settings.FajrAngle.HasValue)
            {
                method.FajrAngle = settings.FajrAngle.Value;
                DropSpecialRules(method, PrayerType.Fajr);
            }
            if (settings.IshaAngle.HasValue || settings.IshaMinutes.HasValue)
            {
                method.IshaAngle = settings.IshaAngle;
                method.IshaMinutes = settings.IshaAngle.HasValue ? null : settings.IshaMinutes;
                DropSpecialRules(method, PrayerType.Isha);
            }
            if (settings.Asr.HasValue)
            {
                method.Asr = settings.Asr.Value;
                DropSpecialRules(method, PrayerType.Asr);
            }

            ApplyPolar(method, settings);
            if (settings.NightRule.HasValue)
            {
                method.Calendar = WholeDayCalendar.None; // it would hide the rule
                method.Night = PresetMethods.CreateNightRules(settings.NightRule.Value, method, UsesNearestPlace(method));
                method.UserNight = method.Night;
                method.Changed.Add(PrayerType.Fajr);
                if (method.IshaAngle.HasValue && !method.IshaMinutes.HasValue) method.Changed.Add(PrayerType.Isha);
            }
            else if (settings.Preset.HasValue)
            {
                // Made here, so that it has the user's own angles.
                method.Night = PresetMethods.CreateNightRules(PresetMethods.DefaultNightRule(settings.Preset.Value), method);
                method.UserNight = method.Night;
            }
            if (!settings.UseMosqueHabits) method.Habits.Clear();
            return method;
        }

        /// <summary>The rule for polar days; null when the method's own calendar has them (Norway).</summary>
        /// <exception cref="FormatException">Thrown when the method names a rule that the method file does not have.</exception>
        public static PolarRule ResolvePolar(PrayerMethod method, PrayerMethodDatabase database)
        {
            if (method.CustomPolar != null) return method.CustomPolar;
            string name = method.Polar ?? database.DefaultPolarRule;
            if (name == PolarRule.Source)
            {
                if (method.ActiveCalendar == WholeDayCalendar.Norway) return null;
                name = database.DefaultPolarRule; // the user's night rule switched that calendar off
            }
            return database.FindPolarRule(name) ?? throw new FormatException($"Unknown polar rule: \"{name}\".");
        }

        /// <summary>A new method that the caller may change.</summary>
        private static PrayerMethod ChooseMethod(PrayerCity placeCity, PrayerSettings settings, PrayerMethodDatabase database)
        {
            if (settings.Preset.HasValue)
            {
                // A preset does not define the Asr school, so the city's stays.
                CalculationMethod preset = settings.Preset.Value;
                return PresetMethods.Create(preset, CalculationMethodFactory.Create(preset).Parameters, placeCity.Method.Asr,
                    HighLatitudeRule.AngleBased, false);
            }
            if (settings.MethodCityId == null) return placeCity.Method.Copy();
            PrayerCity city = database.FindCity(settings.MethodCityId) ??
                              throw new ArgumentException($"Unknown city: \"{settings.MethodCityId}\".", nameof(settings));
            PrayerMethod method = city.Method.Copy();
            method.IgnoresFixedClocks = city.CountryCode != placeCity.CountryCode;
            return method;
        }

        /// <summary>The city's special rules for a prayer would hide the user's value. The other prayers keep theirs.</summary>
        private static void DropSpecialRules(PrayerMethod method, PrayerType prayer)
        {
            method.Changed.Add(prayer);
            method.Habits.Remove(prayer);
            if (prayer == PrayerType.Isha) method.Ramadan.Clear();
            if (method.ActiveCalendar != WholeDayCalendar.None) method.OutsideCalendar.Add(prayer);
            else method.Night = method.Night?.Without(prayer);
        }

        private static void ApplyPolar(PrayerMethod method, PrayerSettings settings)
        {
            if (settings.CustomPolarRule != null)
            {
                method.CustomPolar = settings.CustomPolarRule.Copy();
            }
            else if (settings.PolarRule.HasValue)
            {
                method.Polar = PresetMethods.Name(settings.PolarRule.Value);
            }
            else if (settings.Preset.HasValue && PresetMethods.IsShia(settings.Preset.Value))
            {
                method.CustomPolar = PresetMethods.Polar(settings.ShiaMarja);
            }
        }

        /// <summary><see cref="HighLatitudeRule.None"/> takes missing times from the place that the polar rule looks for.</summary>
        private static bool UsesNearestPlace(PrayerMethod method) => method.CustomPolar != null
            ? method.CustomPolar.Times == PolarTimes.NearestPlace || method.CustomPolar.Times == PolarTimes.NearestDayAndNight
            : method.Polar == PresetMethods.Name(PolarEstimationRule.NearestNormalLatitude);
    }
}
