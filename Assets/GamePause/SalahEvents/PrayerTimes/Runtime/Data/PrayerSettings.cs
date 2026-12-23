using System;
using System.Collections.Generic;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Json;
using GamePause.SalahEvents.PrayerTimes.Validation;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>How Ramadan is known. Some cities call Isha or Fajr at another time in Ramadan.</summary>
    public enum RamadanMode
    {
        /// <summary>By <see cref="RamadanCalendar"/>, with <see cref="PrayerSettings.RamadanShiftDays"/>.</summary>
        Automatic,

        /// <summary>It is Ramadan now, whatever the date.</summary>
        On,

        /// <summary>It is not Ramadan, whatever the date.</summary>
        Off
    }

    /// <summary>
    /// What the user changed. Null or the default means the city's own method, so new settings change nothing.
    /// </summary>
    public sealed class PrayerSettings
    {
        /// <summary>The most minutes a prayer can be moved, earlier or later.</summary>
        public const int MaxMinutes = 120;

        /// <summary>The highest latitude a custom polar rule can take its times from: the sun rises and sets there all year.</summary>
        public const double MaxReferenceLatitude = 60;

        /// <summary>
        /// Use the method of this listed city, such as "TR/istanbul", at the place itself. In another country its mosques' fixed
        /// clock times are left out, and those prayers are called when their time begins.
        /// </summary>
        public string MethodCityId;

        /// <summary>Use a preset instead of a city's method. Wins over <see cref="MethodCityId"/>. Asr stays as in the place's city.</summary>
        public CalculationMethod? Preset;

        /// <summary>Whose ruling the presets Tehran and Qom follow on polar days, unless a polar rule is chosen here.</summary>
        public ShiaMarja ShiaMarja = ShiaMarja.Khamenei;

        /// <summary>Degrees. Replaces the city's special rules for Fajr; they would hide the change. The other prayers keep theirs.</summary>
        public double? FajrAngle;

        /// <summary>Degrees. Replaces the city's special rules for Isha, also in Ramadan. Wins over <see cref="IshaMinutes"/>.</summary>
        public double? IshaAngle;

        /// <summary>
        /// Minutes after Maghrib, counted before minutes that the city's method adds to Maghrib. Replaces the city's special
        /// rules for Isha, also in Ramadan.
        /// </summary>
        public double? IshaMinutes;

        /// <summary>Replaces the city's special rules for Asr.</summary>
        public AsrJuristicMethod? Asr;

        /// <summary>Fajr and Isha on short nights, instead of the rule or whole-day calendar of the city or preset.</summary>
        public HighLatitudeRule? NightRule;

        /// <summary>
        /// The rule for days without sunrise or sunset, instead of the city's. Egypt and ShortDays also cover very short and
        /// very long days, Diyanet the whole year from latitude 66° (a <see cref="Preset"/> alone changes none of its six times).
        /// </summary>
        public PolarEstimationRule? PolarRule;

        /// <summary>A polar rule with the user's own numbers. Wins over <see cref="PolarRule"/>.</summary>
        public PolarRule CustomPolarRule;

        /// <summary>False gives the start of each prayer's time instead of the local mosques' own adhan times.</summary>
        public bool UseMosqueHabits = true;

        /// <summary>Added to the adhan times last.</summary>
        public PrayerTimeAdjustments Minutes;

        public RamadanMode Ramadan = RamadanMode.Automatic;

        /// <summary>Days that Ramadan begins and ends later (positive) or earlier (negative) than calculated.</summary>
        public int RamadanShiftDays;

        /// <param name="date">Local calendar date.</param>
        public bool IsRamadan(DateTime date) => Ramadan == RamadanMode.Automatic
            ? RamadanCalendar.IsRamadan(date, RamadanShiftDays)
            : Ramadan == RamadanMode.On;

        public PrayerSettings Copy()
        {
            var copy = (PrayerSettings)MemberwiseClone();
            copy.CustomPolarRule = CustomPolarRule?.Copy();
            return copy;
        }

        public ValidationResult Validate()
        {
            var errors = new List<string>();

            void Range(string name, double? value, double min, double max)
            {
                if (value.HasValue && !(value >= min && value <= max)) // false for NaN too
                {
                    errors.Add($"{name} must be between {min} and {max}. Got: {value}");
                }
            }

            void Known<T>(string name, T? value) where T : struct
            {
                if (value.HasValue && !Enum.IsDefined(typeof(T), value.Value)) errors.Add($"Unknown {name}: {value}");
            }

            Range("Fajr angle", FajrAngle, ParametersValidator.MinFajrAngle, ParametersValidator.MaxFajrAngle);
            Range("Isha angle", IshaAngle, ParametersValidator.MinIshaAngle, ParametersValidator.MaxIshaAngle);
            Range("Isha minutes", IshaMinutes, ParametersValidator.MinIshaInterval, ParametersValidator.MaxIshaInterval);
            Range("Ramadan shift", RamadanShiftDays, -RamadanCalendar.MaxShiftDays, RamadanCalendar.MaxShiftDays);
            foreach (KeyValuePair<string, int> pair in NamedMinutes(Minutes))
            {
                Range($"Minutes of {pair.Key}", pair.Value, -MaxMinutes, MaxMinutes);
            }
            Known<CalculationMethod>("preset", Preset);
            Known<ShiaMarja>("marja", ShiaMarja);
            Known<AsrJuristicMethod>("Asr school", Asr);
            Known<HighLatitudeRule>("night rule", NightRule);
            Known<PolarEstimationRule>("polar rule", PolarRule);
            Known<RamadanMode>("Ramadan mode", Ramadan);

            PolarRule custom = CustomPolarRule;
            if (custom != null)
            {
                Known<PolarCondition>("polar condition", custom.When);
                Known<PolarTimes>("polar times", custom.Times);
                Range("Polar rule: from latitude", custom.FromLatitude, 0, 90);
                Range("Polar rule: latitude", custom.Latitude, 0, MaxReferenceLatitude);
                Range("Polar rule: shortest day", custom.MinDayHours, 0, 24);
                Range("Polar rule: longest day", custom.MaxDayHours, 0, 24);
                if (custom.MinDayHours > custom.MaxDayHours) errors.Add("Polar rule: the shortest day is longer than the longest day.");
            }
            return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
        }

        /// <summary>
        /// Only what differs from the defaults; "{}" when nothing does. When both polar rules are set, only the
        /// custom one is written, because it is the one in use.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when the settings are invalid: they could not be read back.</exception>
        public string ToJson()
        {
            ValidationResult validation = Validate();
            if (!validation.IsValid) throw new InvalidOperationException(validation.GetErrorMessage());

            var json = new JsonObject();
            if (MethodCityId != null) json["city"] = MethodCityId;
            if (Preset.HasValue) json["preset"] = Preset.Value.ToString();
            if (ShiaMarja != ShiaMarja.Khamenei) json["shia_marja"] = ShiaMarja.ToString();

            var parameters = new JsonObject();
            if (FajrAngle.HasValue) parameters["fajr_angle"] = FajrAngle.Value;
            if (IshaAngle.HasValue) parameters["isha_angle"] = IshaAngle.Value;
            if (IshaMinutes.HasValue) parameters["isha_interval_min"] = IshaMinutes.Value;
            if (Asr.HasValue) parameters["asr_school"] = Asr == AsrJuristicMethod.Hanafi ? "hanafi" : "standard";
            if (parameters.Count > 0) json["parameters"] = parameters;

            if (NightRule.HasValue) json["night_rule"] = NightRule.Value.ToString();
            if (CustomPolarRule != null) json["polar"] = CustomPolarRule.Write();
            else if (PolarRule.HasValue) json["polar"] = PresetMethods.Name(PolarRule.Value);
            if (!UseMosqueHabits) json["mosque_habits"] = false;

            var minutes = new JsonObject();
            foreach (KeyValuePair<string, int> pair in NamedMinutes(Minutes))
            {
                if (pair.Value != 0) minutes[pair.Key] = pair.Value;
            }
            if (minutes.Count > 0) json["minutes"] = minutes;

            var ramadan = new JsonObject();
            if (Ramadan != RamadanMode.Automatic) ramadan["mode"] = Ramadan == RamadanMode.On ? "on" : "off";
            if (RamadanShiftDays != 0) ramadan["shift_days"] = RamadanShiftDays;
            if (ramadan.Count > 0) json["ramadan"] = ramadan;
            return JsonText.Write(json);
        }

        /// <exception cref="FormatException">Thrown for text that is not JSON, an unknown name or a value out of range.</exception>
        public static PrayerSettings FromJson(string json)
        {
            JsonObject root = JsonText.ParseObject(json);
            root.AllowOnly("the settings", "city", "preset", "shia_marja", "parameters", "night_rule", "polar",
                "mosque_habits", "minutes", "ramadan");
            var settings = new PrayerSettings
            {
                MethodCityId = root.Text("city"),
                Preset = ReadEnum<CalculationMethod>(root, "preset"),
                ShiaMarja = ReadEnum<ShiaMarja>(root, "shia_marja") ?? ShiaMarja.Khamenei,
                NightRule = ReadEnum<HighLatitudeRule>(root, "night_rule"),
                UseMosqueHabits = root.Flag("mosque_habits", true)
            };

            JsonObject parameters = root.Object("parameters");
            if (parameters != null)
            {
                parameters.AllowOnly("\"parameters\"", "fajr_angle", "isha_angle", "isha_interval_min", "asr_school");
                settings.FajrAngle = parameters.Number("fajr_angle");
                settings.IshaAngle = parameters.Number("isha_angle");
                settings.IshaMinutes = parameters.Number("isha_interval_min");
                if (parameters.Has("asr_school")) settings.Asr = PrayerMethod.ReadAsr(parameters.Text("asr_school"));
            }

            if (root.Has("polar"))
            {
                if (root["polar"] is string name)
                {
                    settings.PolarRule = PrayerMethod.Choose(name, "polar rule", Enum.GetValues(typeof(PolarEstimationRule))
                        .Cast<PolarEstimationRule>().Select(x => (PresetMethods.Name(x), x)).ToArray());
                }
                else
                {
                    JsonObject custom = root.Object("polar");
                    custom.AllowOnly("\"polar\"", "when", "method", "from_latitude", "min_day_h", "max_day_h", "latitude");
                    settings.CustomPolarRule = Data.PolarRule.Read(custom);
                }
            }

            JsonObject minutes = root.Object("minutes");
            if (minutes != null)
            {
                minutes.AllowOnly("\"minutes\"", NamedMinutes(default).Select(x => x.Key).ToArray());
                settings.Minutes = new PrayerTimeAdjustments(Whole(minutes, "fajr"), Whole(minutes, "sunrise"),
                    Whole(minutes, "dhuhr"), Whole(minutes, "asr"), Whole(minutes, "maghrib"), Whole(minutes, "isha"));
            }

            JsonObject ramadan = root.Object("ramadan");
            if (ramadan != null)
            {
                ramadan.AllowOnly("\"ramadan\"", "mode", "shift_days");
                if (ramadan.Has("mode"))
                {
                    settings.Ramadan = PrayerMethod.Choose(ramadan.Text("mode"), "Ramadan mode", ("on", RamadanMode.On), ("off", RamadanMode.Off));
                }
                settings.RamadanShiftDays = Whole(ramadan, "shift_days");
            }

            ValidationResult validation = settings.Validate();
            if (!validation.IsValid) throw new FormatException(validation.GetErrorMessage());
            return settings;
        }

        private static KeyValuePair<string, int>[] NamedMinutes(PrayerTimeAdjustments m) => new[]
        {
            new KeyValuePair<string, int>("fajr", m.Fajr), new KeyValuePair<string, int>("sunrise", m.Sunrise),
            new KeyValuePair<string, int>("dhuhr", m.Dhuhr), new KeyValuePair<string, int>("asr", m.Asr),
            new KeyValuePair<string, int>("maghrib", m.Maghrib), new KeyValuePair<string, int>("isha", m.Isha)
        };

        /// <summary>By name only: Enum.Parse would also take numbers.</summary>
        private static T? ReadEnum<T>(JsonObject json, string key) where T : struct
        {
            if (!json.Has(key)) return null;
            return PrayerMethod.Choose(json.Text(key), key, Enum.GetValues(typeof(T)).Cast<T>().Select(x => (x.ToString(), x)).ToArray());
        }

        private static int Whole(JsonObject json, string key)
        {
            double value = json.Number(key, 0);
            if (!(Math.Abs(value) <= int.MaxValue) || value != Math.Floor(value))
            {
                throw new FormatException($"\"{key}\" must be a whole number.");
            }
            return (int)value;
        }
    }
}
