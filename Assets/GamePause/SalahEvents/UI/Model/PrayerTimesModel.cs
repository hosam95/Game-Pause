using System;
using System.Collections.Generic;
using GamePause.SalahEvents.PrayerTimes;
using GamePause.SalahEvents.PrayerTimes.Astronomical;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Validation;

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// What a prayer-time screen shows and what its buttons do, without any look: today's times, the automatic times beside
    /// them, the player's changes, and undo. The package's own screens use it, and a game can build its own on it.
    /// A change by the player touches only what it names, and the automatic selection never touches a change.
    /// </summary>
    public sealed class PrayerTimesModel
    {
        /// <summary>From this distance on, a listed city does not speak for the player's place. Our choice.</summary>
        public const double FarKm = 200;

        /// <summary>A move of this many minutes suggests another method instead. Our choice.</summary>
        public const int BigMoveMinutes = 15;

        private const double NightRuleLatitude = 45; // south of it, twilight ends every night
        private const double PolarRuleLatitude = 58; // from about here days get shorter than 6 or longer than 18 hours

        private const double AngleStep = 0.5;
        private const int IshaMinutesStep = 5;
        private const double FirstFajrAngle = 18;
        private const double FirstIshaAngle = 17;
        private const double FirstIshaMinutes = 90;

        private readonly CityPrayerCalculator _automaticCalculator;
        private CityPrayerCalculator _calculator;
        private PrayerSettings _settings;
        private PrayerSettings _before;
        private PrayerDay _day;
        private PrayerDay _automaticDay;

        /// <summary>Raised when anything shown may differ.</summary>
        public event Action Changed;

        /// <summary>Raised with a copy of the settings when the player changed them. Save them then.</summary>
        public event Action<PrayerSettings> SettingsChanged;

        public PrayerMethodDatabase Database { get; }

        /// <summary>Null while the location is unknown. Then there are no times.</summary>
        public PrayerPlace Place { get; private set; }

        /// <summary>The date shown, on the place's calendar.</summary>
        public DateTime Date { get; private set; }

        /// <summary>A copy. Change the settings through this class.</summary>
        public PrayerSettings Settings => _settings.Copy();

        /// <param name="settings">What the player changed before. Null for nothing.</param>
        public PrayerTimesModel(PrayerMethodDatabase database, PrayerSettings settings = null)
        {
            Database = database ?? throw new ArgumentNullException(nameof(database));
            _settings = settings?.Copy() ?? new PrayerSettings();
            if (Database.FindCity(_settings.MethodCityId) == null) _settings.MethodCityId = null; // the file may have dropped a city
            _automaticCalculator = new CityPrayerCalculator(database);
            _calculator = new CityPrayerCalculator(database, _settings);
        }

        #region Place and date

        /// <param name="utcNow">Gives the date at the place.</param>
        public void SetPlace(PrayerPlace place, DateTime utcNow)
        {
            Place = place;
            if (place != null) Date = DateAt(place, utcNow);
            Refresh();
        }

        /// <summary>Moves on to the next day when midnight has passed at the place. Cheap: call it as often as you like.</summary>
        public void SetTime(DateTime utcNow)
        {
            if (Place == null || DateAt(Place, utcNow) == Date) return;
            Date = DateAt(Place, utcNow);
            Refresh();
        }

        private static DateTime DateAt(PrayerPlace place, DateTime utc) => utc.AddMinutes(place.Clock.MinutesAtNoon(utc.Date)).Date;

        #endregion

        #region What to show

        /// <summary>With the player's changes. Null without a place.</summary>
        public PrayerDay Day => Place == null ? null : _day ??= _calculator.Calculate(Date, Place);

        /// <summary>As if the player had changed nothing. Null without a place.</summary>
        public PrayerDay AutomaticDay => Place == null ? null : _automaticDay ??= _automaticCalculator.Calculate(Date, Place);

        /// <summary>The adhan on the place's clock, with the player's changes.</summary>
        public DateTime GetTime(PrayerType prayer) => NeedDay(Day).GetLocalAdhan(prayer);

        public DateTime GetAutomaticTime(PrayerType prayer) => NeedDay(AutomaticDay).GetLocalAdhan(prayer);

        /// <summary>Minutes that today's time is later than the automatic one.</summary>
        public int GetDifference(PrayerType prayer) => MinutesBetween(AutomaticDay, Day, prayer);

        /// <summary>The minutes that the player added to this prayer, every day.</summary>
        public int GetMovedMinutes(PrayerType prayer) => Get(_settings.Minutes, prayer);

        public bool IsBigMove(PrayerType prayer) => Math.Abs(GetMovedMinutes(prayer)) >= BigMoveMinutes;

        public Sureness Sureness
        {
            get
            {
                if (IsFarAway) return Sureness.FarAway;
                switch (NeedPlace().City.Basis)
                {
                    case MethodBasis.OwnSource: return Sureness.Checked;
                    case MethodBasis.SameCountry: return Sureness.SameCountry;
                    case MethodBasis.Stated: return Sureness.Stated;
                    default: return Sureness.Unverified;
                }
            }
        }

        public bool IsFarAway => NeedPlace().DistanceKm >= FarKm || Place.Match == PlaceMatch.NearestAnywhere;

        /// <summary>Nights are short enough here that Fajr and Isha can need a rule.</summary>
        public bool NeedsNightRule => Place != null && Math.Abs(Place.Coordinates.Latitude) >= NightRuleLatitude;

        /// <summary>Days are short or long enough here that all times can need a rule.</summary>
        public bool NeedsPolarRule => Place != null && Math.Abs(Place.Coordinates.Latitude) >= PolarRuleLatitude;

        /// <summary>Only the Shia presets have it.</summary>
        /// <summary>The method in use has its own timetable for days without sunrise or sunset (northern Norway).</summary>
        public bool HasOwnPolarTimetable => _settings.Preset == null &&
            (Database.FindCity(_settings.MethodCityId) ?? Place?.City)?.HasOwnPolarTimetable == true;

        public bool NeedsShiaMarja => _settings.Preset == CalculationMethod.Tehran || _settings.Preset == CalculationMethod.Qom;

        public SunToday Sun
        {
            get
            {
                double latitude = NeedPlace().Coordinates.Latitude;
                double day = JulianDateCalculator.ToJulianDay(Date) - Place.Coordinates.Longitude / 360;
                if (!double.IsNaN(SolarCalculator.GetSunrise(day, latitude, 0)) && !double.IsNaN(SolarCalculator.GetSunset(day, latitude, 0)))
                {
                    return SunToday.RisesAndSets;
                }
                return SolarCalculator.GetSolarPosition(day).Declination * latitude > 0 ? SunToday.DoesNotSet : SunToday.DoesNotRise;
            }
        }

        /// <summary>It is or may be Ramadan, in one of the countries that announce it a day or two apart, or the player set it by hand.</summary>
        public bool IsRamadanSeason
        {
            get
            {
                if (_settings.Ramadan != RamadanMode.Automatic) return true;
                for (int shift = -RamadanCalendar.MaxShiftDays; shift <= RamadanCalendar.MaxShiftDays; shift++)
                {
                    if (RamadanCalendar.IsRamadan(Date, shift)) return true;
                }
                return false;
            }
        }

        /// <summary>The kind of Asr in use, also when it is the city's own.</summary>
        public AsrJuristicMethod AsrInUse
        {
            get
            {
                if (_settings.Asr.HasValue) return _settings.Asr.Value;
                DateTime now = GetTime(PrayerType.Asr);
                long ToNow(AsrJuristicMethod kind) => Math.Abs((GetAsrTime(kind) - now).Ticks);
                return ToNow(AsrJuristicMethod.Hanafi) < ToNow(AsrJuristicMethod.Standard) ? AsrJuristicMethod.Hanafi : AsrJuristicMethod.Standard;
            }
        }

        /// <summary>Today's Asr if the player chose this kind.</summary>
        public DateTime GetAsrTime(AsrJuristicMethod kind) => With(x => x.Asr = kind).GetLocalAdhan(PrayerType.Asr);

        /// <summary>
        /// Minutes that each prayer, in the order of <see cref="PrayerType"/>, would be later today than the automatic time with
        /// another method. The player's own minutes are left out.
        /// </summary>
        public IReadOnlyList<int> CompareMethod(string cityId, CalculationMethod? preset)
        {
            PrayerDay day = With(x =>
            {
                x.MethodCityId = cityId;
                x.Preset = preset;
                x.Minutes = PrayerTimeAdjustments.None;
            });
            var minutes = new int[6];
            for (int i = 0; i < 6; i++) minutes[i] = MinutesBetween(AutomaticDay, day, (PrayerType)i);
            return minutes;
        }

        #endregion

        #region The player's changes

        public bool HasChanges => Changes.Count > 0;

        public IReadOnlyList<SettingsChange> Changes
        {
            get
            {
                var list = new List<SettingsChange>();
                void Add(bool changed, ChangeKind kind, PrayerType prayer = PrayerType.Fajr)
                {
                    if (changed) list.Add(new SettingsChange(kind, prayer));
                }

                PrayerSettings s = _settings;
                Add(s.Preset.HasValue || s.MethodCityId != null, ChangeKind.Method);
                for (int i = 0; i < 6; i++) Add(Get(s.Minutes, (PrayerType)i) != 0, ChangeKind.Minutes, (PrayerType)i);
                Add(s.Asr.HasValue, ChangeKind.Asr);
                Add(s.FajrAngle.HasValue, ChangeKind.FajrAngle);
                Add(s.IshaAngle.HasValue, ChangeKind.IshaAngle);
                Add(s.IshaMinutes.HasValue && !s.IshaAngle.HasValue, ChangeKind.IshaMinutes);
                Add(s.NightRule.HasValue, ChangeKind.NightRule);
                Add(s.PolarRule.HasValue || s.CustomPolarRule != null, ChangeKind.PolarRule);
                Add(s.ShiaMarja != ShiaMarja.Khamenei, ChangeKind.ShiaMarja);
                Add(!s.UseMosqueHabits, ChangeKind.MosqueHabits);
                Add(s.Ramadan != RamadanMode.Automatic, ChangeKind.Ramadan);
                Add(s.RamadanShiftDays != 0, ChangeKind.RamadanShift);
                return list;
            }
        }

        /// <summary>Takes back one change and leaves the others.</summary>
        public void Undo(SettingsChange change) => Edit(s =>
        {
            switch (change.Kind)
            {
                case ChangeKind.Method: s.Preset = null; s.MethodCityId = null; break;
                case ChangeKind.Minutes: s.Minutes = Set(s.Minutes, change.Prayer, 0); break;
                case ChangeKind.Asr: s.Asr = null; break;
                case ChangeKind.FajrAngle: s.FajrAngle = null; break;
                case ChangeKind.IshaAngle: s.IshaAngle = null; break;
                case ChangeKind.IshaMinutes: s.IshaMinutes = null; break;
                case ChangeKind.NightRule: s.NightRule = null; break;
                case ChangeKind.PolarRule: s.PolarRule = null; s.CustomPolarRule = null; break;
                case ChangeKind.ShiaMarja: s.ShiaMarja = ShiaMarja.Khamenei; break;
                case ChangeKind.MosqueHabits: s.UseMosqueHabits = true; break;
                case ChangeKind.Ramadan: s.Ramadan = RamadanMode.Automatic; break;
                case ChangeKind.RamadanShift: s.RamadanShiftDays = 0; break;
                default: throw new ArgumentOutOfRangeException(nameof(change));
            }
        });

        /// <summary>Takes back what was changed in this prayer's own row: its minutes and, for Asr, its kind.</summary>
        public void UndoPrayer(PrayerType prayer) => Edit(s =>
        {
            s.Minutes = Set(s.Minutes, prayer, 0);
            if (prayer == PrayerType.Asr) s.Asr = null;
        });

        public void ReturnToAutomatic() => Replace(new PrayerSettings());

        /// <summary>The last edit can be taken back.</summary>
        public bool CanUndoLastEdit => _before != null;

        /// <summary>Takes back the last edit, whatever it was; also an undo or <see cref="ReturnToAutomatic"/>.</summary>
        public void UndoLastEdit()
        {
            if (_before != null) Replace(_before, false);
        }

        /// <summary>Moves one prayer, every day. Stops at the most minutes allowed.</summary>
        public void Move(PrayerType prayer, int minutes) => Edit(s =>
            s.Minutes = Set(s.Minutes, prayer, Clamp(Get(s.Minutes, prayer) + minutes, -PrayerSettings.MaxMinutes, PrayerSettings.MaxMinutes)));

        public bool CanMove(PrayerType prayer, int minutes) => Math.Abs(GetMovedMinutes(prayer) + minutes) <= PrayerSettings.MaxMinutes;

        public void ChooseAsr(AsrJuristicMethod kind) => Edit(s => s.Asr = kind);

        public void ChooseCityMethod(string cityId) => Edit(s =>
        {
            if (Database.FindCity(cityId) == null) throw new ArgumentException($"Unknown city: \"{cityId}\".", nameof(cityId));
            s.MethodCityId = cityId;
            s.Preset = null;
        });

        public void ChoosePreset(CalculationMethod preset) => Edit(s =>
        {
            s.Preset = preset;
            s.MethodCityId = null;
        });

        public void ChooseAutomaticMethod() => Undo(new SettingsChange(ChangeKind.Method));

        public void SetRamadan(RamadanMode mode) => Edit(s =>
        {
            s.Ramadan = mode;
            if (mode != RamadanMode.Automatic) s.RamadanShiftDays = 0; // it would have no effect and stay in the list of changes
        });

        public void StepRamadanShift(int days) => Edit(s =>
            s.RamadanShiftDays = Clamp(s.RamadanShiftDays + days, -RamadanCalendar.MaxShiftDays, RamadanCalendar.MaxShiftDays));

        public void UseMosqueHabits(bool use) => Edit(s => s.UseMosqueHabits = use);

        /// <param name="own">False returns to the method's own value.</param>
        public void UseFajrAngle(bool own) => Edit(s => s.FajrAngle = own ? s.FajrAngle ?? FirstFajrAngle : (double?)null);

        public void StepFajrAngle(int steps) => Edit(s =>
            s.FajrAngle = Clamp((s.FajrAngle ?? FirstFajrAngle) + steps * AngleStep, ParametersValidator.MinFajrAngle, ParametersValidator.MaxFajrAngle));

        public void UseAutomaticIsha() => Edit(s =>
        {
            s.IshaAngle = null;
            s.IshaMinutes = null;
        });

        public void UseIshaAngle() => Edit(s =>
        {
            s.IshaAngle ??= FirstIshaAngle;
            s.IshaMinutes = null;
        });

        public void UseIshaMinutes() => Edit(s =>
        {
            s.IshaMinutes ??= FirstIshaMinutes;
            s.IshaAngle = null;
        });

        public void StepIshaAngle(int steps) => Edit(s =>
            s.IshaAngle = Clamp((s.IshaAngle ?? FirstIshaAngle) + steps * AngleStep, ParametersValidator.MinIshaAngle, ParametersValidator.MaxIshaAngle));

        public void StepIshaMinutes(int steps) => Edit(s =>
            s.IshaMinutes = Clamp((s.IshaMinutes ?? FirstIshaMinutes) + steps * IshaMinutesStep, ParametersValidator.MinIshaInterval, ParametersValidator.MaxIshaInterval));

        /// <param name="rule">Null for automatic.</param>
        public void ChooseNightRule(HighLatitudeRule? rule) => Edit(s => s.NightRule = rule);

        /// <param name="rule">Null for automatic.</param>
        public void ChoosePolarRule(PolarEstimationRule? rule) => Edit(s =>
        {
            s.PolarRule = rule;
            s.CustomPolarRule = null;
        });

        /// <summary>A rule with the player's own numbers.</summary>
        /// <returns>False, and nothing changes, when the numbers are not valid.</returns>
        public bool ChooseCustomPolarRule(PolarRule rule)
        {
            if (rule == null) throw new ArgumentNullException(nameof(rule));
            var trial = new PrayerSettings { CustomPolarRule = rule };
            if (!trial.Validate().IsValid) return false;
            Edit(s =>
            {
                s.CustomPolarRule = trial.Copy().CustomPolarRule;
                s.PolarRule = null;
            });
            return true;
        }

        public void ChooseShiaMarja(ShiaMarja marja) => Edit(s => s.ShiaMarja = marja);

        private void Edit(Action<PrayerSettings> change)
        {
            PrayerSettings settings = _settings.Copy();
            change(settings);
            Replace(settings);
        }

        private void Replace(PrayerSettings settings, bool canUndo = true)
        {
            if (settings.ToJson() == _settings.ToJson()) return;
            _calculator = new CityPrayerCalculator(Database, settings); // throws before anything has changed
            _before = canUndo ? _settings : null;
            _settings = settings;
            Refresh();
            SettingsChanged?.Invoke(Settings);
        }

        #endregion

        private void Refresh()
        {
            _day = null;
            _automaticDay = null;
            Changed?.Invoke();
        }

        /// <summary>Today, if the player also made this change.</summary>
        private PrayerDay With(Action<PrayerSettings> change)
        {
            PrayerSettings settings = _settings.Copy();
            change(settings);
            return new CityPrayerCalculator(Database, settings).Calculate(Date, NeedPlace());
        }

        private PrayerPlace NeedPlace() => Place ?? throw new InvalidOperationException("The location is unknown.");
        private static PrayerDay NeedDay(PrayerDay day) => day ?? throw new InvalidOperationException("The location is unknown.");

        private static int MinutesBetween(PrayerDay from, PrayerDay to, PrayerType prayer) =>
            (int)Math.Round((NeedDay(to).Adhan.Get(prayer) - NeedDay(from).Adhan.Get(prayer)).TotalMinutes);

        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));

        private static int Get(PrayerTimeAdjustments m, PrayerType prayer)
        {
            switch (prayer)
            {
                case PrayerType.Fajr: return m.Fajr;
                case PrayerType.Sunrise: return m.Sunrise;
                case PrayerType.Dhuhr: return m.Dhuhr;
                case PrayerType.Asr: return m.Asr;
                case PrayerType.Maghrib: return m.Maghrib;
                case PrayerType.Isha: return m.Isha;
                default: throw new ArgumentOutOfRangeException(nameof(prayer));
            }
        }

        private static PrayerTimeAdjustments Set(PrayerTimeAdjustments m, PrayerType prayer, int minutes)
        {
            int Pick(PrayerType one, int old) => one == prayer ? minutes : old;
            return new PrayerTimeAdjustments(Pick(PrayerType.Fajr, m.Fajr), Pick(PrayerType.Sunrise, m.Sunrise), Pick(PrayerType.Dhuhr, m.Dhuhr),
                Pick(PrayerType.Asr, m.Asr), Pick(PrayerType.Maghrib, m.Maghrib), Pick(PrayerType.Isha, m.Isha));
        }
    }
}
