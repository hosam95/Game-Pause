using System;
using NUnit.Framework;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    /// <summary>
    /// Tests for the high-latitude (<see cref="HighLatitudeRule"/>) and polar
    /// (<see cref="PolarEstimationRule"/>, <see cref="ShiaMarja"/>) behavior of the calculator.
    /// </summary>
    [TestFixture]
    public class HighLatitudeTests
    {
        private static readonly GeographicCoordinates Cairo = new GeographicCoordinates(30.0444, 31.2357);
        private static readonly GeographicCoordinates Reykjavik = new GeographicCoordinates(64.1466, -21.9426);
        private static readonly GeographicCoordinates Tromso = new GeographicCoordinates(69.6492, 18.9553);
        private static readonly GeographicCoordinates Longyearbyen = new GeographicCoordinates(78.2232, 15.6267);
        private static readonly GeographicCoordinates McMurdo = new GeographicCoordinates(-77.85, 166.67);

        // ----- 1. Normal latitude: nothing is estimated -----

        [Test]
        public void Calculate_CairoInOctober_HasNoEstimatedTimes()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(CalculationMethod.EgyptianAuthority);

            DailyPrayerTimes times = calculator.Calculate(new DateTime(2026, 10, 9), Cairo);

            Assert.IsFalse(times.HasEstimatedTimes);
            AssertInOrder(times);
        }

        // ----- 2-4. Reykjavik at the summer solstice (twilight never ends) -----

        [Test]
        public void Calculate_ReykjavikSolsticeWithHighLatitudeNone_FajrAndIshaEstimatedAndInOrder()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, highLatitudeRule: HighLatitudeRule.None);

            DailyPrayerTimes times = calculator.Calculate(new DateTime(2026, 6, 21), Reykjavik);

            Assert.IsTrue(times.IsEstimated(PrayerType.Fajr));
            Assert.IsTrue(times.IsEstimated(PrayerType.Isha));
            Assert.IsFalse(times.IsEstimated(PrayerType.Sunrise));
            Assert.IsFalse(times.IsEstimated(PrayerType.Dhuhr));
            Assert.IsFalse(times.IsEstimated(PrayerType.Asr));
            Assert.IsFalse(times.IsEstimated(PrayerType.Maghrib));
            AssertInOrder(times);
        }

        [Test]
        public void Calculate_ReykjavikSolsticeWithAngleBased_FajrAndIshaEstimatedAndInOrder()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, highLatitudeRule: HighLatitudeRule.AngleBased);

            DailyPrayerTimes times = calculator.Calculate(new DateTime(2026, 6, 21), Reykjavik);

            Assert.IsTrue(times.IsEstimated(PrayerType.Fajr));
            Assert.IsTrue(times.IsEstimated(PrayerType.Isha));
            AssertInOrder(times);
        }

        [Test]
        public void Calculate_ReykjavikSolsticeWithNightFractionAt45_FajrDiffersFromAngleBased()
        {
            PrayerTimeCalculator nightFraction = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, highLatitudeRule: HighLatitudeRule.NightFractionAt45);
            PrayerTimeCalculator angleBased = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, highLatitudeRule: HighLatitudeRule.AngleBased);
            DateTime date = new DateTime(2026, 6, 21);

            DailyPrayerTimes times = nightFraction.Calculate(date, Reykjavik);
            DailyPrayerTimes angleBasedTimes = angleBased.Calculate(date, Reykjavik);

            Assert.IsTrue(times.IsEstimated(PrayerType.Fajr));
            Assert.IsTrue(times.IsEstimated(PrayerType.Isha));
            AssertInOrder(times);
            Assert.AreNotEqual(angleBasedTimes.Fajr, times.Fajr,
                "NightFractionAt45 must take the 45-degree fraction of the night, not angle/60");
        }

        // ----- 5. Longyearbyen at both solstices (polar day and polar night) -----

        [Test]
        public void Calculate_LongyearbyenBothSolstices_OnlyDhuhrIsNotEstimated()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague);
            DateTime[] solstices = { new DateTime(2026, 12, 21), new DateTime(2026, 6, 21) };

            foreach (DateTime date in solstices)
            {
                DailyPrayerTimes times = calculator.Calculate(date, Longyearbyen);

                Assert.IsFalse(times.IsEstimated(PrayerType.Dhuhr), date.ToString("yyyy-MM-dd"));
                Assert.IsTrue(times.IsEstimated(PrayerType.Fajr), date.ToString("yyyy-MM-dd"));
                Assert.IsTrue(times.IsEstimated(PrayerType.Sunrise), date.ToString("yyyy-MM-dd"));
                Assert.IsTrue(times.IsEstimated(PrayerType.Asr), date.ToString("yyyy-MM-dd"));
                Assert.IsTrue(times.IsEstimated(PrayerType.Maghrib), date.ToString("yyyy-MM-dd"));
                Assert.IsTrue(times.IsEstimated(PrayerType.Isha), date.ToString("yyyy-MM-dd"));
                AssertInOrder(times);
            }
        }

        // ----- 6-7. Polar results equal the reference-latitude results -----

        [Test]
        public void Calculate_LongyearbyenWinterWithReferenceLatitude_TimesEqualReferenceAt45Degrees()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague);
            DateTime date = new DateTime(2026, 12, 21);

            DailyPrayerTimes polar = calculator.Calculate(date, Longyearbyen);
            DailyPrayerTimes reference = calculator.Calculate(date, new GeographicCoordinates(45.0, 15.6267));

            AssertEqualTimes(polar, reference);
        }

        // The numbers are the reference code's (methods/events.py, polar_times) for a plain 18°/17° method.

        [Test]
        public void Calculate_ReykjavikShortDayWithEgypt_LocalFajrThenMeccaIntervals()
        {
            PrayerTimeCalculator egypt = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, polarEstimationRule: PolarEstimationRule.Egypt);
            DateTime date = new DateTime(2026, 12, 21); // sunrise to sunset is 4.1 hours

            DailyPrayerTimes times = egypt.Calculate(date, Reykjavik);
            DailyPrayerTimes local = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague).Calculate(date, Reykjavik);
            DailyPrayerTimes mecca = new PrayerTimeCalculator(CalculationMethod.UmmAlQura)
                .Calculate(date, new GeographicCoordinates(21.4225, 39.8262), isRamadan: false);

            Assert.AreEqual(local.Fajr, times.Fajr);
            Assert.IsFalse(times.IsEstimated(PrayerType.Fajr));
            foreach (PrayerType prayer in new[]
                     { PrayerType.Sunrise, PrayerType.Dhuhr, PrayerType.Asr, PrayerType.Maghrib, PrayerType.Isha })
            {
                Assert.AreEqual((mecca.Get(prayer) - mecca.Fajr).TotalMinutes, (times.Get(prayer) - times.Fajr).TotalMinutes,
                    0.001, $"Interval from Fajr to {prayer}");
                Assert.IsTrue(times.IsEstimated(prayer), prayer.ToString());
            }
            AssertMinutes(times, 473.78, 555.50, 880.41, 1064.42, 1205.32, 1295.32);
        }

        [Test]
        public void Calculate_EgyptOnDayOfSixToEighteenHours_TimesAreLocal()
        {
            DateTime date = new DateTime(2026, 3, 20);
            AssertEqualTimes(
                new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, polarEstimationRule: PolarEstimationRule.Egypt)
                    .Calculate(date, Tromso),
                new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague).Calculate(date, Tromso));
        }

        [Test]
        public void Calculate_ShortDays_UsesLatitude45OnShortDaysFromLatitude66Only()
        {
            PrayerTimeCalculator shortDays = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, polarEstimationRule: PolarEstimationRule.ShortDays);
            PrayerTimeCalculator standard = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague);
            DateTime shortDay = new DateTime(2026, 1, 20); // Tromsø has sunrise and sunset, 2.7 hours apart

            DailyPrayerTimes tromso = shortDays.Calculate(shortDay, Tromso);

            AssertEqualTimes(tromso, standard.Calculate(shortDay, new GeographicCoordinates(45.0, Tromso.Longitude)));
            AssertMinutes(tromso, 272.38, 375.70, 655.18, 794.60, 935.18, 1032.65);
            Assert.IsFalse(AllSixTimesEqual(tromso, standard.Calculate(shortDay, Tromso)),
                "The default rule keeps the local times of this day");
            // Reykjavik's day is under six hours too, but it is south of latitude 66.
            AssertEqualTimes(shortDays.Calculate(shortDay, Reykjavik), standard.Calculate(shortDay, Reykjavik));
        }

        [Test]
        public void Calculate_Diyanet_UsesItsCalendarAllYearFromLatitude66Only()
        {
            PrayerTimeCalculator diyanet = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, polarEstimationRule: PolarEstimationRule.Diyanet);
            PrayerTimeCalculator standard = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague);

            AssertMinutes(diyanet.Calculate(new DateTime(2026, 3, 20), Tromso),
                121.99, 278.05, 656.66, 819.30, 1025.56, 1163.04);
            // The polar night: a day of five hours, with Asr at Dhuhr as Diyanet prints it.
            AssertMinutes(diyanet.Calculate(new DateTime(2026, 12, 21), Tromso),
                328.12, 497.22, 647.22, 647.22, 797.22, 931.02);
            AssertMinutes(diyanet.Calculate(new DateTime(2026, 6, 21), Tromso),
                17.37, 80.99, 650.99, 961.62, 1220.99, 1277.55);
            DateTime date = new DateTime(2026, 12, 21);
            AssertEqualTimes(diyanet.Calculate(date, Reykjavik), standard.Calculate(date, Reykjavik));
        }

        [Test]
        public void Calculate_McMurdoMidnightSunWithReferenceLatitude_TimesEqualReferenceAt45DegreesSouth()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague);
            DateTime date = new DateTime(2026, 6, 21);

            DailyPrayerTimes polar = calculator.Calculate(date, McMurdo);
            DailyPrayerTimes reference = calculator.Calculate(date, new GeographicCoordinates(-45.0, 166.67));

            AssertEqualTimes(polar, reference);
        }

        // ----- 8. NearestNormalLatitude differs from ReferenceLatitude -----

        [Test]
        public void Calculate_LongyearbyenMidnightSunWithNearestNormalLatitude_InOrderAndDiffersFromReferenceLatitude()
        {
            PrayerTimeCalculator nearest = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, polarEstimationRule: PolarEstimationRule.NearestNormalLatitude);
            PrayerTimeCalculator reference = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague);
            DateTime date = new DateTime(2026, 6, 21);

            DailyPrayerTimes nearestTimes = nearest.Calculate(date, Longyearbyen);
            DailyPrayerTimes referenceTimes = reference.Calculate(date, Longyearbyen);

            AssertInOrder(nearestTimes);
            Assert.IsFalse(AllSixTimesEqual(nearestTimes, referenceTimes),
                "The nearest normal latitude must give different times than the 45-degree reference");
        }

        // events.compute with the night rule "ref_share" at the nearest whole latitude where the sun reaches both angles
        [Test]
        public void Calculate_ReykjavikSolsticeWithNoneAndNearest_UsesTheNearestNightShare()
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, highLatitudeRule: HighLatitudeRule.None,
                polarEstimationRule: PolarEstimationRule.NearestNormalLatitude).Calculate(new DateTime(2027, 6, 21), new GeographicCoordinates(64.15, -21.94));

            Assert.That(times.Fajr, Is.EqualTo(new DateTime(2027, 6, 21, 1, 44, 0)).Within(30).Seconds, "02:03 at 45 degrees");
            Assert.That(times.Isha, Is.EqualTo(new DateTime(2027, 6, 22, 1, 6, 0)).Within(30).Seconds, "00:52 at 45 degrees");
        }

        [TestCase(2, 15, false)]
        [TestCase(3, 20, true)]
        public void Calculate_Diyanet_FlagsOnlyTheEstimatedTimes(int month, int dayOfMonth, bool twilightIsEstimated)
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, polarEstimationRule: PolarEstimationRule.Diyanet)
                .Calculate(new DateTime(2027, month, dayOfMonth), Tromso);

            foreach (PrayerType prayer in Enum.GetValues(typeof(PrayerType)))
            {
                bool twilight = prayer == PrayerType.Fajr || prayer == PrayerType.Isha;
                Assert.AreEqual(twilight && twilightIsEstimated, times.IsEstimated(prayer), prayer.ToString());
            }
        }

        // praycalc.compute at the first latitude, in steps of half a degree, that has a sunrise and sunset (67.1492);
        // Maghrib without the angle/60 limit
        [Test]
        public void Calculate_QomWithSistani_PolarNightFollowsTheNearestDay()
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.Qom, shiaMarja: ShiaMarja.Sistani)
                .Calculate(new DateTime(2027, 12, 21), Tromso);
            double[] expected = { 341.010, 605.938, 642.093, 647.666, 776.659, 920.361 };

            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(expected[i], (times.Get((PrayerType)i) - new DateTime(2027, 12, 21)).TotalMinutes, 0.01, ((PrayerType)i).ToString());
            }
        }

        // praycalc.compute's sunset and highlat.gap("ref_share", 45, ..., 4.5): on the 26th the sun just reaches 4.5 degrees.
        [TestCase(26, 105.908)]
        [TestCase(27, 12.522)]
        public void Calculate_TehranReykjavik_MaghribWhereItsAngleIsNotReached(int dayOfMonth, double minutesAfterSunset)
        {
            DailyPrayerTimes tehran = new PrayerTimeCalculator(CalculationMethod.Tehran).Calculate(new DateTime(2027, 5, dayOfMonth), Reykjavik);
            DailyPrayerTimes sunset = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague).Calculate(new DateTime(2027, 5, dayOfMonth), Reykjavik);

            Assert.AreEqual(minutesAfterSunset, (tehran.Maghrib - sunset.Maghrib).TotalMinutes, 0.01);
        }

        [Test]
        public void Calculate_Tehran_FollowsTheMarjaNotThePolarRule()
        {
            var date = new DateTime(2027, 11, 15);
            var murmansk = new GeographicCoordinates(68.97, 33.08);

            AssertEqualTimes(new PrayerTimeCalculator(CalculationMethod.Tehran, polarEstimationRule: PolarEstimationRule.ShortDays).Calculate(date, murmansk),
                new PrayerTimeCalculator(CalculationMethod.Tehran).Calculate(date, murmansk));
        }

        // 23:14 and 23:44 UTC the evening before, as in PrayerSettingsTests
        [TestCase(ShiaMarja.Sistani, -46)]
        [TestCase(ShiaMarja.Khamenei, -16)]
        public void Calculate_TehranWithNone_TakesTheLatitudeOfTheMarja(ShiaMarja marja, double expected)
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.Tehran, highLatitudeRule: HighLatitudeRule.None, shiaMarja: marja)
                .Calculate(new DateTime(2027, 6, 21), new GeographicCoordinates(60, 20));

            Assert.AreEqual(expected, (times.Fajr - new DateTime(2027, 6, 21)).TotalMinutes, 0.6);
        }

        // highlat.gap("night_share", 1/7, ...) and praycalc.compute(..., high_lat="none")
        [Test]
        public void Calculate_SeventhOfNight_LimitsBothToASeventh()
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, highLatitudeRule: HighLatitudeRule.SeventhOfNight)
                .Calculate(new DateTime(2027, 6, 21), new GeographicCoordinates(52, 0));
            var midnight = new DateTime(2027, 6, 21);

            Assert.AreEqual(157.484, (times.Fajr - midnight).TotalMinutes, 0.01);
            Assert.AreEqual(1286.071, (times.Isha - midnight).TotalMinutes, 0.01);
        }

        // London, 11 May 2027: the sun reaches 18 degrees at 01:26, but the rule's limit comes first.
        [TestCase(HighLatitudeRule.AngleBased)]
        [TestCase(HighLatitudeRule.SeventhOfNight)]
        public void Calculate_LimitBeforeAnAngleThatIsReached_IsEstimated(HighLatitudeRule rule)
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.MuslimWorldLeague, highLatitudeRule: rule)
                .Calculate(new DateTime(2027, 5, 11), new GeographicCoordinates(51.5074, -0.1278));

            Assert.Greater(times.Fajr, new DateTime(2027, 5, 11, 1, 26, 0));
            Assert.IsTrue(times.IsEstimated(PrayerType.Fajr));
        }

        // ----- 9. Year sweep: every polar estimation rule keeps the times in order -----

        [Test]
        public void Calculate_EverySeventhDayOf2026ForHighLatitudePlaces_TimesAlwaysInOrder()
        {
            GeographicCoordinates[] places = { Reykjavik, Tromso, Longyearbyen };
            DateTime first = new DateTime(2026, 1, 1);

            for (int k = 0; ; k++)
            {
                DateTime date = first.AddDays(7 * k);
                if (date.Year != 2026)
                {
                    break;
                }

                foreach (GeographicCoordinates place in places)
                {
                    foreach (PolarEstimationRule rule in Enum.GetValues(typeof(PolarEstimationRule)))
                    {
                        PrayerTimeCalculator calculator = new PrayerTimeCalculator(
                            CalculationMethod.MuslimWorldLeague, polarEstimationRule: rule);

                        DailyPrayerTimes times = calculator.Calculate(date, place);
                        // Diyanet prints Asr with Dhuhr in the polar night, and just before it local times can meet.
                        bool canMeet = rule == PolarEstimationRule.Diyanet || rule == PolarEstimationRule.NearestNormalLatitude;
                        AssertInOrder(times, canMeet);
                    }
                }
            }
        }

        // ----- 10. Umm Al-Qura's fixed-interval Isha combined with Maghrib -----

        // Isha joins Maghrib from the first day on which its minutes would pass the next Fajr.
        [TestCase(6, 14, false, 90)]
        [TestCase(6, 15, false, 0)]
        [TestCase(6, 5, true, 120)]
        [TestCase(6, 6, true, 0)]
        public void Calculate_UmmAlQuraAt65_IshaJoinsMaghribOnceItPassesFajr(int month, int dayOfMonth, bool isRamadan, double expected)
        {
            DailyPrayerTimes times = new PrayerTimeCalculator(CalculationMethod.UmmAlQura)
                .Calculate(new DateTime(2027, month, dayOfMonth), new GeographicCoordinates(65, 0), isRamadan);

            Assert.AreEqual(expected, (times.Isha - times.Maghrib).TotalMinutes, 0.01);
        }

        [Test]
        public void Calculate_UmmAlQuraTromsoOnShortNight_IshaCombinedWithMaghrib()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(
                CalculationMethod.UmmAlQura, highLatitudeRule: HighLatitudeRule.None);

            DailyPrayerTimes times = calculator.Calculate(new DateTime(2026, 5, 16), Tromso, isRamadan: false);

            Assert.AreEqual(times.Maghrib, times.Isha,
                "A 90-minute Isha that would fall past Fajr must be combined with Maghrib");
            Assert.IsTrue(times.IsEstimated(PrayerType.Isha));
        }

        [Test]
        public void Calculate_UmmAlQuraTromsoOnNormalNight_IshaIsNinetyMinutesAfterMaghrib()
        {
            PrayerTimeCalculator calculator = new PrayerTimeCalculator(
                CalculationMethod.UmmAlQura, highLatitudeRule: HighLatitudeRule.None);

            DailyPrayerTimes times = calculator.Calculate(new DateTime(2026, 3, 20), Tromso, isRamadan: false);

            Assert.AreEqual(TimeSpan.FromMinutes(90), times.Isha - times.Maghrib);
            Assert.IsFalse(times.IsEstimated(PrayerType.Isha));
            Assert.IsFalse(times.HasEstimatedTimes);
        }

        // ----- 11. Shia methods never shorten Maghrib -----

        [Test]
        public void Calculate_TehranReykjavikWithAngleBased_MaghribIsNeverShortened()
        {
            PrayerTimeCalculator angleBased = new PrayerTimeCalculator(CalculationMethod.Tehran);
            PrayerTimeCalculator noRule = new PrayerTimeCalculator(
                CalculationMethod.Tehran, highLatitudeRule: HighLatitudeRule.None);
            DateTime date = new DateTime(2026, 5, 10);

            DailyPrayerTimes times = angleBased.Calculate(date, Reykjavik);
            DailyPrayerTimes noRuleTimes = noRule.Calculate(date, Reykjavik);

            Assert.IsFalse(times.IsEstimated(PrayerType.Maghrib));
            Assert.AreEqual(noRuleTimes.Maghrib, times.Maghrib,
                "Maghrib must be the local astronomical time for the Shia methods");
            Assert.IsTrue(times.IsEstimated(PrayerType.Isha));
            Assert.LessOrEqual(times.Maghrib, times.Isha);
        }

        // ----- 12. ShiaMarja polar references -----

        [Test]
        public void Calculate_TehranLongyearbyenWinterWithKhameneiOrMakarem_TimesEqualReferenceAt45Degrees()
        {
            PrayerTimeCalculator khamenei = new PrayerTimeCalculator(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Khamenei);
            PrayerTimeCalculator makarem = new PrayerTimeCalculator(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Makarem);
            DateTime date = new DateTime(2026, 12, 21);

            DailyPrayerTimes khameneiTimes = khamenei.Calculate(date, Longyearbyen);
            DailyPrayerTimes makaremTimes = makarem.Calculate(date, Longyearbyen);
            DailyPrayerTimes reference = khamenei.Calculate(date, new GeographicCoordinates(45.0, 15.6267));

            AssertEqualTimes(khameneiTimes, makaremTimes);
            AssertEqualTimes(khameneiTimes, reference);
        }

        [Test]
        public void Calculate_TehranLongyearbyenWinterWithSistani_InOrderAndDiffersFromKhamenei()
        {
            PrayerTimeCalculator sistani = new PrayerTimeCalculator(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Sistani);
            PrayerTimeCalculator khamenei = new PrayerTimeCalculator(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Khamenei);
            DateTime date = new DateTime(2026, 12, 21);

            DailyPrayerTimes sistaniTimes = sistani.Calculate(date, Longyearbyen);
            DailyPrayerTimes khameneiTimes = khamenei.Calculate(date, Longyearbyen);

            AssertInOrder(sistaniTimes);
            Assert.IsFalse(AllSixTimesEqual(sistaniTimes, khameneiTimes),
                "Sistani uses the nearest place with a day and night, not the 45-degree reference");
        }

        // ----- 13. ShiaMarja has no effect on non-Shia methods -----

        [Test]
        public void Calculate_MuslimWorldLeagueWithAnyShiaMarja_TimesAreEqual()
        {
            DateTime date = new DateTime(2026, 12, 21);
            DailyPrayerTimes khamenei = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, shiaMarja: ShiaMarja.Khamenei).Calculate(date, Longyearbyen);
            DailyPrayerTimes sistani = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, shiaMarja: ShiaMarja.Sistani).Calculate(date, Longyearbyen);
            DailyPrayerTimes makarem = new PrayerTimeCalculator(
                CalculationMethod.MuslimWorldLeague, shiaMarja: ShiaMarja.Makarem).Calculate(date, Longyearbyen);

            AssertEqualTimes(khamenei, sistani);
            AssertEqualTimes(khamenei, makarem);
        }

        // ----- 14. CalculationParameters with ShiaMarja -----

        [Test]
        public void ForMethod_TehranWithSistani_KeepsMarjaAndMarksShiaMethod()
        {
            CalculationParameters tehran = CalculationParameters.ForMethod(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Sistani);
            CalculationParameters mwl = CalculationParameters.ForMethod(CalculationMethod.MuslimWorldLeague);

            Assert.AreEqual(ShiaMarja.Sistani, tehran.ShiaMarja);
            Assert.IsTrue(tehran.IsShiaMethod);
            Assert.IsFalse(mwl.IsShiaMethod);
        }

        [Test]
        public void ForMethod_ParametersDifferingOnlyInShiaMarja_AreNotEqualAndDefaultRuleIsAngleBased()
        {
            CalculationParameters sistani = CalculationParameters.ForMethod(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Sistani);
            CalculationParameters makarem = CalculationParameters.ForMethod(
                CalculationMethod.Tehran, shiaMarja: ShiaMarja.Makarem);

            Assert.IsFalse(sistani.Equals(makarem));
            Assert.AreEqual(HighLatitudeRule.AngleBased,
                CalculationParameters.ForMethod(CalculationMethod.Tehran).HighLatitudeRule);
        }

        [Test]
        public void DefaultNightRule_IsTheDecreeOnlyForTheMuslimWorldLeague([Values] CalculationMethod method)
        {
            HighLatitudeRule expected = method == CalculationMethod.MuslimWorldLeague ? HighLatitudeRule.NightFractionAt45 : HighLatitudeRule.AngleBased;

            Assert.AreEqual(expected, new PrayerTimeCalculator(method).Parameters.HighLatitudeRule);
            Assert.AreEqual(HighLatitudeRule.SeventhOfNight,
                new PrayerTimeCalculator(method, highLatitudeRule: HighLatitudeRule.SeventhOfNight).Parameters.HighLatitudeRule);
        }

        // ----- Helpers -----

        /// <summary>Fajr &lt; Sunrise &lt; Dhuhr &lt; Asr &lt; Maghrib &lt;= Isha.</summary>
        private static void AssertInOrder(DailyPrayerTimes times, bool asrCanMeetItsNeighbours = false)
        {
            Assert.Less(times.Fajr, times.Sunrise, "Fajr < Sunrise");
            Assert.Less(times.Sunrise, times.Dhuhr, "Sunrise < Dhuhr");
            Assert.LessOrEqual(times.Dhuhr, times.Asr, "Dhuhr <= Asr");
            Assert.LessOrEqual(times.Asr, times.Maghrib, "Asr <= Maghrib");
            if (!asrCanMeetItsNeighbours)
            {
                Assert.AreNotEqual(times.Dhuhr, times.Asr, "Dhuhr < Asr");
                Assert.AreNotEqual(times.Asr, times.Maghrib, "Asr < Maghrib");
            }
            Assert.LessOrEqual(times.Maghrib, times.Isha, "Maghrib <= Isha");
        }

        private static void AssertEqualTimes(DailyPrayerTimes left, DailyPrayerTimes right)
        {
            Assert.AreEqual(left.Fajr, right.Fajr, "Fajr");
            Assert.AreEqual(left.Sunrise, right.Sunrise, "Sunrise");
            Assert.AreEqual(left.Dhuhr, right.Dhuhr, "Dhuhr");
            Assert.AreEqual(left.Asr, right.Asr, "Asr");
            Assert.AreEqual(left.Maghrib, right.Maghrib, "Maghrib");
            Assert.AreEqual(left.Isha, right.Isha, "Isha");
        }

        /// <summary>Compares with minutes after 00:00 UTC, given to a hundredth of a minute.</summary>
        private static void AssertMinutes(DailyPrayerTimes times, params double[] expected)
        {
            for (int i = 0; i < expected.Length; i++)
            {
                PrayerType prayer = (PrayerType)i;
                Assert.AreEqual(expected[i], (times.Get(prayer) - times.Date).TotalMinutes, 0.006, prayer.ToString());
            }
        }

        private static bool AllSixTimesEqual(DailyPrayerTimes left, DailyPrayerTimes right)
        {
            return left.Fajr == right.Fajr && left.Sunrise == right.Sunrise && left.Dhuhr == right.Dhuhr &&
                   left.Asr == right.Asr && left.Maghrib == right.Maghrib && left.Isha == right.Isha;
        }
    }
}
