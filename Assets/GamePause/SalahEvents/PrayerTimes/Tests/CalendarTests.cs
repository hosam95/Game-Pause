using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>The two whole-day calendars against the Python code of the World Prayer Methods dataset 1.0.1.</summary>
    [TestFixture]
    public class CalendarTests
    {
        private const double Tolerance = 1e-5; // minutes; the expected values have six decimals
        private static readonly LocalClock Utc = LocalClock.Fixed(TimeSpan.Zero);

        private static readonly LocalClock Oslo = LocalClock.FromTable("Europe/Oslo",
            new[] { new DateTime(2020, 1, 1), new DateTime(2027, 3, 28), new DateTime(2027, 10, 31), new DateTime(2028, 3, 26), new DateTime(2028, 10, 29) },
            new double[] { 60, 120, 60, 120, 60 });

        // eurotakvim.times(date, latitude, longitude, "UTC")
        [TestCase("2027-01-15", 48.2082, 16.3738, 289.131763, 393.642272, 668.808208, 791.230567, 933.617993, 1025.805533)]
        [TestCase("2027-05-01", 48.2082, 16.3738, 87.877727, 209.856557, 656.651265, 894.557005, 1093.568823, 1198.027894)]
        [TestCase("2027-06-21", 48.2082, 16.3738, 68.262343, 166.854468, 661.271268, 916.105819, 1145.470204, 1233.107649)]
        [TestCase("2027-08-20", 48.2082, 16.3738, 112.137841, 227.849772, 662.969731, 895.675703, 1088.326425, 1187.563622)]
        [TestCase("2027-06-21", 44.49, 16.0, 42.117453, 184.194458, 662.766694, 909.893154, 1131.121066, 1249.168687)]
        [TestCase("2027-06-21", 44.5, 16.0, 52.494003, 184.155366, 662.766694, 909.914005, 1131.160158, 1248.192481)]
        [TestCase("2027-06-21", 48.2082, 6.3738, 108.270377, 206.859778, 701.277316, 956.112090, 1185.477002, 1273.112025)]
        [TestCase("2027-06-21", 41.0, 29.0, 24.087826, 144.892467, 610.758830, 850.521183, 1066.407316, 1168.811288)]
        [TestCase("2027-12-31", -54.8, -68.3, 390.337448, 471.983969, 1001.149539, 1268.855736, 79.837004, 152.639266)]
        [TestCase("2028-01-01", -54.8, -68.3, 391.207810, 473.110354, 1001.624022, 1269.125399, 79.664458, 152.718120)]
        [TestCase("2027-06-21", 69.65, 18.96, 18.298283, 80.924903, 650.924903, 961.550021, 1220.924903, 1276.592920)]
        [TestCase("2027-12-21", 69.65, 18.96, 327.956711, 497.073717, 647.073717, 647.073717, 797.073717, 930.903443)]
        public void Diyanet_EqualsReference(string date, double latitude, double longitude,
            double fajr, double sunrise, double dhuhr, double asr, double maghrib, double isha)
        {
            DayTimes times = DiyanetCalendar.Compute(new PlaceDay(Date(date), latitude, longitude, Utc));

            AssertTimes(times, fajr, sunrise, dhuhr, asr, maghrib, isha);
        }

        // norway.times(date, latitude, longitude, "Europe/Oslo", polar=withPolarDays); summer time begins on 2027-03-28
        [TestCase("2027-01-15", 59.92, 10.77, true, 404.217402, 544.484472, 751.228908, 837.789582, 953.912570, 1080.648250)]
        [TestCase("2027-03-27", 59.92, 10.77, true, 227.557292, 358.417381, 752.366394, 992.439213, 1132.679209, 1249.334647)]
        [TestCase("2027-03-28", 59.92, 10.77, true, 283.709617, 415.388269, 812.064782, 1002.156392, 1195.104797, 1312.481711)]
        [TestCase("2027-06-21", 59.92, 10.77, true, 173.601431, 233.601431, 808.689857, 1080.316430, 1368.783847, 1408.783847)]
        [TestCase("2028-08-15", 60.39, 5.33, true, 224.000000, 352.323089, 833.079034, 1068.524499, 1297.503858, 1362.333333)]
        [TestCase("2027-09-30", 63.42, 10.42, true, 302.438551, 442.704964, 793.381642, 953.106777, 1137.500911, 1262.458004)]
        [TestCase("2027-01-01", 69.66, 18.95, true, 302.753447, 381.952258, 712.626525, 870.126575, 1038.376371, 1112.535804)]
        [TestCase("2027-04-20", 69.66, 18.95, true, 234.755090, 338.561890, 773.183230, 976.649490, 1194.002795, 1301.900976)]
        [TestCase("2027-06-21", 69.66, 18.95, true, 277.376368, 362.778673, 775.964909, 968.488408, 1174.152083, 1254.546172)]
        [TestCase("2027-10-15", 69.66, 18.95, true, 295.024688, 473.759135, 755.031359, 887.553742, 1029.121086, 1190.672208)]
        [TestCase("2027-05-15", 69.66, 18.95, false, 43.196744, 103.196744, 770.569189, 1044.978870, 1428.476539, 1468.476539)]
        [TestCase("2027-06-21", 69.66, 18.95, false, double.NaN, double.NaN, 775.964909, 1077.757611, double.NaN, double.NaN)]
        public void Norway_EqualsReference(string date, double latitude, double longitude, bool withPolarDays,
            double fajr, double sunrise, double dhuhr, double asr, double maghrib, double isha)
        {
            DayTimes times = NorwayCalendar.Compute(new PlaceDay(Date(date), latitude, longitude, Oslo), withPolarDays);

            AssertTimes(times, fajr, sunrise, dhuhr, asr, maghrib, isha);
        }

        /// <summary>The Python code counts one night a day too long here, where noon passes midnight UTC. No listed city from latitude 44.5 is this close.</summary>
        [Test]
        public void Diyanet_NextToTheDateLine_ChangesSlowlyFromDayToDay()
        {
            var first = new DateTime(2028, 4, 1);
            for (int i = 0; i < 30; i++)
            {
                DayTimes day = At(first.AddDays(i)), next = At(first.AddDays(i + 1));
                foreach (PrayerType prayer in Enum.GetValues(typeof(PrayerType)))
                {
                    double change = DayTimes.Wrap(next[prayer] - day[prayer] + 720) - 720;
                    Assert.AreEqual(0, change, 30, $"{prayer} after {first.AddDays(i):yyyy-MM-dd}");
                }
            }

            DayTimes At(DateTime date) => DiyanetCalendar.Compute(new PlaceDay(date, 67.6, -179.9, Utc));
        }

        [Test]
        public void Diyanet_FlagsOnlyWhatTheSunDoesNotGive()
        {
            // Vienna: true times in winter, an estimated Fajr and Isha in summer.
            CollectionAssert.AreEqual(new bool[6], Flags("2027-01-15", 48.2082));
            CollectionAssert.AreEqual(new[] { true, false, false, false, false, true }, Flags("2027-06-21", 48.2082));
            // Midnight sun: the Asr is still the sun's. Polar night: it is not.
            CollectionAssert.AreEqual(new[] { true, true, false, false, true, true }, Flags("2027-06-21", 69.65));
            CollectionAssert.AreEqual(new[] { false, true, false, true, true, false }, Flags("2027-12-21", 69.65));

            bool[] Flags(string date, double latitude) =>
                DiyanetCalendar.Compute(new PlaceDay(Date(date), latitude, 16.3738, Utc)).Estimated;
        }

        [Test]
        public void Norway_FlagsClockTimesThatReplaceTheAngle()
        {
            CollectionAssert.AreEqual(new bool[6], Flags("2027-01-15"));
            CollectionAssert.AreEqual(new[] { true, false, false, false, false, true }, Flags("2027-06-21"));
            // Tromsø's midnight sun: the timetable blends in another place's times.
            Assert.IsTrue(NorwayCalendar.Compute(new PlaceDay(Date("2027-06-21"), 69.66, 18.95, Oslo)).Estimated[(int)PrayerType.Maghrib]);

            bool[] Flags(string date) => NorwayCalendar.Compute(new PlaceDay(Date(date), 59.92, 10.77, Oslo)).Estimated;
        }

        [Test]
        public void Diyanet_ManyThreads_SameTimesAsOneThread()
        {
            // More places and years than the cache keeps, so that threads also fill and clear it.
            PlaceDay[] days = Enumerable.Range(0, 12)
                .Select(i => new PlaceDay(new DateTime(2027 + i % 3, 6, 1 + i), 45 + i % 4, 10, Utc)).ToArray();
            double[] expected = days.Select(d => DiyanetCalendar.Compute(d).Fajr).ToArray();

            Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
                Assert.AreEqual(expected[i % 12], DiyanetCalendar.Compute(days[i % 12]).Fajr));
        }

        private static DateTime Date(string text) => DateTime.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static void AssertTimes(DayTimes actual, params double[] expected)
        {
            for (int i = 0; i < 6; i++)
            {
                var prayer = (PrayerType)i;
                // Both may count an Isha after midnight as 1440 and more.
                Assert.AreEqual(DayTimes.Wrap(expected[i]), DayTimes.Wrap(actual[prayer]), Tolerance, prayer.ToString());
            }
        }
    }
}
