using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using NUnit.Framework;

namespace GamePause.SalahEvents.UI.Tests
{
    /// <summary>What a prayer-time screen's buttons do to a place's times, and what they leave alone.</summary>
    [TestFixture]
    public class PrayerTimesModelTests
    {
        private const string DataFile = "Assets/GamePause/SalahEvents/PrayerTimes/Unity/Resources/GamePause/world-prayer-methods.json";
        private const string CairoId = "EG/al-qahirah-cairo";
        private const string IstanbulId = "TR/istanbul";
        private const string LondonId = "GB/london";
        private const string MurmanskId = "RU/murmansk";
        private const string KampalaId = "UG/kampala";
        private const string UnknownCityId = "XX/not-a-city";

        // Cairo on 2026-12-25, local clock: Fajr, Sunrise, Dhuhr, Asr, Maghrib, Isha.
        private static readonly string[] CairoTimes = { "05:16", "06:49", "11:55", "14:43", "17:01", "18:25" };

        private static readonly DateTime MorningUtc = new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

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

        // ----- helpers -----

        private static PrayerSettings Settings(params ChangeKind[] kinds)
        {
            var settings = new PrayerSettings();
            foreach (ChangeKind kind in kinds)
            {
                switch (kind)
                {
                    case ChangeKind.Method: settings.MethodCityId = IstanbulId; break;
                    case ChangeKind.Asr: settings.Asr = AsrJuristicMethod.Hanafi; break;
                    case ChangeKind.FajrAngle: settings.FajrAngle = 17; break;
                    case ChangeKind.IshaAngle: settings.IshaAngle = 16; break;
                    case ChangeKind.IshaMinutes: settings.IshaMinutes = 95; break;
                    case ChangeKind.NightRule: settings.NightRule = HighLatitudeRule.AngleBased; break;
                    case ChangeKind.PolarRule: settings.PolarRule = PolarEstimationRule.Diyanet; break;
                    case ChangeKind.ShiaMarja: settings.ShiaMarja = ShiaMarja.Sistani; break;
                    case ChangeKind.MosqueHabits: settings.UseMosqueHabits = false; break;
                    case ChangeKind.Ramadan: settings.Ramadan = RamadanMode.On; break;
                    case ChangeKind.RamadanShift: settings.RamadanShiftDays = 1; break;
                    default: break; // Minutes is made below
                }
            }
            return settings;
        }

