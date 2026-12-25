using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GamePause.Location.Tests
{
    [TestFixture]
    public class LocationChangedTests
    {
        private const string SavedLocationKey = "GamePause_LocationData";

        private GameObject _object;
        private LocationManager _manager;
        private List<LocationData> _raised;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Location");
            _manager = _object.AddComponent<LocationManager>();
            _manager.PersistenceSettings.EnablePersistence = false; // the developer's own saved location stays as it is
            _raised = new List<LocationData>();
            _manager.LocationChanged += _raised.Add;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_object);

        [Test]
        public void FirstLocation_IsRaisedOnce()
        {
            _manager.Initialize();
            Set(41.0082, 28.9784, "TR", "Europe/Istanbul");
            Set(41.0082, 28.9784, "TR", "Europe/Istanbul");

            Assert.AreEqual(1, _raised.Count);
            Assert.AreEqual("TR", _raised[0].CountryCode);
            Assert.AreEqual(41.0082, _manager.CurrentLocation.Latitude);
        }

        [Test]
        public void Jitter_IsNotRaisedButASlowMoveIs()
        {
            _manager.Initialize();
            Set(60, 25, "FI", "Europe/Helsinki");
            Set(60.005, 25.01, "FI", "Europe/Helsinki");
            Assert.AreEqual(1, _raised.Count);

            Set(60.0099, 25, "FI", "Europe/Helsinki");
            Assert.AreEqual(1, _raised.Count);

            Set(60.0101, 25, "FI", "Europe/Helsinki"); // small steps add up: measured from the last raised location
            Assert.AreEqual(2, _raised.Count);
        }

        [Test]
        public void AnotherCountryOrZoneAtTheSamePoint_IsRaised()
        {
            _manager.Initialize();
            Set(32.552, -117.043, "", "");
            Set(32.552, -117.043, "", "America/Los_Angeles");
            Set(32.552, -117.043, "US", "America/Los_Angeles");

            Assert.AreEqual(3, _raised.Count);
        }

        [Test]
        public void CityFromTheList_HasItsCountryCode()
        {
            _manager.Initialize();
            _manager.SetManualLocation("Egypt", "Cairo");

            Assert.AreEqual("EG", _raised[0].CountryCode);
        }

        [Test]
        public void ManualCoordinatesWithoutZone_DoNotGetTheDevicesZone()
        {
            _manager.Initialize();
            _manager.SetManualLocationCoordinates(21.4225, 39.8262);

            Assert.AreEqual("", _raised[0].Timezone);
        }

        [Test]
        public void SavedLocation_IsRaisedOnStart()
        {
            string saved = PlayerPrefs.GetString(SavedLocationKey, null);
            bool hadSaved = PlayerPrefs.HasKey(SavedLocationKey);
            try
            {
                LocationPersistence.SaveLocation(new LocationData(30.0444, 31.2357, "Cairo", "Egypt", "Africa/Cairo", false, "EG"));
                _manager.PersistenceSettings.EnablePersistence = true;
                _manager.PersistenceSettings.EnableRateLimiting = true; // the location is fresh, so nothing goes to the network

                typeof(LocationManager).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_manager, null);

                Assert.AreEqual(1, _raised.Count);
                Assert.AreEqual("EG", _raised[0].CountryCode);
            }
            finally
            {
                if (hadSaved) PlayerPrefs.SetString(SavedLocationKey, saved);
                else PlayerPrefs.DeleteKey(SavedLocationKey);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void SavedManualLocation_IsNotReplacedOnStart()
        {
            string saved = PlayerPrefs.GetString(SavedLocationKey, null);
            bool hadSaved = PlayerPrefs.HasKey(SavedLocationKey);
            try
            {
                LocationPersistence.SaveLocation(new LocationData(30.0444, 31.2357, "Cairo", "Egypt", "Africa/Cairo", true, "EG"));
                _manager.PersistenceSettings.EnablePersistence = true;

                typeof(LocationManager).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_manager, null);

                Assert.AreEqual(LocationFetchStatus.LoadedFromCache, _manager.Status); // a new search would be "Fetching"
                Assert.AreEqual("EG", _manager.CurrentLocation.CountryCode);
            }
            finally
            {
                if (hadSaved) PlayerPrefs.SetString(SavedLocationKey, saved);
                else PlayerPrefs.DeleteKey(SavedLocationKey);
                PlayerPrefs.Save();
            }
        }

        private void Set(double latitude, double longitude, string countryCode, string timezone) =>
            _manager.SetManualLocationCoordinates(latitude, longitude, "", "", timezone, countryCode);
    }
}
