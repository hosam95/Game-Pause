using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Json;
using GamePause.SalahEvents.PrayerTimes.Validation;

namespace GamePause.SalahEvents.PrayerTimes.Data
{
    /// <summary>
    /// The method file: every listed city with its method, the polar rules and the zone offsets.
    /// Tools/build_method_data.py writes the file and explains its format.
    /// </summary>
    public sealed class PrayerMethodDatabase
    {
        private const int SupportedFormat = 1;

        /// <summary>
        /// Up to this distance a player gets the city's own coordinates: the mosques of one city follow one timetable.
        /// The figure is this project's choice, not the dataset's.
        /// </summary>
        private const double SameTimetableKm = 30;

        /// <summary>
        /// If no city of a time zone is this near, the zone is not the player's: a phone that keeps its home time abroad.
        /// The figure is this project's choice.
        /// </summary>
        private const double SameZoneKm = 1000;

        private readonly Dictionary<string, PrayerCity> _citiesById = new Dictionary<string, PrayerCity>(StringComparer.Ordinal);
        private readonly Dictionary<string, LocalClock> _clocks = new Dictionary<string, LocalClock>(StringComparer.Ordinal);
        private readonly Dictionary<string, PolarRule> _polarRules = new Dictionary<string, PolarRule>(StringComparer.Ordinal);

        /// <summary>Name of the dataset.</summary>
        public string Name { get; private set; }

        /// <summary>Version of the dataset, such as "1.0.1".</summary>
        public string Version { get; private set; }

        public string License { get; private set; }

        /// <summary>The attribution that the license asks for. Show it where users can find it.</summary>
        public string Credit { get; private set; }

        /// <summary>The IANA release behind the zone offsets, such as "2026.5".</summary>
        public string TimeZoneDataVersion { get; private set; }

        public IReadOnlyList<PrayerCity> Cities { get; private set; }

        /// <summary>Name of the polar rule for methods that name none.</summary>
        internal string DefaultPolarRule { get; private set; }

        private PrayerMethodDatabase()
        {
        }

        /// <summary>Reads the whole file, so that a broken one fails here and not during play.</summary>
        /// <exception cref="ArgumentNullException">Thrown when the text is null.</exception>
        /// <exception cref="FormatException">Thrown when the text is not a complete method file of a known format.</exception>
        public static PrayerMethodDatabase Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            try
            {
                var database = new PrayerMethodDatabase();
                database.Read(JsonText.ParseObject(json));
                return database;
            }
            catch (Exception e) when (e is InvalidCastException || e is KeyNotFoundException || e is IndexOutOfRangeException ||
                                      e is ArgumentException || e is OverflowException || e is NullReferenceException)
            {
                throw new FormatException("The prayer method file is damaged: " + e.Message, e);
            }
        }

        /// <param name="id">Such as "TR/istanbul".</param>
        /// <returns>Null when the file has no such city.</returns>
        public PrayerCity FindCity(string id) => id != null && _citiesById.TryGetValue(id, out PrayerCity city) ? city : null;

        /// <summary>The city itself as the place.</summary>
        public PrayerPlace PlaceOf(PrayerCity city)
        {
            if (city == null) throw new ArgumentNullException(nameof(city));
            return new PrayerPlace(city, city.Coordinates, FindClock(city.TimeZoneName));
        }

