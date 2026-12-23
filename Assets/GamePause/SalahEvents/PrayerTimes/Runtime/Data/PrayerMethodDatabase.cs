using System;
using System.Collections.Generic;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>The method file: every listed city with its method, the polar rules and the zone offsets.</summary>
    public sealed class PrayerMethodDatabase
    {
        public string Name { get; private set; }
        public string Version { get; private set; }
        public string License { get; private set; }
        public string Credit { get; private set; }
        public string TimeZoneDataVersion { get; private set; }
        public IReadOnlyList<PrayerCity> Cities { get; private set; }

        public static PrayerMethodDatabase Parse(string json) => throw new NotImplementedException();
        public PrayerCity FindCity(string id) => throw new NotImplementedException();
        public PrayerPlace PlaceOf(PrayerCity city) => throw new NotImplementedException();
        public PrayerPlace FindPlace(GeographicCoordinates coordinates, string country = null, string timeZoneName = null) => throw new NotImplementedException();
        public LocalClock FindClock(string timeZoneName) => throw new NotImplementedException();
        internal string DefaultPolarRule { get; private set; }
        internal PolarRule FindPolarRule(string name) => throw new NotImplementedException();
    }
}
