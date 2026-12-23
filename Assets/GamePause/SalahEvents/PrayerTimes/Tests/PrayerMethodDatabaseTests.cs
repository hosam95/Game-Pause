using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    [TestFixture]
    public class PrayerMethodDatabaseTests
    {
        private const string FilePath = "Assets/GamePause/SalahEvents/PrayerTimes/Unity/Resources/GamePause/world-prayer-methods.json";

        private string _json;
        private PrayerMethodDatabase _database;

        [OneTimeSetUp]
        public void ReadFile()
        {
            _json = File.ReadAllText(FindFile());
            _database = PrayerMethodDatabase.Parse(_json);
        }

        // Unity runs in the project root; other test runners start elsewhere, so look above this source file too
        private static string FindFile([CallerFilePath] string source = "")
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), Path.GetDirectoryName(source) }.Where(x => !string.IsNullOrEmpty(x)))
            {
                for (var folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
                {
                    string path = Path.Combine(folder.FullName, FilePath);
                    if (File.Exists(path)) return path;
                }
            }
            throw new FileNotFoundException(FilePath);
        }

        // ----- Content -----

        [Test]
        public void Parse_BundledFile_HasEveryCityAndItsCredit()
        {
            Assert.AreEqual(1537, _database.Cities.Count);
            Assert.AreEqual("World Prayer Methods", _database.Name);
            Assert.AreEqual("1.0.1", _database.Version);
            StringAssert.Contains("CC BY 4.0", _database.License);
            StringAssert.Contains("Hosam Saeed", _database.Credit);
            StringAssert.Contains("GeoNames", _database.Credit);
            Assert.IsNotEmpty(_database.TimeZoneDataVersion);
            Assert.AreEqual("mwl", _database.DefaultPolarRule);
        }

        [Test]
        public void Cities_All_HaveMethodZoneAndNames()
        {
            foreach (PrayerCity city in _database.Cities)
            {
                Assert.IsNotNull(city.Method, city.Id);
                Assert.IsNotNull(_database.FindClock(city.TimeZoneName), city.Id);
                Assert.IsNotEmpty(city.Name, city.Id);
                Assert.IsNotEmpty(city.Country, city.Id);
                Assert.IsNotNull(city.Assumed, city.Id);
                Assert.AreSame(city, _database.FindCity(city.Id));
                Assert.IsTrue(city.Method.Polar == PolarRule.Source ||
                              _database.FindPolarRule(city.Method.Polar ?? _database.DefaultPolarRule) != null, city.Id);
            }
        }

        [Test]
        public void Cities_WithHeight_DoNotChangeTheMethodTheyShare()
        {
            Assert.AreEqual(704, _database.FindCity("ID/bandung").Method.ElevationMeters);
            Assert.AreEqual(8, _database.FindCity("ID/jakarta").Method.ElevationMeters);
            Assert.AreEqual(41, _database.Cities.Count(c => c.Method.ElevationMeters != 0));
        }

        [Test]
        public void FindCity_UnknownId_ReturnsNull()
        {
            Assert.IsNull(_database.FindCity("TR/atlantis"));
            Assert.IsNull(_database.FindCity(null));
        }

        [TestCase(PolarEstimationRule.ReferenceLatitude)]
        [TestCase(PolarEstimationRule.ShortDays)]
        [TestCase(PolarEstimationRule.NearestNormalLatitude)]
        [TestCase(PolarEstimationRule.Egypt)]
        [TestCase(PolarEstimationRule.Diyanet)]
        public void FindPolarRule_EveryRule_EqualsTheNumbersInCode(PolarEstimationRule rule)
        {
            PolarRule file = _database.FindPolarRule(PresetMethods.Name(rule));
            PolarRule code = PresetMethods.Polar(rule);

            Assert.IsNotNull(file);
            Assert.AreEqual(JsonText.Write(file.Write()), JsonText.Write(code.Write()));
            Assert.AreEqual(file.MeccaLatitude, code.MeccaLatitude);
            Assert.AreEqual(file.MeccaLongitude, code.MeccaLongitude);
            Assert.AreEqual(file.MeccaFajrAngle, code.MeccaFajrAngle);
            Assert.AreEqual(file.MeccaIshaMinutes, code.MeccaIshaMinutes);
            Assert.AreEqual(file.MeccaRamadanIshaMinutes, code.MeccaRamadanIshaMinutes);
        }

        [Test]
        public void FindPolarRule_UnknownName_ReturnsNull()
        {
            Assert.IsNull(_database.FindPolarRule("mecca"));
            Assert.IsNull(_database.FindPolarRule(null));
        }

        // ----- Places -----

        [Test]
        public void PlaceOf_City_IsTheCityItself()
        {
            PrayerCity city = _database.FindCity("TR/istanbul");

            PrayerPlace place = _database.PlaceOf(city);

            Assert.AreSame(city, place.City);
            Assert.AreEqual(city.Coordinates, place.Coordinates);
            Assert.AreEqual(city.TimeZoneName, place.Clock.Name);
            Assert.Throws<ArgumentNullException>(() => _database.PlaceOf(null));
        }

        // ----- Clocks -----

        // Western Canada stopped changing its clocks in 2026; devices with older data are an hour off
        [TestCase("America/Winnipeg", -5, -5)]
        [TestCase("America/Edmonton", -6, -6)]
        [TestCase("America/Vancouver", -7, -7)]
        [TestCase("Europe/Oslo", 1, 2)]
        [TestCase("Europe/Istanbul", 3, 3)]
        [TestCase("Asia/Kolkata", 5.5, 5.5)]
        public void FindClock_In2027_HasTheOffsetsOfTheZone(string zone, double january, double july)
        {
            LocalClock clock = _database.FindClock(zone);

            Assert.AreEqual(january * 60, clock.MinutesAtNoon(new DateTime(2027, 1, 1)));
            Assert.AreEqual(july * 60, clock.MinutesAtNoon(new DateTime(2027, 7, 1)));
        }

        [Test]
        public void FindClock_DayOfTheChange_CountsFromNoon()
        {
            LocalClock oslo = _database.FindClock("Europe/Oslo");

            Assert.AreEqual(60, oslo.MinutesAtNoon(new DateTime(2027, 3, 27)));
            Assert.AreEqual(120, oslo.MinutesAtNoon(new DateTime(2027, 3, 28)));
            Assert.AreEqual(120, oslo.MinutesAtNoon(new DateTime(2027, 10, 30)));
            Assert.AreEqual(60, oslo.MinutesAtNoon(new DateTime(2027, 10, 31, 23, 0, 0)));
        }

        [Test]
        public void FindClock_UnknownName_ReturnsNull()
        {
            Assert.IsNull(_database.FindClock("Europe/Atlantis"));
            Assert.IsNull(_database.FindClock(null));
        }

        // ----- Damaged files -----

        [Test]
        public void Parse_NewerFormat_SaysSo()
        {
            var e = Assert.Throws<FormatException>(() => PrayerMethodDatabase.Parse(Change("\"format\":1", "\"format\":2")));

            StringAssert.Contains("newer format 2", e.Message);
        }

        [TestCase("\"format\":1,", "")]
        [TestCase("\"format\":1", "\"format\":\"1\"")]
        [TestCase("\"polar_default\":\"mwl\"", "\"polar_default\":\"other\"")]
        [TestCase("\"polar_rules\":", "\"x\":")]
        [TestCase("\"countries\":", "\"x\":")]
        [TestCase("\"zones\":", "\"x\":")]
        [TestCase("\"zone_patterns\":", "\"x\":")]
        [TestCase("\"methods\":", "\"x\":")]
        [TestCase("\"cities\":", "\"x\":")]
        [TestCase("\"TR\":", "\"X\":")]
        [TestCase("[\"TR/istanbul\"", "[7")]
        [TestCase("[\"TR/istanbul\"", "[\"istanbul\"")]
        [TestCase("[\"TR/istanbul\"", "[\"TR/ankara\"")]
        [TestCase("[\"Europe/Istanbul\",", "[\"Europe/Istanbul\",99999],[\"Europe/Istanbul2\",")]
        [TestCase("[\"Europe/Istanbul\",", "[\"Europe/Istanbul\",-1],[\"Europe/Istanbul2\",")]
        [TestCase("[\"Europe/Istanbul\",", "[\"Europe/Istanbul\",1e300],[\"Europe/Istanbul2\",")]
        [TestCase("[\"Europe/Istanbul\",", "[\"Europe/Istanbul\",0.5],[\"Europe/Istanbul2\",")]
        [TestCase("[\"2020-01-01\"", "[\"2020-13-01\"")]
        [TestCase("\"rule\":\"window\"", "\"new\":1,\"rule\":\"window\"")]
        [TestCase("\"rule\":\"moonsighting\"", "\"rule\":\"moonsighting\",\"value\":\"red\"")]
        [TestCase("{\"parameters\":{", "{\"new\":1,\"parameters\":{")]
        [TestCase("{\"parameters\":{", "{\"parameters\":{\"new\":1,")]
        [TestCase("{\"anchor\":", "{\"new\":1,\"anchor\":")]
        [TestCase("{\"from\":", "{\"new\":1,\"from\":")]
        [TestCase("\"when\":\"no_sun\"", "\"new\":1,\"when\":\"no_sun\"")]
        public void Parse_DamagedFile_ThrowsFormatException(string text, string replacement)
        {
            Assert.Throws<FormatException>(() => PrayerMethodDatabase.Parse(Change(text, replacement)));
        }

        [Test]
        public void Parse_IncompleteDownload_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => PrayerMethodDatabase.Parse(_json.Substring(0, _json.Length / 2)));
            Assert.Throws<FormatException>(() => PrayerMethodDatabase.Parse(""));
            Assert.Throws<ArgumentNullException>(() => PrayerMethodDatabase.Parse(null));
        }

        /// <summary>The bundled file with the first occurrence of a text replaced.</summary>
        private string Change(string text, string replacement)
        {
            int at = _json.IndexOf(text, StringComparison.Ordinal);
            Assert.GreaterOrEqual(at, 0, text);
            return _json.Substring(0, at) + replacement + _json.Substring(at + text.Length);
        }
    }
}