        /// <summary>Finds the city whose method applies at a location: the nearest of the country, else of the time zone, else of all.</summary>
        /// <param name="countryCode">ISO two-letter code. May be null.</param>
        /// <param name="timeZoneName">IANA name of the player's zone. May be null.</param>
        /// <returns>Null when the coordinates are not on the globe.</returns>
        public PrayerPlace FindPlace(GeographicCoordinates coordinates, string countryCode = null, string timeZoneName = null)
        {
            if (!new CoordinatesValidator().Validate(coordinates).IsValid) return null;

            LocalClock clock = FindClock(timeZoneName);
            PrayerCity inZone = Nearest(coordinates, x => x.TimeZoneName == timeZoneName, out double zoneKm);
            if (inZone != null && zoneKm > SameZoneKm)
            {
                inZone = null;
                clock = null;
            }

            PlaceMatch match = PlaceMatch.SameCountry;
            PrayerCity city = Nearest(coordinates, x => string.Equals(x.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase), out double km);
            if (city == null)
            {
                match = PlaceMatch.SameTimeZone;
                city = inZone;
                km = zoneKm;
            }
            if (city == null)
            {
                match = PlaceMatch.NearestAnywhere;
                city = Nearest(coordinates, x => true, out km);
            }
            return new PrayerPlace(city, km <= SameTimetableKm ? city.Coordinates : coordinates,
                clock ?? FindClock(city.TimeZoneName), match, km);
        }

        /// <returns>Null, and an infinite distance, when no city fits.</returns>
        private PrayerCity Nearest(GeographicCoordinates from, Predicate<PrayerCity> fits, out double km)
        {
            PrayerCity nearest = null;
            km = double.PositiveInfinity;
            foreach (PrayerCity city in Cities)
            {
                if (!fits(city)) continue;
                double distance = DistanceKm(from, city.Coordinates);
                if (distance >= km) continue;
                nearest = city;
                km = distance;
            }
            return nearest;
        }

        /// <param name="timeZoneName">IANA name such as "Europe/Istanbul".</param>
        /// <returns>Null when the file does not know the zone.</returns>
        public LocalClock FindClock(string timeZoneName)
        {
            return timeZoneName != null && _clocks.TryGetValue(timeZoneName, out LocalClock clock) ? clock : null;
        }

        /// <returns>Null when the file has no rule of that name.</returns>
        internal PolarRule FindPolarRule(string name) => name != null && _polarRules.TryGetValue(name, out PolarRule rule) ? rule : null;

        private void Read(JsonObject file)
        {
            double format = file.Number("format") ?? throw Missing("format");
            if (format > SupportedFormat)
            {
                throw new FormatException($"The prayer method file has the newer format {format.ToString(CultureInfo.InvariantCulture)}; " +
                                          $"this version of the game reads format {SupportedFormat}.");
            }
            if (format != SupportedFormat) throw new FormatException("The prayer method file has an unknown format.");

            Name = RequiredText(file, "name");
            Version = RequiredText(file, "version");
            License = RequiredText(file, "license");
            Credit = RequiredText(file, "credit");
            TimeZoneDataVersion = RequiredText(file, "tzdata");
            ReadPolarRules(file);
            ReadCities(file, ReadZones(file), file.Object("countries") ?? throw Missing("countries"));
        }

        private void ReadPolarRules(JsonObject file)
        {
            JsonObject rules = file.Object("polar_rules") ?? throw Missing("polar_rules");
            foreach (string name in rules.Keys)
            {
                _polarRules.Add(name, PolarRule.Read(rules.Object(name)));
            }
            DefaultPolarRule = RequiredText(file, "polar_default");
            if (!_polarRules.ContainsKey(DefaultPolarRule)) throw new FormatException($"Unknown polar rule: \"{DefaultPolarRule}\".");
        }

