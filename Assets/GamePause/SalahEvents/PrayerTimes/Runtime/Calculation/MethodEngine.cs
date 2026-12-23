using System;
using System.Collections.Generic;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Calculation
{
    /// <summary>The unrounded times of one day by one method.</summary>
    internal sealed class EngineDay
    {
        /// <summary>When each prayer's time begins.</summary>
        public DayTimes Start;

        /// <summary>When the mosque calls: the start times with the mosque's habits and the user's minutes.</summary>
        public DayTimes Adhan;

        /// <summary>A polar rule gave the day, or a single missing time came from another latitude.</summary>
        public bool FollowsAnotherPlace;
    }

    /// <summary>
    /// Computes the six times of a <see cref="PrayerMethod"/>. Every prayer always gets a time.
    /// The order of the steps matters; it is that of methods/events.py (compute) of the World Prayer Methods dataset:
    /// polar rule or whole-day calendar or sun times with offsets, night rules, missing times from latitude 45,
    /// mosque habits, the user's minutes, the order of the prayers.
    /// </summary>
    internal static class MethodEngine
    {
        private const double ReferenceLatitude = 45;

        // Next to the midnight sun a sunrise, with its margin, can come more than 12 hours before Dhuhr.
        private const double LongestMorningGap = 960;

        /// <param name="polar">The rule for polar days; null when the city's own calendar has them.</param>
        /// <param name="minutes">The user's minutes, in <see cref="PrayerType"/> order.</param>
        public static EngineDay Compute(PrayerMethod method, in PlaceDay day, PolarRule polar, bool isRamadan, double[] minutes)
        {
            bool ownPolarDays = method.ActiveCalendar == WholeDayCalendar.Norway;
            PrayerMethod elsewhere = ownPolarDays ? WithoutCalendar(method) : method; // Norway's calendar fits only Norway
            var result = new EngineDay();

            DayTimes start;
            if (polar != null && Applies(polar, day))
            {
                start = PolarDay(polar, elsewhere, day, isRamadan);
                result.FollowsAnotherPlace = true;
            }
            else if (ownPolarDays)
            {
                start = NorwayCalendar.Compute(day, withPolarDays: polar == null);
                ApplyChangedValues(start, method, day, isRamadan);
                start.Sunset = SunTimes.Plain(day).Maghrib;
            }
            else
            {
                start = StartTimes(method, day, isRamadan);
            }

            if (start.HasMissingTime)
            {
                result.FollowsAnotherPlace = true;
                PlaceDay reference = day.AtLatitude(day.Latitude < 0 ? -ReferenceLatitude : ReferenceLatitude);
                FillMissing(start, StartTimes(elsewhere, reference, isRamadan));
                if (start.HasMissingTime)
                {
                    // An angle so deep that latitude 45 lacks it too: angle/60 of the night always gives a time.
                    FillMissing(start, StartTimes(WithoutCalendar(elsewhere), reference, isRamadan));
                }
            }

            DayTimes adhan = ApplyHabits(method, start, day.Date, isRamadan);
            for (int i = 0; i < 6; i++) adhan[(PrayerType)i] += minutes?[i] ?? 0;

            KeepOrder(start);
            KeepOrder(adhan);
            result.Start = start;
            result.Adhan = adhan;
            return result;
        }

        /// <summary>The computed times of the method at a place, before any polar rule. NaN where the sun gives none.</summary>
        private static DayTimes StartTimes(PrayerMethod method, in PlaceDay day, bool isRamadan)
        {
            DayTimes plain = SunTimes.Plain(day);
            NightRules night = method.Night?.At(day.Latitude);
            WholeDayCalendar calendar = method.Calendar != WholeDayCalendar.None
                ? method.Calendar : night?.Fajr?.Calendar ?? WholeDayCalendar.None;
            if (calendar != WholeDayCalendar.None)
            {
                DayTimes whole = calendar == WholeDayCalendar.Norway ? NorwayCalendar.Compute(day) : DiyanetCalendar.Compute(day);
                ApplyChangedValues(whole, method, day, isRamadan);
                whole.Sunset = plain.Maghrib;
                return whole;
            }
            if (!plain.HasSunriseAndSunset) return new DayTimes();

            SunRequest request = Request(method, isRamadan);
            DayTimes times = SunTimes.Compute(day, request);
            if (!times.HasSunriseAndSunset)
            {
                // The method's rougher sun misses a sunset next to the polar days.
                request.SunAtDayStart = false;
                request.ElevationMeters = 0;
                times = SunTimes.Compute(day, request);
            }
            times.Sunset = plain.Maghrib;
            ApplyNightRule(night?.Fajr, method, times, day, plain, PrayerType.Fajr);
            ApplyNightRule(night?.Isha, method, times, day, plain, PrayerType.Isha);

            if (double.IsNaN(times.Maghrib) && method.MaghribAngle.HasValue && method.MaghribIsNeverLimited)
            {
                // A Shia preset's Maghrib where dusk never gets that deep: the share of the night it has at latitude 45.
                var rule = new NightRule { Kind = NightRuleKind.ReferenceShare, Value = ReferenceLatitude, Angle = method.MaghribAngle.Value };
                times.Maghrib = plain.Maghrib + NightRuleCalculator.Gap(rule, day, plain, false, out _) + method.Offsets[(int)PrayerType.Maghrib];
                times.MarkEstimated(PrayerType.Maghrib);
            }
            if (method.CombinesIshaPastFajr && method.IshaMinutes.HasValue &&
                DayTimes.Wrap(times.Isha - plain.Maghrib) > NightRuleCalculator.Night(plain) - DayTimes.Wrap(plain.Sunrise - times.Fajr))
            {
                times.Isha = times.Maghrib;
                times.MarkEstimated(PrayerType.Isha);
            }
            return times;
        }

        /// <summary>Puts the prayers whose value the user changed into the times of a whole-day calendar.</summary>
        private static void ApplyChangedValues(DayTimes times, PrayerMethod method, in PlaceDay day, bool isRamadan)
        {
            Replace(times, method.OutsideCalendar, WithoutCalendar(method), day, isRamadan);
        }

        private static void Replace(DayTimes times, List<PrayerType> prayers, PrayerMethod method, in PlaceDay day, bool isRamadan)
        {
            if (prayers.Count == 0) return;
            DayTimes own = StartTimes(method, day, isRamadan);
            foreach (PrayerType prayer in prayers)
            {
                times[prayer] = own[prayer];
                times.Estimated[(int)prayer] = own.Estimated[(int)prayer];
            }
        }

        private static SunRequest Request(PrayerMethod method, bool isRamadan)
        {
            var request = new SunRequest
            {
                FajrAngle = method.FajrAngle,
                IshaAngle = method.IshaAngle,
                IshaMinutes = method.IshaMinutes,
                MaghribAngle = method.MaghribAngle,
                MaghribMinutes = method.MaghribMinutes,
                Asr = method.Asr,
                Offsets = method.Offsets,
                ElevationMeters = method.ElevationMeters,
                SunAtDayStart = method.SunAtDayStart,
                LimitToAngleShare = true,
                MaghribIsNeverLimited = method.MaghribIsNeverLimited
            };
            if (!isRamadan) return request;
            foreach (RamadanChange change in method.Ramadan)
            {
                if (change.IshaMinutes.HasValue) (request.IshaAngle, request.IshaMinutes) = (null, change.IshaMinutes);
                var offsets = new double[6];
                for (int i = 0; i < 6; i++) offsets[i] = request.Offsets[i] + change.Offsets[i];
                request.Offsets = offsets;
            }
            return request;
        }

        private static void ApplyNightRule(NightRule rule, PrayerMethod method, DayTimes times, in PlaceDay day, DayTimes plain, PrayerType prayer)
        {
            // The angle/60 limit is already in the sun times, before the offsets.
            if (rule == null || rule.Kind == NightRuleKind.AngleBased) return;
            if (rule.Kind == NightRuleKind.ReferenceShare && double.IsNaN(rule.Value))
            {
                rule = new NightRule { Kind = rule.Kind, Angle = rule.Angle, Value = NearestCompleteLatitude(method, day) };
            }

            bool morning = prayer == PrayerType.Fajr;
            double gap = NightRuleCalculator.Gap(rule, day, plain, morning, out bool estimated) + rule.OffsetMinutes;
            // Without a gap the angle/60 limit of the sun times stays, as in the reference code.
            if (double.IsNaN(gap)) return;
            times[prayer] = morning ? plain.Sunrise - gap : plain.Maghrib + gap;
            times.Estimated[(int)prayer] = estimated;
        }

        /// <summary>Does the rule replace the local times of this day?</summary>
        private static bool Applies(PolarRule rule, in PlaceDay day)
        {
            DayTimes plain = SunTimes.Plain(day);
            if (!plain.HasSunriseAndSunset) return true;
            if (Math.Abs(day.Latitude) < rule.FromLatitude) return false;
            double hours = DayTimes.Wrap(plain.Maghrib - plain.Sunrise) / 60;
            return rule.When == PolarCondition.Always ||
                   rule.When == PolarCondition.DayLength && !(rule.MinDayHours <= hours && hours <= rule.MaxDayHours);
        }

        private static DayTimes PolarDay(PolarRule rule, PrayerMethod method, in PlaceDay day, bool isRamadan)
        {
            double side = day.Latitude < 0 ? -1 : 1;
            DayTimes times;
            switch (rule.Times)
            {
                case PolarTimes.DiyanetCalendar:
                    times = DiyanetCalendar.Compute(day);
                    times.Sunset = times.Maghrib;
                    if (SunTimes.Plain(day).HasSunriseAndSunset)
                    {
                        PrayerMethod own = WithoutCalendar(method);
                        own.Night = method.UserNight;
                        Replace(times, method.Changed, own, day, isRamadan);
                    }
                    return times; // it follows the local sun and marks what it estimates

                case PolarTimes.MeccaIntervals:
                    return MeccaDay(rule, method, day, isRamadan);

                case PolarTimes.NearestDayAndNight:
                    times = new DayTimes();
                    for (double latitude = Math.Abs(day.Latitude) - 0.5; latitude > 0 && times.HasMissingTime; latitude -= 0.5)
                    {
                        times = StartTimes(method, day.AtLatitude(side * latitude), isRamadan);
                    }
                    break;

                case PolarTimes.NearestPlace:
                    times = StartTimes(method, day.AtLatitude(side * NearestCompleteLatitude(method, day)), isRamadan);
                    break;

                default:
                    times = StartTimes(method, day.AtLatitude(side * rule.Latitude), isRamadan);
                    break;
            }
            // The same longitude, so noon stays local.
            times.MarkEstimated(PrayerType.Fajr, PrayerType.Sunrise, PrayerType.Asr, PrayerType.Maghrib, PrayerType.Isha);
            return times;
        }

        /// <summary>The first whole latitude towards the equator, not below 45, where dawn, sunrise, sunset and nightfall all exist.</summary>
        private static double NearestCompleteLatitude(PrayerMethod method, in PlaceDay day)
        {
            var signs = new SunRequest { FajrAngle = method.FajrAngle, IshaAngle = method.IshaAngle ?? SunTimes.RiseSetAngle };
            double latitude = Math.Floor(Math.Abs(day.Latitude));
            while (latitude > ReferenceLatitude &&
                   SunTimes.Compute(day.AtLatitude(day.Latitude < 0 ? -latitude : latitude), signs).HasMissingTime)
            {
                latitude--;
            }
            return latitude;
        }

        /// <summary>
        /// Dar al-Ifta of Egypt, fatwa 2347 (2013): the local Fajr, then the intervals between Mecca's prayers.
        /// The fatwa is silent where no local dawn exists; the dawn of latitude 45 is used there (provisional).
        /// </summary>
        private static DayTimes MeccaDay(PolarRule rule, PrayerMethod method, in PlaceDay day, bool isRamadan)
        {
            double fajr;
            bool estimatedDawn = false;
            if (SunTimes.Plain(day).HasSunriseAndSunset)
            {
                DayTimes local = StartTimes(method, day, isRamadan); // with the source's own rule for a missing dawn
                fajr = local.Fajr;
                estimatedDawn = local.Estimated[(int)PrayerType.Fajr];
            }
            else
            {
                fajr = SunTimes.Compute(day, new SunRequest { FajrAngle = method.FajrAngle }).Fajr;
            }
            if (double.IsNaN(fajr))
            {
                estimatedDawn = true;
                fajr = StartTimes(method, day.AtLatitude(day.Latitude < 0 ? -rule.Latitude : rule.Latitude), isRamadan).Fajr;
            }

            // Only the intervals count, so Mecca's own clock does not matter.
            DayTimes mecca = SunTimes.Compute(new PlaceDay(day.Date, rule.MeccaLatitude, rule.MeccaLongitude, day.Clock), new SunRequest
            {
                FajrAngle = rule.MeccaFajrAngle,
                IshaMinutes = isRamadan ? rule.MeccaRamadanIshaMinutes : rule.MeccaIshaMinutes
            });
            var times = new DayTimes();
            for (int i = 0; i < 6; i++)
            {
                times[(PrayerType)i] = fajr + DayTimes.Wrap(mecca[(PrayerType)i] - mecca.Fajr);
                times.Estimated[i] = i > 0 || estimatedDawn;
            }
            times.Sunset = times.Maghrib;
            return times;
        }

        private static void FillMissing(DayTimes times, DayTimes reference)
        {
            for (int i = 0; i < 6; i++)
            {
                var prayer = (PrayerType)i;
                if (!double.IsNaN(times[prayer])) continue;
                times[prayer] = reference[prayer];
                times.MarkEstimated(prayer);
            }
        }

        /// <summary>Every habit reads the times as they were before any habit, so their order does not matter.</summary>
        private static DayTimes ApplyHabits(PrayerMethod method, DayTimes start, DateTime date, bool isRamadan)
        {
            DayTimes adhan = start.Copy();
            foreach (KeyValuePair<PrayerType, List<AdhanHabit>> pair in method.Habits)
            {
                AdhanHabit habit = pair.Value.Find(x => x.Applies(date, isRamadan));
                if (habit == null) continue;
                if (habit.FixedClock.HasValue)
                {
                    if (method.IgnoresFixedClocks || !IsInItsTime(pair.Key, habit.FixedClock.Value, start)) continue;
                    adhan[pair.Key] = habit.FixedClock.Value;
                    adhan.Estimated[(int)pair.Key] = false;
                    continue;
                }
                double anchor = habit.Anchor.HasValue ? start[habit.Anchor.Value] : start.Sunset;
                if (double.IsNaN(anchor)) continue;
                adhan[pair.Key] = DayTimes.Wrap(anchor + habit.OffsetMinutes);
                adhan.Estimated[(int)pair.Key] = start.Estimated[(int)(habit.Anchor ?? PrayerType.Maghrib)];
            }
            return adhan;
        }

        /// <summary>
        /// An adhan before the prayer's time is not valid, nor one after the next prayer has begun: on a day a polar rule
        /// moved, or far from the habit's city. For Isha only the first is checked.
        /// </summary>
        private static bool IsInItsTime(PrayerType prayer, double clock, DayTimes start)
        {
            if (MinutesFrom(clock, start[prayer]) > 0) return false;
            if (prayer == PrayerType.Isha) return true;
            double next = start[prayer + 1];
            return MinutesFrom(start[prayer], next) <= 0 || MinutesFrom(clock, next) > 0;
        }

        /// <summary>From one clock time to another, the shorter way: -720 to 720.</summary>
        private static double MinutesFrom(double from, double to) => DayTimes.Wrap(to - from + DayTimes.Day / 2) - DayTimes.Day / 2;

        /// <summary>
        /// No prayer before the one it follows. Near a polar day or night a printed margin can outlast the gap.
        /// Asr, Maghrib and Isha move forward as in the reference code. Fajr and sunrise move back: the reference code
        /// has no such guard, because no listed city needs it, but a place far north of its nearest listed city can.
        /// </summary>
        private static void KeepOrder(DayTimes times)
        {
            foreach (PrayerType prayer in new[] { PrayerType.Asr, PrayerType.Maghrib, PrayerType.Isha })
            {
                if (!DayTimes.IsBefore(times[prayer], times[prayer - 1])) continue;
                times[prayer] = times[prayer - 1];
                times.MarkEstimated(prayer);
            }
            foreach (PrayerType prayer in new[] { PrayerType.Sunrise, PrayerType.Fajr })
            {
                if (DayTimes.Wrap(times[prayer + 1] - times[prayer]) <= LongestMorningGap) continue;
                times[prayer] = times[prayer + 1];
                times.MarkEstimated(prayer);
            }
        }

        private static PrayerMethod WithoutCalendar(PrayerMethod method)
        {
            PrayerMethod copy = method.Copy();
            copy.Calendar = WholeDayCalendar.None;
            copy.Night = null;
            return copy;
        }

        /// <summary>
        /// The times as UTC, unwrapped around noon: Fajr and sunrise before Dhuhr, the others after it.
        /// </summary>
        /// <param name="offsetMinutes">What the times' clock is ahead of UTC.</param>
        /// <param name="noonNear">Roughly when noon is on that clock; 720 for a local clock.</param>
        public static DateTime[] ToUtc(DayTimes times, DateTime date, double offsetMinutes, double noonNear, Func<double, double> round)
        {
            var day = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);
            double noon = round(times.Dhuhr);
            noon += DayTimes.Day * Math.Round((noonNear - noon) / DayTimes.Day);
            var result = new DateTime[6];
            for (int i = 0; i < 6; i++)
            {
                double t = round(times[(PrayerType)i]);
                double minutes = i < 2 ? noon - DayTimes.Wrap(noon - t) : noon + DayTimes.Wrap(t - noon);
                result[i] = day.AddTicks((long)Math.Round((minutes - offsetMinutes) * 60000) * TimeSpan.TicksPerMillisecond);
            }
            return result;
        }

        public static double Round(double minutes, MinuteRounding mode)
        {
            switch (mode)
            {
                case MinuteRounding.Up: return Math.Ceiling(minutes - 1e-9);
                case MinuteRounding.Down: return Math.Floor(minutes + 1e-9);
                default: return Math.Floor(minutes + 0.5);
            }
        }
    }
}
