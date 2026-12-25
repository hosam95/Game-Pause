using System;
using System.Runtime.CompilerServices;
using GamePause.Location;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Unity;
using UnityEngine;

[assembly: InternalsVisibleTo("GamePause.SalahEvents.Tests")]

namespace GamePause.SalahEvents
{
    /// <summary>
    /// Keeps the listed city whose prayer-time method applies where the player is. Add it next to the <see cref="LocationManager"/>.
    /// What the user chose by hand stays in <see cref="PrayerSettings"/>, which this class never touches.
    /// </summary>
    [RequireComponent(typeof(LocationManager))]
    public sealed class PrayerPlaceSelector : MonoBehaviour
    {
        private PrayerMethodDatabase _database;
        private LocationManager _location;

        /// <summary>The method file, loaded once.</summary>
        public PrayerMethodDatabase Database => _database ??= PrayerMethodFile.Load();

        /// <summary>The selected city, how it was matched and its distance. Null while the location is unknown or invalid.</summary>
        public PrayerPlace Current { get; private set; }

        /// <summary>
        /// Raised with the new <see cref="Current"/>, which may be null, when prayer times may differ: another city, another
        /// clock, or a move far from any listed city. Compare <see cref="PrayerPlace.City"/> to tell whether the method changed.
        /// Whoever subscribes later must also read <see cref="Current"/>.
        /// </summary>
        public event Action<PrayerPlace> Changed;

        internal void OnEnable()
        {
            _location = GetComponent<LocationManager>();
            _location.LocationChanged += Select;
            Select(_location.CurrentLocation);
        }

        internal void OnDisable()
        {
            _location.LocationChanged -= Select;
        }

        private void Select(LocationData location)
        {
            PrayerPlace place = null;
            if (location.IsValid)
            {
                place = Database.FindPlace(new GeographicCoordinates(location.Latitude, location.Longitude),
                    location.CountryCode, location.Timezone);
                if (place == null) Debug.LogWarning($"[{nameof(PrayerPlaceSelector)}] No prayer-time method: the location is not on the globe.");
            }

            bool same = IsSame(place, Current);
            Current = place;
            if (!same) Changed?.Invoke(place);
        }

        private static bool IsSame(PrayerPlace a, PrayerPlace b)
        {
            if (a == null || b == null) return a == b;
            return a.City == b.City && a.Match == b.Match && a.Clock == b.Clock && a.Coordinates == b.Coordinates;
        }
    }
}
