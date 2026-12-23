using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using NUnit.Framework;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>What each setting changes, and what it leaves alone.</summary>
    [TestFixture]
    public class PrayerSettingsTests
    {
        private const string DataFile = "Assets/GamePause/SalahEvents/PrayerTimes/Unity/Resources/GamePause/world-prayer-methods.json";
        private const string Istanbul = "TR/istanbul";
        private const string Karachi = "PK/karachi";
        private const string Riyadh = "SA/ar-riyad-riyadh";
        private const string Oslo = "NO/oslo";
        private const string Vienna = "AT/wien-vienna";
        private const string Helsinki = "FI/helsinki-helsingfors";
        private static readonly DateTime OutsideRamadan = new DateTime(2027, 5, 10);
        private static readonly DateTime InRamadan = new DateTime(2027, 2, 20);

        private PrayerMethodDatabase _database;

        [OneTimeSetUp]
        public void LoadDatabase()
        {
            // Unity runs tests in the project's root, dotnet in the output folder.
            string root = File.Exists(DataFile) ? "." : TestContext.CurrentContext.TestDirectory;
            while (root != null && !File.Exists(Path.Combine(root, DataFile))) root = Path.GetDirectoryName(root);
            Assert.IsNotNull(root, "The method file was not found.");
            _database = PrayerMethodDatabase.Parse(File.ReadAllText(Path.Combine(root, DataFile)));
        }

        private PrayerMethod Method(string city) => _database.FindCity(city).Method;

        private PrayerMethod Apply(string city, PrayerSettings settings) => SettingsApplier.Apply(Method(city), settings, _database);

        private PrayerDay Day(string city, DateTime date, PrayerSettings settings = null) =>
            new CityPrayerCalculator(_database, settings).Calculate(date, _database.PlaceOf(_database.FindCity(city)));

        private static PrayerSettings Everything() => new PrayerSettings
        {
            MethodCityId = Istanbul,
            Preset = CalculationMethod.Qom,
            ShiaMarja = ShiaMarja.Sistani,
            FajrAngle = 15.1,
            IshaAngle = 14.3,
            IshaMinutes = 77.5,
            Asr = AsrJuristicMethod.Hanafi,
            NightRule = HighLatitudeRule.SeventhOfNight,
            CustomPolarRule = new PolarRule
            {
                When = PolarCondition.DayLength, Times = PolarTimes.NearestPlace, FromLatitude = 60.5,
                MinDayHours = 4.25, MaxDayHours = 20, Latitude = 50
            },
            UseMosqueHabits = false,
            Minutes = new PrayerTimeAdjustments(1, -2, 3, -4, 5, -120),
            Ramadan = RamadanMode.Off,
            RamadanShiftDays = -2
        };

        // ----- JSON -----

        [Test]
        public void ToJson_Defaults_WritesNothing()
        {
            Assert.AreEqual("{}", new PrayerSettings().ToJson());
            Assert.AreEqual("{}", PrayerSettings.FromJson("{}").ToJson());
        }

        [Test]
        public void ToJson_WritesTheDocumentedNames()
        {
            var settings = new PrayerSettings
            {
                Preset = CalculationMethod.UmmAlQura, Asr = AsrJuristicMethod.Standard, FajrAngle = 15,
                PolarRule = PolarEstimationRule.ShortDays, Minutes = new PrayerTimeAdjustments(fajr: 2), RamadanShiftDays = 1
            };

            Assert.AreEqual("{\"preset\":\"UmmAlQura\",\"parameters\":{\"fajr_angle\":15,\"asr_school\":\"standard\"}," +
                            "\"polar\":\"short_days\",\"minutes\":{\"fajr\":2},\"ramadan\":{\"shift_days\":1}}", settings.ToJson());
        }

        [Test]
        public void Json_RoundTrip_KeepsEveryValue()
        {
            PrayerSettings expected = Everything();

            PrayerSettings actual = PrayerSettings.FromJson(expected.ToJson());

            Assert.AreEqual(expected.ToJson(), actual.ToJson());
            foreach (var field in typeof(PrayerSettings).GetFields().Where(x => !x.IsLiteral && x.FieldType != typeof(PolarRule)))
            {
                Assert.AreEqual(field.GetValue(expected), field.GetValue(actual), field.Name);
                Assert.AreNotEqual(field.GetValue(new PrayerSettings()), field.Name == nameof(PrayerSettings.PolarRule)
                    ? "not set beside a custom rule" : field.GetValue(expected), field.Name + " is not covered by this test");
            }
            foreach (var field in typeof(PolarRule).GetFields().Where(x => !x.IsLiteral))
            {
                Assert.AreEqual(field.GetValue(expected.CustomPolarRule), field.GetValue(actual.CustomPolarRule), field.Name);
            }
        }

        [Test]
        public void Json_RoundTrip_KeepsEveryName()
        {
            foreach (PolarEstimationRule rule in Enum.GetValues(typeof(PolarEstimationRule)))
            {
                Assert.AreEqual(rule, PrayerSettings.FromJson(new PrayerSettings { PolarRule = rule }.ToJson()).PolarRule);
            }
            foreach (CalculationMethod preset in Enum.GetValues(typeof(CalculationMethod)))
            {
                Assert.AreEqual(preset, PrayerSettings.FromJson(new PrayerSettings { Preset = preset }.ToJson()).Preset);
            }
            foreach (HighLatitudeRule rule in Enum.GetValues(typeof(HighLatitudeRule)))
            {
                Assert.AreEqual(rule, PrayerSettings.FromJson(new PrayerSettings { NightRule = rule }.ToJson()).NightRule);
            }
        }

        [TestCase("")]
        [TestCase("null")]
        [TestCase("[]")]
        [TestCase("{\"cty\":\"TR/istanbul\"}")]
        [TestCase("{\"city\":5}")]
        [TestCase("{\"preset\":\"3\"}")]
        [TestCase("{\"preset\":3}")]
        [TestCase("{\"preset\":\"ummalqura\"}")]
        [TestCase("{\"shia_marja\":\"Nobody\"}")]
        [TestCase("{\"parameters\":[]}")]
        [TestCase("{\"parameters\":{\"fajr\":15}}")]
        [TestCase("{\"parameters\":{\"fajr_angle\":\"15\"}}")]
        [TestCase("{\"parameters\":{\"fajr_angle\":90}}")]
        [TestCase("{\"parameters\":{\"asr_school\":\"maliki\"}}")]
        [TestCase("{\"night_rule\":\"seventh\"}")]
        [TestCase("{\"polar\":\"mecca\"}")]
        [TestCase("{\"polar\":45}")]
        [TestCase("{\"polar\":{}}")]
        [TestCase("{\"polar\":{\"when\":\"no_sun\",\"method\":\"latitude\",\"lat\":50}}")]
        [TestCase("{\"polar\":{\"when\":\"no_sun\",\"method\":\"latitude\",\"latitude\":80}}")]
        [TestCase("{\"mosque_habits\":\"no\"}")]
        [TestCase("{\"minutes\":{\"witr\":1}}")]
        [TestCase("{\"minutes\":{\"fajr\":1.5}}")]
        [TestCase("{\"minutes\":{\"fajr\":1e300}}")]
        [TestCase("{\"minutes\":{\"fajr\":121}}")]
        [TestCase("{\"ramadan\":\"on\"}")]
        [TestCase("{\"ramadan\":{\"mode\":\"auto\"}}")]
        [TestCase("{\"ramadan\":{\"shift_days\":3}}")]
        public void FromJson_BadText_ThrowsFormatException(string json)
        {
            var error = Assert.Throws<FormatException>(() => PrayerSettings.FromJson(json));
            Assert.IsNotEmpty(error.Message);
        }

        [Test]
        public void ToJson_InvalidSettings_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new PrayerSettings { FajrAngle = double.NaN }.ToJson());
        }

        // ----- Validation and copies -----

        [Test]
        public void Validate_AcceptsDefaultsAndLimits()
        {
            Assert.IsTrue(new PrayerSettings().Validate().IsValid);
            Assert.IsTrue(Everything().Validate().IsValid, Everything().Validate().GetErrorMessage());
            Assert.IsTrue(new PrayerSettings { FajrAngle = 10, IshaAngle = 25, IshaMinutes = 150, RamadanShiftDays = 2 }.Validate().IsValid);
            Assert.IsTrue(new PrayerSettings { CustomPolarRule = new PolarRule { MinDayHours = 0, MaxDayHours = 24, Latitude = 60, FromLatitude = 90 } }
                .Validate().IsValid);
        }

        private static IEnumerable<PrayerSettings> Invalid()
        {
            foreach (double angle in new[] { 9.9, 25.1, double.NaN, double.PositiveInfinity })
            {
                yield return new PrayerSettings { FajrAngle = angle };
                yield return new PrayerSettings { IshaAngle = angle };
            }
            foreach (double minutes in new[] { 29, 151, double.NaN }) yield return new PrayerSettings { IshaMinutes = minutes };
            yield return new PrayerSettings { RamadanShiftDays = 3 };
            yield return new PrayerSettings { RamadanShiftDays = -3 };
            yield return new PrayerSettings { Minutes = new PrayerTimeAdjustments(isha: 121) };
            yield return new PrayerSettings { Minutes = new PrayerTimeAdjustments(fajr: -121) };
            yield return new PrayerSettings { Preset = (CalculationMethod)99 };
            yield return new PrayerSettings { PolarRule = (PolarEstimationRule)2 }; // the removed Mecca rule
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { MinDayHours = 19 } };
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { MinDayHours = -1 } };
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { MaxDayHours = 25 } };
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { MaxDayHours = double.NaN } };
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { Latitude = 61 } };
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { Latitude = double.NaN } };
            yield return new PrayerSettings { CustomPolarRule = new PolarRule { FromLatitude = 91 } };
        }

        [Test]
        public void Validate_RejectsValuesOutOfRange()
        {
            int i = 0;
            foreach (PrayerSettings settings in Invalid())
            {
                Assert.AreEqual(1, settings.Validate().Errors.Count, $"Case {i++}: {settings.Validate().GetErrorMessage()}");
            }
        }

        [Test]
        public void Copy_IsIndependent()
        {
            PrayerSettings original = Everything();
            string before = original.ToJson();

            PrayerSettings copy = original.Copy();
            Assert.AreEqual(before, copy.ToJson());
            copy.CustomPolarRule.Latitude = 48;
            copy.FajrAngle = 12;

            Assert.AreEqual(before, original.ToJson());
        }

        // ----- Ramadan -----

        [Test]
        public void IsRamadan_Automatic_FollowsTheCalendarAndTheShift()
        {
            // Calculated Umm al-Qura: 8 February to 8 March 2027.
            var first = new DateTime(2027, 2, 8);
            DateTime last = first;
            while (RamadanCalendar.IsRamadan(last.AddDays(1))) last = last.AddDays(1);
            Assert.That((last - first).Days + 1, Is.EqualTo(29).Or.EqualTo(30));

            for (int shift = -RamadanCalendar.MaxShiftDays; shift <= RamadanCalendar.MaxShiftDays; shift++)
            {
                var settings = new PrayerSettings { RamadanShiftDays = shift };
                Assert.IsFalse(settings.IsRamadan(first.AddDays(shift - 1)), $"the day before, shift {shift}");
                Assert.IsTrue(settings.IsRamadan(first.AddDays(shift)), $"the first day, shift {shift}");
                Assert.IsTrue(settings.IsRamadan(last.AddDays(shift).AddHours(23)), $"the last day, shift {shift}");
                Assert.IsFalse(settings.IsRamadan(last.AddDays(shift + 1)), $"the day after, shift {shift}");
            }
        }

        [Test]
        public void IsRamadan_ByHand_IgnoresTheDate()
        {
            Assert.IsTrue(new PrayerSettings { Ramadan = RamadanMode.On }.IsRamadan(OutsideRamadan));
            Assert.IsFalse(new PrayerSettings { Ramadan = RamadanMode.Off }.IsRamadan(InRamadan));
        }

        [Test]
        public void RamadanCalendar_NextTenYears_HasOneMonthPerLunarYear()
        {
            var starts = new List<DateTime>();
            for (var day = new DateTime(2027, 1, 1); day.Year <= 2036; day = day.AddDays(1))
            {
                if (RamadanCalendar.IsRamadan(day) && !RamadanCalendar.IsRamadan(day.AddDays(-1))) starts.Add(day);
            }

            Assert.AreEqual(11, starts.Count); // two in 2030
            for (int i = 1; i < starts.Count; i++) Assert.That((starts[i] - starts[i - 1]).Days, Is.InRange(354, 355));
        }

        // ----- Applying -----

        [Test]
        public void Apply_Defaults_ChangesNoTime()
        {
            foreach (string city in new[] { Istanbul, Karachi, Riyadh, Oslo, Vienna, Helsinki })
            {
                PrayerMethod method = Apply(city, new PrayerSettings());
                Assert.AreNotSame(Method(city), method);
                Assert.AreEqual(Describe(Method(city)), Describe(method));
            }
        }

        [Test]
        public void Apply_NeverChangesItsInput()
        {
            PrayerSettings withoutPreset = Everything();
            withoutPreset.Preset = null;
            withoutPreset.MethodCityId = null;
            foreach (string city in new[] { Istanbul, Karachi, Riyadh, Oslo, Vienna, Helsinki })
            {
                foreach (PrayerSettings settings in new[] { Everything(), withoutPreset, new PrayerSettings { MethodCityId = city, Asr = AsrJuristicMethod.Hanafi, UseMosqueHabits = false } })
                {
                    string method = Describe(Method(city)), json = settings.ToJson();
                    PrayerMethod result = Apply(city, settings);
                    Assert.AreEqual(method, Describe(Method(city)), city);
                    Assert.AreEqual(json, settings.ToJson(), city);
                    Assert.AreNotSame(settings.CustomPolarRule ?? new PolarRule(), result.CustomPolar);
                }
            }
        }

        [Test]
        public void MethodCity_ReplacesTheMethod()
        {
            PrayerMethod method = Apply(Karachi, new PrayerSettings { MethodCityId = Istanbul });
            Assert.AreEqual(Describe(Method(Istanbul)), Describe(method));
            Assert.Throws<ArgumentException>(() => Apply(Karachi, new PrayerSettings { MethodCityId = "TR/nowhere" }));
        }

        [Test]
        public void MethodCity_KeepsItsHeight()
        {
            PrayerCity high = _database.Cities.First(x => x.Method.ElevationMeters > 0);
            Assert.AreEqual(high.Method.ElevationMeters, Apply(Karachi, new PrayerSettings { MethodCityId = high.Id }).ElevationMeters);
        }

        [Test]
        public void Preset_KeepsTheCitysAsrSchool()
        {
            Assert.AreEqual(AsrJuristicMethod.Hanafi, Method(Karachi).Asr);
            var settings = new PrayerSettings { Preset = CalculationMethod.ISNA };

            PrayerMethod method = Apply(Karachi, settings);

            Assert.AreEqual(AsrJuristicMethod.Hanafi, method.Asr);
            Assert.AreEqual(15, method.FajrAngle);
            Assert.AreEqual(AsrJuristicMethod.Standard, Apply(Riyadh, settings).Asr);
            settings.Asr = AsrJuristicMethod.Standard;
            Assert.AreEqual(AsrJuristicMethod.Standard, Apply(Karachi, settings).Asr);
        }

        [Test]
        public void Preset_WinsOverTheMethodCity()
        {
            PrayerMethod method = Apply(Istanbul, new PrayerSettings { Preset = CalculationMethod.UmmAlQura, MethodCityId = Karachi });

            Assert.AreEqual(18.5, method.FajrAngle);
            Assert.AreEqual(90, method.IshaMinutes);
            Assert.AreEqual(120, method.Ramadan.Single().IshaMinutes);
            Assert.IsEmpty(method.Habits);
            Assert.IsNull(method.Polar);
        }

        [Test]
        public void FajrAngle_RemovesOnlyFajrsHabit()
        {
            Assert.That(Method(Istanbul).Habits.Keys, Does.Contain(PrayerType.Fajr));
            var settings = new PrayerSettings { FajrAngle = 15 };

            PrayerMethod method = Apply(Istanbul, settings);
            PrayerDay day = Day(Istanbul, OutsideRamadan, settings);

            Assert.AreEqual(15, method.FajrAngle);
            CollectionAssert.AreEquivalent(Method(Istanbul).Habits.Keys.Where(x => x != PrayerType.Fajr), method.Habits.Keys);
            Assert.AreEqual(day.Start.Fajr, day.Adhan.Fajr);
            Assert.AreEqual(Method(Istanbul).IshaAngle, method.IshaAngle);
        }

        [Test]
        public void ChangedValue_KeepsTheHabitsOfOtherPrayers()
        {
            // A city with a habit for a prayer besides the changed one.
            PrayerCity city = _database.Cities.First(x => x.Method.Habits.ContainsKey(PrayerType.Dhuhr) || x.Method.Habits.ContainsKey(PrayerType.Maghrib));
            PrayerMethod method = Apply(city.Id, new PrayerSettings { FajrAngle = 15, IshaAngle = 15, Asr = AsrJuristicMethod.Standard });
            CollectionAssert.AreEquivalent(city.Method.Habits.Keys.Except(new[] { PrayerType.Fajr, PrayerType.Asr, PrayerType.Isha }), method.Habits.Keys);
            Assert.IsNotEmpty(method.Habits);
        }

        [Test]
        public void Istanbul_FajrBeginsBeforeTheAdhanOutsideRamadan()
        {
            PrayerDay day = Day(Istanbul, OutsideRamadan);
            Assert.Less(day.Start.Fajr, day.Adhan.Fajr);

            PrayerDay withoutHabits = Day(Istanbul, OutsideRamadan, new PrayerSettings { UseMosqueHabits = false });
            Assert.AreEqual(day.Start.Fajr, withoutHabits.Start.Fajr);
            foreach (PrayerType prayer in Enum.GetValues(typeof(PrayerType)))
            {
                Assert.AreEqual(withoutHabits.Start.Get(prayer), withoutHabits.Adhan.Get(prayer), prayer.ToString());
            }
        }

        [Test]
        public void Isha_AngleAndMinutesReplaceEachOther()
        {
            PrayerMethod minutes = Apply(Istanbul, new PrayerSettings { IshaMinutes = 90 });
            Assert.AreEqual(90, minutes.IshaMinutes);
            Assert.IsNull(minutes.IshaAngle);

            PrayerMethod angle = Apply(Riyadh, new PrayerSettings { IshaAngle = 17 });
            Assert.AreEqual(17, angle.IshaAngle);
            Assert.IsNull(angle.IshaMinutes);

            PrayerMethod both = Apply(Riyadh, new PrayerSettings { IshaAngle = 17, IshaMinutes = 100 });
            Assert.AreEqual(17, both.IshaAngle);
            Assert.IsNull(both.IshaMinutes);
        }

        [Test]
        public void ChangedIsha_ClearsTheRamadanChanges()
        {
            Assert.IsNotEmpty(Method(Riyadh).Ramadan);
            Assert.IsEmpty(Apply(Riyadh, new PrayerSettings { IshaMinutes = 100 }).Ramadan);
            Assert.IsNotEmpty(Apply(Riyadh, new PrayerSettings { FajrAngle = 18, Asr = AsrJuristicMethod.Hanafi }).Ramadan);
            Assert.IsNotEmpty(Apply(Riyadh, new PrayerSettings { Minutes = new PrayerTimeAdjustments(1), UseMosqueHabits = false }).Ramadan);
        }

        [TestCase(Vienna)]
        [TestCase(Oslo)]
        public void ChangedValue_KeepsAWholeDayCalendarForTheOtherPrayers(string city)
        {
            var date = new DateTime(2027, 4, 20); // every prayer comes from the calendar, and the sun reaches every angle
            PrayerPlace place = _database.PlaceOf(_database.FindCity(city));
            PrayerDay usual = new CityPrayerCalculator(_database).Calculate(date, place);
            foreach ((PrayerSettings settings, PrayerType changed) in new[]
                     {
                         (new PrayerSettings { FajrAngle = 14 }, PrayerType.Fajr), (new PrayerSettings { IshaMinutes = 65 }, PrayerType.Isha),
                         (new PrayerSettings { Asr = AsrJuristicMethod.Hanafi }, PrayerType.Asr)
                     })
            {
                PrayerDay day = new CityPrayerCalculator(_database, settings).Calculate(date, place);
                foreach (PrayerType prayer in Enum.GetValues(typeof(PrayerType)))
                {
                    if (prayer == changed) Assert.AreNotEqual(usual.Adhan.Get(prayer), day.Adhan.Get(prayer), $"{changed}");
                    else Assert.AreEqual(usual.Adhan.Get(prayer), day.Adhan.Get(prayer), $"{prayer} after a change of {changed}");
                }
            }
        }

        [Test]
        public void UnknownCity_FailsAtOnce()
        {
            Assert.Throws<ArgumentException>(() => new CityPrayerCalculator(_database, new PrayerSettings { MethodCityId = "TR/atlantis" }));
        }

        [Test]
        public void ChangedValue_DropsOnlyItsOwnNightRule()
        {
            Assert.IsNotNull(Method(Helsinki).Night.Below);

            NightRules fajr = Apply(Helsinki, new PrayerSettings { FajrAngle = 15 }).Night;
            NightRules isha = Apply(Helsinki, new PrayerSettings { IshaAngle = 15 }).Night;
            NightRules asr = Apply(Helsinki, new PrayerSettings { Asr = AsrJuristicMethod.Hanafi }).Night;

            Assert.IsNull(fajr.Fajr);
            Assert.AreSame(Method(Helsinki).Night.Isha, fajr.Isha);
            Assert.IsNull(isha.Isha);
            Assert.AreSame(Method(Helsinki).Night.Fajr, isha.Fajr);
            Assert.AreSame(Method(Helsinki).Night.Fajr, asr.Fajr);
            Assert.AreSame(Method(Helsinki).Night.Isha, asr.Isha);
            NightRules below = Method(Helsinki).Night.Below;
            Assert.IsNull(fajr.Below.Fajr);
            Assert.AreSame(below.Isha, fajr.Below.Isha);
            Assert.IsNull(isha.Below.Isha);
            Assert.AreSame(below.Fajr, isha.Below.Fajr);
            Assert.AreSame(below.Fajr, asr.Below.Fajr);
            Assert.AreSame(below.Isha, asr.Below.Isha);
            Assert.AreEqual(Method(Helsinki).Night.BelowLatitude, asr.BelowLatitude);
        }

        [Test]
        public void NightRule_ReplacesTheCitysRulesAndCalendar()
        {
            foreach (string city in new[] { Vienna, Oslo, Helsinki, Istanbul })
            {
                PrayerMethod method = Apply(city, new PrayerSettings { NightRule = HighLatitudeRule.SeventhOfNight, FajrAngle = 14 });
                Assert.AreEqual(WholeDayCalendar.None, method.ActiveCalendar, city);
                Assert.IsNull(method.Night.Below, city);
                Assert.AreEqual(NightRuleKind.NightShare, method.Night.Fajr.Kind, city);
                Assert.AreEqual(14, method.Night.Fajr.Angle, city); // the user's value, not the city's
                Assert.AreEqual(1.0 / 7, method.Night.Isha.Value, city);
            }
            Assert.IsNull(Apply(Oslo, new PrayerSettings { NightRule = HighLatitudeRule.AngleBased }).Night);
            CollectionAssert.AreEquivalent(Method(Istanbul).Habits.Keys,
                Apply(Istanbul, new PrayerSettings { NightRule = HighLatitudeRule.SeventhOfNight }).Habits.Keys);
        }

        // ----- Polar rule -----

        private PolarRule Polar(string city, PrayerSettings settings) => SettingsApplier.ResolvePolar(Apply(city, settings), _database);

        [Test]
        public void Polar_NorwayKeepsItsOwnDaysOnlyWithItsCalendar()
        {
            Assert.IsNull(Polar(Oslo, new PrayerSettings()));
            PolarRule mwl = _database.FindPolarRule("mwl");
            Assert.IsNull(Polar(Oslo, new PrayerSettings { FajrAngle = 16 }), "the calendar stays for the other prayers");
            Assert.AreEqual(mwl.Write(), Polar(Oslo, new PrayerSettings { NightRule = HighLatitudeRule.AngleBased }).Write());
            Assert.AreEqual(mwl.Write(), Polar(Istanbul, new PrayerSettings()).Write());
            Assert.AreEqual(mwl.Write(), Polar(Oslo, new PrayerSettings { PolarRule = PolarEstimationRule.ReferenceLatitude }).Write());
        }

        // events.compute with the rule "mwl": the sun sets after midnight, and Isha stays at least 40 minutes after Maghrib.
        [TestCase("2027-05-17", "00:19", "00:59")]
        [TestCase("2027-07-26", "00:28", "01:08")]
        [TestCase("2027-07-27", "00:10", "00:50")]
        public void Polar_TromsoWithSunsetAfterMidnight_KeepsFortyMinutesToIsha(string date, string maghrib, string isha)
        {
            var settings = new PrayerSettings { PolarRule = PolarEstimationRule.ReferenceLatitude };
            PrayerDay day = new CityPrayerCalculator(_database, settings)
                .Calculate(DateTime.Parse(date), _database.PlaceOf(_database.FindCity("NO/troms")));

            Assert.AreEqual(maghrib, day.GetLocalAdhan(PrayerType.Maghrib).ToString("HH:mm"));
            Assert.AreEqual(isha, day.GetLocalAdhan(PrayerType.Isha).ToString("HH:mm"));
        }

        [Test]
        public void Polar_TheUsersChoiceWins()
        {
            foreach (PolarEstimationRule rule in Enum.GetValues(typeof(PolarEstimationRule)))
            {
                Assert.AreEqual(_database.FindPolarRule(PresetMethods.Name(rule)).Write(), Polar(Istanbul, new PrayerSettings { PolarRule = rule }).Write());
            }
            var custom = new PolarRule { Latitude = 50 };
            Assert.AreEqual(50, Polar(Oslo, new PrayerSettings { PolarRule = PolarEstimationRule.Egypt, CustomPolarRule = custom }).Latitude);
        }

        [Test]
        public void Polar_ShiaPresetFollowsTheMarjaUnlessARuleIsChosen()
        {
            var settings = new PrayerSettings { Preset = CalculationMethod.Qom, ShiaMarja = ShiaMarja.Sistani };
            Assert.AreEqual(PolarTimes.NearestDayAndNight, Polar(Oslo, settings).Times);

            settings.PolarRule = PolarEstimationRule.Diyanet;
            Assert.AreEqual(PolarTimes.DiyanetCalendar, Polar(Oslo, settings).Times);

            settings.PolarRule = null;
            settings.Preset = CalculationMethod.ISNA; // the marja belongs to the Shia presets only
            Assert.AreEqual(PolarTimes.ReferenceLatitude, Polar(Oslo, settings).Times);
        }

        [Test]
        public void ResolvePolar_UnknownNameThrows()
        {
            PrayerMethod method = Method(Istanbul).Copy();
            method.Polar = "nowhere";
            Assert.Throws<FormatException>(() => SettingsApplier.ResolvePolar(method, _database));
            method.Polar = null;
            Assert.IsNotNull(SettingsApplier.ResolvePolar(method, _database));
        }

        /// <summary>Everything in a method that the settings can change.</summary>
        private static string Describe(PrayerMethod m)
        {
            string Rule(NightRule r) => r == null ? "-" : $"{r.Kind} {r.Angle} {r.Value} {r.Variant} {r.Calendar} {r.OffsetMinutes}";
            string Rules(NightRules r) => r == null ? "-" : $"[{Rule(r.Fajr)}; {Rule(r.Isha)}; {r.BelowLatitude} {Rules(r.Below)}]";
            string habits = string.Join(",", m.Habits.Select(x => $"{x.Key}:{x.Value.Count}"));
            string ramadan = string.Join(",", m.Ramadan.Select(x => $"{x.IshaMinutes} {string.Join(" ", x.Offsets)}"));
            return $"{m.FajrAngle}|{m.IshaAngle}|{m.IshaMinutes}|{m.Asr}|{string.Join(" ", m.Offsets)}|{m.Rounding}|{m.SunAtDayStart}|" +
                   $"{m.ElevationMeters}|{m.Calendar}|{Rules(m.Night)}|{habits}|{ramadan}|{m.Polar}|{m.CustomPolar?.Latitude}";
        }
    }
}
