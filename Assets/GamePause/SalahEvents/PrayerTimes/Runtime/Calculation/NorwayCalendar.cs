using System;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>
    /// Norway's joint timetable (Islamsk Råd Norge, bonnetid.no): Fajr 16° and Isha 15°, with a fixed Fajr clock time
    /// in spring and autumn, a straight line for the summer Isha, and Tromsø's own polar days. The council states only
    /// the two angles; the rest is described from its printed times of 2026.
    /// Ported from methods/norway.py of the World Prayer Methods dataset.
    /// </summary>
    internal static class NorwayCalendar
    {
        private const double MeccaLatitude = 21.4225;
        private const double TromsoAsrShare = 0.4835;       // of the time from Dhuhr to Maghrib
        private const int Tromso = 3;

        private sealed class City
        {
            public double Latitude, Longitude;
            public double SpringHold, AutumnHold;           // clock minutes, summer time
            public double[] SpringLine, AutumnLine;         // month-day, clock minutes, month-day, clock minutes
        }

        private static readonly City[] Cities =
        {
            new City { Latitude = 59.92, Longitude = 10.77, SpringHold = 217, AutumnHold = 197,         // Oslo
                SpringLine = new double[] { 401, 1322, 531, 1386 }, AutumnLine = new double[] { 801, 1365, 904, 1328 } },
            new City { Latitude = 60.39, Longitude = 5.33, SpringHold = 239, AutumnHold = 224,          // Bergen
                SpringLine = new double[] { 401, 1333, 516, 1390 }, AutumnLine = new double[] { 801, 1381, 906, 1333 } },
            new City { Latitude = 63.42, Longitude = 10.42, SpringHold = 249, AutumnHold = 216,         // Trondheim
                SpringLine = new double[] { 401, 1334, 511, 1396 }, AutumnLine = new double[] { 801, 1395, 906, 1337 } },
            new City { Latitude = 69.66, Longitude = 18.95, SpringHold = 228, AutumnHold = 222,         // Tromsø
                SpringLine = new double[] { 401, 1309, 419, 1304 }, AutumnLine = new double[] { 901, 1305, 919, 1299 } }
        };

        // First and last day, then the weight of a day of Mecca's length at the two ends.
        private static readonly int[][] PolarDaylight =
        {
            new[] { 414, 425, 0, 1 }, new[] { 425, 818, 1, 1 }, new[] { 818, 901, 1, 0 },
            new[] { 1031, 1129, 0, 1 }, new[] { 1129, 1231, 1, 1 }, new[] { 101, 108, 1, 1 }, new[] { 108, 208, 1, 0 }
        };
        private static readonly int[][] PolarTwilight =
        {
            new[] { 419, 430, 0, 1 }, new[] { 430, 814, 1, 1 }, new[] { 814, 823, 1, 0 },
            new[] { 1031, 1129, 0, 1 }, new[] { 1129, 1231, 1, 1 }, new[] { 101, 108, 1, 1 }, new[] { 108, 208, 1, 0 }
        };

        /// <param name="withPolarDays">False: Tromsø without the council's own days around the midnight sun and the polar night.</param>
        public static DayTimes Compute(in PlaceDay day, bool withPolarDays = true)
        {
            int index = Nearest(day.Latitude, day.Longitude);
            City city = Cities[index];
            DayTimes times = Ordinary(day, city, index);
            if (index != Tromso) return times;

            if (!withPolarDays)
            {
                if (!double.IsNaN(times.Fajr) && !double.IsNaN(times.Sunrise)) // its spring clock time can pass the sunrise
                {
                    double noon = times.Dhuhr;
                    double beforeNoon = DayTimes.Wrap(noon - times.Fajr), atLeast = DayTimes.Wrap(noon - times.Sunrise) + 60;
                    times.Fajr = noon - Math.Max(beforeNoon, atLeast);
                    if (atLeast > beforeNoon) times.MarkEstimated(PrayerType.Fajr);
                }
                return times;
            }

            DayTimes mecca = SunTimes.Compute(day.AtLatitude(MeccaLatitude), new SunRequest { FajrAngle = 18, IshaAngle = 18 });
            mecca.Maghrib += 5;
            var result = new DayTimes { Dhuhr = times.Dhuhr };
            foreach (PrayerType prayer in new[] { PrayerType.Fajr, PrayerType.Sunrise, PrayerType.Maghrib, PrayerType.Isha })
            {
                result[prayer] = Blend(prayer, day, city, times, mecca, out bool blended);
                if (blended || times.Estimated[(int)prayer]) result.MarkEstimated(prayer);
            }
            result.Asr = result.Dhuhr + TromsoAsrShare * (result.Maghrib - result.Dhuhr);
            if (result.Estimated[(int)PrayerType.Maghrib]) result.MarkEstimated(PrayerType.Asr);
            if (result.Sunrise <= result.Fajr) // keeps the day in order
            {
                result.Sunrise = result.Fajr + 60;
                result.MarkEstimated(PrayerType.Sunrise);
            }
            return result;
        }

        private static int Nearest(double latitude, double longitude)
        {
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < Cities.Length; i++)
            {
                double north = Cities[i].Latitude - latitude, east = (Cities[i].Longitude - longitude) / 2;
                double distance = north * north + east * east;
                if (distance < bestDistance) (best, bestDistance) = (i, distance);
            }
            return best;
        }

        private static DateTime Date(int year, double monthDay) => new DateTime(year, (int)monthDay / 100, (int)monthDay % 100);

        private static DayTimes Ordinary(in PlaceDay day, City city, int index)
        {
            DateTime date = day.Date;
            int monthDay = day.MonthDay;
            bool summerTime = day.Clock.IsSummerTime(date);
            // Two shadows in winter time, one in summer time, as the council's table prints them.
            DayTimes times = SunTimes.Compute(day, new SunRequest
            {
                FajrAngle = 16, IshaAngle = 15, Asr = summerTime ? AsrJuristicMethod.Standard : AsrJuristicMethod.Hanafi
            });
            if (double.IsNaN(times.Fajr)) times.MarkEstimated(PrayerType.Fajr);
            if (double.IsNaN(times.Isha)) times.MarkEstimated(PrayerType.Isha);

            times.Dhuhr += monthDay >= 320 && monthDay <= 920 ? 10 : 5;
            if (!times.HasSunriseAndSunset) return times;
            times.Maghrib = times.Dhuhr + DayTimes.Wrap(times.Maghrib - times.Dhuhr) + 5; // the sun can set after midnight
            if (times.Isha < times.Maghrib) times.Isha += DayTimes.Day;
            double fajrByAngle = times.Fajr, ishaByAngle = times.Isha;

            if (monthDay >= 315 && monthDay <= 930)
            {
                bool autumn = monthDay > 621;
                double winterClock = summerTime ? 0 : 60;
                double hold = (autumn ? city.AutumnHold : city.SpringHold) - winterClock;
                times.Fajr = double.IsNaN(times.Fajr) ? hold : Math.Max(times.Fajr, hold);

                double[] line = autumn ? city.AutumnLine : city.SpringLine;
                DateTime first = Date(date.Year, line[0]), last = Date(date.Year, line[2]);
                double onLine = line[1] + (line[3] - line[1]) * (date - first).Days / (last - first).Days - winterClock;
                times.Isha = Math.Max(times.Maghrib + 40, double.IsNaN(times.Isha) ? onLine : Math.Min(onLine, times.Isha));
            }
            if (!double.IsNaN(times.Fajr) && index != Tromso) times.Fajr = Math.Min(times.Fajr, times.Sunrise - 60);
            if (times.Fajr != fajrByAngle) times.MarkEstimated(PrayerType.Fajr);
            if (times.Isha != ishaByAngle) times.MarkEstimated(PrayerType.Isha);
            return times;
        }

        private static double Blend(PrayerType prayer, in PlaceDay day, City city, DayTimes ordinary, DayTimes mecca, out bool blended)
        {
            int[][] seasons = prayer == PrayerType.Fajr || prayer == PrayerType.Isha ? PolarTwilight : PolarDaylight;
            foreach (int[] season in seasons)
            {
                DateTime first = Date(day.Date.Year, season[0]), last = Date(day.Date.Year, season[1]);
                if (day.Date < first || day.Date > last) continue;

                blended = true;
                double weight = season[2] + (double)((season[3] - season[2]) * (day.Date - first).Days) / (last - first).Days;
                if (weight == 1) return mecca[prayer];
                // The ordinary day at the outer end of the transition, carried along as minutes from solar noon.
                PlaceDay edge = day.On(season[2] == 0 ? first : last);
                double shift = SunTimes.Plain(day).Dhuhr - SunTimes.Plain(edge).Dhuhr;
                return (1 - weight) * (Ordinary(edge, city, Tromso)[prayer] + shift) + weight * mecca[prayer];
            }
            blended = false;
            return ordinary[prayer];
        }
    }
}
