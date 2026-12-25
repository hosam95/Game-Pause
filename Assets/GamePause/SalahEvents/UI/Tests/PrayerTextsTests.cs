using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using NUnit.Framework;

namespace GamePause.SalahEvents.UI.Tests
{
    /// <summary>The words the screens show: one per choice, filled in, found by search.</summary>
    [TestFixture]
    public class PrayerTextsTests
    {
        private const string DataFile = "Assets/GamePause/SalahEvents/PrayerTimes/Unity/Resources/GamePause/world-prayer-methods.json";
        private const string CairoId = "EG/al-qahirah-cairo";
        private const string KabulId = "AF/kabul-kabul";
        private const string IstanbulId = "TR/istanbul";
        private const string KampalaId = "UG/kampala";
        private const string MurmanskId = "RU/murmansk";
        private const string LondonId = "GB/london";

        private static readonly DateTime MorningUtc = new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

        private PrayerMethodDatabase _database;
        private PrayerTexts _texts = new PrayerTexts();

        [OneTimeSetUp]
        public void LoadDatabase()
        {
            // Unity runs tests in the project's root, dotnet in the output folder.
            string root = File.Exists(DataFile) ? "." : TestContext.CurrentContext.TestDirectory;
            while (root != null && !File.Exists(Path.Combine(root, DataFile))) root = Path.GetDirectoryName(root);
            Assert.IsNotNull(root, "The method file was not found.");
            _database = PrayerMethodDatabase.Parse(File.ReadAllText(Path.Combine(root, DataFile)));
        }

        [SetUp]
        public void NewTexts() => _texts = new PrayerTexts();

        private PrayerTimesModel Model(string cityId, Action<PrayerTimesModel> change = null)
        {
            var model = new PrayerTimesModel(_database);
            model.SetPlace(_database.PlaceOf(_database.FindCity(cityId)), MorningUtc);
            change?.Invoke(model);
            return model;
        }

        private static void NoBraces(string text)
        {
            Assert.IsNotEmpty(text);
            Assert.IsFalse(text.Contains("{"), text);
        }

        // ----- one word per choice -----

        [Test]
        public void EveryChoiceHasItsWord()
        {
            Assert.AreEqual(((Array)Enum.GetValues(typeof(PrayerType))).Length, _texts.Prayers.Length);
            Assert.AreEqual(Enum.GetValues(typeof(CalculationMethod)).Length, _texts.Organisations.Length);
            Assert.AreEqual(Enum.GetValues(typeof(HighLatitudeRule)).Length, _texts.NightRules.Length);
            Assert.AreEqual(Enum.GetValues(typeof(ShiaMarja)).Length, _texts.Marjas.Length);
            Assert.AreEqual(Enum.GetValues(typeof(PolarCondition)).Length, _texts.PolarConditions.Length);
            Assert.AreEqual(Enum.GetValues(typeof(PolarTimes)).Length, _texts.PolarSources.Length);
        }

        [Test]
        public void EveryPolarRuleHasItsChoice()
        {
            foreach (PolarEstimationRule rule in Enum.GetValues(typeof(PolarEstimationRule)).Cast<PolarEstimationRule>())
            {
                Assert.IsNotEmpty(_texts.PolarRule(rule).Name, rule + " has no name");
                Assert.IsNotEmpty(_texts.PolarRule(rule).Detail, rule + " has no detail");
            }
        }

        // ----- numbers and times -----

        [Test]
        public void Signed_ShowsAPlusOrARealMinus()
        {
            Assert.AreEqual("+3", _texts.Signed(3));
            Assert.AreEqual("+0", _texts.Signed(0));
            Assert.AreEqual("\u22123", _texts.Signed(-3));
        }

        [Test]
        public void Time_UsesTheFormatAndCulture_UnknownCultureIsSurvivable()
        {
            var time = new DateTime(2026, 12, 25, 17, 1, 0);
            Assert.AreEqual("17:01", _texts.Time(time));
            _texts.TimeFormat = "h:mm tt";
            Assert.AreEqual("5:01 PM", _texts.Time(time));

            _texts.Culture = "xx-nonsense";
            Assert.AreEqual("5:01 PM", _texts.Time(time));
            Assert.IsNotEmpty(_texts.Date(time));
        }

        // ----- cities -----

        [Test]
        public void CityName_TakesThePartInBrackets()
        {
            Assert.AreEqual("Kabul", PrayerTexts.CityName(_database.FindCity(KabulId)));
            Assert.AreEqual("Cairo", PrayerTexts.CityName(_database.FindCity(CairoId)));
        }

