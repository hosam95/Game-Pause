using System;
using System.Collections.Generic;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.UI
{
    /// <summary>Today's times. Without a location, the question where the player is.</summary>
    internal sealed class MainPage : ScreenPage
    {
        private static readonly PrayerType[] Prayers = (PrayerType[])Enum.GetValues(typeof(PrayerType));

        private PrayerType? _open;
        private bool _showReason;

        public MainPage(PrayerTimesScreen screen) : base(screen) { }

        public override string Title => Texts.Title;

        public override void Draw(PartList list) => Draw(list, list);

        /// <param name="rows">Another column on a wide screen.</param>
        public void Draw(PartList list, PartList rows)
        {
            if (Model.Place == null)
            {
                DrawNoPlace(list);
                return;
            }
            DrawHead(list);
            DrawRows(rows);
            DrawFoot(list);
        }

        private void DrawNoPlace(PartList list)
        {
            PartList section = list.Group(Parts.Section, "No place");
            section.Text(Parts.BigHeading, "Question", Texts.WhereAreYou);
            section.Body("Help", Texts.WhereAreYouHelp);
            if (Screen.Source.IsSearching) section.Note("Searching", Texts.Searching);
            else
            {
                if (Screen.Source.SearchFailed) section.Add(Parts.Notice, "Failed").Set(Texts.LocationFailed, false);
                section.Button(Parts.MainButton, "Find", Texts.UseMyLocation, Screen.Source.FindLocation);
            }
            section.Button(Parts.SecondButton, "Choose", Texts.ChooseCity, Screen.GoToLocation);
            section.End();
        }

        private void DrawHead(PartList list)
        {
            PartList head = list.Group(Parts.Section, "Head");
            head.Text(Parts.BigHeading, "Place", Texts.Place(Model.Place, Model.IsFarAway));
            head.Note("Date", Texts.Date(Model.Date));
            head.Body("Source", Texts.Source(Model));
            bool ownMethod = Model.Settings.Preset.HasValue || Model.Settings.MethodCityId != null;
            if (!ownMethod)
            {
                Sureness sure = Model.Sureness;
                head.Add(Parts.Notice, "Sureness").Set(Texts.Sure(sure), sure == Sureness.Checked || sure == Sureness.SameCountry);
            }
            head.Button(Parts.Link, "Why", _showReason ? Texts.HideReason : Texts.ShowReason, () =>
            {
                _showReason = !_showReason;
                Screen.Draw();
            });
            if (_showReason)
            {
                PartList card = head.Group(Parts.Card, "Reason");
                card.Body("Text", Texts.Reason(Model));
                card.Button(Parts.Link, "Change", Texts.ChangeLocation, Screen.GoToLocation);
                card.End();
            }

            SunToday sun = Model.Sun;
            if (sun != SunToday.RisesAndSets)
            {
                PartList card = head.Group(Parts.Card, "No sun");
                card.Body("Text", (sun == SunToday.DoesNotRise ? Texts.SunDoesNotRise : Texts.SunDoesNotSet) + " " +
                                  string.Format(Texts.PolarRuleInUse, Texts.PolarRuleName(Model)));
                card.Button(Parts.Link, "Change", Texts.ChangeRule, Screen.GoToSettings);
                card.End();
            }
            if (Model.IsRamadanSeason)
            {
                PartList card = head.Group(Parts.Card, "Ramadan");
                card.Body("Text", Texts.RamadanToday(Model));
                card.Button(Parts.Link, "Change", Texts.ChangeRamadan, Screen.GoToSettings);
                card.End();
            }
            head.End();
        }

        private void DrawRows(PartList list)
        {
            PartList rows = list.Group(Parts.Rows, "Rows");
            foreach (PrayerType prayer in Prayers)
            {
                PrayerType one = prayer;
                bool open = _open == prayer;
                string badge = Screen.Badge(prayer);
                PrayerRow row = rows.Add(Parts.PrayerRow, prayer.ToString());
                row.Set(prayer, Texts.Prayer(prayer), Time(prayer), badge,
                    badge == null ? null : string.Format(Texts.AutomaticTime, Texts.Time(Model.GetAutomaticTime(prayer))), () =>
                    {
                        _open = _open == one ? (PrayerType?)null : one;
                        Screen.Draw();
                    });
                PartList editor = row.OpenEditor(open, rows);
                if (editor == null) continue;
                DrawEditor(editor, prayer);
                editor.End();
            }
            rows.End();
        }

        private void DrawEditor(PartList editor, PrayerType prayer)
        {
            editor.Body("Help", prayer == PrayerType.Sunrise ? Texts.SetSunrise : string.Format(Texts.SetToMosque, Texts.Prayer(prayer)));
            editor.Add(Parts.Stepper, "Time").Set(Time(prayer), x => Model.Move(prayer, x), Model.CanMove(prayer, -1), Model.CanMove(prayer, 1));
            int moved = Model.GetMovedMinutes(prayer);
            string automatic = Texts.Time(Model.GetAutomaticTime(prayer));
            editor.Note("Moved", moved == 0
                ? string.Format(Texts.AutomaticIs, automatic)
                : string.Format(Texts.MovedEveryDay, Texts.Signed(moved), automatic));
            if (prayer == PrayerType.Asr)
            {
                AsrJuristicMethod used = Model.AsrInUse;
                SegmentsPart.Segment Kind(AsrJuristicMethod kind, string name, string who) => new SegmentsPart.Segment(
                    $"{name} {Texts.Time(Model.GetAsrTime(kind))}", used == kind, () => Model.ChooseAsr(kind), who);
                editor.Segments("Kind", Kind(AsrJuristicMethod.Standard, Texts.EarlierAsr, Texts.EarlierAsrWho),
                    Kind(AsrJuristicMethod.Hanafi, Texts.LaterAsr, Texts.LaterAsrWho));
            }
            if (Model.IsBigMove(prayer))
            {
                PartList card = editor.Group(Parts.WarningCard, "Big move");
                card.Body("Text", prayer == PrayerType.Asr ? Texts.BigMoveAsr : Texts.BigMove);
                card.Button(Parts.SecondButton, "Methods", Texts.SeeMethods, Screen.GoToMethods);
                card.End();
            }
            PartList buttons = editor.Group(Parts.Line, "Buttons");
            if (moved != 0 || (prayer == PrayerType.Asr && Model.Settings.Asr.HasValue))
            {
                buttons.Button(Parts.SecondButton, "Undo", Texts.Undo, () => Model.UndoPrayer(prayer));
            }
            buttons.Button(Parts.MainButton, "Done", Texts.Done, () =>
            {
                _open = null;
                Screen.Draw();
            });
            buttons.End();
        }

        private void DrawFoot(PartList list)
        {
            PartList foot = list.Group(Parts.Section, "Foot");
            IReadOnlyList<SettingsChange> changes = Model.Changes;
            if (changes.Count == 0) foot.Body("Hint", Texts.TapToChange);
            else
            {
                PartList card = foot.Group(Parts.ChangesCard, "Changes");
                card.Heading("Title", Texts.YourChanges);
                foreach (SettingsChange change in changes)
                {
                    SettingsChange one = change;
                    string text = Texts.Change(change, Model);
                    PartList line = card.Group(Parts.Line, change.ToString());
                    line.Body("Text", text);
                    line.Button(Parts.Link, "Undo", Texts.Undo, () =>
                        Screen.EditWithToast(() => Model.Undo(one), () => string.Format(Texts.Undone, text)));
                    line.End();
                }
                card.End();
                foot.Button(Parts.MainButton, "Reset", Texts.ReturnToAutomatic, () =>
                    Screen.EditWithToast(Model.ReturnToAutomatic, () => Texts.BackToAutomatic));
            }
            foot.Button(Parts.SecondButton, "Methods", Texts.SeveralWrong, Screen.GoToMethods);
            foot.Button(Parts.Link, "Settings", Texts.SettingsTitle, Screen.GoToSettings);
            foot.End();
        }
    }
}
