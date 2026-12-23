using System;
using System.Collections.Generic;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>How the final times become whole minutes.</summary>
    internal enum MinuteRounding { Nearest, Up, Down }

    /// <summary>A timetable that gives all six times with its own formula.</summary>
    internal enum WholeDayCalendar { None, Diyanet, Norway }

    /// <summary>
    /// One way of computing the six adhan times: plain values plus optional rules. Read from the method file
    /// (field names follow "event_method" of the World Prayer Methods dataset) or made from a preset.
    /// Never changed after it is built; <see cref="Copy"/> makes a variant.
    /// </summary>
    internal sealed class PrayerMethod
    {
        /// <summary>Degrees below the horizon at Fajr.</summary>
        public double FajrAngle;

        /// <summary>Degrees below the horizon at Isha; null when Isha is a number of minutes after Maghrib.</summary>
        public double? IshaAngle;

        /// <summary>Minutes from Maghrib (before its offset) to Isha. Wins over the angle when both are set.</summary>
        public double? IshaMinutes;

        /// <summary>Degrees below the horizon at Maghrib; null means sunset.</summary>
        public double? MaghribAngle;

        /// <summary>Minutes from sunset to Maghrib; null means sunset or the angle.</summary>
        public double? MaghribMinutes;

        public AsrJuristicMethod Asr = AsrJuristicMethod.Standard;

        /// <summary>Minutes added to each computed time, in <see cref="PrayerType"/> order.</summary>
        public double[] Offsets = new double[6];

        public MinuteRounding Rounding = MinuteRounding.Nearest;

        /// <summary>The sun's position is taken once per date instead of at each time.</summary>
        public bool SunAtDayStart;

        /// <summary>Height of the city for sunrise and Maghrib; 0 for sea level.</summary>
        public double ElevationMeters;

        /// <summary>What changes in Ramadan.</summary>
        public List<RamadanChange> Ramadan = new List<RamadanChange>();

        /// <summary>All six times come from this calendar.</summary>
        public WholeDayCalendar Calendar = WholeDayCalendar.None;

        /// <summary>Prayers whose value the user changed: from the plain values, beside the whole-day calendar of the others.</summary>
        public List<PrayerType> OutsideCalendar = new List<PrayerType>();

        /// <summary>Prayers that the user changed, by a value or a night rule. They stay beside a polar rule that is a calendar.</summary>
        public List<PrayerType> Changed = new List<PrayerType>();

        /// <summary>The user's own night rule, if any.</summary>
        public NightRules UserNight;

        /// <summary>Fajr and Isha where nights are short; null limits both to angle/60 of the night.</summary>
        public NightRules Night;

        /// <summary>When the mosque calls at another time than the computed one, per prayer. The first that applies wins.</summary>
        public Dictionary<PrayerType, List<AdhanHabit>> Habits = new Dictionary<PrayerType, List<AdhanHabit>>();

        /// <summary>A mosque's fixed clock times are left out: the method is used in another country than its city's.</summary>
        public bool IgnoresFixedClocks;

        /// <summary>Name of a polar rule of the method file, or <see cref="PolarRule.Source"/>.</summary>
        public string Polar;

        /// <summary>A polar rule with its own numbers; replaces <see cref="Polar"/>.</summary>
        public PolarRule CustomPolar;

        /// <summary>Maghrib is never limited to a share of the night (Shia presets).</summary>
        public bool MaghribIsNeverLimited;

        /// <summary>An Isha a fixed time after Maghrib that would pass the next Fajr is combined with Maghrib (presets).</summary>
        public bool CombinesIshaPastFajr;

        /// <summary>The whole-day calendar in use, wherever the method file names it.</summary>
        public WholeDayCalendar ActiveCalendar =>
            Calendar != WholeDayCalendar.None ? Calendar : Night?.Fajr?.Calendar ?? WholeDayCalendar.None;

        public PrayerMethod Copy()
        {
            var copy = (PrayerMethod)MemberwiseClone();
            copy.Offsets = (double[])Offsets.Clone();
            copy.Ramadan = new List<RamadanChange>(Ramadan);
            copy.OutsideCalendar = new List<PrayerType>(OutsideCalendar);
            copy.Changed = new List<PrayerType>(Changed);
            copy.Habits = new Dictionary<PrayerType, List<AdhanHabit>>(Habits);
            return copy;
        }

        /// <exception cref="FormatException">Thrown for a value this calculator does not know: a silent skip would give wrong times.</exception>
        public static PrayerMethod Read(JsonObject json)
        {
            JsonObject p = json.Object("parameters") ?? throw new FormatException("A method has no parameters.");
            json.AllowOnly("a method", "parameters", "high_latitude", "adhan", "polar");
            p.AllowOnly("a method's parameters", "fajr_angle", "isha_angle", "isha_interval_min", "maghrib_angle", "asr_school",
                "rounding", "sun_epoch", "horizon", "formula", "offsets_min", "ramadan");
            if (p.Has("horizon")) Choose(p.Text("horizon"), "horizon", ("elevation", true)); // the city's height is in its own row
            var method = new PrayerMethod
            {
                FajrAngle = p.Number("fajr_angle") ?? throw new FormatException("A method has no Fajr angle."),
                IshaAngle = p.Number("isha_angle"),
                IshaMinutes = p.Number("isha_interval_min"),
                MaghribAngle = p.Number("maghrib_angle"),
                Asr = ReadAsr(p.Text("asr_school")),
                Rounding = Choose(p.Text("rounding") ?? "nearest", "rounding",
                    ("nearest", MinuteRounding.Nearest), ("up", MinuteRounding.Up), ("down", MinuteRounding.Down)),
                SunAtDayStart = Choose(p.Text("sun_epoch") ?? "event", "sun_epoch", ("event", false), ("day_start", true)),
                Calendar = p.Has("formula")
                    ? Choose(p.Text("formula"), "formula", ("eurotakvim", WholeDayCalendar.Diyanet), ("norway", WholeDayCalendar.Norway))
                    : WholeDayCalendar.None,
                Night = NightRules.Read(json.Object("high_latitude")),
                Polar = json.Text("polar")
            };
            if (method.IshaAngle == null && method.IshaMinutes == null)
            {
                throw new FormatException("A method has neither an Isha angle nor Isha minutes.");
            }
            AddMinutes(method.Offsets, p.Object("offsets_min"));
            foreach (object item in p.List("ramadan") ?? new List<object>())
            {
                method.Ramadan.Add(RamadanChange.Read((JsonObject)item));
            }
            JsonObject adhan = json.Object("adhan");
            if (adhan != null)
            {
                foreach (KeyValuePair<string, object> pair in adhan)
                {
                    method.Habits[ReadPrayer(pair.Key)] = ((List<object>)pair.Value).ConvertAll(x => AdhanHabit.Read((JsonObject)x));
                }
            }
            return method;
        }

        public static AsrJuristicMethod ReadAsr(string name) => Choose(name ?? "standard", "asr_school",
            ("standard", AsrJuristicMethod.Standard), ("hanafi", AsrJuristicMethod.Hanafi));

        public static PrayerType ReadPrayer(string name) => Choose(name, "prayer",
            ("fajr", PrayerType.Fajr), ("sunrise", PrayerType.Sunrise), ("dhuhr", PrayerType.Dhuhr),
            ("asr", PrayerType.Asr), ("maghrib", PrayerType.Maghrib), ("isha", PrayerType.Isha));

        public static void AddMinutes(double[] target, JsonObject minutes)
        {
            if (minutes == null) return;
            foreach (string name in minutes.Keys)
            {
                target[(int)ReadPrayer(name)] += minutes.Number(name, 0);
            }
        }

        public static T Choose<T>(string name, string field, params (string Name, T Value)[] options)
        {
            foreach ((string Name, T Value) option in options)
            {
                if (option.Name == name) return option.Value;
            }
            throw new FormatException($"Unknown {field}: \"{name}\".");
        }
    }

    /// <summary>What a method changes in Ramadan.</summary>
    internal sealed class RamadanChange
    {
        public double? IshaMinutes;
        public double[] Offsets = new double[6];

        public static RamadanChange Read(JsonObject json)
        {
            json.AllowOnly("a Ramadan change", "isha_interval_min", "offset_min");
            var change = new RamadanChange { IshaMinutes = json.Number("isha_interval_min") };
            PrayerMethod.AddMinutes(change.Offsets, json.Object("offset_min"));
            return change;
        }
    }

    internal enum NightRuleKind
    {
        Angle, AngleBased, NightShare, Interval, ReferenceShare, ReferenceShareCap, Moonsighting, SeasonalCurve, Window, Calendar
    }

    /// <summary>
    /// Gives the minutes between Fajr and sunrise, or between sunset and Isha. The meaning of the value depends
    /// on the rule; see <see cref="Calculation.NightRuleCalculator"/>.
    /// </summary>
    internal sealed class NightRule
    {
        public NightRuleKind Kind;
        public double Angle;

        /// <summary>Night share, minutes or reference latitude. NaN as a latitude: the nearest one where every angle is reached.</summary>
        public double Value;
        public string Variant;
        public double[] Curve;
        public NightWindow[] Windows;
        public double OffsetMinutes;
        public WholeDayCalendar Calendar = WholeDayCalendar.None;

        public static NightRule Read(JsonObject json)
        {
            if (json == null) return null;
            json.AllowOnly("a night rule", "rule", "value", "angle", "offset_min");
            string name = json.Text("rule");
            var rule = new NightRule
            {
                Kind = PrayerMethod.Choose(name, "night rule",
                    ("angle", NightRuleKind.Angle), ("angle_based", NightRuleKind.AngleBased),
                    ("night_share", NightRuleKind.NightShare), ("interval", NightRuleKind.Interval),
                    ("ref_share", NightRuleKind.ReferenceShare), ("ref_share_cap", NightRuleKind.ReferenceShareCap),
                    ("moonsighting", NightRuleKind.Moonsighting), ("seasonal_curve", NightRuleKind.SeasonalCurve),
                    ("window", NightRuleKind.Window), ("eurotakvim", NightRuleKind.Calendar), ("norway", NightRuleKind.Calendar)),
                Angle = json.Number("angle", 0),
                OffsetMinutes = json.Number("offset_min", 0)
            };
            switch (rule.Kind)
            {
                case NightRuleKind.Calendar:
                    rule.Calendar = name == "norway" ? WholeDayCalendar.Norway : WholeDayCalendar.Diyanet;
                    break;
                case NightRuleKind.NightShare:
                case NightRuleKind.Interval:
                case NightRuleKind.ReferenceShare:
                case NightRuleKind.ReferenceShareCap:
                    rule.Value = json.Number("value") ?? throw new FormatException($"The night rule {name} has no value.");
                    break;
                case NightRuleKind.Moonsighting:
                    rule.Variant = json.Text("value");
                    if (rule.Variant != null) PrayerMethod.Choose(rule.Variant, "twilight", ("ahmer", true), ("abyad", true));
                    break;
                case NightRuleKind.SeasonalCurve:
                    rule.Curve = Numbers(json.List("value"));
                    if (rule.Curve.Length % 2 != 1) throw new FormatException("A seasonal curve is incomplete.");
                    break;
                case NightRuleKind.Window:
                    rule.Windows = json.List("value").ConvertAll(x => NightWindow.Read((JsonObject)x)).ToArray();
                    if (rule.Windows.Length == 0) throw new FormatException("A window rule has no window.");
                    break;
            }
            return rule;
        }

        public static double[] Numbers(List<object> list) => list.ConvertAll(x => (double)x).ToArray();
    }

    /// <summary>A part of the year with its own gap, or its own angle with an optional limit. Dates are month * 100 + day.</summary>
    internal sealed class NightWindow
    {
        public int From;
        public int To;

        /// <summary>a, b, c of a + b h + c h² minutes, h = length of the night in units of 100 minutes; null when an angle is used.</summary>
        public double[] Gap;

        public double Angle;
        public double? CapMinutes;

        /// <summary>Minutes after midnight that Isha does not pass, or that Fajr does not precede.</summary>
        public double? UntilClock;

        public static NightWindow Read(JsonObject json)
        {
            json.AllowOnly("a window", "from", "to", "gap", "angle", "cap", "until");
            var window = new NightWindow
            {
                From = int.Parse(json.Text("from")),
                To = int.Parse(json.Text("to")),
                CapMinutes = json.Number("cap"),
                UntilClock = json.Has("until") ? AdhanHabit.ReadClock(json.Text("until")) : (double?)null
            };
            if (json.Has("angle")) window.Angle = json.Number("angle", 0);
            else window.Gap = NightRule.Numbers(json.List("gap") ?? throw new FormatException("A window has neither a gap nor an angle."));
            return window;
        }
    }

    /// <summary>The night rules of Fajr and Isha, with other rules for cities closer to the equator.</summary>
    internal sealed class NightRules
    {
        public NightRule Fajr;
        public NightRule Isha;

        /// <summary>Used instead of these rules below <see cref="BelowLatitude"/>, north or south.</summary>
        public NightRules Below;
        public double BelowLatitude;

        public NightRules At(double latitude)
        {
            NightRules rules = this;
            while (rules.Below != null && Math.Abs(latitude) < rules.BelowLatitude) rules = rules.Below;
            return rules;
        }

        /// <summary>The rules without those of one prayer, at every latitude.</summary>
        public NightRules Without(PrayerType prayer) => new NightRules
        {
            Fajr = prayer == PrayerType.Fajr ? null : Fajr,
            Isha = prayer == PrayerType.Isha ? null : Isha,
            Below = Below?.Without(prayer),
            BelowLatitude = BelowLatitude
        };

        public static NightRules Read(JsonObject json)
        {
            if (json == null) return null;
            json.AllowOnly("the night rules", "fajr", "isha", "below_lat", "lat");
            JsonObject below = json.Object("below_lat");
            return new NightRules
            {
                Fajr = NightRule.Read(json.Object("fajr")),
                Isha = NightRule.Read(json.Object("isha")),
                Below = Read(below),
                BelowLatitude = below?.Number("lat") ?? 0
            };
        }
    }

    /// <summary>A mosque's own adhan time: a fixed clock time, or minutes from another time of the day.</summary>
    internal sealed class AdhanHabit
    {
        public enum Season { Always, Ramadan, OutsideRamadan, Dates, Weekday }

        public double? FixedClock;

        /// <summary>The time that <see cref="OffsetMinutes"/> counts from; null means the plain sunset.</summary>
        public PrayerType? Anchor;
        public double OffsetMinutes;

        public Season When = Season.Always;
        public int From;
        public int To;

        /// <summary>1 Monday to 7 Sunday.</summary>
        public int IsoWeekday;

        public bool Applies(DateTime date, bool isRamadan)
        {
            switch (When)
            {
                case Season.Ramadan: return isRamadan;
                case Season.OutsideRamadan: return !isRamadan;
                case Season.Weekday: return (date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek) == IsoWeekday;
                case Season.Dates:
                    int day = date.Month * 100 + date.Day;
                    return From <= To ? From <= day && day <= To : day >= From || day <= To; // may cross the new year
                default: return true;
            }
        }

        public static AdhanHabit Read(JsonObject json)
        {
            json.AllowOnly("an adhan habit", "fixed", "anchor", "offset_min", "when");
            var habit = new AdhanHabit();
            if (json.Has("fixed"))
            {
                habit.FixedClock = ReadClock(json.Text("fixed"));
            }
            else
            {
                string anchor = json.Text("anchor");
                habit.Anchor = anchor == "sunset" ? (PrayerType?)null : PrayerMethod.ReadPrayer(anchor);
                habit.OffsetMinutes = json.Number("offset_min") ?? throw new FormatException("An adhan habit has no offset.");
            }
            if (!json.Has("when")) return habit;
            if (json["when"] is string season)
            {
                habit.When = PrayerMethod.Choose(season, "when", ("ramadan", Season.Ramadan), ("outside_ramadan", Season.OutsideRamadan));
                return habit;
            }
            JsonObject when = json.Object("when");
            when.AllowOnly("the season of an adhan habit", "from", "to", "weekday");
            if (when.Has("weekday"))
            {
                habit.When = Season.Weekday;
                habit.IsoWeekday = (int)when.Number("weekday", 0);
                if (habit.IsoWeekday < 1 || habit.IsoWeekday > 7) throw new FormatException("A weekday must be 1 to 7.");
            }
            else
            {
                habit.When = Season.Dates;
                habit.From = int.Parse(when.Text("from").Replace("-", ""));
                habit.To = int.Parse(when.Text("to").Replace("-", ""));
            }
            return habit;
        }

        /// <summary>"HH:MM" as minutes after midnight.</summary>
        public static double ReadClock(string text)
        {
            string[] parts = text.Split(':');
            int hour = int.Parse(parts[0]), minute = int.Parse(parts[1]);
            if (hour < 0 || hour > 23 || minute < 0 || minute > 59) throw new FormatException($"\"{text}\" is not a clock time.");
            return hour * 60 + minute;
        }
    }
}
