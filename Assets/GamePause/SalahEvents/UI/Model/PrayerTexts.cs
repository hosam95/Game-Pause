using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// Every word on the package's screens, in one place to translate or change. {0} and {1} are filled in.
    /// The rules' names and descriptions follow README.md, which gives their sources.
    /// </summary>
    [Serializable]
    public sealed class PrayerTexts
    {
        /// <summary>.NET formats. "h:mm tt" gives a 12-hour clock.</summary>
        public string TimeFormat = "H:mm";
        public string DateFormat = "dddd d MMMM";

        /// <summary>Such as "ar" or "tr", for the names of days and months. Empty is English.</summary>
        public string Culture = "";

        public string Title = "Prayer times";
        public string MethodTitle = "Choose another method";
        public string SettingsTitle = "More settings";
        public string LocationTitle = "Choose a city";

        /// <summary>In the order of <see cref="PrayerType"/>.</summary>
        public string[] Prayers = { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" };

        public string CityAndCountry = "{0}, {1}";
        public string NearCity = "{1} km from {0}";
        public string ChangeTimes = "Change prayer times";

        // Where the times come from
        public string FromSource = "Automatic, from: {0}";
        public string FromEstimate = "Automatic, by an estimate for the region";
        public string FromFarCity = "Automatic, by the method of {0}";
        public string FromPlayer = "Your choice: {0}";
        public string Checked = "Checked against a local timetable";
        public string SameCountry = "From another source in the same country";
        public string Stated = "From a local source, not checked against a timetable";
        public string Unverified = "Not verified: we have nothing from local mosques";
        public string FarAway = "Not verified for your place";
        public string ShowReason = "Why these times?";
        public string HideReason = "Hide the reason";
        public string YouAreIn = "You are in or near {0}.";
        public string YouAreFrom = "You are {1} km from {0}, the nearest city in our list.";
        public string CheckedReason = "The times follow: {0}. We compared them with its timetable.";
        public string SameCountryReason = "We found no timetable for {1} itself, so the times follow another source of the country: {0}.";
        public string StatedReason = "The times follow: {0}. We had no timetable to compare them with.";
        public string UnverifiedReason = "We found no timetable from mosques in {1}. The times are an estimate from what is usual in the region. Please compare them with your mosque.";
        public string ChangeLocation = "Wrong place? Change location";

        // Today
        public string SunDoesNotRise = "The sun does not rise here today.";
        public string SunDoesNotSet = "The sun does not set here today.";
        public string PolarRuleInUse = "The times follow: {0}.";
        public string ChangeRule = "Change the rule";
        public string RamadanCalculated = "Ramadan (calculated)";
        public string NoRamadanCalculated = "Not Ramadan (calculated)";
        public string RamadanByPlayer = "Ramadan (set by you)";
        public string NoRamadanByPlayer = "Not Ramadan (set by you)";
        public string ChangeRamadan = "Different where you are?";

        // A prayer's row
        public string AutomaticTime = "automatic {0}";
        public string MovedBadge = "{0} min";
        public string SetToMosque = "Set {0} to the time your mosque calls";
        public string SetSunrise = "Set sunrise, the end of Fajr";
        public string MovedEveryDay = "{0} min, every day. Automatic is {1}.";
        public string AutomaticIs = "Automatic is {0}.";
        public string EarlierAsr = "Earlier Asr";
        public string EarlierAsrWho = "Shafi'i, Maliki, Hanbali";
        public string LaterAsr = "Later Asr";
        public string LaterAsrWho = "Hanafi";
        public string BigMove = "That is a big change. It may fit today but not in another season. Try another method.";
        public string BigMoveAsr = "That is a big change. It may fit today but not in another season. Check the two kinds of Asr above, or try another method.";
        public string SeeMethods = "See other methods";
        public string Undo = "Undo";
        public string Done = "Done";
        public string TapToChange = "Is one time different at your mosque? Select it.";
        public string SeveralWrong = "Several times are wrong";
        public string YourChanges = "Your changes";
        public string ReturnToAutomatic = "Return to automatic";
        public string Undone = "Undone: {0}";
        public string BackToAutomatic = "Back to automatic";

        // The list of changes
        public string ChangedMethod = "Method: {0}";
        public string ChangedMinutes = "{0} {1} min";
        public string ChangedFajrAngle = "Fajr angle {0}\u00b0";
        public string ChangedIshaAngle = "Isha angle {0}\u00b0";
        public string ChangedIshaMinutes = "Isha {0} min after Maghrib";
        public string ChangedNightRule = "Short nights: {0}";
        public string ChangedPolarRule = "No sunrise or sunset: {0}";
        public string ChangedMarja = "Shia ruling: {0}";
        public string ChangedHabits = "Called when the time begins";
        public string ChangedRamadanOn = "It is Ramadan";
        public string ChangedRamadanOff = "It is not Ramadan";
        public string ChangedRamadanShift = "Ramadan: {0}";

        // Choose another method
        public string MethodHelp = "Pick the one your mosque follows. The times stay for your place; only the way to work them out changes. Under each: how today would differ from automatic.";
        public string Automatic = "Automatic";
        public string AutomaticMethodDetail = "The times chosen for your place";
        public string SearchMethod = "Search a city or organisation";
        public string AsInCity = "As in another city";
        public string AsOrganisation = "As an organisation says";
        public string CityMethod = "{0}'s method";
        public string NoFixedTimes = "Times that mosques abroad fix by the clock are not copied to another country.";
        public string SameTimesToday = "Same times today";
        public string DifferentToday = "{0} min";
        public string NothingFound = "Nothing found.";
        public string MoreFound = "{0} more. Type to find them.";

        // More settings
        public string SettingsHelp = "You rarely need these. Automatic is right for most players.";
        public string ChangedBadge = "Changed";
        public string RamadanHelp = "In some cities Isha or Fajr is called at another time in Ramadan.";
        public string Ramadan = "Ramadan";
        public string IsRamadan = "It is Ramadan";
        public string IsNotRamadan = "It is not";
        public string RamadanShiftHelp = "Does it start on another day where you are?";
        public string AsCalculated = "As calculated";
        public string DayLater = "{0} day later";
        public string DaysLater = "{0} days later";
        public string DayEarlier = "{0} day earlier";
        public string DaysEarlier = "{0} days earlier";
        public string WhenToCall = "When to call";
        public string WhenMosquesCall = "When mosques call (automatic)";
        public string WhenTimeBegins = "As soon as the time begins";
        public string WhenToCallHelp = "Some mosques call a little after the time begins, or at a fixed clock time.";
        public string ExactValues = "Exact values";
        public string ExactValuesHelp = "Use these only if your mosque publishes them. The angle says how far the sun is below the horizon.";
        public string Angle = "Angle";
        public string MinutesAfterMaghrib = "Minutes after Maghrib";
        public string Degrees = "{0}\u00b0";
        public string Minutes = "{0} min";
        public string TodayTime = "Today: {0} {1}";
        public string TodayTimes = "Today: {0}";
        public string ShortNights = "Short summer nights";
        public string ShortNightsHelp = "In summer it may not get fully dark here. Then Fajr and Isha need a rule.";
        public string AutomaticNightRule = "The rule of your city's timetable or method.";
        public string NoSun = "Days without sunrise or sunset";
        public string NoSunHelp = "Religious bodies differ here. We do not say which is right.";
        public string AutomaticPolarRule = "The Muslim World League's rule";
        public string NorwegianPolarRule = "The joint Norwegian timetable";
        public string OwnNumbers = "My own numbers";
        public string OwnNumbersDetail = "For experts.";
        public string FromLatitude = "From latitude";
        public string ShortestDay = "Shortest day, hours";
        public string LongestDay = "Longest day, hours";
        public string TimesOfLatitude = "Take times from latitude";
        public string When = "When";
        public string TimesFrom = "Times from";
        public string WrongNumbers = "These numbers cannot be used, so the last ones stay. Latitudes: {0} to {1}. The shortest day must not be longer than the longest.";
        public string ShiaRuling = "Shia ruling";
        public string ShiaRulingHelp = "Used on such days, unless you choose a rule above.";
        public string OnlyWhereNeeded = "Rules for very short nights, and for days without a sunrise or sunset, appear only in places that have them.";
        public string PolarOnlyWhereNeeded = "Rules for days without a sunrise or sunset appear only in places that have them.";
        public string AboutData = "About the data";
        public string AboutDataHelp = "It records what mosques do. It does not give religious rulings.";

        // Location
        public string WhereAreYou = "Where are you?";
        public string WhereAreYouHelp = "Prayer times depend on your place. Until we know it, no prayer will be called.";
        public string UseMyLocation = "Use my location";
        public string Searching = "Looking for your location\u2026";
        public string LocationFailed = "We could not find your location. Please choose a city.";
        public string ChooseCity = "Choose a city";
        public string SearchCity = "Search a city or country";
        public string LocationHelp = "Pick the nearest city in the list.";

        /// <summary>In the order of <see cref="CalculationMethod"/>.</summary>
        public Choice[] Organisations =
        {
            new Choice("Egyptian General Authority of Survey", "Egypt"),
            new Choice("Umm al-Qura University, Mecca", "Saudi Arabia"),
            new Choice("Muslim World League", "Used in parts of Europe and the Far East"),
            new Choice("Islamic Society of North America", "USA"),
            new Choice("University of Islamic Sciences, Karachi", "Pakistan, India, Bangladesh, Afghanistan"),
            new Choice("Institute of Geophysics, Tehran", "Iran, Shia"),
            new Choice("Leva Institute, Qom", "Shia"),
            new Choice("Muslims of France", "France"),
            new Choice("Spiritual Administration of Muslims of Russia", "Russia"),
            new Choice("Islamic Religious Council of Singapore", "Singapore")
        };

        /// <summary>In the order of <see cref="HighLatitudeRule"/>.</summary>
        public Choice[] NightRules =
        {
            new Choice("No limit", "Fajr and Isha can come very close together."),
            new Choice("Half of the night", "Reported historical practice in Bulghar."),
            new Choice("One seventh of the night", "Hanafi authorities; Moonsighting Committee."),
            new Choice("Share of the night by angle", "Limits Fajr and Isha to part of the night. From PrayTimes.org."),
            new Choice("Same share of the night as at latitude 45\u00b0", "Muslim World League, Islamic Fiqh Council.")
        };

        public Choice PolarMuslimWorldLeague = new Choice("Muslim World League", "Uses the times of latitude 45\u00b0, only on days without a sunrise or sunset.");
        public Choice PolarSaudiCouncil = new Choice("Saudi Council of Senior Scholars", "Uses the nearest place where day and night are normal.");
        public Choice PolarEgypt = new Choice("Dar al-Ifta of Egypt", "Uses the gaps between Mecca's prayers. Also on very short and very long days.");
        public Choice PolarDiyanet = new Choice("Diyanet and the European Council for Fatwa", "Uses Diyanet's calendar, all year in the far north.");
        public Choice PolarShortDays = new Choice("Latitude 45\u00b0, also on very short days", "Not the rule of any religious body. Fits Murmansk's timetable best.");

        /// <summary>In the order of <see cref="ShiaMarja"/>.</summary>
        public string[] Marjas = { "Khamenei", "Sistani", "Makarem Shirazi" };

        /// <summary>In the order of <see cref="PolarCondition"/>.</summary>
        public string[] PolarConditions = { "No sunrise or sunset", "Also short and long days", "Every day" };

        /// <summary>In the order of <see cref="PolarTimes"/>.</summary>
        public string[] PolarSources = { "That latitude", "Nearest normal place", "Gaps between Mecca's prayers", "Diyanet's calendar", "Nearest place with day and night" };

        /// <summary>A name and the line under it.</summary>
        [Serializable]
        public struct Choice
        {
            public string Name;
            public string Detail;

            public Choice(string name, string detail)
            {
                Name = name;
                Detail = detail;
            }
        }

        #region Sentences

        public string Prayer(PrayerType prayer) => Prayers[(int)prayer];
        public string Time(DateTime time) => time.ToString(TimeFormat, FindCulture());
        public string Date(DateTime date) => date.ToString(DateFormat, FindCulture());
        public string Number(double value) => value.ToString("0.##", FindCulture());

        /// <summary>With + or a real minus sign.</summary>
        public string Signed(int minutes) => (minutes < 0 ? "\u2212" : "+") + Math.Abs(minutes).ToString(CultureInfo.InvariantCulture);

        /// <summary>The name in Latin letters: the method file writes "K\u0101bul (Kabul)".</summary>
        public static string CityName(PrayerCity city)
        {
            int open = city.Name.LastIndexOf('(');
            return open > 0 && city.Name.EndsWith(")") ? city.Name.Substring(open + 1, city.Name.Length - open - 2) : city.Name;
        }

        public string City(PrayerCity city) => string.Format(CityAndCountry, CityName(city), city.Country);

        /// <summary>The heading: the listed city, or how far it is when the times are not its own.</summary>
        public string Place(PrayerPlace place, bool far) =>
            far ? string.Format(NearCity, CityName(place.City), Number(Math.Round(place.DistanceKm))) : City(place.City);

        /// <summary>Who the times come from, in one line.</summary>
        public string Source(PrayerTimesModel model)
        {
            PrayerSettings settings = model.Settings;
            PrayerCity city = model.Place.City;
            if (settings.Preset.HasValue || settings.MethodCityId != null) return string.Format(FromPlayer, Method(model));
            if (model.IsFarAway) return string.Format(FromFarCity, CityName(city));
            return city.Basis == MethodBasis.Convention || city.SourceName == null ? FromEstimate : string.Format(FromSource, city.SourceName);
        }

        public string Sure(Sureness sureness)
        {
            switch (sureness)
            {
                case Sureness.Checked: return Checked;
                case Sureness.SameCountry: return SameCountry;
                case Sureness.Stated: return Stated;
                case Sureness.Unverified: return Unverified;
                default: return FarAway;
            }
        }

        /// <summary>The answer to "Why these times?", about the automatic times.</summary>
        public string Reason(PrayerTimesModel model)
        {
            PrayerCity city = model.Place.City;
            string name = CityName(city);
            string where = model.Place.DistanceKm < 30 ? YouAreIn : YouAreFrom;
            string why = city.Basis == MethodBasis.OwnSource ? CheckedReason
                : city.Basis == MethodBasis.SameCountry ? SameCountryReason
                : city.Basis == MethodBasis.Stated ? StatedReason : UnverifiedReason;
            if (city.SourceName == null) why = UnverifiedReason;
            return string.Format(where, name, Number(Math.Round(model.Place.DistanceKm))) + " " + string.Format(why, city.SourceName, name);
        }

        /// <summary>The method in use.</summary>
        public string Method(PrayerTimesModel model)
        {
            PrayerSettings settings = model.Settings;
            if (settings.Preset.HasValue) return Organisations[(int)settings.Preset.Value].Name;
            PrayerCity city = model.Database.FindCity(settings.MethodCityId);
            return city == null ? Automatic : string.Format(CityMethod, CityName(city));
        }

        public Choice PolarRule(PolarEstimationRule rule)
        {
            switch (rule)
            {
                case PolarEstimationRule.ReferenceLatitude: return PolarMuslimWorldLeague;
                case PolarEstimationRule.NearestNormalLatitude: return PolarSaudiCouncil;
                case PolarEstimationRule.Egypt: return PolarEgypt;
                case PolarEstimationRule.Diyanet: return PolarDiyanet;
                case PolarEstimationRule.ShortDays: return PolarShortDays;
                default: throw new ArgumentOutOfRangeException(nameof(rule));
            }
        }

        /// <summary>Whose rule gives the times on a day without sunrise or sunset.</summary>
        public string PolarRuleName(PrayerTimesModel model)
        {
            PrayerSettings settings = model.Settings;
            if (settings.CustomPolarRule != null) return OwnNumbers;
            if (settings.PolarRule.HasValue) return PolarRule(settings.PolarRule.Value).Name;
            bool shia = settings.Preset == CalculationMethod.Tehran || settings.Preset == CalculationMethod.Qom;
            return shia ? Marjas[(int)settings.ShiaMarja] : AutomaticPolarRuleName(model);
        }

        public string AutomaticPolarRuleName(PrayerTimesModel model) => model.HasOwnPolarTimetable ? NorwegianPolarRule : AutomaticPolarRule;

        public string RamadanShift(int days)
        {
            if (days == 0) return AsCalculated;
            string text = days > 0 ? (days == 1 ? DayLater : DaysLater) : (days == -1 ? DayEarlier : DaysEarlier);
            return string.Format(text, Math.Abs(days));
        }

        public string RamadanToday(PrayerTimesModel model)
        {
            bool byPlayer = model.Settings.Ramadan != RamadanMode.Automatic;
            return model.Day.IsRamadan ? (byPlayer ? RamadanByPlayer : RamadanCalculated) : (byPlayer ? NoRamadanByPlayer : NoRamadanCalculated);
        }

        /// <summary>How today differs from automatic, such as "Fajr +3, Isha \u22122 min".</summary>
        /// <param name="minutes">From <see cref="PrayerTimesModel.CompareMethod"/>.</param>
        public string Differences(IReadOnlyList<int> minutes)
        {
            string[] parts = Enumerable.Range(0, minutes.Count).Where(i => minutes[i] != 0).Select(i => $"{Prayers[i]} {Signed(minutes[i])}").ToArray();
            return parts.Length == 0 ? SameTimesToday : string.Format(DifferentToday, string.Join(", ", parts));
        }

        /// <summary>A line of the list of changes.</summary>
        public string Change(SettingsChange change, PrayerTimesModel model)
        {
            PrayerSettings s = model.Settings;
            switch (change.Kind)
            {
                case ChangeKind.Method: return string.Format(ChangedMethod, Method(model));
                case ChangeKind.Minutes: return string.Format(ChangedMinutes, Prayer(change.Prayer), Signed(model.GetMovedMinutes(change.Prayer)));
                case ChangeKind.Asr: return s.Asr == AsrJuristicMethod.Hanafi ? $"{LaterAsr} ({LaterAsrWho})" : EarlierAsr;
                case ChangeKind.FajrAngle: return string.Format(ChangedFajrAngle, Number(s.FajrAngle ?? 0));
                case ChangeKind.IshaAngle: return string.Format(ChangedIshaAngle, Number(s.IshaAngle ?? 0));
                case ChangeKind.IshaMinutes: return string.Format(ChangedIshaMinutes, Number(s.IshaMinutes ?? 0));
                case ChangeKind.NightRule: return string.Format(ChangedNightRule, NightRules[(int)(s.NightRule ?? 0)].Name);
                case ChangeKind.PolarRule: return string.Format(ChangedPolarRule, PolarRuleName(model));
                case ChangeKind.ShiaMarja: return string.Format(ChangedMarja, Marjas[(int)s.ShiaMarja]);
                case ChangeKind.MosqueHabits: return ChangedHabits;
                case ChangeKind.Ramadan: return s.Ramadan == RamadanMode.On ? ChangedRamadanOn : ChangedRamadanOff;
                case ChangeKind.RamadanShift: return string.Format(ChangedRamadanShift, RamadanShift(s.RamadanShiftDays));
                default: throw new ArgumentOutOfRangeException(nameof(change));
            }
        }

        #endregion

        #region Search

        /// <summary>Organisations whose name or detail contains the text.</summary>
        public IEnumerable<CalculationMethod> FindOrganisations(string text) =>
            Enum.GetValues(typeof(CalculationMethod)).Cast<CalculationMethod>()
                .Where(x => Contains(Organisations[(int)x].Name + " " + Organisations[(int)x].Detail, text));

        /// <summary>Cities whose name or country contains the text: those of the country first, names that begin with it before others, then by name.</summary>
        /// <param name="countryCode">Comes first. May be null.</param>
        public static List<PrayerCity> FindCities(PrayerMethodDatabase database, string text, string countryCode)
        {
            string wanted = Plain(text);
            return database.Cities.Where(x => Contains($"{x.Name} {x.Country}", text))
                .OrderByDescending(x => string.Equals(x.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(x => wanted.Length > 0 && (Plain(CityName(x)).StartsWith(wanted) || Plain(x.Name).StartsWith(wanted)))
                .ThenBy(x => Plain(CityName(x)), StringComparer.Ordinal).ToList();
        }

        private static bool Contains(string where, string text) => Plain(where).Contains(Plain(text));

        /// <summary>Small letters without accents, so that "istanbul" finds "\u0130stanbul" and "lodz" finds "\u0141\u00f3d\u017a".</summary>
        internal static string Plain(string text)
        {
            var plain = new StringBuilder();
            foreach (char c in (text ?? "").Trim().Normalize(NormalizationForm.FormD).ToLowerInvariant()) // in this order: a dotted capital I has no small letter
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == '\u02bb' || c == '\u2018' || c == '\'') continue;
                plain.Append(c == '\u0131' ? 'i' : c == '\u0142' ? 'l' : c == '\u00f8' ? 'o' : c == '\u0259' ? 'a' : c);
            }
            return plain.ToString();
        }

        #endregion

        private CultureInfo FindCulture()
        {
            if (string.IsNullOrEmpty(Culture)) return CultureInfo.InvariantCulture;
            try
            {
                return CultureInfo.GetCultureInfo(Culture);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture; // a device may lack it
            }
        }
    }
}
