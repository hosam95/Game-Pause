using System;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Validation;

namespace GamePause.SalahEvents.PrayerTimes
{
    /// <summary>
    /// Calculates the daily prayer times for a location and date with one of the preset methods,
    /// without the method file. <see cref="CityPrayerCalculator"/> has the local methods of the listed cities.
    /// Every prayer always gets a time: when the sun never reaches a required angle,
    /// the time is estimated (see <see cref="HighLatitudeRule"/> and <see cref="PolarEstimationRule"/>)
    /// and flagged in the result.
    /// Holds only immutable parameters, so one instance can be reused for any number of calculations.
    /// </summary>
    public sealed class PrayerTimeCalculator
    {
        private static readonly ParametersValidator ParametersValidator = new ParametersValidator();
        private static readonly CoordinatesValidator CoordinatesValidator = new CoordinatesValidator();
        private static readonly LocalClock Utc = LocalClock.Fixed(TimeSpan.Zero);

        private readonly PrayerMethod _method;
        private readonly PolarRule _polar;

        public CalculationParameters Parameters { get; }

        /// <exception cref="ArgumentException">Thrown when the parameters are invalid.</exception>
        public PrayerTimeCalculator(CalculationParameters parameters)
        {
            ValidationResult validation = ParametersValidator.Validate(parameters);
            if (!validation.IsValid)
            {
                throw new ArgumentException(validation.GetErrorMessage(), nameof(parameters));
            }

            Parameters = parameters;
            // Both rules look for the nearest place where the sun gives every time.
            bool nearestPlace = parameters.IsShiaMethod
                ? parameters.ShiaMarja == ShiaMarja.Sistani
                : parameters.PolarEstimationRule == PolarEstimationRule.NearestNormalLatitude;
            _method = PresetMethods.Create(parameters.Method, parameters.MethodParameters, parameters.AsrMethod,
                parameters.HighLatitudeRule, nearestPlace);
            _polar = parameters.IsShiaMethod
                ? PresetMethods.Polar(parameters.ShiaMarja)
                : PresetMethods.Polar(parameters.PolarEstimationRule);
        }

        /// <summary>
        /// Creates a calculator using the angles of a predefined calculation method.
        /// </summary>
        /// <param name="highLatitudeRule">Null takes the method's own: the League's decree for the Muslim World League, else AngleBased.</param>
        public PrayerTimeCalculator(
            CalculationMethod method,
            AsrJuristicMethod asrMethod = AsrJuristicMethod.Standard,
            HighLatitudeRule? highLatitudeRule = null,
            PrayerTimeAdjustments? adjustments = null,
            PolarEstimationRule polarEstimationRule = PolarEstimationRule.ReferenceLatitude,
            ShiaMarja shiaMarja = ShiaMarja.Khamenei)
            : this(CalculationParameters.ForMethod(
                method, asrMethod, highLatitudeRule, adjustments, polarEstimationRule, shiaMarja))
        {
        }

        /// <summary>
        /// Calculates the prayer times for a calendar date at the given location.
        /// </summary>
        /// <param name="date">Local calendar date. Only the year, month and day are used.</param>
        /// <param name="coordinates">Observer's location.</param>
        /// <param name="isRamadan">
        /// Whether the date falls in Ramadan (Umm Al-Qura then uses a 120-minute Isha interval).
        /// Null detects it with the Umm Al-Qura calendar.
        /// </param>
        /// <returns>All six times in UTC, with estimated times flagged.</returns>
        /// <exception cref="ArgumentException">Thrown when the coordinates are out of range.</exception>
        public DailyPrayerTimes Calculate(DateTime date, GeographicCoordinates coordinates, bool? isRamadan = null)
        {
            ValidationResult validation = CoordinatesValidator.Validate(coordinates);
            if (!validation.IsValid)
            {
                throw new ArgumentException(validation.GetErrorMessage(), nameof(coordinates));
            }

            var day = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);
            var place = new PlaceDay(day, coordinates.Latitude, coordinates.Longitude, Utc);
            EngineDay result = MethodEngine.Compute(
                _method, place, _polar, isRamadan ?? RamadanCalendar.IsRamadan(day), minutes: null);

            // On the UTC clock, local noon is four minutes earlier for every degree east.
            DateTime[] utc = MethodEngine.ToUtc(result.Start, day, 0, 720 - 4 * coordinates.Longitude, minutes => minutes);
            Adjust(utc, Parameters.Adjustments);
            return new DailyPrayerTimes(
                day, coordinates, utc[0], utc[1], utc[2], utc[3], utc[4], utc[5], result.Start.Estimated);
        }

        /// <summary>
        /// Adds the user's whole minutes to the final times, so that they shift by exactly that much,
        /// unless a prayer would pass the one before or after it.
        /// </summary>
        private static void Adjust(DateTime[] utc, PrayerTimeAdjustments minutes)
        {
            int[] shifts = { minutes.Fajr, minutes.Sunrise, minutes.Dhuhr, minutes.Asr, minutes.Maghrib, minutes.Isha };
            for (int i = 0; i < utc.Length; i++) utc[i] = utc[i].AddMinutes(shifts[i]);

            const int dhuhr = (int)PrayerType.Dhuhr;
            for (int i = dhuhr + 1; i < utc.Length; i++)
            {
                if (utc[i] < utc[i - 1]) utc[i] = utc[i - 1];
            }
            for (int i = dhuhr - 1; i >= 0; i--)
            {
                if (utc[i] > utc[i + 1]) utc[i] = utc[i + 1];
            }
        }
    }
}
