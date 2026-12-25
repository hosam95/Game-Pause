using System;
using System.Globalization;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using Segment = GamePause.SalahEvents.UI.SegmentsPart.Segment;

namespace GamePause.SalahEvents.UI
{
    /// <summary>What few players need: Ramadan, when to call, exact values, the rules for the far north, and the data's credit.</summary>
    internal sealed class SettingsPage : ScreenPage
    {
        private static readonly PolarEstimationRule[] PolarRules =
        {
            PolarEstimationRule.ReferenceLatitude, PolarEstimationRule.NearestNormalLatitude, PolarEstimationRule.Egypt,
            PolarEstimationRule.Diyanet, PolarEstimationRule.ShortDays
        };

        // The rule closest to the usual one comes first.
        private static readonly HighLatitudeRule[] NightRules =
        {
            HighLatitudeRule.AngleBased, HighLatitudeRule.NightFractionAt45, HighLatitudeRule.SeventhOfNight, HighLatitudeRule.MiddleOfNight,
            HighLatitudeRule.None
        };

        private bool _wrongNumbers;

        public SettingsPage(PrayerTimesScreen screen) : base(screen) { }

        public override string Title => Texts.SettingsTitle;

        public override void Draw(PartList list)
        {
            if (Model.Place == null)
            {
                Screen.GoToMain();
                return;
            }
            PrayerSettings settings = Model.Settings;
            PartList intro = list.Group(Parts.Section, "Intro");
            intro.Note("Help", Texts.SettingsHelp);
            intro.End();
            DrawRamadan(list, settings);
            DrawHabits(list, settings);
            DrawValues(list, settings);
            if (Model.NeedsNightRule) DrawNightRule(list, settings);
            if (Model.NeedsPolarRule) DrawPolarRule(list, settings);
            if (!Model.NeedsPolarRule)
            {
                PartList note = list.Group(Parts.Section, "Elsewhere");
                note.Note("Text", Model.NeedsNightRule ? Texts.PolarOnlyWhereNeeded : Texts.OnlyWhereNeeded);
                note.End();
            }
            PartList about = list.Group(Parts.Section, "About");
            about.Heading("Title", Texts.AboutData);
            about.Note("Credit", $"{Model.Database.Credit} {Model.Database.License}");
            about.Note("Help", Texts.AboutDataHelp);
            about.End();
        }

        private void DrawRamadan(PartList list, PrayerSettings settings)
        {
            PartList section = Open(list, "Ramadan", Texts.Ramadan, settings.Ramadan != RamadanMode.Automatic || settings.RamadanShiftDays != 0);
            section.Note("Help", Texts.RamadanHelp);
            Segment Mode(RamadanMode mode, string name) => new Segment(name, settings.Ramadan == mode, () => Model.SetRamadan(mode));
            section.Segments("Mode", Mode(RamadanMode.Automatic, Texts.Automatic), Mode(RamadanMode.On, Texts.IsRamadan), Mode(RamadanMode.Off, Texts.IsNotRamadan));
            if (settings.Ramadan == RamadanMode.Automatic)
            {
                int shift = settings.RamadanShiftDays;
                section.Body("Shift help", Texts.RamadanShiftHelp);
                section.Add(Parts.Stepper, "Shift").Set(Texts.RamadanShift(shift), Model.StepRamadanShift,
                    shift > -RamadanCalendar.MaxShiftDays, shift < RamadanCalendar.MaxShiftDays);
            }
            section.End();
        }

        private void DrawHabits(PartList list, PrayerSettings settings)
        {
            PartList section = Open(list, "Habits", Texts.WhenToCall, !settings.UseMosqueHabits);
            section.Segments("Habits", new Segment(Texts.WhenMosquesCall, settings.UseMosqueHabits, () => Model.UseMosqueHabits(true)),
                new Segment(Texts.WhenTimeBegins, !settings.UseMosqueHabits, () => Model.UseMosqueHabits(false)));
            section.Note("Help", Texts.WhenToCallHelp);
            section.End();
        }

        private void DrawValues(PartList list, PrayerSettings settings)
        {
            bool fajr = settings.FajrAngle.HasValue, angle = settings.IshaAngle.HasValue, minutes = !angle && settings.IshaMinutes.HasValue;
            PartList section = Open(list, "Values", Texts.ExactValues, fajr || angle || minutes);
            section.Note("Help", Texts.ExactValuesHelp);
            section.Body("Fajr", Texts.Prayer(PrayerType.Fajr));
            section.Segments("Fajr kind", new Segment(Texts.Automatic, !fajr, () => Model.UseFajrAngle(false)),
                new Segment(Texts.Angle, fajr, () => Model.UseFajrAngle(true)));
            if (fajr) section.Add(Parts.Stepper, "Fajr angle").Set(string.Format(Texts.Degrees, Texts.Number(settings.FajrAngle.Value)), Model.StepFajrAngle);
            section.Note("Fajr today", string.Format(Texts.TodayTime, Texts.Prayer(PrayerType.Fajr), Time(PrayerType.Fajr)));

            section.Body("Isha", Texts.Prayer(PrayerType.Isha));
            section.Segments("Isha kind", new Segment(Texts.Automatic, !angle && !minutes, Model.UseAutomaticIsha),
                new Segment(Texts.Angle, angle, Model.UseIshaAngle), new Segment(Texts.MinutesAfterMaghrib, minutes, Model.UseIshaMinutes));
            if (angle) section.Add(Parts.Stepper, "Isha angle").Set(string.Format(Texts.Degrees, Texts.Number(settings.IshaAngle.Value)), Model.StepIshaAngle);
            if (minutes) section.Add(Parts.Stepper, "Isha minutes").Set(string.Format(Texts.Minutes, Texts.Number(settings.IshaMinutes.Value)), Model.StepIshaMinutes);
            section.Note("Isha today", string.Format(Texts.TodayTime, Texts.Prayer(PrayerType.Isha), Time(PrayerType.Isha)));
            section.End();
        }