        private LocalClock[] ReadZones(JsonObject file)
        {
            var patterns = new List<(DateTime[] From, double[] Minutes)>();
            foreach (List<object> row in RequiredList(file, "zone_patterns"))
            {
                if (row.Count == 0 || row.Count % 2 != 0) throw new FormatException("A zone pattern is incomplete.");
                var from = new DateTime[row.Count / 2];
                var minutes = new double[from.Length];
                for (int i = 0; i < from.Length; i++)
                {
                    from[i] = DateTime.ParseExact((string)row[2 * i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    minutes[i] = (double)row[2 * i + 1];
                    if (i > 0 && from[i] <= from[i - 1]) throw new FormatException("The dates of a zone pattern are out of order.");
                }
                patterns.Add((from, minutes));
            }

            var clocks = new List<LocalClock>();
            foreach (List<object> row in RequiredList(file, "zones"))
            {
                var name = (string)row[0];
                (DateTime[] from, double[] minutes) = patterns[Index(row[1])];
                LocalClock clock = LocalClock.FromTable(name, from, minutes);
                clocks.Add(clock);
                _clocks.Add(name, clock);
            }
            return clocks.ToArray();
        }

        private void ReadCities(JsonObject file, LocalClock[] clocks, JsonObject countries)
        {
            List<PrayerMethod> methods = RequiredList(file, "methods").ConvertAll(x => PrayerMethod.Read((JsonObject)x));
            foreach (PrayerMethod method in methods)
            {
                if (method.Polar != null && method.Polar != PolarRule.Source && !_polarRules.ContainsKey(method.Polar))
                {
                    throw new FormatException($"Unknown polar rule: \"{method.Polar}\".");
                }
            }
            List<MethodBasis> bases = RequiredList(file, "bases").ConvertAll(x => PrayerMethod.Choose((string)x, "basis",
                ("model", MethodBasis.OwnSource), ("stated", MethodBasis.Stated),
                ("country", MethodBasis.SameCountry), ("convention", MethodBasis.Convention)));
            List<string> sources = RequiredList(file, "sources").ConvertAll(x => (string)((List<object>)x)[1]);
            List<string[]> assumed = RequiredList(file, "assumed").ConvertAll(x => ((List<object>)x).Cast<string>().ToArray());
            var validator = new CoordinatesValidator();

            var cities = new List<PrayerCity>();
            foreach (List<object> row in RequiredList(file, "cities"))
            {
                var id = (string)row[0];
                string code = id.Substring(0, id.IndexOf('/'));
                PrayerMethod method = methods[Index(row[5])];
                var elevation = (double)row[9];
                if (elevation != 0)
                {
                    method = method.Copy();
                    method.ElevationMeters = elevation;
                }
                var city = new PrayerCity
                {
                    Id = id,
                    Name = (string)row[1],
                    CountryCode = code,
                    Country = RequiredText(countries, code),
                    Coordinates = new GeographicCoordinates((double)row[2], (double)row[3]),
                    TimeZoneName = clocks[Index(row[4])].Name,
                    Method = method,
                    Basis = bases[Index(row[6])],
                    SourceName = sources[Index(row[7])],
                    Assumed = assumed[Index(row[8])]
                };
                if (!validator.Validate(city.Coordinates).IsValid) throw new FormatException($"{id} is not on the globe.");
                cities.Add(city);
                _citiesById.Add(id, city);
            }
            if (cities.Count == 0) throw new FormatException("The prayer method file has no cities.");
            Cities = cities.AsReadOnly();
        }

        /// <summary>Great-circle distance (haversine formula).</summary>
        private static double DistanceKm(GeographicCoordinates a, GeographicCoordinates b)
        {
            const double radians = Math.PI / 180, earthDiameterKm = 12742;
            double sinLatitude = Math.Sin((b.Latitude - a.Latitude) * radians / 2);
            double sinLongitude = Math.Sin((b.Longitude - a.Longitude) * radians / 2);
            double h = sinLatitude * sinLatitude +
                       Math.Cos(a.Latitude * radians) * Math.Cos(b.Latitude * radians) * sinLongitude * sinLongitude;
            return earthDiameterKm * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        }

        private static int Index(object value)
        {
            var number = (double)value;
            int index = checked((int)number);
            return index == number ? index : throw new FormatException("An index is not a whole number.");
        }

        private static string RequiredText(JsonObject file, string key) => file.Text(key) ?? throw Missing(key);

        private static List<object> RequiredList(JsonObject file, string key) => file.List(key) ?? throw Missing(key);

        private static FormatException Missing(string key) => new FormatException($"The prayer method file has no \"{key}\".");
    }
}