        [Test]
        public void Differences_ListsOnlyThePrayersThatDiffer()
        {
            Assert.AreEqual("Same times today", _texts.Differences(new[] { 0, 0, 0, 0, 0, 0 }));
            Assert.AreEqual("Fajr +3, Isha \u22122 min", _texts.Differences(new[] { 3, 0, 0, 0, 0, -2 }));
        }

        // ----- where the times come from -----

        [Test]
        public void Source_ByTheCitiesSource_ThePlayersChoice_AFarCity()
        {
            Assert.IsTrue(_texts.Source(Model(CairoId)).StartsWith("Automatic, from: "), _texts.Source(Model(CairoId)));
            Assert.AreEqual(_texts.FromEstimate, _texts.Source(Model(KampalaId)));
            Assert.AreEqual("Your choice: Muslim World League",
                _texts.Source(Model(CairoId, m => m.ChoosePreset(CalculationMethod.MuslimWorldLeague))));

            var far = new PrayerTimesModel(_database);
            far.SetPlace(new PrayerPlace(_database.FindCity(CairoId), new GeographicCoordinates(78, 31),
                _database.FindClock("Africa/Cairo"), PlaceMatch.SameCountry, 1440), MorningUtc);
            Assert.IsTrue(_texts.Source(far).Contains("Cairo"), _texts.Source(far));
        }

        [Test]
        public void Reason_IsFilledInForEveryCity()
        {
            foreach (PrayerCity city in _database.Cities)
            {
                NoBraces(_texts.Reason(Model(city.Id)));
            }

            var far = new PrayerTimesModel(_database);
            far.SetPlace(new PrayerPlace(_database.FindCity(KampalaId), new GeographicCoordinates(78, 32.6),
                _database.FindClock("Africa/Kampala"), PlaceMatch.NearestAnywhere, 1440), MorningUtc);
            NoBraces(_texts.Reason(far));
        }

        [Test]
        public void PolarRuleName_NamesTheNorwegianTimetableOnlyWhereItIsUsed()
        {
            PrayerCity norwegian = _database.Cities.First(x => x.HasOwnPolarTimetable);
            Assert.AreEqual(_texts.NorwegianPolarRule, _texts.PolarRuleName(Model(norwegian.Id)));
            Assert.AreEqual(_texts.AutomaticPolarRule, _texts.PolarRuleName(Model(MurmanskId)));
            Assert.AreEqual(_texts.AutomaticPolarRule,
                _texts.PolarRuleName(Model(norwegian.Id, m => m.ChoosePreset(CalculationMethod.MuslimWorldLeague))));
        }

        // ----- the list of changes -----

        [Test]
        public void Change_EveryKindHasFilledText()
        {
            foreach (ChangeKind kind in Enum.GetValues(typeof(ChangeKind)).Cast<ChangeKind>())
            {
                PrayerTimesModel model = new PrayerTimesModel(_database);
                model.SetPlace(_database.PlaceOf(_database.FindCity(CairoId)), MorningUtc);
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
                }
                SettingsChange change = model.Changes.Single(x => x.Kind == kind);
                NoBraces(_texts.Change(change, model));
            }
        }

        // ----- search -----

        [Test]
        public void FindCities_IgnoresAccents_TheGivenCountryComesFirst()
        {
            List<PrayerCity> plain = PrayerTexts.FindCities(_database, "istanbul", null);
            List<PrayerCity> accented = PrayerTexts.FindCities(_database, "\u0130stanbul", null);
            Assert.AreEqual(string.Join(",", plain.Select(x => x.Id)), string.Join(",", accented.Select(x => x.Id)));
            Assert.AreEqual(IstanbulId, plain[0].Id);

            List<PrayerCity> lodz = PrayerTexts.FindCities(_database, "lodz", null);
            Assert.IsNotEmpty(lodz);
            Assert.IsTrue(lodz.All(x => x.CountryCode == "PL"), string.Join(", ", lodz.Select(x => x.Id)));

            List<PrayerCity> all = PrayerTexts.FindCities(_database, "", "TR");
            Assert.AreEqual(_database.Cities.Count, all.Count);
            Assert.AreEqual("TR", all[0].CountryCode);
            Assert.AreNotEqual("TR", all[all.Count - 1].CountryCode);

            Assert.AreEqual(0, PrayerTexts.FindCities(_database, "zzqqxxvv", null).Count);
        }

        [Test]
        public void FindOrganisations_ByTheName_OrAll()
        {
            CollectionAssert.Contains(_texts.FindOrganisations("egypt").ToList(), CalculationMethod.EgyptianAuthority);
            Assert.AreEqual(Enum.GetValues(typeof(CalculationMethod)).Length, _texts.FindOrganisations("").Count());
        }
    }
}