using System;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>
    /// When mosques call at another time than the computed one. Expected values: events.compute(METHOD with "adhan",
    /// date, 21.4, 39.8, "Asia/Riyadh", ramadan) of the World Prayer Methods dataset 1.0.1.
    /// </summary>
    [TestFixture]
    public class AdhanHabitTests
    {
        private const string FromSunriseOutsideRamadan =
            "{'fajr':[{'anchor':'fajr','offset_min':-10,'when':'ramadan'},{'anchor':'sunrise','offset_min':-30,'when':'outside_ramadan'}]," +
            "'isha':[{'anchor':'sunset','offset_min':100}]}";
        private const string AcrossNewYear = "{'asr':[{'anchor':'asr','offset_min':20,'when':{'from':'11-15','to':'01-31'}}]}";
        private const string GapOnLeapDay = "{'asr':[{'anchor':'asr','offset_min':20,'when':{'from':'02-01','to':'02-28'}}," +
                                            "{'anchor':'asr','offset_min':30,'when':{'from':'03-01','to':'03-31'}}]}";
        private const string FridayAndSunday = "{'dhuhr':[{'fixed':'13:00','when':{'weekday':5}},{'fixed':'12:45','when':{'weekday':7}}]}";

        [TestCase("{}", "2027-06-21", false, "04:14 05:39 12:23 15:42 19:06 20:26")]
        [TestCase(FromSunriseOutsideRamadan, "2027-06-21", false, "05:09 05:39 12:23 15:42 19:06 20:46")]
        [TestCase(FromSunriseOutsideRamadan, "2027-06-21", true, "04:04 05:39 12:23 15:42 19:06 20:46")]
        [TestCase(FridayAndSunday, "2027-06-24", false, "04:15 05:40 12:23 15:43 19:06 20:26")]
        [TestCase(FridayAndSunday, "2027-06-25", false, "04:15 05:40 13:00 15:43 19:06 20:27")]
        [TestCase(FridayAndSunday, "2027-06-27", false, "04:16 05:41 12:45 15:43 19:07 20:27")]
        [TestCase(AcrossNewYear, "2027-11-14", false, "05:14 06:31 12:05 15:16 17:39 18:52")]
        [TestCase(AcrossNewYear, "2027-11-15", false, "05:15 06:31 12:05 15:36 17:39 18:51")]
        [TestCase(AcrossNewYear, "2027-12-31", false, "05:39 06:58 12:24 15:48 17:49 19:04")]
        [TestCase(AcrossNewYear, "2027-01-01", false, "05:39 06:58 12:24 15:49 17:50 19:05")]
        [TestCase(AcrossNewYear, "2027-02-01", false, "05:42 06:58 12:34 15:47 18:11 19:22")]
        [TestCase(GapOnLeapDay, "2028-02-28", false, "05:29 06:43 12:33 16:14 18:24 19:34")]
        [TestCase(GapOnLeapDay, "2028-02-29", false, "05:28 06:42 12:33 15:54 18:25 19:35")]
        [TestCase(GapOnLeapDay, "2028-03-01", false, "05:27 06:41 12:33 16:24 18:25 19:35")]
        public void Habit_EqualsReference(string habits, string date, bool isRamadan, string expected)
        {
            Assert.AreEqual(expected, Format(Compute(habits, date, isRamadan).Adhan));
        }

        [Test]
        public void FixedDhuhr_NeverBeforeItsTime()
        {
            // Dhuhr begins at 12:23.
            Assert.AreEqual("04:14 05:39 12:23 15:42 19:06 21:15",
                Format(Compute("{'dhuhr':[{'fixed':'12:00'}],'isha':[{'fixed':'21:15'}]}", "2027-06-21").Adhan));
            Assert.AreEqual("04:14 05:39 13:10 15:42 19:06 20:26",
                Format(Compute("{'dhuhr':[{'fixed':'13:10'}]}", "2027-06-21").Adhan));
        }

        [Test]
        public void FixedDhuhr_NeverOnceAsrHasBegun()
        {
            // Asr begins at 15:42.
            Assert.AreEqual("04:14 05:39 15:41 15:42 19:06 20:26",
                Format(Compute("{'dhuhr':[{'fixed':'15:41'}]}", "2027-06-21").Adhan));
            Assert.AreEqual("04:14 05:39 12:23 15:42 19:06 20:26",
                Format(Compute("{'dhuhr':[{'fixed':'15:43'}]}", "2027-06-21").Adhan));
        }

        // Starts: 04:14 05:39 12:23 15:42 19:06 20:26. A clock time outside the prayer's own time gives its start.
        [TestCase("fajr", "04:13", "04:14")]
        [TestCase("fajr", "05:38", "05:38")]
        [TestCase("fajr", "05:40", "04:14")]
        [TestCase("asr", "15:41", "15:42")]
        [TestCase("asr", "19:05", "19:05")]
        [TestCase("asr", "19:07", "15:42")]
        [TestCase("maghrib", "20:25", "20:25")]
        [TestCase("maghrib", "20:27", "19:06")]
        [TestCase("isha", "20:25", "20:26")]
        [TestCase("isha", "00:10", "00:10")]
        public void FixedClock_StaysInThePrayersOwnTime(string prayer, string clock, string expected)
        {
            string adhan = Format(Compute("{'" + prayer + "':[{'fixed':'" + clock + "'}]}", "2027-06-21").Adhan);

            Assert.AreEqual(expected, adhan.Split(' ')[Array.IndexOf(new[] { "fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha" }, prayer)]);
        }

        [Test]
        public void Anchor_IsTheTimeBeforeAnyHabit()
        {
            const string habits = "{'maghrib':[{'anchor':'maghrib','offset_min':10}],'isha':[{'anchor':'maghrib','offset_min':60}]}";

            Assert.AreEqual("04:14 05:39 12:23 15:42 19:16 20:06", Format(Compute(habits, "2027-06-21").Adhan));
        }

        // events.compute; the data has neither yet.
        [TestCase("{}", "'offsets_min':{'maghrib':5}", false, "05:34 06:48 12:35 15:53 18:26 19:31")]
        [TestCase("{'isha':[{'anchor':'sunset','offset_min':100}]}", "'offsets_min':{'maghrib':5}", false, "05:34 06:48 12:35 15:53 18:26 20:01")]
        [TestCase("{}", "'ramadan':[{'offset_min':{'isha':30,'fajr':-5}}]", true, "05:29 06:48 12:35 15:53 18:21 20:01")]
        [TestCase("{}", "'ramadan':[{'offset_min':{'isha':30,'fajr':-5}}]", false, "05:34 06:48 12:35 15:53 18:21 19:31")]
        public void SunsetAnchorAndRamadanMinutes_EqualReference(string habits, string parameters, bool isRamadan, string expected)
        {
            Assert.AreEqual(expected, Format(Compute(habits, "2027-02-20", isRamadan, parameters: parameters).Adhan));
        }

        // events.compute; no method in the data has both yet.
        [Test]
        public void NightRule_WinsOverTheRamadanMinutes()
        {
            const string ramadan = "'ramadan':[{'isha_interval_min':120}]";
            const string rule = ramadan + "},'high_latitude':{'isha':{'rule':'interval','value':100,'angle':17}";

            Assert.AreEqual("05:34 06:48 12:35 15:53 18:21 20:21", Format(Compute("{}", "2027-02-20", true, parameters: ramadan).Adhan));
            Assert.AreEqual("05:34 06:48 12:35 15:53 18:21 19:31", Format(Compute("{}", "2027-02-20", true, parameters: rule).Adhan));
        }

        [Test]
        public void Start_IsNotChangedByHabitsOrMinutes()
        {
            EngineDay day = Compute(FromSunriseOutsideRamadan, "2027-06-21", minutes: new double[] { 5, 0, 0, 0, 0, 0 });

            Assert.AreEqual("04:14 05:39 12:23 15:42 19:06 20:26", Format(day.Start));
            Assert.AreEqual("05:14 05:39 12:23 15:42 19:06 20:46", Format(day.Adhan));
        }

        [Test]
        public void Estimated_FollowsTheTimeThatTheHabitUses()
        {
            // At latitude 58 the June sun does not reach 18 or 17 degrees; an adhan by the clock or sunrise needs neither.
            EngineDay day = Compute("{'fajr':[{'anchor':'sunrise','offset_min':-60}],'isha':[{'fixed':'00:30'}]}", "2027-06-21", latitude: 58);

            CollectionAssert.AreEqual(new[] { true, false, false, false, false, true }, day.Start.Estimated);
            CollectionAssert.AreEqual(new bool[6], day.Adhan.Estimated);
        }

        internal static string Format(DayTimes times) => string.Join(" ", Enumerable.Range(0, 6).Select(i =>
        {
            var minutes = (int)DayTimes.Wrap(MethodEngine.Round(times[(PrayerType)i], MinuteRounding.Nearest));
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }));

        private static EngineDay Compute(string habits, string date, bool isRamadan = false, double[] minutes = null, double latitude = 21.4,
            string parameters = "'offsets_min':{}")
        {
            string json = "{'parameters':{'fajr_angle':18,'isha_angle':17,'asr_school':'standard'," + parameters + "},'adhan':" + habits + "}";
            DateTime day = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            return MethodEngine.Compute(PrayerMethod.Read(JsonText.ParseObject(json.Replace('\'', '"'))),
                new PlaceDay(day, latitude, 39.8, LocalClock.Fixed(TimeSpan.FromHours(3))), new PolarRule(), isRamadan, minutes);
        }
    }
}
