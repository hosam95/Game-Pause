using System.IO;
using GamePause.SalahEvents.PrayerTimes.Data;
using UnityEngine;

namespace GamePause.SalahEvents.PrayerTimes.Unity
{
    /// <summary>
    /// Loads the method file that the package brings.
    /// </summary>
    public static class PrayerMethodFile
    {
        private const string BundledResource = "GamePause/world-prayer-methods";

        /// <summary>Reads and parses the file on every call, so keep the result.</summary>
        public static PrayerMethodDatabase Load()
        {
            var bundled = Resources.Load<TextAsset>(BundledResource);
            if (bundled == null) throw new FileNotFoundException($"The package has no resource \"{BundledResource}\".");
            PrayerMethodDatabase database = PrayerMethodDatabase.Parse(bundled.text);
            Resources.UnloadAsset(bundled);
            return database;
        }
    }
}
