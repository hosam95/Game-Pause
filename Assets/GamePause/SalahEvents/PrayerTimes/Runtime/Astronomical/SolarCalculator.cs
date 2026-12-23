using System;

namespace GamePause.SalahEvents.PrayerTimes.Astronomical
{
    /// <summary>
    /// The sun over one place on one date, with the PrayTimes.org formulas (after the U.S. Naval Observatory's
    /// approximate solar coordinates). Times are hours of local mean time; "at" is the moment, as a fraction of
    /// the day, for which the sun's position is taken.
    /// </summary>
    internal readonly struct SunDay
    {
        private readonly double _latitude;
        private readonly double _julianDay;

        public SunDay(DateTime date, double latitude, double longitude)
            : this(JulianDateCalculator.ToJulianDayStartOfDay(date), latitude, longitude)
        {
        }

        public SunDay(double julianDay, double latitude, double longitude)
        {
            _latitude = latitude;
            _julianDay = julianDay - longitude / (15 * 24);
        }

        /// <summary>Declination in degrees and equation of time in hours (which may be off by whole days).</summary>
        public static (double Declination, double EquationOfTime) Position(double julianDay)
        {
            double days = julianDay - 2451545.0;
            double anomaly = AngleUtilities.Fix(357.529 + 0.98560028 * days, 360);
            double meanLongitude = AngleUtilities.Fix(280.459 + 0.98564736 * days, 360);
            double longitude = AngleUtilities.Fix(
                meanLongitude + 1.915 * AngleUtilities.SinDegrees(anomaly) + 0.020 * AngleUtilities.SinDegrees(2 * anomaly), 360);
            double obliquity = 23.439 - 0.00000036 * days;
            double rightAscension = AngleUtilities.Fix(AngleUtilities.Atan2Degrees(
                AngleUtilities.CosDegrees(obliquity) * AngleUtilities.SinDegrees(longitude),
                AngleUtilities.CosDegrees(longitude)) / 15, 24);
            double declination = AngleUtilities.AsinDegrees(
                AngleUtilities.SinDegrees(obliquity) * AngleUtilities.SinDegrees(longitude));
            return (declination, meanLongitude / 15 - rightAscension);
        }

        public double Noon(double at) => AngleUtilities.Fix(12 - Position(_julianDay + at).EquationOfTime, 24);

        /// <summary>When the sun is this many degrees below the horizon, before or after noon; NaN if never.</summary>
        public double TimeAtAngle(double angle, double at, bool beforeNoon)
        {
            double declination = Position(_julianDay + at).Declination;
            double noon = Noon(at);
            double cosine = (-AngleUtilities.SinDegrees(angle)
                             - AngleUtilities.SinDegrees(declination) * AngleUtilities.SinDegrees(_latitude))
                            / (AngleUtilities.CosDegrees(declination) * AngleUtilities.CosDegrees(_latitude));
            if (!(cosine >= -1 && cosine <= 1)) return double.NaN;
            double hours = AngleUtilities.AcosDegrees(cosine) / 15;
            return beforeNoon ? noon - hours : noon + hours;
        }

        /// <param name="shadowFactor">1 standard, 2 Hanafi: object lengths added to the noon shadow.</param>
        public double Asr(int shadowFactor, double at)
        {
            double declination = Position(_julianDay + at).Declination;
            double altitude = AngleUtilities.AtanDegrees(
                1 / (shadowFactor + AngleUtilities.TanDegrees(Math.Abs(_latitude - declination))));
            return TimeAtAngle(-altitude, at, false);
        }
    }

    /// <summary>
    /// Single sun times in hours after 00:00 UTC, with the same formulas as the prayer-time calculators.
    /// </summary>
    public static class SolarCalculator
    {
        private const double HorizonAngle = 0.833; // refraction and the sun's radius

        // First guesses, as fractions of the day, at which the sun's position is taken (PrayTimes.org).
        private const double MorningGuess = 6.0 / 24;
        private const double TwilightGuess = 5.0 / 24;
        private const double NoonGuess = 12.0 / 24;
        private const double AsrGuess = 13.0 / 24;
        private const double EveningGuess = 18.0 / 24;

        #region Solar Position

        /// <summary>
        /// Calculates solar position for a given Julian Day.
        /// </summary>
        public static SolarPosition GetSolarPosition(double julianDay)
        {
            (double declination, double equationOfTime) = SunDay.Position(julianDay);
            return new SolarPosition(declination, (AngleUtilities.Fix(equationOfTime + 12, 24) - 12) * 60);
        }

