using System;
using System.Collections.Generic;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>
    /// The common European timetable of Diyanet and the European Council for Fatwa and Research, from latitude 44.5.
    /// Criteria: https://awqatsalah.com/sub/34/tespit-kriterleri ("Vakit Tespit Kriterleri"). Fajr 18°, Isha 16°,
    /// fixed margins, Isha at the latest a third of the night after Maghrib (Fajr 18/16 of that third before sunrise),
    /// a gradual change in spring and autumn, and no day or night under five hours.
    /// Ported from methods/eurotakvim.py of the World Prayer Methods dataset, which says what was read from the printed tables.
    /// </summary>
    internal static class DiyanetCalendar
    {
        private const double MinLatitude = 44.5;
        private const double FajrAngle = 18, IshaAngle = 16;
        private const double AngleMargin = 0.02;            // degrees past 18 for a day to count as having a true Fajr
        private const double SunriseMargin = -7, DhuhrMargin = 5, AsrMargin = 4, MaghribMargin = 7;
        private const double LeadMinutes = 20;              // the change starts this long before the estimated time
        private const double ShortestSpan = 300;            // of a day or a night
        private const int CachedYears = 8;

        // The summer rules look at the whole year, so a year is computed at once and kept for the next days.
        private static readonly Dictionary<(int, double, double), Entry[]> Years = new Dictionary<(int, double, double), Entry[]>();
        private static readonly LocalClock Utc = LocalClock.Fixed(TimeSpan.Zero);

        /// <summary>One date in UTC minutes, unwrapped around noon: morning before it, evening after it.</summary>
        private sealed class Entry
        {
            public DateTime Date;
            public double Noon, Asr, TrueFajr, TrueSunrise, TrueMaghrib, TrueIsha;
            public double Rise, Set;                // printed, with the shortest day and night
            public double NightBefore, NightAfter;
            public double Fajr, Isha;               // printed
            public bool DayIsEstimated;             // no sunrise, or the shortest day or night replaced it
            public bool AsrIsEstimated;

            /// <summary>A third of the night (Maghrib to Fajr) of a day with a true Fajr.</summary>
            public double Third => (NightBefore - (Rise - TrueFajr)) / 3;
        }

        public static DayTimes Compute(in PlaceDay day)
        {
            Entry entry = Array.Find(Year(day.Date.Year, day.Latitude, day.Longitude), SameDate(day.Date));
            double offset = day.Clock.MinutesAtNoon(day.Date);
            var times = new DayTimes
            {
                Fajr = DayTimes.Wrap(entry.Fajr + offset),
                Sunrise = DayTimes.Wrap(entry.Rise + offset),
                Dhuhr = DayTimes.Wrap(entry.Noon + DhuhrMargin + offset),
                Asr = DayTimes.Wrap(entry.Asr + AsrMargin + offset),
                Maghrib = DayTimes.Wrap(entry.Set + offset),
                Isha = DayTimes.Wrap(entry.Isha + offset)
            };
            if (entry.Fajr != entry.TrueFajr) times.MarkEstimated(PrayerType.Fajr);
            if (entry.Isha != entry.TrueIsha) times.MarkEstimated(PrayerType.Isha);
            if (entry.DayIsEstimated) times.MarkEstimated(PrayerType.Sunrise, PrayerType.Maghrib);
            if (entry.AsrIsEstimated) times.MarkEstimated(PrayerType.Asr);
            return times;
        }

        private static Predicate<Entry> SameDate(DateTime date) => entry => entry.Date == date;

        private static Entry[] Year(int year, double latitude, double longitude)
        {
            var key = (year, latitude, longitude);
            lock (Years)
            {
                if (Years.TryGetValue(key, out Entry[] days)) return days;
                if (Years.Count >= CachedYears) Years.Clear();
                return Years[key] = ComputeYear(year, latitude, longitude);
            }
        }

        private static Entry[] ComputeYear(int year, double latitude, double longitude)
        {
            bool north = latitude >= 0;
            // A southern summer crosses the new year.
            DateTime first = north ? new DateTime(year - 1, 12, 31) : new DateTime(year - 1, 7, 1);
            DateTime last = north ? new DateTime(year + 1, 1, 2) : new DateTime(year + 1, 7, 1);
            var days = new Entry[(last - first).Days + 1];
            for (int i = 0; i < days.Length; i++)
            {
                days[i] = SunOnly(new PlaceDay(first.AddDays(i), latitude, longitude, Utc));
                SetPrintedDay(days[i], north == (days[i].Date.Month >= 3 && days[i].Date.Month <= 9));
            }
            for (int i = 0; i < days.Length; i++)
            {
                days[i].NightAfter = days[Math.Min(i + 1, days.Length - 1)].Rise + DayTimes.Day - days[i].Set;
                days[i].NightBefore = days[i].Rise + DayTimes.Day - days[Math.Max(i - 1, 0)].Set;
                days[i].Fajr = days[i].TrueFajr;
                days[i].Isha = days[i].TrueIsha;
            }
            if (Math.Abs(latitude) >= MinLatitude)
            {
                int solsticeMonth = north ? 6 : 12;
                for (int i = 0; i < days.Length; i++)
                {
                    if (days[i].Date.Month == solsticeMonth && days[i].Date.Day == 21) EstimateSummer(days, i);
                }
            }
            return days;
        }

        private static Entry SunOnly(in PlaceDay day)
        {
            var request = new SunRequest { FajrAngle = FajrAngle, IshaAngle = IshaAngle, SunAtDayStart = true };
            DayTimes sun = SunTimes.Compute(day, request);
            if (!double.IsNaN(sun.Fajr) && Math.Abs(day.Latitude) >= MinLatitude)
            {
                request.FajrAngle = FajrAngle + AngleMargin;
                if (double.IsNaN(SunTimes.Compute(day, request).Fajr)) sun.Fajr = double.NaN;
            }
            // The whole year around the same noon: next to longitude 180 it would jump a day at midnight UTC.
            double usualNoon = DayTimes.Day / 2 - 4 * day.Longitude;
            double noon = usualNoon + DayTimes.Wrap(sun.Dhuhr - usualNoon + DayTimes.Day / 2) - DayTimes.Day / 2;
            return new Entry
            {
                Date = day.Date,
                Noon = noon,
                Asr = sun.Asr,
                TrueFajr = noon - DayTimes.Wrap(noon - sun.Fajr),
                TrueSunrise = noon - DayTimes.Wrap(noon - sun.Sunrise),
                TrueMaghrib = noon + DayTimes.Wrap(sun.Maghrib - noon),
                TrueIsha = noon + DayTimes.Wrap(sun.Isha - noon)
            };
        }

        /// <summary>Printed sunrise and Maghrib, with a day and a night of at least five hours.</summary>
        private static void SetPrintedDay(Entry entry, bool summerHalf)
        {
            double middle = entry.Noon + DhuhrMargin;
            double length;
            if (double.IsNaN(entry.TrueSunrise))
            {
                length = summerHalf ? DayTimes.Day - ShortestSpan : ShortestSpan;
                entry.DayIsEstimated = true;
                if (!summerHalf)
                {
                    entry.Asr = middle - AsrMargin; // polar night: Asr with Dhuhr, as Diyanet prints
                    entry.AsrIsEstimated = true;
                }
            }
            else
            {
                double rise = entry.TrueSunrise + SunriseMargin, set = entry.TrueMaghrib + MaghribMargin;
                length = Math.Min(Math.Max(set - rise, ShortestSpan), DayTimes.Day - ShortestSpan);
                entry.DayIsEstimated = length != set - rise;
                if (length != ShortestSpan) middle = (set + rise) / 2;
            }
            entry.Rise = middle - length / 2;
            entry.Set = middle + length / 2;
        }

        private static void EstimateSummer(Entry[] days, int solstice)
        {
            foreach (int step in new[] { -1, 1 })           // from the solstice back to spring, and on to autumn
            {
                int edge = solstice;                        // the last day with a true Fajr
                if (double.IsNaN(days[solstice].TrueFajr))
                {
                    while (edge + step >= 0 && edge + step < days.Length && double.IsNaN(days[edge].TrueFajr)) edge += step;
                    double share = days[edge].Third / days[edge].NightBefore;
                    for (int i = solstice; i != edge; i += step)
                    {
                        days[i].Isha = days[i].Set + share * days[i].NightAfter;
                        days[i].Fajr = days[i].Rise - share * days[i].NightBefore * FajrAngle / IshaAngle;
                    }
                }
                double third = days[edge].Third;
                Approach(days, edge, step, days[edge].Set + third, 1, d => d.TrueIsha, (d, v) => d.Isha = v);
                Approach(days, edge, step, days[edge].Rise - third * FajrAngle / IshaAngle, -1, d => d.TrueFajr, (d, v) => d.Fajr = v);
            }
        }

        /// <summary>
        /// The gradual change: linear in clock time from the last day whose true time is still 20 minutes short of
        /// the estimated one to the last day with a true Fajr.
        /// </summary>
        private static void Approach(Entry[] days, int edge, int step, double end, int sign,
            Func<Entry, double> trueTime, Action<Entry, double> print)
        {
            double atEdge = trueTime(days[edge]);
            if (!double.IsNaN(atEdge) && sign * (atEdge - end) <= -LeadMinutes) return; // never close: no estimate needed

            int start = edge;
            while (start + step >= 0 && start + step < days.Length &&
                   (double.IsNaN(trueTime(days[start])) || sign * (trueTime(days[start]) - end) > -LeadMinutes))
            {
                start += step;
            }
            double span = Math.Max(Math.Abs(edge - start), 1);
            double begin = end - sign * LeadMinutes;
            for (int i = edge; i != start; i += step)
            {
                print(days[i], begin + (end - begin) * (1 - Math.Abs(i - edge) / span));
            }
        }
    }
}
