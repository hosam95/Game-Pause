using System;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Json;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>
    /// The sun times and the night rules against the World Prayer Methods dataset's own Python code (methods/ folder).
    /// The expected values are minutes. L stands for (date, latitude, 5.0, "Etc/GMT-2"); the latitude is 52 unless shown.
    /// At latitude 52 the sun never gets 15 degrees below the horizon in the middle of June.
    /// </summary>
    [TestFixture]
    public class NightRuleTests
    {
        private const double Tolerance = 1e-5;
        private const string Winter = "2027-01-15";
        private const string Summer = "2027-06-15";

        private static PlaceDay Place(string date, double latitude = 52, double longitude = 5, double hoursFromUtc = 2) =>
            new PlaceDay(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), latitude, longitude,
                LocalClock.Fixed(TimeSpan.FromHours(hoursFromUtc)));

        private static double Gap(string rule, string date, double latitude, bool morning, out bool estimated)
        {
            PlaceDay day = Place(date, latitude);
            return NightRuleCalculator.Gap(NightRule.Read(JsonText.ParseObject(rule)), day, SunTimes.Plain(day), morning, out estimated);
        }

        private static double Gap(string rule, string date, double latitude, bool morning) => Gap(rule, date, latitude, morning, out _);

        // ----- Sun times: praycalc.compute -----

        [Test]
        public void Sun_Elevation_MovesOnlySunriseAndSunset()
        {
            DayTimes low = SunTimes.Plain(Place(Summer));
            DayTimes high = SunTimes.Compute(Place(Summer), new SunRequest { ElevationMeters = 2400 });

            // compute(*L, {}, "none") and compute(*L, {"elevation_m": 2400}, "none")
            Assert.AreEqual(319.504238, low.Sunrise, Tolerance);
            Assert.AreEqual(1321.597362, low.Maghrib, Tolerance);
            Assert.AreEqual(304.429136, high.Sunrise, Tolerance);
            Assert.AreEqual(1336.682949, high.Maghrib, Tolerance);
            Assert.AreEqual(1084.028886, high.Asr, Tolerance);
            Assert.AreEqual(low.Dhuhr, high.Dhuhr, Tolerance);
        }

        // compute("2027-01-15", 36.0, 3.0, "Etc/GMT-1", {"fajr_angle": 18, "isha_angle": 17, "sun_epoch": ...})
        [TestCase(false, 387.729734, 477.965575, 777.316529, 937.778994, 1076.982442, 1162.070823)]
        [TestCase(true, 387.758488, 478.032134, 777.316529, 937.301814, 1076.245182, 1161.426079)]
        public void Sun_DayStart_TakesTheSunOncePerDate(bool dayStart, params double[] expected)
        {
            DayTimes times = SunTimes.Compute(Place(Winter, 36, 3, 1),
                new SunRequest { FajrAngle = 18, IshaAngle = 17, SunAtDayStart = dayStart, LimitToAngleShare = true });

            for (int i = 0; i < 6; i++) Assert.AreEqual(expected[i], times[(PrayerType)i], Tolerance, ((PrayerType)i).ToString());
        }

        [Test]
        public void Sun_AngleShareLimit_ComesBeforeTheOffsets()
        {
            var request = new SunRequest { FajrAngle = 18, IshaAngle = 17, LimitToAngleShare = true };
            DayTimes plain = SunTimes.Compute(Place(Summer), request);
            request.Offsets = new double[] { 3, 0, 0, 0, 2, -4 };
            DayTimes moved = SunTimes.Compute(Place(Summer), request);

            // compute(*L, {"fajr_angle": 18, "isha_angle": 17}), then with "offsets_min": {"fajr": 3, "maghrib": 2, "isha": -4}
            Assert.AreEqual(188.132176, plain.Fajr, Tolerance);
            Assert.AreEqual(5.670977, plain.Isha, Tolerance, "after midnight");
            Assert.AreEqual(191.132176, moved.Fajr, Tolerance);
            Assert.AreEqual(1323.597362, moved.Maghrib, Tolerance);
            Assert.AreEqual(1.670977, moved.Isha, Tolerance, "counts from sunset, not from the moved Maghrib");
            Assert.IsTrue(moved.Estimated[(int)PrayerType.Fajr]);
        }

        [Test]
        public void Sun_WithoutLimit_MissingAnglesStayMissing()
        {
            // compute(*L, {"fajr_angle": 18, "isha_angle": 17}, "none")
            DayTimes times = SunTimes.Compute(Place(Summer), new SunRequest { FajrAngle = 18, IshaAngle = 17 });

            Assert.IsNaN(times.Fajr);
            Assert.IsNaN(times.Isha);
        }

        // ----- One rule: highlat.gap(rule, value, L, angle, "fajr" or "isha") -----

        // Long nights leave the angle alone (121.95 and 121.83 minutes); short ones have a limit.
        [TestCase("{\"rule\":\"angle\",\"angle\":18}", Winter, true, 121.949112, false)]
        [TestCase("{\"rule\":\"angle\",\"angle\":12}", Summer, true, 126.075071, false)]
        [TestCase("{\"rule\":\"angle\",\"angle\":18}", Summer, true, double.NaN, true)]
        [TestCase("{\"rule\":\"angle_based\",\"angle\":18}", Winter, false, 121.829142, false)]
        [TestCase("{\"rule\":\"angle_based\",\"angle\":18}", Summer, false, 131.372063, true)]
        [TestCase("{\"rule\":\"night_share\",\"value\":0.3,\"angle\":18}", Winter, true, 121.949112, false)]
        [TestCase("{\"rule\":\"night_share\",\"value\":0.3,\"angle\":18}", Summer, true, 131.372063, true)]
        [TestCase("{\"rule\":\"interval\",\"value\":90,\"angle\":18}", Winter, false, 90, true)]
        [TestCase("{\"rule\":\"interval\",\"value\":90,\"angle\":12}", Winter, false, 81.406073, false)]
        public void Gap_SimpleRules(string rule, string date, bool morning, double expected, bool expectEstimated)
        {
            Assert.AreEqual(expected, Gap(rule, date, 52, morning, out bool estimated), Tolerance);
            Assert.AreEqual(expectEstimated, estimated);
        }

        // Only the "cap" kind also limits an angle that the sun does reach. The south uses the southern latitude.
        [TestCase("ref_share", 45, 18, Winter, 52, true, 121.949112)]
        [TestCase("ref_share_cap", 45, 18, Winter, 52, true, 110.525540)]
        [TestCase("ref_share", 45, 18, Summer, 52, true, 132.243889)]
        [TestCase("ref_share", 45, 18, Summer, 52, false, 132.399769)]
        [TestCase("ref_share_cap", 48, 12, Summer, 52, true, 90.042762)]
        [TestCase("ref_share", 45, 18, Summer, 45, true, 152.294774)]
        [TestCase("ref_share", 45, 18, "2027-12-15", -52, true, 132.007742)]
        public void Gap_ReferenceShare(string name, double reference, double angle, string date, double latitude, bool morning, double expected)
        {
            string rule = FormattableString.Invariant($"{{\"rule\":\"{name}\",\"value\":{reference},\"angle\":{angle}}}");
            Assert.AreEqual(expected, Gap(rule, date, latitude, morning), Tolerance);
        }

        // gap("seasonal_curve", [104.38, -6.53, 0.53, 10.7, -4.59], L, 16, "isha")
        [TestCase(Winter, 105.587394, false)]
        [TestCase(Summer, 122.153105, true)]
        [TestCase("2028-12-31", 108.655276, false)]
        public void Gap_SeasonalCurve(string date, double expected, bool expectEstimated)
        {
            const string rule = "{\"rule\":\"seasonal_curve\",\"value\":[104.38,-6.53,0.53,10.7,-4.59],\"angle\":16}";
            Assert.AreEqual(expected, Gap(rule, date, 52, false, out bool estimated), Tolerance);
            Assert.AreEqual(expectEstimated, estimated);
        }

        // Windows of the Finnish timetable at latitude 60. The first and last day belong to a window; the days outside
        // have the plain angle.
        [TestCase("2027-04-18", 208.914583)]
        [TestCase("2027-04-19", 218.935871)]
        [TestCase("2027-06-21", 119.791892)]
        [TestCase("2027-06-22", 123.116360)]
        [TestCase("2027-08-24", 223.000775)]
        [TestCase("2027-08-25", 211.090310)]
        public void Gap_Window_WithPrintedGaps(string date, double expected)
        {
            const string rule = "{\"rule\":\"window\",\"angle\":18,\"value\":[{\"from\":\"0419\",\"to\":\"0621\",\"gap\":[85.0,-5.92,5.59]}," +
                                "{\"from\":\"0622\",\"to\":\"0824\",\"gap\":[-34.16,56.26,-1.69]}]}";
            Assert.AreEqual(expected, Gap(rule, date, 60, true), Tolerance);
        }

        // The nearest season has an angle of its own and no printed gap, so the method's angle/60 limit decides.
        [Test]
        public void Gap_Window_MissingAngleNextToASeasonWithAnAngle_HasNoGap()
        {
            const string rule = "{\"rule\":\"window\",\"angle\":18,\"value\":[{\"from\":\"0801\",\"to\":\"0831\",\"angle\":12}]}";
            Assert.IsNaN(Gap(rule, Summer, 60, false));
        }

        // gap("window", [{"from": "0610", "to": "0620", "gap": [70]}, {"from": "0621", "to": "0625", "gap": [0, 20]}], L, 18, "isha")
        [Test]
        public void Gap_Window_MissingAngleOutside_UsesTheNearestEnd()
        {
            const string rule = "{\"rule\":\"window\",\"angle\":18,\"value\":[{\"from\":\"0610\",\"to\":\"0620\",\"gap\":[70]}," +
                                "{\"from\":\"0621\",\"to\":\"0625\",\"gap\":[0,20]}]}";

            Assert.AreEqual(70, Gap(rule, "2027-06-09", 52, false, out bool estimated), Tolerance);
            Assert.IsTrue(estimated);
            Assert.AreEqual(87.443630, Gap(rule, "2027-06-26", 52, false), Tolerance);
        }

        // Isha with its own angle per season, no later than a clock time or a number of minutes.
        [TestCase("2027-04-30", 151.389807, false)]
        [TestCase("2027-05-01", 85.684936, true)]   // 22:30; the angle would give 118.7
        [TestCase(Summer, 28.402638, true)]         // 22:30; the angle is not reached
        [TestCase("2027-08-16", 80, true)]          // the cap
        [TestCase("2027-10-10", 112.263478, false)] // outside: 18 degrees
        public void Gap_Window_WithAnglesAndLimits(string date, double expected, bool expectEstimated)
        {
            const string rule = "{\"rule\":\"window\",\"angle\":18,\"value\":[{\"from\":\"0301\",\"to\":\"0430\",\"angle\":18}," +
                                "{\"from\":\"0501\",\"to\":\"0815\",\"angle\":15,\"until\":\"22:30\"},{\"from\":\"0816\",\"to\":\"1009\",\"angle\":15,\"cap\":80}]}";
            Assert.AreEqual(expected, Gap(rule, date, 52, false, out bool estimated), Tolerance);
            Assert.AreEqual(expectEstimated, estimated);
        }

        // Fajr no earlier than 01:33.
        [TestCase("2027-05-04", 151.250946)]
        [TestCase("2027-05-05", 160.151963)]
        [TestCase(Summer, 226.504238)]
        public void Gap_Window_FajrNotBeforeAClockTime(string date, double expected)
        {
            const string rule = "{\"rule\":\"window\",\"angle\":17.5,\"value\":[{\"from\":\"0505\",\"to\":\"0808\",\"angle\":18,\"until\":\"01:33\"}]}";
            Assert.AreEqual(expected, Gap(rule, date, 52, true), Tolerance);
        }

        // gap("moonsighting", None | "ahmer" | "abyad", L, 60, "fajr" | "isha"). An angle of 60 degrees is always past the
        // limit, so only the season shows. The south's year starts at its own winter solstice.
        [TestCase("2027-06-21", 50, 118.423715, 80.278458, 79.389723, 148.510672)]
        [TestCase("2028-06-21", 50, 118.727273, 80.581818, 79.672727, 149.400000)]
        [TestCase("2027-12-21", -50, 118.727273, 80.581818, 79.672727, 149.400000)]
        [TestCase("2027-12-21", 50, 101.045455, 98.272727, 77.818182, 98.272727)]
        [TestCase("2027-06-21", -50, 101.045455, 98.272727, 77.818182, 98.272727)]
        [TestCase("2028-06-21", -50, 101.045455, 98.272727, 77.818182, 98.272727)]
        [TestCase("2028-12-31", 50, 100.125375, 95.920080, 75.364635, 96.430569)]
        [TestCase("2028-12-31", -50, 115.691700, 77.548221, 76.842688, 140.506719)]
        public void Gap_Moonsighting_FollowsTheSeasonOfTheHemisphere(string date, double latitude, double fajr, double isha, double red, double white)
        {
            const string rule = "{\"rule\":\"moonsighting\",\"angle\":60";
            Assert.AreEqual(fajr, Gap(rule + "}", date, latitude, true), Tolerance);
            Assert.AreEqual(isha, Gap(rule + "}", date, latitude, false), Tolerance);
            Assert.AreEqual(red, Gap(rule + ",\"value\":\"ahmer\"}", date, latitude, false), Tolerance);
            Assert.AreEqual(white, Gap(rule + ",\"value\":\"abyad\"}", date, latitude, false), Tolerance);
        }

        [TestCase(55, 120.762609)]
        [TestCase(57, 52.756831)]
        public void Gap_Moonsighting_IsASeventhOfTheNightAbove55(double latitude, double expected)
        {
            Assert.AreEqual(expected, Gap("{\"rule\":\"moonsighting\",\"angle\":18}", Summer, latitude, true), Tolerance);
        }

        // ----- A method with night rules: events.start_times(method, *L, False), unrounded -----

        private static DayTimes Start(string nightRules, double latitude)
        {
            PrayerMethod method = PrayerMethod.Read(JsonText.ParseObject(
                "{\"parameters\":{\"fajr_angle\":18,\"isha_angle\":17,\"offsets_min\":{\"fajr\":3,\"maghrib\":2,\"isha\":-4}}" +
                (nightRules == null ? "}" : ",\"high_latitude\":" + nightRules + "}")));
            return MethodEngine.Compute(method, Place(Summer, latitude), null, false, null).Start;
        }

        [TestCase(null)]
        [TestCase("{\"fajr\":{\"rule\":\"angle_based\",\"angle\":18},\"isha\":{\"rule\":\"angle_based\",\"angle\":17}}")]
        public void Method_AngleBased_KeepsTheOffsets(string nightRules)
        {
            DayTimes times = Start(nightRules, 52);

            Assert.AreEqual(191.132176, times.Fajr, Tolerance);
            Assert.AreEqual(1.670977, times.Isha, Tolerance);
        }

        [Test]
        public void Method_AnotherNightRule_ReplacesTheOffsetsOfFajrAndIsha()
        {
            DayTimes times = Start("{\"fajr\":{\"rule\":\"night_share\",\"value\":0.25,\"angle\":18,\"offset_min\":1}," +
                                   "\"isha\":{\"rule\":\"interval\",\"value\":90,\"angle\":17}}", 52);

            Assert.AreEqual(209.027519, times.Fajr, Tolerance, "only the rule's own minute");
            Assert.AreEqual(1411.597362, times.Isha, Tolerance, "from the plain sunset");
            Assert.AreEqual(1323.597362, times.Maghrib, Tolerance, "keeps its offset");
        }

        // The limit latitude itself still has the rule above it; the south counts like the north.
        [TestCase(50, 230.287470, 1400.798759)]
        [TestCase(49.99, 250.338293, 1380.747866)]
        [TestCase(-49, 492.870462, 1137.944854)]
        [TestCase(48, 259.922349, 1371.150900)]
        [TestCase(47.99, 279.968027, 1351.105161)]
        public void Method_BelowLatitude_SwitchesTheRules(double latitude, double fajr, double isha)
        {
            string Rules(int morning, int evening, string more) =>
                $"{{\"fajr\":{{\"rule\":\"interval\",\"value\":{morning},\"angle\":18}},\"isha\":{{\"rule\":\"interval\",\"value\":{evening},\"angle\":17}}{more}}}";
            string low = Rules(60, 50, ",\"lat\":48");
            string middle = Rules(80, 70, ",\"lat\":50,\"below_lat\":" + low);

            DayTimes times = Start(Rules(100, 90, ",\"below_lat\":" + middle), latitude);

            Assert.AreEqual(fajr, times.Fajr, Tolerance);
            Assert.AreEqual(isha, times.Isha, Tolerance);
        }
    }
}
