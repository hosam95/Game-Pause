using System;
using GamePause.SalahEvents.PrayerTimes.Enums;
using TMPro;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>What a colour is for. A theme gives each one its value.</summary>
    public enum ThemeColor
    {
        Backdrop,
        Panel,
        Text,
        SoftText,
        Line,
        Fill,
        Accent,
        OnAccent,
        Change,
        ChangeFill,
        Good,
        WarningFill,
        WarningIcon,
        OnWarningIcon
    }

    /// <summary>Which of the theme's images a graphic takes.</summary>
    public enum ThemeShape
    {
        /// <summary>Keeps its own image.</summary>
        Own,
        Panel,
        Button,
        ButtonOutline,
        Card,
        Badge
    }

    public enum RowStyle
    {
        /// <summary>Plain rows with a strip in the prayer's colour.</summary>
        Strip,

        /// <summary>The whole row in the prayer's colour.</summary>
        Filled
    }

    /// <summary>
    /// The look of the package's screens. Duplicate one of the ready themes, change it, and put it on the screen's prefab.
    /// </summary>
    [CreateAssetMenu(menuName = "Game Pause/Prayer Screen Theme", fileName = "Prayer Screen Theme")]
    public sealed class PrayerScreenTheme : ScriptableObject
    {
        [Header("Colours")]
        [Tooltip("Covers the game behind the screen")]
        public Color Backdrop = new Color(0, 0, 0, 0.5f);
        public Color Panel = Color.white;
        public Color Text = Color.black;
        [Tooltip("Less important text")]
        public Color SoftText = Color.gray;
        public Color Line = Color.gray;
        [Tooltip("Cards and unselected buttons on the panel")]
        public Color Fill = Color.gray;
        [Tooltip("Main buttons, links and the selected choice")]
        public Color Accent = Color.blue;
        [Tooltip("Text on the accent colour")]
        public Color OnAccent = Color.white;
        [Tooltip("Marks what the player changed")]
        public Color Change = Color.blue;
        public Color ChangeFill = Color.white;
        [Tooltip("The line that says the times are checked")]
        public Color Good = Color.blue;
        public Color WarningFill = Color.yellow;
        public Color WarningIcon = Color.yellow;
        public Color OnWarningIcon = Color.black;

        [Header("Prayer rows")]
        public RowStyle Rows = RowStyle.Strip;
        [Tooltip("Fajr, Sunrise, Dhuhr, Asr, Maghrib, Isha")]
        public Color[] PrayerColors = new Color[6];
        [Tooltip("Text on these colours, for filled rows only")]
        public Color[] OnPrayerColors = new Color[6];
        [Min(0)] public float StripWidth = 8;

        [Header("Images: sliced sprites, or none for plain rectangles")]
        public Sprite PanelImage;
        public Sprite ButtonImage;
        [Tooltip("The border of a less important button")]
        public Sprite ButtonOutlineImage;
        public Sprite CardImage;
        public Sprite BadgeImage;
        [Tooltip("More makes corners and borders smaller")]
        [Min(0.01f)] public float ImagePixelsPerUnit = 1;

        [Tooltip("The width of the frame that is part of the panel's image. Nothing is drawn on it")]
        [Min(0)] public float PanelFrame;

        [Header("Text")]
        [Tooltip("None uses the default font of TextMesh Pro")]
        public TMP_FontAsset Font;
        [Range(0.7f, 1.6f)] public float TextScale = 1;

        public Color Get(ThemeColor color)
        {
            switch (color)
            {
                case ThemeColor.Backdrop: return Backdrop;
                case ThemeColor.Panel: return Panel;
                case ThemeColor.Text: return Text;
                case ThemeColor.SoftText: return SoftText;
                case ThemeColor.Line: return Line;
                case ThemeColor.Fill: return Fill;
                case ThemeColor.Accent: return Accent;
                case ThemeColor.OnAccent: return OnAccent;
                case ThemeColor.Change: return Change;
                case ThemeColor.ChangeFill: return ChangeFill;
                case ThemeColor.Good: return Good;
                case ThemeColor.WarningFill: return WarningFill;
                case ThemeColor.WarningIcon: return WarningIcon;
                case ThemeColor.OnWarningIcon: return OnWarningIcon;
                default: throw new ArgumentOutOfRangeException(nameof(color));
            }
        }

        public Sprite Get(ThemeShape shape)
        {
            switch (shape)
            {
                case ThemeShape.Panel: return PanelImage;
                case ThemeShape.Button: return ButtonImage;
                case ThemeShape.ButtonOutline: return ButtonOutlineImage;
                case ThemeShape.Card: return CardImage;
                case ThemeShape.Badge: return BadgeImage;
                default: throw new ArgumentOutOfRangeException(nameof(shape));
            }
        }

        public Color GetPrayerColor(PrayerType prayer) => (int)prayer < PrayerColors.Length ? PrayerColors[(int)prayer] : Accent;
        public Color GetOnPrayerColor(PrayerType prayer) => (int)prayer < OnPrayerColors.Length ? OnPrayerColors[(int)prayer] : OnAccent;

        /// <summary>Gives everything under the object this look.</summary>
        public void Apply(GameObject root)
        {
            foreach (ThemedGraphic graphic in root.GetComponentsInChildren<ThemedGraphic>(true)) graphic.Apply(this);
            foreach (ThemedText text in root.GetComponentsInChildren<ThemedText>(true)) text.Apply(this);
        }
    }
}
