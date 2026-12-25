using System;
using GamePause.SalahEvents.PrayerTimes.Enums;
using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// Today's times in a small list, for a game's own menu. Its button opens the full <see cref="PrayerTimesScreen"/>.
    /// Put the prefab under any Canvas.
    /// </summary>
    public sealed class PrayerTimesList : PrayerView
    {
        [SerializeField] private RectTransform _content;
        [SerializeField] [Tooltip("Opened when the scene has no such screen. It gets this list's look and words.")]
        private PrayerTimesScreen _screenPrefab;

        private PartList _list;

        /// <summary>Opens the full screen of the scene, or makes one.</summary>
        public void OpenScreen()
        {
            var screen = FindFirstObjectByType<PrayerTimesScreen>(FindObjectsInactive.Include);
            if (screen == null)
            {
                var asleep = new GameObject(); // the screen must get its look before it wakes up
                asleep.SetActive(false);
                screen = Instantiate(_screenPrefab, asleep.transform);
                screen.TextsAsset = TextsAsset;
                screen.Theme = Theme;
                screen.transform.SetParent(null, false);
                Destroy(asleep);
            }
            screen.gameObject.SetActive(true);
            screen.Show();
        }

        internal override void Draw()
        {
            _list ??= new PartList(_content, this);
            int frame = Mathf.CeilToInt(Theme.PanelFrame);
            if (_content.TryGetComponent(out LayoutGroup layout)) layout.padding = new RectOffset(frame, frame, frame, frame);
            _list.Begin();
            PartList head = _list.Group(Parts.Section, "Head");
            head.Heading("Place", Model.Place == null ? Texts.WhereAreYou : Texts.Place(Model.Place, Model.IsFarAway));
            head.End();
            if (Model.Place != null)
            {
                PartList rows = _list.Group(Parts.Rows, "Rows");
                foreach (PrayerType prayer in (PrayerType[])Enum.GetValues(typeof(PrayerType)))
                {
                    rows.Add(Parts.SmallPrayerRow, prayer.ToString()).Set(prayer, Texts.Prayer(prayer), Texts.Time(Model.GetTime(prayer)), Badge(prayer));
                }
                rows.End();
            }
            PartList foot = _list.Group(Parts.Section, "Foot");
            foot.Button(Parts.SecondButton, "Open", Model.Place == null ? Texts.ChooseCity : Texts.ChangeTimes, OpenScreen);
            foot.End();
            _list.End();
        }
    }
}
