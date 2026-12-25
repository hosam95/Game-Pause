using System;
using GamePause.SalahEvents.PrayerTimes.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>One prayer with its time. The big row also opens to change it.</summary>
    public sealed class PrayerRow : ScreenPart
    {
        private const float SunriseScale = 0.8f; // it is not a prayer, only the end of Fajr

        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _time;
        [SerializeField] [Tooltip("The whole row")] private Image _ground;
        [SerializeField] [Tooltip("In the prayer's colour")] private LayoutElement _strip;
        [SerializeField] [Tooltip("Under a plain row")] private GameObject _line;
        [SerializeField] [Tooltip("The minutes that the time differs")] private GameObject _badge;
        [SerializeField] private TMP_Text _badgeText;

        [Header("Only in the big row")]
        [SerializeField] private Button _button;
        [SerializeField] private LayoutElement _header;
        [SerializeField] private TMP_Text _automatic;
        [SerializeField] private RectTransform _arrow;
        [SerializeField] private GameObject _editor;
        [SerializeField] private RectTransform _editorContent;

        private PrayerType _prayer;
        private PrayerScreenTheme _theme;
        private PartList _list;

        /// <param name="badge">Null when the time is automatic.</param>
        /// <param name="automatic">Under the name. Null when the time is automatic.</param>
        public void Set(PrayerType prayer, string name, string time, string badge, string automatic = null, Action onClick = null)
        {
            _prayer = prayer;
            _name.text = name;
            _time.text = time;
            _badge.SetActive(badge != null);
            _badgeText.text = badge;
            if (_automatic != null)
            {
                _automatic.gameObject.SetActive(automatic != null);
                _automatic.text = automatic;
            }
            if (_button != null) OnClick(_button, onClick);
            ShowColors();
        }

        /// <summary>Opens or closes the part to change the time. Null when closed.</summary>
        internal PartList OpenEditor(bool open, PartList parent)
        {
            _editor.SetActive(open);
            _arrow.localScale = new Vector3(1, open ? -1 : 1, 1);
            return open ? (_list ??= new PartList(_editorContent, parent)).Begin() : null;
        }

        internal override void OnThemed(PrayerScreenTheme theme)
        {
            _theme = theme;
            ShowColors();
        }

        private void ShowColors()
        {
            if (_theme == null) return;
            bool filled = _theme.Rows == RowStyle.Filled;
            Color color = _theme.GetPrayerColor(_prayer);
            Color text = filled ? _theme.GetOnPrayerColor(_prayer) : _theme.Text;
            _ground.color = filled ? color : Color.clear;
            _line.SetActive(!filled);
            _strip.gameObject.SetActive(!filled && _theme.StripWidth > 0);
            _strip.minWidth = _strip.preferredWidth = _theme.StripWidth;
            _strip.GetComponent<Image>().color = color;
            SetSize(_name);
            SetSize(_time);
            _name.color = text;
            _time.color = text;
            if (_automatic != null) _automatic.color = text;
            if (_arrow != null) _arrow.GetComponent<Image>().color = text;
            if (_header != null) _header.minHeight = _prayer == PrayerType.Sunrise ? 46 : 60;
        }

        private void SetSize(TMP_Text text) => text.fontSize =
            text.GetComponent<ThemedText>().Size * _theme.TextScale * (_prayer == PrayerType.Sunrise ? SunriseScale : 1);
    }
}
