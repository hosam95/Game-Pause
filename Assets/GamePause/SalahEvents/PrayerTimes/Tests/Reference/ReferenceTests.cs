using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using NUnit.Framework;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>
    /// The calculator against the World Prayer Methods dataset's own Python code, to the minute.
    /// Tools/build_reference.py writes the expected times; reference_times.txt explains its format in its first lines.
    /// </summary>
    [TestFixture]
    public class ReferenceTests
    {
        private const string PackageFolder = "Assets/GamePause/SalahEvents/PrayerTimes";
        private const int ShownMismatches = 20;
        private static readonly PrayerType[] Prayers = (PrayerType[])Enum.GetValues(typeof(PrayerType));

        private PrayerMethodDatabase _database;
        private readonly Dictionary<string, (DateTime Date, bool IsRamadan)[]> _dates = new Dictionary<string, (DateTime, bool)[]>();
        private readonly Dictionary<string, string> _settings = new Dictionary<string, string> { ["-"] = "{}" };
        private readonly Dictionary<string, string[]> _places = new Dictionary<string, string[]>();
        private readonly Dictionary<string, List<Row>> _sections = new Dictionary<string, List<Row>>();

        private sealed class Row
        {
            public string City, Place, Settings, Dates;
            public string[] Cells;
        }

        [OneTimeSetUp]
        public void Load()
        {
            _database = PrayerMethodDatabase.Parse(File.ReadAllText(FindFile("Unity/Resources/GamePause/world-prayer-methods.json")));
            List<Row> section = null;
            foreach (string line in File.ReadLines(FindFile("Tests/Reference/reference_times.txt")))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] f = line.Split('\t');
                if (line.StartsWith("section ")) _sections[line.Substring(8, 1)] = section = new List<Row>();
                else if (f[0] == "dates") _dates[f[1]] = ReadDates(f[2]).ToArray();
                else if (f[0] == "settings") _settings[f[1]] = f[2];
                else if (f[0] == "place") _places[f[1]] = f;
                else section.Add(new Row { City = f[0], Place = f[1], Settings = f[2], Dates = f[3], Cells = f[4].Split(' ') });
            }
        }

        [Test]
        public void EveryCity_MatchesThePythonCode() => Check("a", 20000);

        [Test]
        public void EveryMethodThroughAYear_MatchesThePythonCode() => Check("b", 5000);

        [Test]
        public void PolarRules_MatchThePythonCode() => Check("c", 5000);

        [Test]
        public void UserSettings_MatchThePythonCode() => Check("d", 2500);

        private void Check(string section, int atLeast)
        {
            var mismatches = new List<string>();
            int count = 0;
            foreach (Row row in _sections[section])
            {
                PrayerCity city = _database.FindCity(row.City);
                Assert.IsNotNull(city, row.City);
                PrayerPlace place = PlaceOf(row, city);
                CityPrayerCalculator usual = Calculator(row, RamadanMode.Off), ramadan = Calculator(row, RamadanMode.On);
                (DateTime Date, bool IsRamadan)[] dates = _dates[row.Dates];
                Assert.AreEqual(dates.Length, row.Cells.Length, $"{row.City}: a damaged line in the reference file");

                for (int i = 0; i < dates.Length; i++)
                {
                    count++;
                    string problem;
                    try
                    {
                        problem = Compare(row.Cells[i], (dates[i].IsRamadan ? ramadan : usual).Calculate(dates[i].Date, place));
                    }
                    catch (Exception e)
                    {
                        problem = $"{e.GetType().Name}: {e.Message}";
                    }
                    if (problem == null) continue;
                    string settings = row.Settings == "-" ? "" : " " + _settings[row.Settings];
                    string at = row.Place == "-" ? "" : $" at {row.Place}";
                    mismatches.Add($"{row.City}{at}{settings} {dates[i].Date:yyyy-MM-dd}{(dates[i].IsRamadan ? " Ramadan" : "")}: {problem}");
                }
            }
            Assert.GreaterOrEqual(count, atLeast, "The reference file is incomplete.");
            if (mismatches.Count > 0)
            {
                Assert.Fail($"{mismatches.Count} of {count} days differ:\n" + string.Join("\n", mismatches.Take(ShownMismatches)));
            }
        }

        private CityPrayerCalculator Calculator(Row row, RamadanMode mode)
        {
            PrayerSettings settings = PrayerSettings.FromJson(_settings[row.Settings]);
            settings.Ramadan = mode;
            return new CityPrayerCalculator(_database, settings);
        }

        private PrayerPlace PlaceOf(Row row, PrayerCity city)
        {
            if (row.Place == "-") return _database.PlaceOf(city);
            string[] p = _places[row.Place];
            var coordinates = new GeographicCoordinates(
                double.Parse(p[2], CultureInfo.InvariantCulture), double.Parse(p[3], CultureInfo.InvariantCulture));
            return new PrayerPlace(city, coordinates, _database.FindClock(p[4]));
        }

        /// <summary>What is wrong with the day, or null.</summary>
        private static string Compare(string cell, PrayerDay day)
        {
            string actual = string.Concat(Prayers.Select(p => day.GetLocalAdhan(p).ToString("HHmm", CultureInfo.InvariantCulture)));
            for (int i = 1; i < Prayers.Length; i++)
            {
                if (day.Adhan.Get(Prayers[i]) < day.Adhan.Get(Prayers[i - 1])) return $"{Prayers[i]} before {Prayers[i - 1]}: {actual}";
            }
            if (cell == "-") return null; // the Python code has no answer; an ordered day is all we can ask

            string expected = cell.Substring(0, 24);
            // Out of order in Python: the calculator moves Fajr and sunrise, so only the other four can be compared.
            int from = cell.EndsWith("!") ? 8 : 0;
            if (actual.Substring(from) != expected.Substring(from)) return $"expected {expected}, was {actual}";
            bool followsAnotherPlace = cell.Contains("*");
            return day.FollowsAnotherPlace == followsAnotherPlace ? null : $"FollowsAnotherPlace should be {followsAnotherPlace}";
        }

        private static IEnumerable<(DateTime, bool)> ReadDates(string text)
        {
            int year = 0;
            foreach (string item in text.Split(' '))
            {
                if (item.EndsWith(":")) year = int.Parse(item.TrimEnd(':'));
                else yield return (new DateTime(year, int.Parse(item.Substring(0, 2)), int.Parse(item.Substring(2, 2))), item.EndsWith("r"));
            }
        }

        /// <summary>Unity runs in the project folder; other test runners start somewhere below it.</summary>
        private static string FindFile(string name)
        {
            for (var folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder != null; folder = folder.Parent)
            {
                string path = Path.Combine(folder.FullName, PackageFolder, name);
                if (File.Exists(path)) return path;
            }
            throw new FileNotFoundException($"{PackageFolder}/{name} is not in a folder above {Directory.GetCurrentDirectory()}.");
        }
    }
}
