using System;
using System.Collections.Generic;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>How sure the dataset is that a city's mosques follow its method.</summary>
    public enum MethodBasis
    {
        /// <summary>The city's own best source, checked against that source's timetable.</summary>
        OwnSource,

        /// <summary>Values stated for the city, not checked against a timetable.</summary>
        Stated,

        /// <summary>Another source of the same country.</summary>
        SameCountry,

        /// <summary>A regional convention: no evidence of what local mosques do. Show it to the user as unverified.</summary>
        Convention
    }

    /// <summary>A city of the method file.</summary>
    public sealed class PrayerCity
    {
        /// <summary>Country code and name, such as "TR/istanbul".</summary>
        public string Id { get; internal set; }
        public string Name { get; internal set; }

        /// <summary>ISO 3166 two-letter code.</summary>
        public string CountryCode { get; internal set; }
        public string Country { get; internal set; }
        public GeographicCoordinates Coordinates { get; internal set; }

        /// <summary>IANA name, such as "Europe/Istanbul".</summary>
        public string TimeZoneName { get; internal set; }

        public MethodBasis Basis { get; internal set; }

        /// <summary>Who the method comes from, or why a convention was chosen. May be null.</summary>
        public string SourceName { get; internal set; }

        /// <summary>Values that no source states for this city: "fajr", "isha", "asr_school", "high_latitude".</summary>
        public IReadOnlyList<string> Assumed { get; internal set; } = Array.Empty<string>();

        /// <summary>The city's own timetable gives the times on days without sunrise or sunset, not a rule.</summary>
        public bool HasOwnPolarTimetable => Method.Polar == PolarRule.Source;

        /// <summary>The city's method, with its height.</summary>
        internal PrayerMethod Method { get; set; }

        public override string ToString() => $"{Name}, {Country}";
    }

    /// <summary>How a place found its city.</summary>
    public enum PlaceMatch
    {
        /// <summary>The nearest listed city of the player's country.</summary>
        SameCountry,

        /// <summary>The country is unknown or has no listed city: the nearest city in the player's time zone.</summary>
        SameTimeZone,

        /// <summary>The time zone did not help either: the nearest city anywhere. The method may be another country's.</summary>
        NearestAnywhere
    }

    /// <summary>Where to calculate, and whose method to use there.</summary>
    public sealed class PrayerPlace
    {
        /// <summary>The listed city whose method applies.</summary>
        public PrayerCity City { get; }

        public GeographicCoordinates Coordinates { get; }
        public LocalClock Clock { get; }
        public PlaceMatch Match { get; }

        /// <summary>From the player to the city's listed point. Far away, the method is only an estimate.</summary>
        public double DistanceKm { get; }

        public PrayerPlace(PrayerCity city, GeographicCoordinates coordinates, LocalClock clock,
            PlaceMatch match = PlaceMatch.SameCountry, double distanceKm = 0)
        {
            City = city ?? throw new ArgumentNullException(nameof(city));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Coordinates = coordinates;
            Match = match;
            DistanceKm = distanceKm;
        }
    }
}
