using TMPro;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>Takes the colour and font of a text from the theme.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ThemedText : MonoBehaviour
    {
        [SerializeField] private ThemeColor _color = ThemeColor.Text;
        [SerializeField] [Min(1)] private float _size = 16;

        public ThemeColor Color
        {
            get => _color;
            set => _color = value;
        }

        public float Size
        {
            get => _size;
            set => _size = value;
        }

        public void Apply(PrayerScreenTheme theme)
        {
            var text = GetComponent<TMP_Text>();
            TMP_FontAsset font = theme.Font != null ? theme.Font : TMP_Settings.defaultFontAsset;
            if (font != null && text.font != font) text.font = font;
            text.color = theme.Get(_color);
            text.fontSize = _size * theme.TextScale;
        }
    }
}
