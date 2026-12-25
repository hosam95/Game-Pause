using System;
using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>A piece of a screen, made from a prefab in <see cref="PrayerScreenParts"/>.</summary>
    public abstract class ScreenPart : MonoBehaviour
    {
        protected static void OnClick(Button button, Action action)
        {
            button.onClick.RemoveAllListeners(); // only those added by code
            if (action != null) button.onClick.AddListener(() => action());
        }

        /// <summary>Called after the theme was applied to everything under this part.</summary>
        internal virtual void OnThemed(PrayerScreenTheme theme) { }
    }
}