        /// <summary>One change per kind, made through the public methods.</summary>
        private PrayerTimesModel ModelWith(ChangeKind kind)
        {
            var model = NewModel();
            switch (kind)
            {
                case ChangeKind.Method: model.ChooseCityMethod(IstanbulId); break;
                case ChangeKind.Minutes: model.Move(PrayerType.Fajr, 3); break;
                case ChangeKind.Asr: model.ChooseAsr(AsrJuristicMethod.Hanafi); model.Undo(new SettingsChange(ChangeKind.Asr)); model.ChooseAsr(AsrJuristicMethod.Standard); break;
                case ChangeKind.FajrAngle: model.StepFajrAngle(-2); break;
                case ChangeKind.IshaAngle: model.StepIshaAngle(-2); break;
                case ChangeKind.IshaMinutes: model.StepIshaMinutes(1); break;
                case ChangeKind.NightRule: model.ChooseNightRule(HighLatitudeRule.AngleBased); break;
                case ChangeKind.PolarRule: model.ChoosePolarRule(PolarEstimationRule.Diyanet); break;
                case ChangeKind.ShiaMarja: model.ChooseShiaMarja(ShiaMarja.Sistani); break;
                case ChangeKind.MosqueHabits: model.UseMosqueHabits(false); break;
                case ChangeKind.Ramadan: model.SetRamadan(RamadanMode.On); break;
                case ChangeKind.RamadanShift: model.StepRamadanShift(1); break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
            return model;
        }

        private PrayerTimesModel NewModel(PrayerSettings settings = null) => new PrayerTimesModel(_database, settings);

        private PrayerTimesModel CairoModel(PrayerSettings settings = null)
        {
            var model = NewModel(settings);
            model.SetPlace(_database.PlaceOf(_database.FindCity(CairoId)), MorningUtc);
            return model;
        }

        private PrayerTimesModel PlaceModel(string cityId, DateTime utc, PrayerSettings settings = null)
        {
            var model = NewModel(settings);
            model.SetPlace(_database.PlaceOf(_database.FindCity(cityId)), utc);
            return model;
        }

        /// <summary>A place far from every listed city, far to the north, with the clock of a listed one.</summary>
        private PrayerPlace FarNorthernPlace(string clockCityId)
        {
            PrayerCity city = _database.FindCity(clockCityId);
            return new PrayerPlace(city, new GeographicCoordinates(78, city.Coordinates.Longitude), city.TimeZoneName == null
                ? null : _database.FindClock(city.TimeZoneName), PlaceMatch.SameCountry, 1440);
        }

        private static string Clock(PrayerDay day, params PrayerType[] prayers) =>
            string.Join(" ", prayers.Select(p => day.GetLocalAdhan(p).ToString("HH:mm")));

        private static List<SettingsChange> Changes(PrayerTimesModel model) => model.Changes.ToList();

        private static IEnumerable<TestCaseData> EveryKind() => Enum.GetValues(typeof(ChangeKind)).Cast<ChangeKind>()
            .Select(kind => new TestCaseData(kind).SetName($"{kind}_IsListed_Undone_Alone"));

        // ----- no place -----

        [Test]
        public void NoPlace_DayAndAutomaticDay_AreNull_GetTime_Throws_ButSettingsCanBeEdited()
        {
            var model = NewModel();
            model.Move(PrayerType.Fajr, 3);

            Assert.IsNull(model.Place);
            Assert.IsNull(model.Day);
            Assert.IsNull(model.AutomaticDay);
            Assert.Throws<InvalidOperationException>(() => model.GetTime(PrayerType.Fajr));
            Assert.Throws<InvalidOperationException>(() => model.GetAutomaticTime(PrayerType.Fajr));
            Assert.AreEqual(3, model.Settings.Minutes.Fajr);
            Assert.AreEqual(1, Changes(model).Count);
        }

        // ----- new settings -----

        [Test]
        public void NewSettings_ChangeNothing_GiveTheCairoTimes()
        {
            var model = CairoModel();

            Assert.IsFalse(model.HasChanges);
            Assert.AreEqual(0, Changes(model).Count);
            Assert.AreEqual("{}", model.Settings.ToJson());
            for (int i = 0; i < 6; i++) Assert.AreEqual(0, model.GetDifference((PrayerType)i), (PrayerType)i + " differs");
            Assert.AreEqual(string.Join(" ", CairoTimes), Clock(model.Day,
                PrayerType.Fajr, PrayerType.Sunrise, PrayerType.Dhuhr, PrayerType.Asr, PrayerType.Maghrib, PrayerType.Isha));
        }

        // ----- moving -----

        [Test]
        public void Move_TouchesOnlyThePrayerNamed()
        {
            var model = CairoModel();

            model.Move(PrayerType.Fajr, 3);

            Assert.AreEqual(3, model.GetDifference(PrayerType.Fajr));
            for (int i = 1; i < 6; i++) Assert.AreEqual(0, model.GetDifference((PrayerType)i), (PrayerType)i + " differs");
            CollectionAssert.AreEqual(new[] { new SettingsChange(ChangeKind.Minutes, PrayerType.Fajr) }, Changes(model));
            Assert.AreEqual(3, model.Settings.Minutes.Fajr);
        }

        [Test]
        public void Move_RaisesSettingsChangedOnceWithTheNewMinutes_AndChanged()
        {
            var model = CairoModel();
            int changed = 0;
            var raised = new List<PrayerSettings>();
            model.Changed += () => changed++;
            model.SettingsChanged += raised.Add;

            model.Move(PrayerType.Fajr, 3);

            Assert.AreEqual(1, raised.Count);
            Assert.AreEqual(3, raised[0].Minutes.Fajr);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Move_StopsAtTheLimits()
        {
            var model = CairoModel();

            model.Move(PrayerType.Fajr, 500);
            Assert.AreEqual(PrayerSettings.MaxMinutes, model.GetMovedMinutes(PrayerType.Fajr));
            model.Move(PrayerType.Isha, -900);
            Assert.AreEqual(-PrayerSettings.MaxMinutes, model.GetMovedMinutes(PrayerType.Isha));
        }

        [Test]
        public void Move_AtALimit_RaisesNothing_CanMoveIsRight()
        {
            var model = CairoModel();
            int changed = 0;
            model.Changed += () => changed++;
            model.SettingsChanged += _ => changed++;

            model.Move(PrayerType.Fajr, 120);
            Assert.AreEqual(2, changed);
            Assert.IsTrue(model.CanMove(PrayerType.Fajr, 0));
            Assert.IsFalse(model.CanMove(PrayerType.Fajr, 1));
            Assert.IsTrue(model.CanMove(PrayerType.Fajr, -1));

            model.Move(PrayerType.Fajr, 1);
            Assert.AreEqual(2, changed);
            Assert.AreEqual(120, model.GetMovedMinutes(PrayerType.Fajr));

            model.UndoPrayer(PrayerType.Fajr);
            model.Move(PrayerType.Fajr, -120);
            Assert.IsFalse(model.CanMove(PrayerType.Fajr, -1));
            Assert.IsTrue(model.CanMove(PrayerType.Fajr, 1));
        }

        // ----- Asr -----

        [Test]
        public void ChooseAsr_Hanafi_ChangesOnlyAsr_ShowsTheKindInUse()
        {
            var model = CairoModel();
            PrayerDay before = model.Day;
            Assert.AreEqual(AsrJuristicMethod.Standard, model.AsrInUse);

            model.ChooseAsr(AsrJuristicMethod.Hanafi);

            Assert.AreEqual(AsrJuristicMethod.Hanafi, model.AsrInUse);
            Assert.AreEqual("15:24", model.Day.GetLocalAdhan(PrayerType.Asr).ToString("HH:mm"));
            Assert.AreEqual(41, model.GetDifference(PrayerType.Asr));
            for (int i = 0; i < 6; i++)
            {
                if (i == (int)PrayerType.Asr) continue;
                Assert.AreEqual(before.GetLocalAdhan((PrayerType)i), model.Day.GetLocalAdhan((PrayerType)i), (PrayerType)i + " moved");
            }
        }

        [Test]
        public void UndoPrayer_Asr_ClearsItsMinutesAndKind_UndoesNothingElse()
        {
            var model = CairoModel();
            model.ChooseAsr(AsrJuristicMethod.Hanafi);
            model.Move(PrayerType.Asr, 4);
            model.Move(PrayerType.Fajr, 3);

            model.UndoPrayer(PrayerType.Asr);

            Assert.IsNull(model.Settings.Asr);
            Assert.AreEqual(0, model.GetMovedMinutes(PrayerType.Asr));
            Assert.AreEqual(AsrJuristicMethod.Standard, model.AsrInUse);
            Assert.AreEqual(3, model.Settings.Minutes.Fajr);
            CollectionAssert.AreEqual(new[] { new SettingsChange(ChangeKind.Minutes, PrayerType.Fajr) }, Changes(model));
        }

        // ----- every kind of change -----

        [TestCaseSource(nameof(EveryKind))]
        public void Change_IsListed_UndoTakesItBack_KeepsTheOthers(ChangeKind kind)
        {
            var model = ModelWith(kind);
            model.Move(PrayerType.Isha, 2); // an unrelated change that must stay
            string ishaOnly = new PrayerSettings { Minutes = new PrayerTimeAdjustments(isha: 2) }.ToJson();

            SettingsChange change = Changes(model).First(x => x.Kind == kind); // Fajr comes before Isha
            model.Undo(change);

            CollectionAssert.DoesNotContain(Changes(model), change);
            Assert.AreEqual(2, model.Settings.Minutes.Isha);
            Assert.AreEqual(ishaOnly, model.Settings.ToJson());
        }

        // ----- undo -----

        [Test]
        public void ReturnToAutomatic_ClearsEveryChange()
        {
            var model = CairoModel(Settings(ChangeKind.Method, ChangeKind.Asr, ChangeKind.FajrAngle, ChangeKind.IshaMinutes,
                ChangeKind.MosqueHabits, ChangeKind.RamadanShift));
            model.Move(PrayerType.Maghrib, -5);

            model.ReturnToAutomatic();

            Assert.IsFalse(model.HasChanges);
            Assert.AreEqual("{}", model.Settings.ToJson());
            for (int i = 0; i < 6; i++) Assert.AreEqual(0, model.GetDifference((PrayerType)i));
        }

        [Test]
        public void UndoLastEdit_BringsEverythingBack_FalseWhenThereIsNothingToUndo()
        {
            var model = NewModel();
            Assert.IsFalse(model.CanUndoLastEdit);

            model.Move(PrayerType.Fajr, 3);
            model.ChooseAsr(AsrJuristicMethod.Hanafi);
            string json = model.Settings.ToJson();
            model.ReturnToAutomatic();
            Assert.IsTrue(model.CanUndoLastEdit);

            model.UndoLastEdit();

            Assert.AreEqual(json, model.Settings.ToJson());
            Assert.IsFalse(model.CanUndoLastEdit);
            model.UndoLastEdit(); // nothing left to take back
            Assert.AreEqual(json, model.Settings.ToJson());
        }

        [Test]
        public void UndoLastEdit_UndoingIsAlsoUndoable()
        {
            var model = CairoModel();
            model.Move(PrayerType.Fajr, 3);
            model.Undo(new SettingsChange(ChangeKind.Minutes, PrayerType.Fajr));
            Assert.IsTrue(model.CanUndoLastEdit);
            model.UndoLastEdit();
            Assert.AreEqual(3, model.GetMovedMinutes(PrayerType.Fajr));
            Assert.IsFalse(model.CanUndoLastEdit);
        }

        // ----- the place -----

        [Test]
        public void SetPlace_KeepsEveryChange_GivesTheNewCitysTimesWithTheMovedMinutes()
        {
            var model = CairoModel();
            model.Move(PrayerType.Fajr, 3);
            model.ChooseAsr(AsrJuristicMethod.Hanafi);
            model.SetRamadan(RamadanMode.Off);
            string json = model.Settings.ToJson();
            int settingsChanged = 0;
            model.SettingsChanged += _ => settingsChanged++;

            model.SetPlace(_database.PlaceOf(_database.FindCity(IstanbulId)), MorningUtc);

            Assert.AreEqual(json, model.Settings.ToJson());
            Assert.AreEqual(0, settingsChanged);
            PrayerDay automatic = model.AutomaticDay;
            Assert.AreEqual(3, model.GetDifference(PrayerType.Fajr));
            for (int i = 1; i < 6; i++)
            {
                if (i == (int)PrayerType.Asr) continue;
                Assert.AreEqual(automatic.GetLocalAdhan((PrayerType)i), model.Day.GetLocalAdhan((PrayerType)i), (PrayerType)i + " differs");
            }
        }

        // ----- the method -----

        [Test]
        public void ChooseCityMethod_ChoosePreset_ReplaceEachOther_UnknownCityKeepsTheSettings()
        {
            var model = CairoModel();

            model.ChooseCityMethod(IstanbulId);
            Assert.AreEqual(IstanbulId, model.Settings.MethodCityId);
            Assert.IsNull(model.Settings.Preset);

            model.ChoosePreset(CalculationMethod.ISNA);
            Assert.IsNull(model.Settings.MethodCityId);
            Assert.AreEqual(CalculationMethod.ISNA, model.Settings.Preset);

            string json = model.Settings.ToJson();
            Assert.Throws<ArgumentException>(() => model.ChooseCityMethod(UnknownCityId));
            Assert.AreEqual(json, model.Settings.ToJson());
            Assert.AreEqual(CalculationMethod.ISNA, model.Settings.Preset);

            model.ChooseAutomaticMethod();
            Assert.AreEqual("{}", model.Settings.ToJson());
            Assert.IsFalse(model.HasChanges);
        }

        [Test]
        public void SettingsWithAnUnknownCityId_ThatIdIsIgnoredTheOtherChangesStay()
        {
            var settings = PrayerSettings.FromJson($"{{\"city\":\"{UnknownCityId}\",\"minutes\":{{\"fajr\":3}},\"polar\":\"short_days\"}}");
            var model = CairoModel(settings);

            Assert.IsNull(model.Settings.MethodCityId);
            Assert.IsFalse(Changes(model).Any(x => x.Kind == ChangeKind.Method));
            Assert.AreEqual(3, model.GetDifference(PrayerType.Fajr));
            Assert.IsTrue(Changes(model).Any(x => x.Kind == ChangeKind.PolarRule));
            Assert.AreEqual(PolarEstimationRule.ShortDays, model.Settings.PolarRule);
        }

        [Test]
        public void CompareMethod_LeavesTheSettingsAlone_IgnoresThePlayersMinutes()
        {
            var model = CairoModel();
            CollectionAssert.AreEqual(new int[6], model.CompareMethod(null, null).ToList());
            List<int> untouched = model.CompareMethod(null, CalculationMethod.ISNA).ToList();
            model.Move(PrayerType.Fajr, 3);
            string json = model.Settings.ToJson();

            List<int> compared = model.CompareMethod(null, CalculationMethod.ISNA).ToList();

            Assert.AreEqual(json, model.Settings.ToJson());
            CollectionAssert.AreEqual(untouched, compared);
            Assert.Greater(compared[(int)PrayerType.Fajr], 10, "15 degrees is much later than Egypt's 19.5.");
        }

        // ----- angles and Isha minutes -----

        [Test]
        public void Angles_StepByHalfADegree_StopAtTheLimits()
        {
            var model = CairoModel();
            model.StepFajrAngle(1);
            Assert.AreEqual(18.5, model.Settings.FajrAngle);
            model.StepFajrAngle(-1);
            Assert.AreEqual(18, model.Settings.FajrAngle);
            model.StepFajrAngle(-100);
            Assert.AreEqual(10, model.Settings.FajrAngle);
            model.StepFajrAngle(-1);
            Assert.AreEqual(10, model.Settings.FajrAngle);
            model.StepFajrAngle(100);
            Assert.AreEqual(25, model.Settings.FajrAngle);
            model.StepFajrAngle(1);
            Assert.AreEqual(25, model.Settings.FajrAngle);

            model.StepIshaAngle(1);
            Assert.AreEqual(17.5, model.Settings.IshaAngle);
            model.StepIshaAngle(-100);
            Assert.AreEqual(10, model.Settings.IshaAngle);
            model.StepIshaAngle(100);
            Assert.AreEqual(25, model.Settings.IshaAngle);
        }

        [Test]
        public void IshaMinutes_StepByFive_StopAtTheLimits()
        {
            var model = CairoModel();
            model.UseIshaMinutes();
            Assert.AreEqual(90, model.Settings.IshaMinutes);
            model.StepIshaMinutes(1);
            Assert.AreEqual(95, model.Settings.IshaMinutes);
            model.StepIshaMinutes(-100);
            Assert.AreEqual(30, model.Settings.IshaMinutes);
            model.StepIshaMinutes(-1);
            Assert.AreEqual(30, model.Settings.IshaMinutes);
            model.StepIshaMinutes(100);
            Assert.AreEqual(150, model.Settings.IshaMinutes);
            model.StepIshaMinutes(1);
            Assert.AreEqual(150, model.Settings.IshaMinutes);
        }

        [Test]
        public void Isha_AngleAndMinutes_AreEitherOr()
        {
            var model = CairoModel();

            model.UseIshaMinutes();
            model.StepIshaMinutes(1);
            model.UseIshaAngle();
            Assert.IsNull(model.Settings.IshaMinutes);
            Assert.AreEqual(17, model.Settings.IshaAngle);

            model.UseIshaMinutes();
            Assert.IsNull(model.Settings.IshaAngle);
            Assert.AreEqual(90, model.Settings.IshaMinutes);

            model.UseAutomaticIsha();
            Assert.IsNull(model.Settings.IshaAngle);
            Assert.IsNull(model.Settings.IshaMinutes);
        }

        // ----- Ramadan -----

        [Test]
        public void Ramadan_SettingItByHand_ClearsTheShift_TheShiftStopsAtItsLimits()
        {
            var model = CairoModel();
            model.StepRamadanShift(2);
            Assert.AreEqual(2, model.Settings.RamadanShiftDays);

            model.SetRamadan(RamadanMode.On);

            Assert.AreEqual(0, model.Settings.RamadanShiftDays);
            Assert.IsFalse(Changes(model).Any(x => x.Kind == ChangeKind.RamadanShift));
            Assert.IsTrue(Changes(model).Any(x => x.Kind == ChangeKind.Ramadan));

            model.SetRamadan(RamadanMode.Automatic);
            model.StepRamadanShift(5);
            Assert.AreEqual(RamadanCalendar.MaxShiftDays, model.Settings.RamadanShiftDays);
            model.StepRamadanShift(-5);
            Assert.AreEqual(-RamadanCalendar.MaxShiftDays, model.Settings.RamadanShiftDays);
            model.StepRamadanShift(-5);
            Assert.AreEqual(-RamadanCalendar.MaxShiftDays, model.Settings.RamadanShiftDays);
        }

        [Test]
        public void IsRamadanSeason_ByDate_OrSetByHand()
        {
            var ramadan = CairoModel();
            ramadan.SetPlace(ramadan.Place, new DateTime(2027, 2, 15, 10, 0, 0, DateTimeKind.Utc));
            var winter = CairoModel();
            var byHand = CairoModel();
            byHand.SetRamadan(RamadanMode.On);
            var byHandOff = CairoModel();
            byHandOff.SetRamadan(RamadanMode.Off);

            Assert.IsTrue(ramadan.IsRamadanSeason);
            Assert.IsFalse(winter.IsRamadanSeason);
            Assert.IsTrue(byHand.IsRamadanSeason);
            Assert.IsTrue(byHandOff.IsRamadanSeason);
        }

        // ----- polar rules -----

        [Test]
        public void ChooseCustomPolarRule_ChecksTheNumbers_KeepsItsOwnCopy()
        {
            var model = CairoModel();
            var rule = new PolarRule { FromLatitude = 50, Latitude = 50 };

            rule.MinDayHours = 20;
            Assert.IsFalse(model.ChooseCustomPolarRule(rule));
            Assert.IsNull(model.Settings.CustomPolarRule);
            Assert.IsFalse(model.HasChanges);

            rule.MinDayHours = 4;
            Assert.IsTrue(model.ChooseCustomPolarRule(rule));
            Assert.IsNotNull(model.Settings.CustomPolarRule);

            rule.FromLatitude = 10;
            rule.Latitude = 60;
            Assert.AreEqual(50, model.Settings.CustomPolarRule.FromLatitude);
            Assert.AreEqual(50, model.Settings.CustomPolarRule.Latitude);
            Assert.AreEqual(4, model.Settings.CustomPolarRule.MinDayHours);
        }

        // ----- the place's sureness -----

        [Test]
        public void Sureness_ByTheCitiesSource_FarAwayWhenTheNearestCityIsFar()
        {
            Assert.AreEqual(Sureness.Checked, CairoModel().Sureness);
            Assert.AreEqual(Sureness.Unverified, PlaceModel(KampalaId, MorningUtc).Sureness);

            var far = NewModel();
            far.SetPlace(FarNorthernPlace(CairoId), MorningUtc);
            Assert.IsTrue(far.IsFarAway);
            Assert.AreEqual(Sureness.FarAway, far.Sureness);
        }

        [Test]
        public void NeedsNightRuleAndPolarRule_ByTheLatitude()
        {
            var cairo = CairoModel();
            Assert.IsFalse(cairo.NeedsNightRule);
            Assert.IsFalse(cairo.NeedsPolarRule);

            var london = PlaceModel(LondonId, MorningUtc);
            Assert.IsTrue(london.NeedsNightRule);
            Assert.IsFalse(london.NeedsPolarRule);

            var murmansk = PlaceModel(MurmanskId, MorningUtc);
            Assert.IsTrue(murmansk.NeedsNightRule);
            Assert.IsTrue(murmansk.NeedsPolarRule);
        }

        [Test]
        public void NeedsShiaMarja_OnlyWithTheShiaPresets()
        {
            var model = CairoModel();
            Assert.IsFalse(model.NeedsShiaMarja);
            model.ChoosePreset(CalculationMethod.Tehran);
            Assert.IsTrue(model.NeedsShiaMarja);
            model.ChoosePreset(CalculationMethod.Qom);
            Assert.IsTrue(model.NeedsShiaMarja);
            model.ChoosePreset(CalculationMethod.MuslimWorldLeague);
            Assert.IsFalse(model.NeedsShiaMarja);
        }

        // ----- the sun -----

        [Test]
        public void Sun_CairoRisesAndSets_MurmanskHasDaysWithoutSunriseAndWithoutSunset()
        {
            Assert.AreEqual(SunToday.RisesAndSets, CairoModel().Sun);
            Assert.AreEqual(SunToday.DoesNotRise, PlaceModel(MurmanskId, MorningUtc).Sun);
            Assert.AreEqual(SunToday.DoesNotSet,
                PlaceModel(MurmanskId, new DateTime(2027, 6, 21, 10, 0, 0, DateTimeKind.Utc)).Sun);
        }

        // ----- the day moving on -----

        [Test]
        public void SetTime_Cairo_BeforeMidnightNothingAfterMidnightTheNextDay()
        {
            var model = NewModel();
            model.SetPlace(_database.PlaceOf(_database.FindCity(CairoId)), new DateTime(2026, 12, 25, 21, 59, 0, DateTimeKind.Utc));
            Assert.AreEqual(new DateTime(2026, 12, 25), model.Date);
            int changed = 0;
            model.Changed += () => changed++;

            model.SetTime(new DateTime(2026, 12, 25, 21, 59, 59, DateTimeKind.Utc)); // midnight in Cairo is 22:00 UTC

            Assert.AreEqual(0, changed);
            model.SetTime(new DateTime(2026, 12, 25, 22, 30, 0, DateTimeKind.Utc));
            Assert.AreEqual(new DateTime(2026, 12, 26), model.Date);
            Assert.AreEqual(1, changed);
            model.SetTime(new DateTime(2026, 12, 25, 23, 0, 0, DateTimeKind.Utc));
            Assert.AreEqual(1, changed);
        }

        // ----- the settings -----

        [Test]
        public void Settings_IsACopy_EditingItChangesNothing()
        {
            var model = CairoModel();
            model.ChooseCustomPolarRule(new PolarRule());
            PrayerSettings copy = model.Settings;

            copy.Minutes = new PrayerTimeAdjustments(fajr: 7);
            copy.Asr = AsrJuristicMethod.Hanafi;
            copy.FajrAngle = 12;
            copy.CustomPolarRule.Latitude = 5;

            Assert.IsNull(model.Settings.Asr);
            Assert.IsNull(model.Settings.FajrAngle);
            Assert.AreEqual(0, model.GetDifference(PrayerType.Fajr));
            Assert.AreEqual(45, model.Settings.CustomPolarRule.Latitude);
        }
    }
}