using System;
using GamePause.SalahEvents.PrayerTimes.Calculation;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Validation;

namespace GamePause.SalahEvents.PrayerTimes
{
    /// <summary>
    /// The adhan times of the local mosques, for any place and date, by the city's method in the
    /// <see cref="PrayerMethodDatabase"/> and the user's <see cref="PrayerSettings"/>.
    /// Every prayer always gets a time, in order, at any latitude.
    /// </summary>
    public sealed class CityPrayerCalculator
    {
        private const double Noon = 720;
        private static readonly CoordinatesValidator CoordinatesValidator = new CoordinatesValidator();

        private readonly PrayerMethodDatabase _database;
        private readonly PrayerSettings _settings;
        private readonly double[] _minutes;

        /// <param name="settings">Null uses every default. A copy is kept, so later changes need a new calculator.</param>
        /// <exception cref="ArgumentException">Thrown when the settings are invalid or name an unknown city.</exception>
        public CityPrayerCalculator(PrayerMethodDatabase database, PrayerSettings settings = null)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _settings = settings?.Copy() ?? new PrayerSettings();
            ValidationResult validation = _settings.Validate();
            if (!validation.IsValid) throw new ArgumentException(validation.GetErrorMessage(), nameof(settings));
            if (_settings.MethodCityId != null && database.FindCity(_settings.MethodCityId) == null)
            {
                throw new ArgumentException($"Unknown city: \"{_settings.MethodCityId}\".", nameof(settings));
            }

            PrayerTimeAdjustments m = _settings.Minutes;
            _minutes = new double[] { m.Fajr, m.Sunrise, m.Dhuhr, m.Asr, m.Maghrib, m.Isha };
        }

        /// <param name="date">Local calendar date at the place. Only the year, month and day are used.</param>
        /// <exception cref="ArgumentException">Thrown when the coordinates are out of range.</exception>
        public PrayerDay Calculate(DateTime date, PrayerPlace place)
        {
            if (place == null) throw new ArgumentNullException(nameof(place));
            ValidationResult validation = CoordinatesValidator.Validate(place.Coordinates);
            if (!validation.IsValid) throw new ArgumentException(validation.GetErrorMessage(), nameof(place));

            PrayerMethod method = SettingsApplier.Apply(place.City.Method, _settings, _database);
            PolarRule polar = SettingsApplier.ResolvePolar(method, _database);
            bool isRamadan = _settings.IsRamadan(date);
            var day = new PlaceDay(date, place.Coordinates.Latitude, place.Coordinates.Longitude, place.Clock);

            EngineDay times = MethodEngine.Compute(method, day, polar, isRamadan, _minutes);
            double offset = place.Clock.MinutesAtNoon(day.Date);
            return new PrayerDay(ToResult(times.Adhan), ToResult(times.Start), place, isRamadan,
                times.FollowsAnotherPlace, TimeSpan.FromMinutes(offset));

            DailyPrayerTimes ToResult(DayTimes t)
            {
                DateTime[] utc = MethodEngine.ToUtc(t, day.Date, offset, Noon, x => MethodEngine.Round(x, method.Rounding));
                return new DailyPrayerTimes(day.Date, place.Coordinates, utc[0], utc[1], utc[2], utc[3], utc[4], utc[5], t.Estimated);
            }
        }
    }
}
