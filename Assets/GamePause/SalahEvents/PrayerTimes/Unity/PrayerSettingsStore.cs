using System;
using GamePause.SalahEvents.PrayerTimes.Data;
using UnityEngine;

namespace GamePause.SalahEvents.PrayerTimes.Unity
{
    /// <summary>
    /// Keeps the user's prayer settings between sessions
    /// </summary>
    public static class PrayerSettingsStore
    {
        private const string PRAYER_SETTINGS_KEY = "GamePause_PrayerSettings";

        public static void Save(PrayerSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            PlayerPrefs.SetString(PRAYER_SETTINGS_KEY, settings.ToJson());
            PlayerPrefs.Save();
        }

        /// <summary>The saved settings, or the defaults when there are none or they cannot be read.</summary>
        public static PrayerSettings Load()
        {
            if (!PlayerPrefs.HasKey(PRAYER_SETTINGS_KEY)) return new PrayerSettings();
            try
            {
                return PrayerSettings.FromJson(PlayerPrefs.GetString(PRAYER_SETTINGS_KEY));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"The saved prayer settings cannot be read, so the defaults are used. {e.Message}");
                return new PrayerSettings();
            }
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(PRAYER_SETTINGS_KEY);
            PlayerPrefs.Save();
        }
    }
}
