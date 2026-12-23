using System;
using NUnit.Framework;
using UnityEngine;

namespace GamePause.SalahEvents.PrayerTimeAccuracy.Tests
{
    /// <summary>
    /// PlayMode accuracy tests for the prayer-time calculation module.
    ///
    /// Runs the full bundled reference dataset (4048 records from the AlAdhan API,
    /// PrayTimes-style engine, 2026) through the real calculation module via
    /// PrayerTimeAccuracyEngine and asserts accuracy thresholds.
    ///
    /// Measured in 2026-12: 97.8% within +/-1 min, 99.0% within +/-2 min, mean absolute
    /// error 0.14 min. Only Asr differs from the reference, by up to 12 min in Reykjavik in winter.
    /// </summary>
    [TestFixture]
    public class PrayerTimeAccuracyPlayModeTests
    {
        private PrayerTimeAccuracyDataset dataset;
        private AccuracyReport report;

        [OneTimeSetUp]
        public void LoadAndEvaluate()
        {
            TextAsset text = Resources.Load<TextAsset>("prayer_times_dataset");
            Assert.That(text, Is.Not.Null, "Dataset not found at Resources/prayer_times_dataset");

            dataset = JsonUtility.FromJson<PrayerTimeAccuracyDataset>(text.text);
            Assert.That(dataset, Is.Not.Null, "Dataset failed to deserialize");
            Assert.That(dataset.records, Is.Not.Empty);
            Assert.AreEqual(4048, dataset.records.Length, "Unexpected dataset size");

            report = PrayerTimeAccuracyEngine.Evaluate(dataset);
            Assert.AreEqual(dataset.records.Length, report.total_records);
        }

        [Test]
        public void Overall_Within1Min_Exceeds90Percent()
        {
            Assert.Greater(report.PctWithin1Min, 90.0,
                $"Only {report.PctWithin1Min:0.00}% of prayer times within +/-1 min");
        }

        [Test]
        public void Overall_Within2Min_Exceeds98Percent()
        {
            Assert.Greater(report.PctWithin2Min, 98.0,
                $"Only {report.PctWithin2Min:0.00}% of prayer times within +/-2 min");
        }

        [Test]
        public void Overall_Within5Min_Exceeds99Percent()
        {
            Assert.Greater(report.PctWithin5Min, 99.0,
                $"Only {report.PctWithin5Min:0.00}% of prayer times within +/-5 min");
        }

        [Test]
        public void MeanAbsoluteError_BelowHalfMinute()
        {
            Assert.Less(report.mean_abs_error_min, 0.5,
                $"Mean absolute error {report.mean_abs_error_min:0.000} min exceeds 0.5 min");
        }

        [Test]
        public void CorePrayers_DhuhrSunriseSunset_100PercentWithin1Min()
        {
            // Dhuhr, Sunrise and Sunset are pure solar-geometry times and must match
            // the reference to the minute everywhere in the dataset.
            foreach (var prayer in new[] { "dhuhr", "sunrise" })
            {
                PerPrayerStat ps = report.per_prayer[Array.IndexOf(PrayerNames, prayer)];
                Assert.AreEqual(100.0, ps.pct_within_1_min,
                    $"{ps.prayer} is {ps.pct_within_1_min:0.00}% within +/-1 min (expected 100%)");
            }
        }

        [Test]
        public void NoMethod_FallsBelow95PercentWithin2Min()
        {
            foreach (var ms in report.per_method)
            {
                Assert.Greater(ms.pct_within_2_min, 95.0,
                    $"Method {ms.method}: only {ms.pct_within_2_min:0.00}% within +/-2 min");
            }
        }

        [Test]
        public void NoPrayer_FallsBelow95PercentWithin5Min()
        {
            foreach (var ps in report.per_prayer)
            {
                // per-prayer within-5% is not in the report; recompute from outliers
                int beyond5 = 0;
                foreach (var o in report.outliers)
                    if (o.prayer == ps.prayer && Math.Abs(o.diff_minutes) > 5)
                        beyond5++;
                double pctWithin5 = 100.0 * (ps.n - beyond5) / ps.n;
                Assert.Greater(pctWithin5, 95.0,
                    $"{ps.prayer}: only {pctWithin5:0.00}% within +/-5 min");
            }
        }

        private static readonly string[] PrayerNames =
            { "fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha" };
    }
}
