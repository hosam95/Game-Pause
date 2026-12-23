using System;
using System.Globalization;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>
    /// The engine around the midnight sun and the polar night. Expected values: events.compute(METHOD, date, latitude,
    /// longitude, "UTC", ramadan, {"polar": rule}) of the World Prayer Methods dataset 1.0.1.
    /// </summary>
    [TestFixture]
    public class PolarRuleTests
    {
        private const string Parameters = "\"parameters\":{\"fajr_angle\":18,\"isha_angle\":17,\"asr_school\":\"standard\"}";
        private const string EightToSixteenHours = "{\"when\":\"day_length\",\"min_day_h\":8,\"max_day_h\":16,\"from_latitude\":60,\"method\":\"latitude\",\"latitude\":50}";

        // The rules as in the method file.
        private static readonly JsonObject Rules = JsonText.ParseObject(@"{
            ""mwl"":{""when"":""no_sun"",""from_latitude"":66,""method"":""latitude"",""latitude"":45},
            ""short_days"":{""when"":""day_length"",""min_day_h"":6,""max_day_h"":18,""from_latitude"":66,""method"":""latitude"",""latitude"":45},
            ""nearest"":{""when"":""no_sun"",""method"":""nearest""},
            ""egypt"":{""when"":""day_length"",""min_day_h"":6,""max_day_h"":18,""from_latitude"":0,""method"":""mecca"",
                ""mecca"":{""lat"":21.4225,""lon"":39.8262,""tz"":""Asia/Riyadh"",
                    ""parameters"":{""fajr_angle"":18.5,""isha_interval_min"":90},""ramadan"":{""isha_interval_min"":120}}},
            ""diyanet"":{""when"":""always"",""from_latitude"":66,""method"":""diyanet""}}");

        // "P": Python's "estimated", the day follows another place
        [TestCase("mwl", "2027-06-21", 69.65, "00:27 02:57 10:46 14:55 18:34 20:55 P")]
        [TestCase("mwl", "2027-12-21", 69.65, "04:32 06:19 10:42 12:48 15:05 16:46 P")]
        [TestCase("mwl", "2027-02-01", 69.65, "04:35 08:26 10:58 11:29 13:32 17:10")]
        [TestCase("mwl", "2027-01-01", -72.0, "00:31 03:01 10:48 14:56 18:34 20:51 P")]
        [TestCase("short_days", "2027-06-21", 69.65, "00:27 02:57 10:46 14:55 18:34 20:55 P")]
        [TestCase("short_days", "2027-12-21", 69.65, "04:32 06:19 10:42 12:48 15:05 16:46 P")]
        [TestCase("short_days", "2027-02-01", 69.65, "04:24 06:04 10:58 13:28 15:52 17:27 P")]
        [TestCase("short_days", "2027-01-01", -72.0, "00:31 03:01 10:48 14:56 18:34 20:51 P")]
        [TestCase("nearest", "2027-06-21", 69.65, "00:21 02:45 10:46 15:01 18:47 21:03 P")]
        [TestCase("nearest", "2027-12-21", 69.65, "05:19 09:57 10:42 10:46 11:27 15:55 P")]
        [TestCase("nearest", "2027-02-01", 69.65, "04:35 08:26 10:58 11:29 13:32 17:10")]
        [TestCase("nearest", "2027-01-01", -72.0, "00:24 02:49 10:48 15:02 18:46 21:03 P")]
        [TestCase("egypt", "2027-06-21", 69.65, "00:27 01:55 08:38 11:58 15:21 16:51 P")]
        [TestCase("egypt", "2027-12-21", 69.65, "05:28 06:50 12:15 15:19 17:40 19:10 P")]
        [TestCase("egypt", "2027-02-01", 69.65, "04:35 05:54 11:30 14:43 17:06 18:36 P")]
        [TestCase("egypt", "2027-01-01", -72.0, "00:31 01:52 07:18 10:23 12:44 14:14 P")]
        [TestCase("diyanet", "2027-06-21", 69.65, "00:18 01:21 10:51 16:02 20:21 21:17 P")]
        [TestCase("diyanet", "2027-12-21", 69.65, "05:28 08:17 10:47 10:47 13:17 15:31 P")]
        [TestCase("diyanet", "2027-02-01", 69.65, "04:36 08:20 11:03 11:31 13:35 16:56 P")]
        [TestCase("diyanet", "2027-01-01", -72.0, "00:24 01:23 10:53 16:11 20:23 21:14 P")]
        public void Rule_EqualsReference(string rule, string date, double latitude, string expected)
        {
            Assert.AreEqual(expected, Compute(PolarRule.Read(Rules.Object(rule)), date, latitude, 18.96));
        }

        [Test]
        public void Egypt_InRamadan_IshaTwoHoursAfterMaghrib()
        {
            Assert.AreEqual("00:27 01:55 08:38 11:58 15:21 17:21 P",
                Compute(PolarRule.Read(Rules.Object("egypt")), "2027-06-21", 69.65, 18.96, isRamadan: true));
        }

        [TestCase(61, "23:49 02:22 09:56 14:03 17:32 19:52 P")]
        [TestCase(59, "23:27 01:41 09:56 14:15 18:13 20:20")]
        public void ChangedNumbers_ApplyFromTheirLatitude(double latitude, string expected)
        {
            PolarRule rule = PolarRule.Read(JsonText.ParseObject(EightToSixteenHours));

            Assert.AreEqual(expected, Compute(rule, "2027-05-10", latitude, 30));
        }

        [Test]
        public void WriteAndRead_KeepsTheRule()
        {
            PolarRule rule = PolarRule.Read(JsonText.ParseObject(EightToSixteenHours));
            PolarRule copy = PolarRule.Read(JsonText.ParseObject(JsonText.Write(rule.Write())));

            Assert.AreEqual(PolarCondition.DayLength, copy.When);
            Assert.AreEqual(PolarTimes.ReferenceLatitude, copy.Times);
            Assert.AreEqual(60, copy.FromLatitude);
            Assert.AreEqual(8, copy.MinDayHours);
            Assert.AreEqual(16, copy.MaxDayHours);
            Assert.AreEqual(50, copy.Latitude);
        }

        [Test]
        public void UnknownName_Throws()
        {
            Assert.Throws<FormatException>(() => PolarRule.Read(JsonText.ParseObject("{\"when\":\"no_sun\",\"method\":\"moon\"}")));
        }

        [Test]
        public void PolarDay_NoonStaysLocal_OtherTimesAreEstimated()
        {
            DayTimes times = Engine(Method(""), PolarRule.Read(Rules.Object("mwl")), "2027-06-21", 69.65, 18.96, false).Start;

            CollectionAssert.AreEqual(new[] { true, true, false, true, true, true }, times.Estimated);
        }

        // events.compute; Isha's angle is the larger one here and decides the latitude.
        [Test]
        public void Nearest_NeedsIshaAsWellAsFajr()
        {
            PrayerMethod method = PrayerMethod.Read(JsonText.ParseObject(
                "{\"parameters\":{\"fajr_angle\":15,\"isha_angle\":18,\"asr_school\":\"standard\"}}"));

            Assert.AreEqual("00:45 02:45 10:46 15:01 18:47 21:10",
                AdhanHabitTests.Format(Engine(method, PolarRule.Read(Rules.Object("nearest")), "2027-06-21", 69.65, 18.96, false).Adhan));
        }

        // events.compute: "from_latitude" limits only days that have a sunrise and sunset.
        [Test]
        public void DayWithoutSunset_BelowFromLatitude_StillFollowsTheRule()
        {
            PolarRule rule = PolarRule.Read(JsonText.ParseObject(
                "{\"when\":\"no_sun\",\"from_latitude\":66,\"method\":\"latitude\",\"latitude\":55}"));

            Assert.AreEqual("00:05 02:05 10:46 15:16 19:27 21:20 P", Compute(rule, "2027-06-21", 65.9, 18.96));
        }

        // Novy Urengoy, the last days before the midnight sun: events.compute(METHOD, "2027-07-02", 66.083, 76.633,
        // "Asia/Yekaterinburg", polar "nearest", minutes {"fajr": -20, "sunrise": -20})
        [Test]
        public void SunriseMoreThanTwelveHoursBeforeDhuhr_Stays()
        {
            PolarRule rule = PolarRule.Read(Rules.Object("nearest"));
            EngineDay day = MethodEngine.Compute(Method(""), new PlaceDay(new DateTime(2027, 7, 2), 66.083, 76.633, LocalClock.Fixed(TimeSpan.FromHours(5))),
                rule, false, new double[] { -20, -20, 0, 0, 0, 0 });

            Assert.AreEqual("23:40 23:48 11:57 16:54 23:41 23:48", AdhanHabitTests.Format(day.Adhan));
        }

        [TestCase("")]
        [TestCase(",\"high_latitude\":{\"fajr\":{\"rule\":\"eurotakvim\"},\"isha\":{\"rule\":\"eurotakvim\"}}")]
        [TestCase(",\"high_latitude\":{\"fajr\":{\"rule\":\"norway\"},\"isha\":{\"rule\":\"norway\"}}")]
        public void AnyPlace_EveryRule_SixTimesInOrder(string nightRules)
        {
            PrayerMethod method = Method(nightRules);
            foreach (string name in Rules.Keys)
            {
                PolarRule rule = PolarRule.Read(Rules.Object(name));
                for (int latitude = -90; latitude <= 90; latitude += 15)
                {
                    for (int day = 0; day < 365; day += 13)
                    {
                        string date = new DateTime(2027, 1, 1).AddDays(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        EngineDay result = Engine(method, rule, date, latitude, 0, false);
                        AssertInOrder(result.Start, $"{name} {latitude} {date}");
                        AssertInOrder(result.Adhan, $"{name} {latitude} {date}");
                    }
                }
            }
        }

        private static PrayerMethod Method(string rules) => PrayerMethod.Read(JsonText.ParseObject("{" + Parameters + rules + "}"));

        private static EngineDay Engine(PrayerMethod method, PolarRule rule, string date, double latitude, double longitude, bool isRamadan)
        {
            DateTime day = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            return MethodEngine.Compute(method, new PlaceDay(day, latitude, longitude, LocalClock.Fixed(TimeSpan.Zero)), rule, isRamadan, null);
        }

        private static string Compute(PolarRule rule, string date, double latitude, double longitude, bool isRamadan = false)
        {
            EngineDay day = Engine(Method(""), rule, date, latitude, longitude, isRamadan);
            return AdhanHabitTests.Format(day.Adhan) + (day.FollowsAnotherPlace ? " P" : "");
        }

        private static void AssertInOrder(DayTimes times, string message)
        {
            Assert.IsFalse(times.HasMissingTime, message);
            for (int i = 1; i < 6; i++)
            {
                // More than 16 hours forward is a step back.
                double gap = DayTimes.Wrap(times[(PrayerType)i] - times[(PrayerType)(i - 1)]);
                Assert.LessOrEqual(gap, 960, $"{message} {(PrayerType)i}");
            }
        }
    }
}
