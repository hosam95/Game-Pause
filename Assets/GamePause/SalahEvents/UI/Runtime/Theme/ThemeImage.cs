using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>The ground of a button, card or badge. The text decides its size, never the theme's image.</summary>
    public sealed class ThemeImage : Image
    {
        public override float preferredWidth => -1;
        public override float preferredHeight => -1;
    }
}
