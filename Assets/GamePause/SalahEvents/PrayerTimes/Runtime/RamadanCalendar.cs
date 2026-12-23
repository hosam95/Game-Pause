using System;
using System.Globalization;

namespace GamePause.SalahEvents.PrayerTimes
{
    /// <summary>
    /// Ramadan by the calculated Umm al-Qura calendar. Countries announce Ramadan, often a day or two apart, so the
    /// user can shift it or switch it by hand (<see cref="Data.PrayerSettings"/>).
    /// </summary>
    public static class RamadanCalendar
    {
        public const int MaxShiftDays = 2;
        private const int RamadanMonth = 9;
        private static readonly UmAlQuraCalendar Calendar = new UmAlQuraCalendar();

        /// <param name="date">Local calendar date.</param>
        /// <param name="shiftDays">Days that Ramadan begins and ends later (positive) or earlier (negative) than calculated.</param>
        public static bool IsRamadan(DateTime date, int shiftDays = 0)
        {
            DateTime day = date.Date.AddDays(-shiftDays);
            return day >= Calendar.MinSupportedDateTime && day <= Calendar.MaxSupportedDateTime &&
                   Calendar.GetMonth(day) == RamadanMonth;
        }
    }
}
