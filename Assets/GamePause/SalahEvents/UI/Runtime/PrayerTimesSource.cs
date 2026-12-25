using System;
using GamePause.Location;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Unity;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// Connects a <see cref="PrayerTimesModel"/> to the player's location, the clock and the saved settings.
    /// The package's screens make one by themselves; a screen of your own can call <see cref="FindOrCreate"/> too.
    /// </summary>
    [RequireComponent(typeof(PrayerPlaceSelector))]
    [DisallowMultipleComponent]
    public sealed class PrayerTimesSource : MonoBehaviour
    {
        /// <summary>Tests and demonstrations can show another day.</summary>
        internal static Func<DateTime> UtcNow = () => DateTime.UtcNow;

        private PrayerPlaceSelector _selector;
        private LocationManager _location;
        private PrayerTimesModel _model;
        private LocationFetchStatus _lastStatus;
        private bool _searching;

        /// <summary>Today's times and the player's changes. Changes are saved at once.</summary>
        public PrayerTimesModel Model
        {
            get
            {
                if (_model == null) Connect();
                return _model;
            }
        }

        /// <summary>The device is being asked where it is.</summary>
        public bool IsSearching => _location != null && _location.Status == LocationFetchStatus.Fetching;

        /// <summary>The last search that the player started found nothing.</summary>
        public bool SearchFailed { get; private set; }

        /// <summary>Raised when <see cref="IsSearching"/> or <see cref="SearchFailed"/> changes.</summary>
        public event Action SearchChanged;

        /// <summary>
        /// The source in the scene. Without one it is added to the scene's <see cref="PrayerPlaceSelector"/> or
        /// <see cref="LocationManager"/>, or to a new object with both.
        /// </summary>
        public static PrayerTimesSource FindOrCreate()
        {
            var source = FindFirstObjectByType<PrayerTimesSource>();
            if (source != null) return source;
            var selector = FindFirstObjectByType<PrayerPlaceSelector>();
            if (selector != null) return selector.gameObject.AddComponent<PrayerTimesSource>();
            var location = FindFirstObjectByType<LocationManager>();
            GameObject host = location != null ? location.gameObject : new GameObject("Prayer Times Source");
            return host.AddComponent<PrayerTimesSource>(); // brings the selector and the location manager
        }

        /// <summary>Asks the device where it is, also when a city was chosen before.</summary>
        public void FindLocation()
        {
            _searching = true;
            SearchFailed = false;
            _location.FetchLocation(true);
            CheckSearch();
        }

        /// <summary>The player says where they are. It stays until they choose again.</summary>
        public void ChooseCity(PrayerCity city)
        {
            if (city == null) throw new ArgumentNullException(nameof(city));
            _searching = false;
            SearchFailed = false;
            _location.StopFetching(); // a late answer would replace the player's choice
            _location.SetManualLocationCoordinates(city.Coordinates.Latitude, city.Coordinates.Longitude, PrayerTexts.CityName(city),
                city.Country, city.TimeZoneName, city.CountryCode);
        }

        private void Connect()
        {
            _selector = GetComponent<PrayerPlaceSelector>();
            _location = GetComponent<LocationManager>();
            _model = new PrayerTimesModel(_selector.Database, PrayerSettingsStore.Load());
            _model.SettingsChanged += PrayerSettingsStore.Save;
            _model.SetPlace(_selector.Current, UtcNow());
            _selector.Changed += ShowPlace;
        }

        private void Awake() => _ = Model;

        private void OnDestroy()
        {
            if (_selector != null) _selector.Changed -= ShowPlace;
        }

        private void ShowPlace(PrayerPlace place) => _model.SetPlace(place, UtcNow());

        private void Update()
        {
            _model.SetTime(UtcNow());
            CheckSearch();
        }

        private void CheckSearch()
        {
            LocationFetchStatus status = _location.Status;
            if (status == _lastStatus) return;
            _lastStatus = status;
            if (status != LocationFetchStatus.Fetching)
            {
                SearchFailed = _searching && status != LocationFetchStatus.Success;
                _searching = false;
            }
            SearchChanged?.Invoke();
        }
    }
}
