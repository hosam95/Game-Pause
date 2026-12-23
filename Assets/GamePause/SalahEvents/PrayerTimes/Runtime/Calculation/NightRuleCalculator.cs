using System;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>
    /// The minutes between Fajr and sunrise, or between sunset and Isha, by a <see cref="NightRule"/>.
    /// Counts from the plain sunrise and sunset. Ported from methods/highlat.py (gap) of the World Prayer Methods dataset.
    /// </summary>
    internal static class NightRuleCalculator
    {
        private static readonly DateTime CurveStart = new DateTime(2026, 1, 1);
        private const double CurveYear = 365.2422;

        /// <param name="plain">The place's plain sun times (<see cref="SunTimes.Plain"/>) of the day.</param>
        /// <param name="morning">True for Fajr, false for Isha (or an evening twilight in general).</param>
        /// <param name="estimated">
        /// Whether a limit decided, or the sun does not reach the angle. A printed gap (a curve or a window) on a day
        /// that has the angle is a local time like any other.
        /// </param>
        /// <returns>The gap in minutes, or NaN when the rule gives none.</returns>
        public static double Gap(NightRule rule, in PlaceDay day, DayTimes plain, bool morning, out bool estimated)
        {
            double angleGap = AngleGap(day, plain, rule.Angle, morning);
            estimated = double.IsNaN(angleGap);
            if (rule.Kind == NightRuleKind.SeasonalCurve) return Curve(rule.Curve, day.Date);

            double night = Night(plain);
            if (double.IsNaN(night)) return double.NaN;

            double limit;
            switch (rule.Kind)
            {
                case NightRuleKind.Angle:
                    return angleGap;
                case NightRuleKind.Window:
                    return Window(rule.Windows, day, plain, angleGap, night, morning, ref estimated);
                case NightRuleKind.AngleBased:
                    limit = rule.Angle / 60 * night;
                    break;
                case NightRuleKind.NightShare:
                    limit = rule.Value * night;
                    break;
                case NightRuleKind.Interval:
                    limit = rule.Value;
                    break;
                case NightRuleKind.Moonsighting:
                    limit = Moonsighting(day, night, rule.Variant ?? (morning ? "fajr" : "isha"));
                    break;
                case NightRuleKind.ReferenceShare:
                case NightRuleKind.ReferenceShareCap:
                    if (rule.Kind == NightRuleKind.ReferenceShare && !double.IsNaN(angleGap)) return angleGap;
                    if (Math.Abs(day.Latitude) <= rule.Value) return angleGap;
                    PlaceDay reference = day.AtLatitude(day.Latitude < 0 ? -rule.Value : rule.Value);
                    DayTimes referencePlain = SunTimes.Plain(reference);
                    limit = AngleGap(reference, referencePlain, rule.Angle, morning) / Night(referencePlain) * night;
                    if (double.IsNaN(limit)) return angleGap;
                    break;
                default:
                    throw new InvalidOperationException($"{rule.Kind} is not a rule for one prayer.");
            }
            if (!double.IsNaN(angleGap) && angleGap <= limit) return angleGap;
            estimated = true;
            return limit;
        }

        public static double Night(DayTimes plain) => DayTimes.Wrap(plain.Sunrise - plain.Maghrib);

        /// <summary>Minutes the sun needs between the angle and the horizon; NaN where it never gets that low.</summary>
        private static double AngleGap(in PlaceDay day, DayTimes plain, double angle, bool morning)
        {
            if (!plain.HasSunriseAndSunset) return double.NaN;
            DayTimes times = SunTimes.Compute(day, morning ? new SunRequest { FajrAngle = angle } : new SunRequest { IshaAngle = angle });
            return morning ? DayTimes.Wrap(plain.Sunrise - times.Fajr) : DayTimes.Wrap(times.Isha - plain.Maghrib);
        }

        /// <summary>A yearly wave: a0, then a cosine and a sine factor per harmonic.</summary>
        private static double Curve(double[] factors, DateTime date)
        {
            double x = 2 * Math.PI * (date - CurveStart).Days / CurveYear;
            double gap = 0;
            for (int k = 1; k <= factors.Length / 2; k++)
            {
                gap += factors[2 * k - 1] * Math.Cos(k * x) + factors[2 * k] * Math.Sin(k * x);
            }
            return factors[0] + gap;
        }

        private static double Window(NightWindow[] windows, in PlaceDay day, DayTimes plain, double angleGap, double night,
            bool morning, ref bool estimated)
        {
            int date = day.MonthDay;
            foreach (NightWindow window in windows)
            {
                if (date < window.From || date > window.To) continue;
                if (window.Gap != null) return Polynomial(window.Gap, night);

                double ownAngleGap = AngleGap(day, plain, window.Angle, morning);
                double gap = ownAngleGap;
                if (window.CapMinutes.HasValue) gap = Smaller(gap, window.CapMinutes.Value);
                if (window.UntilClock.HasValue)
                {
                    gap = Smaller(gap, morning ? plain.Sunrise - window.UntilClock.Value : window.UntilClock.Value - plain.Maghrib);
                }
                estimated = double.IsNaN(ownAngleGap) || gap < ownAngleGap;
                return gap;
            }
            // Where the sun does not reach the angle on a day next to a season with a printed gap, the nearest end of the season counts.
            if (!double.IsNaN(angleGap)) return angleGap;
            NightWindow nearest = date < windows[0].From ? windows[0] : windows[windows.Length - 1];
            return nearest.Gap != null ? Polynomial(nearest.Gap, night) : double.NaN;
        }

        private static double Polynomial(double[] factors, double night)
        {
            double sum = 0;
            for (int i = 0; i < factors.Length; i++) sum += factors[i] * Math.Pow(night / 100, i);
            return sum;
        }

        private static double Smaller(double a, double b) => double.IsNaN(a) || b < a ? b : a;

        /// <summary>
        /// The Moonsighting Committee's seasonal limit up to latitude 55, 1/7 of the night above. Each row has the
        /// minutes at the equator and the four slopes (per 55 degrees) at the season's turning points.
        /// </summary>
        private static double Moonsighting(in PlaceDay day, double night, string variant)
        {
            double latitude = Math.Abs(day.Latitude);
            if (latitude > 55) return night / 7;

            double[] season = PrayerMethod.Choose(variant, "twilight",
                ("fajr", new[] { 75, 28.65, 19.44, 32.74, 48.10 }), ("isha", new[] { 75, 25.60, 2.050, -9.210, 6.140 }),
                ("ahmer", new[] { 62, 17.40, -7.160, 5.120, 19.44 }), ("abyad", new[] { 75, 25.60, 7.160, 36.84, 81.84 }));
            double a = season[0] + season[1] / 55 * latitude;
            double b = season[0] + season[2] / 55 * latitude;
            double c = season[0] + season[3] / 55 * latitude;
            double d = season[0] + season[4] / 55 * latitude;

            bool leap = DateTime.IsLeapYear(day.Date.Year);
            int length = leap ? 366 : 365;
            int dayOfYear = day.Date.DayOfYear;
            int since = day.Latitude >= 0 ? (dayOfYear + 10) % length : (dayOfYear - (leap ? 173 : 172) + length) % length;
            if (since < 91) return a + (b - a) / 91 * since;
            if (since < 137) return b + (c - b) / 46 * (since - 91);
            if (since < 183) return c + (d - c) / 46 * (since - 137);
            if (since < 229) return d + (c - d) / 46 * (since - 183);
            if (since < 275) return c + (b - c) / 46 * (since - 229);
            return b + (a - b) / 91 * (since - 275);
        }
    }
}
