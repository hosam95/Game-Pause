using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>Takes the colour and image of an <see cref="Image"/> from the theme.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class ThemedGraphic : MonoBehaviour
    {
        [SerializeField] private ThemeColor _color;
        [SerializeField] private ThemeShape _shape;

        public ThemeColor Color
        {
            get => _color;
            set => _color = value;
        }

        public ThemeShape Shape
        {
            get => _shape;
            set => _shape = value;
        }

        public void Apply(PrayerScreenTheme theme)
        {
            var image = GetComponent<Image>();
            image.color = theme.Get(_color);
            if (_shape == ThemeShape.Own) return;
            image.sprite = theme.Get(_shape);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = theme.ImagePixelsPerUnit;
            if (_shape == ThemeShape.ButtonOutline && image.sprite == null) image.color = UnityEngine.Color.clear; // still takes clicks, but does not hide the text
        }
    }
}
