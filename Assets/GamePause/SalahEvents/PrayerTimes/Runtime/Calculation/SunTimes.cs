using System;
using GamePause.SalahEvents.PrayerTimes.Astronomical;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>A date at a place, with the place's clock.</summary>
    internal readonly struct PlaceDay
    {
        public readonly DateTime Date;
        public readonly double Latitude;
        public readonly double Longitude;
        public readonly LocalClock Clock;

        public PlaceDay(DateTime date, double latitude, double longitude, LocalClock clock)
        {
            Date = date.Date;
            Latitude = latitude;
            Longitude = longitude;
            Clock = clock;
        }

        public PlaceDay AtLatitude(double latitude) => new PlaceDay(Date, latitude, Longitude, Clock);
        public PlaceDay On(DateTime date) => new PlaceDay(date, Latitude, Longitude, Clock);
        public int MonthDay => Date.Month * 100 + Date.Day;
    }

    /// <summary>
    /// The times of one day in minutes after local midnight, unrounded; NaN marks a time that does not exist.
    /// Values are only meaningful modulo 1440: Isha and Fajr may fall on the other side of midnight.
    /// </summary>
    internal sealed class DayTimes
    {
        public const double Day = 1440;

        private readonly double[] _minutes = { double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN };

        /// <summary>Times that a night or polar rule supplied because the sun does not give them.</summary>
        public readonly bool[] Estimated = new bool[6];

        /// <summary>The plain sunset, from which night rules and some adhan habits count.</summary>
        public double Sunset = double.NaN;

        public double this[PrayerType prayer]
        {
            get => _minutes[(int)prayer];
            set => _minutes[(int)prayer] = value;
        }

        public double Fajr { get => _minutes[0]; set => _minutes[0] = value; }
        public double Sunrise { get => _minutes[1]; set => _minutes[1] = value; }
        public double Dhuhr { get => _minutes[2]; set => _minutes[2] = value; }
        public double Asr { get => _minutes[3]; set => _minutes[3] = value; }
        public double Maghrib { get => _minutes[4]; set => _minutes[4] = value; }
        public double Isha { get => _minutes[5]; set => _minutes[5] = value; }

        public bool HasMissingTime => Array.Exists(_minutes, double.IsNaN);
        public bool HasSunriseAndSunset => !double.IsNaN(Sunrise) && !double.IsNaN(Maghrib);

        public DayTimes Copy()
        {
            var copy = new DayTimes { Sunset = Sunset };
            Array.Copy(_minutes, copy._minutes, 6);
            Array.Copy(Estimated, copy.Estimated, 6);
            return copy;
        }

        public void MarkEstimated(params PrayerType[] prayers)
        {
            foreach (PrayerType prayer in prayers) Estimated[(int)prayer] = true;
        }

        /// <summary>Remainder in [0, 1440).</summary>
        public static double Wrap(double minutes)
        {
            double r = minutes % Day;
            return r < 0 ? r + Day : r;
        }

        /// <summary>Whether <paramref name="second"/> falls before <paramref name="first"/>, across midnight if need be.</summary>
        public static bool IsBefore(double second, double first) => Wrap(second - first + Day / 2) < Day / 2;
    }

    /// <summary>What to compute: the plain values of a method, without its rules.</summary>
    internal struct SunRequest
    {
        public double? FajrAngle;
        public double? IshaAngle;
        public double? IshaMinutes;
        public double? MaghribAngle;
        public double? MaghribMinutes;
        public AsrJuristicMethod Asr;
        public double[] Offsets;
        public double ElevationMeters;
        public bool SunAtDayStart;

        /// <summary>Limits Fajr, Isha and an angle Maghrib to angle/60 of the night, before the offsets are added.</summary>
        public bool LimitToAngleShare;
        public bool MaghribIsNeverLimited;
    }

    /// <summary>
    /// Prayer times from the sun: the PrayTimes.org algorithm (Hamid Zarrabi-Zadeh) with one pass of refinement,
    /// ported line by line from methods/praycalc.py of the World Prayer Methods dataset. The dataset's offsets were
    /// fitted with these formulas, so a more exact ephemeris would make the results worse, not better.
    /// </summary>
    internal static class SunTimes
    {
        /// <summary>Refraction and the sun's radius at sea level, in degrees.</summary>
        public const double RiseSetAngle = 0.833;

        // First guesses in hours; the sun's position is taken at these times.
        private const double FajrGuess = 5, SunriseGuess = 6, NoonGuess = 12, AsrGuess = 13, SunsetGuess = 18;

        public static DayTimes Plain(in PlaceDay day) => Compute(day, new SunRequest());

        public static DayTimes Compute(in PlaceDay day, in SunRequest request)
        {
            var sun = new SunDay(day.Date, day.Latitude, day.Longitude);
            double early = request.SunAtDayStart ? 0 : 1;
            // An observer at height h sees 0.0347 * sqrt(h) degrees further down.
            double riseSet = RiseSetAngle + (request.ElevationMeters > 0 ? 0.0347 * Math.Sqrt(request.ElevationMeters) : 0);

            double fajr = request.FajrAngle.HasValue
                ? sun.TimeAtAngle(request.FajrAngle.Value, FajrGuess / 24 * early, true) : double.NaN;
            double sunrise = sun.TimeAtAngle(riseSet, SunriseGuess / 24 * early, true);
            double dhuhr = sun.Noon(NoonGuess / 24);
            double asr = sun.Asr((int)(request.Asr == 0 ? AsrJuristicMethod.Standard : request.Asr), AsrGuess / 24 * early);
            double sunset = sun.TimeAtAngle(riseSet, SunsetGuess / 24 * early, false);
            double maghrib = request.MaghribAngle.HasValue
                ? sun.TimeAtAngle(request.MaghribAngle.Value, SunsetGuess / 24 * early, false) : sunset;
            double isha = request.IshaAngle.HasValue
                ? sun.TimeAtAngle(request.IshaAngle.Value, SunsetGuess / 24 * early, false) : double.NaN;

            double shift = day.Clock.MinutesAtNoon(day.Date) / 60 - day.Longitude / 15;
            fajr += shift; sunrise += shift; dhuhr += shift; asr += shift; sunset += shift; maghrib += shift; isha += shift;

            var result = new DayTimes();
            if (request.LimitToAngleShare && !double.IsNaN(sunrise) && !double.IsNaN(sunset))
            {
                double night = AngleUtilities.Fix(sunrise - sunset, 24);
                if (request.FajrAngle.HasValue)
                {
                    double limit = request.FajrAngle.Value / 60 * night;
                    if (double.IsNaN(fajr) || AngleUtilities.Fix(sunrise - fajr, 24) > limit)
                    {
                        fajr = sunrise - limit;
                        result.MarkEstimated(PrayerType.Fajr);
                    }
                }
                if (request.IshaAngle.HasValue)
                {
                    double limit = request.IshaAngle.Value / 60 * night;
                    if (double.IsNaN(isha) || AngleUtilities.Fix(isha - sunset, 24) > limit)
                    {
                        isha = sunset + limit;
                        if (!request.IshaMinutes.HasValue) result.MarkEstimated(PrayerType.Isha);
                    }
                }
                if (request.MaghribAngle.HasValue && !request.MaghribIsNeverLimited)
                {
                    double limit = request.MaghribAngle.Value / 60 * night;
                    if (double.IsNaN(maghrib) || AngleUtilities.Fix(maghrib - sunset, 24) > limit)
                    {
                        maghrib = sunset + limit;
                        result.MarkEstimated(PrayerType.Maghrib);
                    }
                }
            }
            if (request.MaghribMinutes.HasValue) maghrib = sunset + request.MaghribMinutes.Value / 60;
            if (request.IshaMinutes.HasValue) isha = maghrib + request.IshaMinutes.Value / 60;

            result.Fajr = ToMinutes(fajr, request.Offsets, 0);
            result.Sunrise = ToMinutes(sunrise, request.Offsets, 1);
            result.Dhuhr = ToMinutes(dhuhr, request.Offsets, 2);
            result.Asr = ToMinutes(asr, request.Offsets, 3);
            result.Maghrib = ToMinutes(maghrib, request.Offsets, 4);
            result.Isha = ToMinutes(isha, request.Offsets, 5);
            return result;
        }

        private static double ToMinutes(double hours, double[] offsets, int prayer) =>
            AngleUtilities.Fix(hours + (offsets?[prayer] ?? 0) / 60, 24) * 60;
    }
}
