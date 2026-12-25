using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>The words of the package's screens. Duplicate the asset to translate them.</summary>
    [CreateAssetMenu(menuName = "Game Pause/Prayer Screen Texts", fileName = "Prayer Screen Texts")]
    public sealed class PrayerScreenTexts : ScriptableObject
    {
        [Tooltip("Mirrors the screens. TextMesh Pro does not join Arabic letters by itself: the texts must come joined, in display order.")]
        public bool RightToLeft;

        public PrayerTexts Texts = new PrayerTexts();
    }
}