        #endregion

        #region Time Calculations

        /// <summary>
        /// Calculates solar noon time in hours (UTC) for a given date and longitude.
        /// </summary>
        /// <param name="julianDay">Julian Day at 00:00 UTC of the calculation date.</param>
        /// <param name="longitude">Observer's longitude in degrees.</param>
        public static double GetSolarNoon(double julianDay, double longitude)
        {
            return new SunDay(julianDay, 0, longitude).Noon(NoonGuess) - longitude / 15;
        }

        /// <summary>
        /// Calculates the time for a given sun angle below/above horizon.
        /// </summary>
        /// <param name="julianDay">Julian Day at 00:00 UTC of the calculation date.</param>
        /// <param name="latitude">Observer's latitude in degrees.</param>
        /// <param name="longitude">Observer's longitude in degrees.</param>
        /// <param name="angle">Sun angle in degrees. Positive = below horizon.</param>
        /// <param name="direction">True for rising (morning), false for setting (evening).</param>
        /// <returns>Time in hours (UTC), or NaN if sun never reaches angle.</returns>
        public static double GetTimeForAngle(
            double julianDay,
            double latitude,
            double longitude,
            double angle,
            bool direction)
        {
            double at = direction ? (angle > HorizonAngle ? TwilightGuess : MorningGuess) : EveningGuess;
            return new SunDay(julianDay, latitude, longitude).TimeAtAngle(angle, at, direction) - longitude / 15;
        }

        /// <summary>
        /// Calculates sunrise time in hours (UTC).
        /// </summary>
        public static double GetSunrise(double julianDay, double latitude, double longitude)
        {
            return GetTimeForAngle(julianDay, latitude, longitude, HorizonAngle, true);
        }

        /// <summary>
        /// Calculates sunset time in hours (UTC).
        /// </summary>
        public static double GetSunset(double julianDay, double latitude, double longitude)
        {
            return GetTimeForAngle(julianDay, latitude, longitude, HorizonAngle, false);
        }

        /// <summary>
        /// Calculates Asr time using shadow length method.
        /// </summary>
        /// <param name="julianDay">Julian Day at 00:00 UTC of the calculation date.</param>
        /// <param name="latitude">Observer's latitude in degrees.</param>
        /// <param name="longitude">Observer's longitude in degrees.</param>
        /// <param name="shadowFactor">Shadow factor (1 for Standard, 2 for Hanafi).</param>
        /// <returns>Asr time in hours (UTC), or NaN if the sun never rises.</returns>
        public static double GetAsrTime(double julianDay, double latitude, double longitude, int shadowFactor)
        {
            // The sun stays below the horizon all day (polar night), so there is no shadow to measure.
            if (Math.Abs(latitude - GetSolarPosition(julianDay).Declination) >= 90.0) return double.NaN;
            return new SunDay(julianDay, latitude, longitude).Asr(shadowFactor, AsrGuess) - longitude / 15;
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Converts hours (decimal) to DateTime on a given date.
        /// </summary>
        /// <param name="baseDate">The date for the time.</param>
        /// <param name="hours">Hours as decimal (e.g., 14.5 = 2:30 PM).</param>
        /// <returns>UTC DateTime, or next day if hours >= 24.</returns>
        public static DateTime HoursToDateTime(DateTime baseDate, double hours)
        {
            if (double.IsNaN(hours))
            {
                throw new ArgumentException("Cannot convert NaN hours to DateTime.", nameof(hours));
            }

            // Handle overflow to next day
            int dayOffset = 0;
            while (hours >= 24)
            {
                hours -= 24;
                dayOffset++;
            }
            while (hours < 0)
            {
                hours += 24;
                dayOffset--;
            }

            int totalSeconds = (int)Math.Round(hours * 3600);
            int h = totalSeconds / 3600;
            int m = (totalSeconds % 3600) / 60;
            int s = totalSeconds % 60;

            return new DateTime(
                baseDate.Year, baseDate.Month, baseDate.Day,
                h, m, s, DateTimeKind.Utc
            ).AddDays(dayOffset);
        }

        /// <summary>
        /// Calculates midnight between sunset and next sunrise.
        /// </summary>
        public static double GetMidnight(double sunset, double nextSunrise)
        {
            if (nextSunrise < sunset)
            {
                nextSunrise += 24;
            }
            return (sunset + nextSunrise) / 2.0;
        }

        #endregion
    }
}
