using System;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>When a <see cref="PolarRule"/> replaces the local times. Days without sunrise or sunset always count.</summary>
    public enum PolarCondition
    {
        /// <summary>Only on days on which the sun does not rise or does not set.</summary>
        NoSunriseOrSunset,

        /// <summary>Also when sunrise to sunset is shorter or longer than the limits.</summary>
        DayLength,

        /// <summary>Every day of the year.</summary>
        Always
    }

    /// <summary>Which times a <see cref="PolarRule"/> uses.</summary>
    public enum PolarTimes
    {
        /// <summary>The same method at <see cref="PolarRule.Latitude"/> on the same longitude and date.</summary>
        ReferenceLatitude,

        /// <summary>The same at the first whole latitude towards the equator, not below 45, where every sign of the day exists.</summary>
        NearestPlace,

        /// <summary>The local Fajr, then the intervals between Mecca's prayers of that date.</summary>
        MeccaIntervals,

        /// <summary>Diyanet's calendar, in which no day or night is shorter than five hours.</summary>
        DiyanetCalendar,

        /// <summary>The nearest latitude that has a sunrise and a sunset (Ayatollah Sistani, for the Shia presets).</summary>
        NearestDayAndNight
    }

    /// <summary>
    /// Which times to use around the midnight sun and the polar night. The rules are positions of religious bodies;
    /// the method file names their sources. A user can choose one or change its numbers.
    /// </summary>
    [Serializable]
    public sealed class PolarRule
    {
        /// <summary>The city's own timetable has its polar days (Tromsø).</summary>
        internal const string Source = "source";

        public PolarCondition When = PolarCondition.NoSunriseOrSunset;
        public PolarTimes Times = PolarTimes.ReferenceLatitude;

        /// <summary><see cref="PolarCondition.DayLength"/> and <see cref="PolarCondition.Always"/> apply only from this latitude, north or south.</summary>
        public double FromLatitude;

        public double MinDayHours = 6;
        public double MaxDayHours = 18;
        public double Latitude = 45;

        /// <summary>The place and values behind <see cref="PolarTimes.MeccaIntervals"/>.</summary>
        internal double MeccaLatitude = 21.4225;
        internal double MeccaLongitude = 39.8262;
        internal double MeccaFajrAngle = 18.5;
        internal double MeccaIshaMinutes = 90;
        internal double MeccaRamadanIshaMinutes = 120;

        internal static PolarRule Read(JsonObject json)
        {
            json.AllowOnly("a polar rule", "name", "sources", "when", "method", "from_latitude", "min_day_h", "max_day_h", "latitude", "mecca");
            var rule = new PolarRule
            {
                When = PrayerMethod.Choose(json.Text("when"), "polar condition", ("no_sun", PolarCondition.NoSunriseOrSunset),
                    ("day_length", PolarCondition.DayLength), ("always", PolarCondition.Always)),
                Times = PrayerMethod.Choose(json.Text("method"), "polar method", ("latitude", PolarTimes.ReferenceLatitude),
                    ("nearest", PolarTimes.NearestPlace), ("mecca", PolarTimes.MeccaIntervals),
                    ("diyanet", PolarTimes.DiyanetCalendar), ("nearest_day", PolarTimes.NearestDayAndNight)),
                FromLatitude = json.Number("from_latitude", 0)
            };
            rule.MinDayHours = json.Number("min_day_h", rule.MinDayHours);
            rule.MaxDayHours = json.Number("max_day_h", rule.MaxDayHours);
            rule.Latitude = json.Number("latitude", rule.Latitude);
            JsonObject mecca = json.Object("mecca");
            if (mecca != null)
            {
                JsonObject values = mecca.Object("parameters");
                rule.MeccaLatitude = mecca.Number("lat", rule.MeccaLatitude);
                rule.MeccaLongitude = mecca.Number("lon", rule.MeccaLongitude);
                rule.MeccaFajrAngle = values.Number("fajr_angle", rule.MeccaFajrAngle);
                rule.MeccaIshaMinutes = values.Number("isha_interval_min", rule.MeccaIshaMinutes);
                rule.MeccaRamadanIshaMinutes = mecca.Object("ramadan")?.Number("isha_interval_min") ?? rule.MeccaIshaMinutes;
            }
            return rule;
        }

        /// <summary>The rule's own numbers in the method file's words. Mecca's values are the fatwa's and are not saved.</summary>
        internal JsonObject Write() => new JsonObject
        {
            ["when"] = new[] { "no_sun", "day_length", "always" }[(int)When],
            ["method"] = new[] { "latitude", "nearest", "mecca", "diyanet", "nearest_day" }[(int)Times],
            ["from_latitude"] = FromLatitude,
            ["min_day_h"] = MinDayHours,
            ["max_day_h"] = MaxDayHours,
            ["latitude"] = Latitude
        };

        internal PolarRule Copy() => (PolarRule)MemberwiseClone();
    }
}
