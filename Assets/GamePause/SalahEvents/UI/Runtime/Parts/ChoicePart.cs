using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>One of several things to choose from.</summary>
    public sealed class ChoicePart : ScreenPart
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _name;
        [SerializeField] [Tooltip("May be none")] private TMP_Text _detail;
        [SerializeField] [Tooltip("May be none")] private TMP_Text _extra;
        [SerializeField] [Tooltip("In the accent colour, behind the texts. Shown while chosen")] private GameObject _chosenGround;
        [SerializeField] [Tooltip("Shown while chosen. May be none")] private GameObject _chosenIcon;

        private PrayerScreenTheme _theme;
        private bool _chosen;

        public void Set(string name, string detail, string extra, bool chosen, Action onClick)
        {
            _chosen = chosen;
            _name.text = name;
            SetOptional(_detail, detail);
            SetOptional(_extra, extra);
            _chosenGround.SetActive(chosen);
            if (_chosenIcon != null) _chosenIcon.SetActive(chosen);
            OnClick(_button, onClick);
            ShowColors();
        }

        internal override void OnThemed(PrayerScreenTheme theme)
        {
            _theme = theme;
            ShowColors();
        }

        private void ShowColors()
        {
            if (_theme == null) return;
            foreach (TMP_Text text in new[] { _name, _detail, _extra })
            {
                if (text != null) text.color = _theme.Get(_chosen ? ThemeColor.OnAccent : text.GetComponent<ThemedText>().Color);
            }
        }

        private static void SetOptional(TMP_Text label, string text)
        {
            if (label == null) return;
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
            label.text = text;
        }
    }
}
