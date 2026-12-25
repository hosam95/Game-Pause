using System;

namespace GamePause.Location
{
    /// <summary>
    /// Represents geographical location data
    /// </summary>
    [Serializable]
    public struct LocationData
    {
        public double Latitude;
        public double Longitude;
        public string City;
        public string Country;

        /// <summary>ISO 3166 two-letter code. Empty when unknown: GPS gives no country.</summary>
        public string CountryCode;

        /// <summary>IANA name such as "Europe/Istanbul". Empty when unknown.</summary>
        public string Timezone;
        public bool IsValid;
        public bool IsManuallySet;
        public long LastUpdateTimestamp;

        public LocationData(double latitude, double longitude, string city = "", string country = "", string timezone = "", bool isManual = false, string countryCode = "")
        {
            Latitude = latitude;
            Longitude = longitude;
            City = city;
            Country = country;
            CountryCode = countryCode;
            Timezone = timezone;
            IsValid = true;
            IsManuallySet = isManual;
            LastUpdateTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public static LocationData Invalid => new LocationData
        {
            Latitude = 0,
            Longitude = 0,
            City = "",
            Country = "",
            CountryCode = "",
            Timezone = "",
            IsValid = false,
            IsManuallySet = false,
            LastUpdateTimestamp = 0
        };

        public DateTime LastUpdateDateTime => DateTimeOffset.FromUnixTimeSeconds(LastUpdateTimestamp).LocalDateTime;

        public override string ToString()
        {
            if (!IsValid)
                return "Invalid Location";

            string source = IsManuallySet ? "(Manual)" : "(Auto)";
            return $"Location {source}: {City}, {Country}\nCoordinates: ({Latitude:F4}, {Longitude:F4})\nTimezone: {Timezone}\nLast Update: {LastUpdateDateTime:g}";
        }
    }
}