        private void DrawNightRule(PartList list, PrayerSettings settings)
        {
            PartList section = Open(list, "Nights", Texts.ShortNights, settings.NightRule.HasValue);
            section.Note("Help", Texts.ShortNightsHelp);
            section.Add(Parts.Choice, "Automatic").Set(Texts.Automatic, Texts.AutomaticNightRule, null, !settings.NightRule.HasValue,
                () => Model.ChooseNightRule(null));
            foreach (HighLatitudeRule rule in NightRules)
            {
                HighLatitudeRule one = rule;
                PrayerTexts.Choice text = Texts.NightRules[(int)rule];
                section.Add(Parts.Choice, rule.ToString()).Set(text.Name, text.Detail, null, settings.NightRule == rule, () => Model.ChooseNightRule(one));
            }
            section.Note("Today", Today(PrayerType.Fajr, PrayerType.Isha));
            section.End();
        }

        private void DrawPolarRule(PartList list, PrayerSettings settings)
        {
            PolarRule own = settings.CustomPolarRule;
            PartList section = Open(list, "Polar", Texts.NoSun, own != null || settings.PolarRule.HasValue || settings.ShiaMarja != ShiaMarja.Khamenei);
            section.Note("Help", Texts.NoSunHelp);
            section.Add(Parts.Choice, "Automatic").Set(Texts.Automatic, Texts.AutomaticPolarRuleName(Model), null, own == null && !settings.PolarRule.HasValue,
                () => Model.ChoosePolarRule(null));
            foreach (PolarEstimationRule rule in PolarRules)
            {
                PolarEstimationRule one = rule;
                PrayerTexts.Choice text = Texts.PolarRule(rule);
                section.Add(Parts.Choice, rule.ToString()).Set(text.Name, text.Detail, null, own == null && settings.PolarRule == rule,
                    () => Model.ChoosePolarRule(one));
            }
            section.Add(Parts.Choice, "Own").Set(Texts.OwnNumbers, Texts.OwnNumbersDetail, null, own != null, () =>
            {
                if (own == null) Model.ChooseCustomPolarRule(new PolarRule { FromLatitude = 66 });
            });
            if (own != null) DrawOwnNumbers(section, own);
            if (Model.NeedsShiaMarja)
            {
                section.Body("Shia", Texts.ShiaRuling);
                section.Note("Shia help", Texts.ShiaRulingHelp);
                foreach (ShiaMarja marja in (ShiaMarja[])Enum.GetValues(typeof(ShiaMarja)))
                {
                    ShiaMarja one = marja;
                    section.Add(Parts.Choice, marja.ToString()).Set(Texts.Marjas[(int)marja], null, null, settings.ShiaMarja == marja,
                        () => Model.ChooseShiaMarja(one));
                }
            }
            section.Note("Today", Today((PrayerType[])Enum.GetValues(typeof(PrayerType))));
            section.End();
        }

        private void DrawOwnNumbers(PartList section, PolarRule own)
        {
            PartList card = section.Group(Parts.Card, "Numbers");
            void Number(string key, string label, double value, Action<double> set) => card.Add(Parts.Number, key).Set(label, Texts.Number(value), null, text =>
            {
                bool isNumber = double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double number);
                if (isNumber) set(number);
                _wrongNumbers = !isNumber || !Model.ChooseCustomPolarRule(own);
                Screen.Draw();
            });
            void Pick<T>(string key, string label, string[] names, T value, Action<T> set) where T : Enum
            {
                card.Body(key, label);
                foreach (T one in (T[])Enum.GetValues(typeof(T)))
                {
                    T picked = one;
                    card.Add(Parts.Choice, $"{key} {one}").Set(names[Convert.ToInt32(one)], null, null, one.Equals(value), () =>
                    {
                        set(picked);
                        Model.ChooseCustomPolarRule(own);
                    });
                }
            }

            if (_wrongNumbers) card.Add(Parts.Notice, "Wrong").Set(string.Format(Texts.WrongNumbers, 0, Texts.Number(PrayerSettings.MaxReferenceLatitude)), false);
            Number("From", Texts.FromLatitude, own.FromLatitude, x => own.FromLatitude = x);
            Number("Shortest", Texts.ShortestDay, own.MinDayHours, x => own.MinDayHours = x);
            Number("Longest", Texts.LongestDay, own.MaxDayHours, x => own.MaxDayHours = x);
            Number("Latitude", Texts.TimesOfLatitude, own.Latitude, x => own.Latitude = x);
            Pick("When", Texts.When, Texts.PolarConditions, own.When, x => own.When = x);
            Pick("Times", Texts.TimesFrom, Texts.PolarSources, own.Times, x => own.Times = x);
            card.End();
        }

        /// <summary>A section with its title and a badge when the player changed something in it.</summary>
        private PartList Open(PartList list, string key, string title, bool changed)
        {
            PartList section = list.Group(Parts.Section, key);
            section.Heading("Title", title);
            if (changed) section.Add(Parts.ChangedBadge, "Changed").Set(Texts.ChangedBadge);
            return section;
        }

        private string Today(params PrayerType[] prayers) =>
            string.Format(Texts.TodayTimes, string.Join(", ", prayers.Select(x => $"{Texts.Prayer(x)} {Time(x)}")));
    }
}
