using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GamePause.Location;
using GamePause.SalahEvents.PrayerTimes;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GamePause.SalahEvents.Tests
{
    /// <summary>Edit mode does not call OnEnable, so the tests do.</summary>
    [TestFixture]
    public class PrayerPlaceSelectorTests
    {
        private GameObject _object;
        private LocationManager _location;
        private PrayerPlaceSelector _selector;
        private List<PrayerPlace> _changes;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Selector");
            _selector = _object.AddComponent<PrayerPlaceSelector>();
            _location = _object.GetComponent<LocationManager>();
            _location.PersistenceSettings.EnablePersistence = false; // the developer's own saved location stays as it is
            _location.Initialize();
            _changes = new List<PrayerPlace>();
            _selector.Changed += _changes.Add;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_object);

        [Test]
        public void UnknownLocation_SelectsNothing()
        {
            _selector.OnEnable();

            Assert.IsNull(_selector.Current);
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void FirstFix_SelectsTheCityWithItsSource()
        {
            _selector.OnEnable();
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");

            Assert.AreEqual("TR/istanbul", _selector.Current.City.Id);
            Assert.AreEqual(PlaceMatch.SameCountry, _selector.Current.Match);
            Assert.AreEqual(MethodBasis.OwnSource, _selector.Current.City.Basis);
            Assert.IsNotEmpty(_selector.Current.City.SourceName);
            Assert.Less(_selector.Current.DistanceKm, 30);
            CollectionAssert.AreEqual(new[] { _selector.Current }, _changes);
        }

        [Test]
        public void LocationKnownBeforeTheSelector_IsUsed()
        {
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");
            _selector.OnEnable();

            Assert.AreEqual("TR/istanbul", _selector.Current.City.Id);
        }

        [Test]
        public void Travel_SwitchesAtOnce()
        {
            _selector.OnEnable();
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");
            GoTo(30.0444, 31.2357, "EG", "Africa/Cairo");

            Assert.AreEqual("EG/al-qahirah-cairo", _selector.Current.City.Id);
            Assert.AreEqual("Africa/Cairo", _selector.Current.Clock.Name);
            Assert.AreEqual(2, _changes.Count);
        }

        [Test]
        public void JitterAndMovesInsideACity_ChangeNothing()
        {
            _selector.OnEnable();
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");
            GoTo(41.0203, 28.9502, "TR", "Europe/Istanbul");
            GoTo(41.06, 28.99, "TR", "Europe/Istanbul");

            Assert.AreEqual(1, _changes.Count);
        }

        [TestCase("US", "", "US/san-diego", PlaceMatch.SameCountry)]
        [TestCase("MX", "", "MX/tijuana", PlaceMatch.SameCountry)]
        [TestCase("", "America/Los_Angeles", "US/san-diego", PlaceMatch.SameTimeZone)]
        [TestCase("??", "", "MX/tijuana", PlaceMatch.NearestAnywhere)]
        public void SanYsidroAndTijuana_FollowTheCountry(string country, string zone, string id, PlaceMatch match)
        {
            _selector.OnEnable();
            GoTo(32.552, -117.043, country, zone);

            Assert.AreEqual(id, _selector.Current.City.Id);
            Assert.AreEqual(match, _selector.Current.Match);
        }

        [Test]
        public void InvalidLocation_ClearsTheSelection()
        {
            _selector.OnEnable();
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");
            LogAssert.Expect(LogType.Warning, new Regex("not on the globe"));
            GoTo(95, 28.95, "TR", "Europe/Istanbul");

            Assert.IsNull(_selector.Current);
            Assert.AreEqual(2, _changes.Count);
            Assert.IsNull(_changes[1]);
        }

        [Test]
        public void Disabled_FollowsNothingAndCatchesUpWhenEnabled()
        {
            _selector.OnEnable();
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");
            _selector.OnDisable();
            GoTo(30.0444, 31.2357, "EG", "Africa/Cairo");
            Assert.AreEqual("TR/istanbul", _selector.Current.City.Id);

            _selector.OnEnable();
            Assert.AreEqual("EG/al-qahirah-cairo", _selector.Current.City.Id);
        }

        [Test]
        public void ManualSettings_StayInUseAfterAMove()
        {
            var date = new DateTime(2027, 6, 1);
            var byCity = new CityPrayerCalculator(_selector.Database, new PrayerSettings { MethodCityId = "TR/istanbul" });
            var byPreset = new CityPrayerCalculator(_selector.Database, new PrayerSettings { Preset = CalculationMethod.Karachi });
            var automatic = new CityPrayerCalculator(_selector.Database);
            _selector.OnEnable();
            GoTo(41.02, 28.95, "TR", "Europe/Istanbul");
            GoTo(30.0444, 31.2357, "EG", "Africa/Cairo");

            PrayerPlace cairo = _selector.Current;
            PrayerPlace cairoByIstanbul = new PrayerPlace(_selector.Database.FindCity("TR/istanbul"), cairo.Coordinates, cairo.Clock);

            Assert.AreEqual(automatic.Calculate(date, cairoByIstanbul).Start.Fajr, byCity.Calculate(date, cairo).Start.Fajr);
            Assert.AreNotEqual(automatic.Calculate(date, cairo).Start.Fajr, byCity.Calculate(date, cairo).Start.Fajr);
            Assert.AreNotEqual(automatic.Calculate(date, cairo).Start.Fajr, byPreset.Calculate(date, cairo).Start.Fajr);
        }

        private void GoTo(double latitude, double longitude, string countryCode, string timezone) =>
            _location.SetManualLocationCoordinates(latitude, longitude, "", "", timezone, countryCode);
    }
}
