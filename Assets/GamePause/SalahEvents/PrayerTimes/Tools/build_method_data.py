"""Build the compact prayer-method file of the package from a World Prayer Methods release.

    python build_method_data.py <world-prayer-methods-X.Y.Z.json> [output.json]

The release has 1,537 cities with all their evidence. The calculator only needs what changes a time, so cities that
share every value and rule share one method. Nothing is rounded or interpreted here; tests compare the result with the
dataset's own Python code (build_reference.py). Needs Python 3.9+ and an up-to-date `tzdata` package.

The file is JSON with one city, method or zone pattern per line, so a new release gives a readable diff.
  methods    parameters, high_latitude, adhan and polar, named as in the release (meta.event_method explains them)
  cities     [id, name, lat, lon, zone, method, basis, source, assumed, elevation_m]; numbers index the lists above them
  countries  {iso2: [names]}; the release's name first, then other names in common use
  zones      {name: pattern}; zone_patterns are ["first date", minutes from UTC at noon, ...] in turn
"""
import datetime
import json
import os
import sys
import zoneinfo

FORMAT = 1
ZONES_FROM, ZONES_TO = datetime.date(2020, 1, 1), datetime.date(2045, 12, 31)
DEFAULT_OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Unity", "Resources", "GamePause",
                           "world-prayer-methods.json")

# Names in common use (geolocation services, older spellings) for countries that the UN list names formally
ALIASES = {
    "BN": ["Brunei"], "BO": ["Bolivia"], "BQ": ["Caribbean Netherlands", "Bonaire"], "BS": ["The Bahamas"], "CD": ["DR Congo", "Congo, The Democratic Republic of the", "Congo (Kinshasa)"],
    "CG": ["Republic of the Congo", "Congo Republic", "Congo (Brazzaville)"], "CI": ["Ivory Coast"], "CV": ["Cape Verde"],
    "CZ": ["Czech Republic"], "FK": ["Falkland Islands"], "FM": ["Micronesia", "Federated States of Micronesia"],
    "GB": ["UK", "Great Britain"], "GM": ["The Gambia"], "HK": ["Hong Kong"], "IR": ["Iran"], "KP": ["North Korea"],
    "KR": ["South Korea", "Korea"], "LA": ["Laos"], "MD": ["Moldova"], "MF": ["Saint Martin"], "MK": ["Macedonia"],
    "MM": ["Burma"], "MO": ["Macao", "Macau"], "PS": ["Palestine", "Palestinian Territory", "Palestinian Territories"], "RU": ["Russia"],
    "SH": ["Saint Helena, Ascension and Tristan da Cunha"], "ST": ["São Tomé and Príncipe"], "SX": ["Sint Maarten"], "SY": ["Syria"],
    "SZ": ["Swaziland"], "TL": ["East Timor"], "TR": ["Turkey"], "TW": ["Taiwan"], "TZ": ["Tanzania"],
    "US": ["United States", "USA"], "VA": ["Vatican City", "Vatican"], "VE": ["Venezuela"], "VI": ["U.S. Virgin Islands"],
    "VN": ["Vietnam"], "WF": ["Wallis and Futuna"], "XK": ["Kosovo"], "NL": ["The Netherlands"],
}

num = lambda v: int(v) if isinstance(v, float) and v == int(v) else v
dump = lambda v: json.dumps(v, ensure_ascii=False, separators=(",", ":"))


def parameters(p):
    keep = ("fajr_angle", "isha_angle", "isha_interval_min", "maghrib_angle", "asr_school", "rounding", "sun_epoch",
            "horizon", "formula")
    defaults = {"rounding": "nearest", "sun_epoch": "event", "horizon": "sea_level"}
    known = set(keep) | {"offsets_min", "seasonal", "elevation_m", "high_latitude"}
    if set(p) - known:
        raise SystemExit(f"unknown parameters, the calculator may need them: {sorted(set(p) - known)}")
    out = {k: num(p[k]) for k in keep if p.get(k) is not None and p[k] != defaults.get(k)}
    offsets = {k: num(v) for k, v in sorted((p.get("offsets_min") or {}).items()) if v}
    if offsets:
        out["offsets_min"] = offsets
    ramadan = [s for s in p.get("seasonal") or [] if "ramadan" in (s.get("name") or "").lower()]
    if ramadan:                                     # the only season that counts (events.py, _ramadan)
        out["ramadan"] = [{k: s[k] for k in ("isha_interval_min", "offset_min") if s.get(k)} for s in ramadan]
    return out


def night_rules(h):
    if not h:
        return None
    out = {k: {x: num(y) for x, y in h[k].items() if x in ("rule", "value", "angle", "offset_min") and y is not None and (x != "offset_min" or y)}
           for k in ("fajr", "isha") if k in h}
    if "below_lat" in h:
        out["below_lat"] = dict(night_rules(h["below_lat"]), lat=h["below_lat"]["lat"])
    return out


def zones():
    """Noon offsets of every zone by date. Bundled because Unity finds no IANA names on Windows and because devices
    with old data are an hour off where a country changed its rules (western Canada, 2026)."""
    names, patterns = {}, {}
    for name in sorted(zoneinfo.available_timezones()):
        if name.startswith(("posix", "right", "SystemV")) or name in ("localtime", "Factory"):
            continue
        z, day, last, row = zoneinfo.ZoneInfo(name), ZONES_FROM, None, []
        while day <= ZONES_TO:
            m = round(z.utcoffset(datetime.datetime(day.year, day.month, day.day, 12)).total_seconds() / 60)
            if m != last:
                row += [day.isoformat(), m]
                last = m
            day += datetime.timedelta(1)
        names[name] = patterns.setdefault(tuple(row), len(patterns))
    return names, [list(p) for p in patterns]


def index(table, key):
    return table.setdefault(key, len(table))


def main(argv):
    if not argv:
        raise SystemExit(__doc__)
    with open(argv[0], encoding="utf-8") as f:
        release = json.load(f)
    meta = release["meta"]
    zone_names, patterns = zones()
    methods, sources, assumed, bases, countries, cities = {}, {}, {}, {}, {}, []
    zone_index = {z: i for i, z in enumerate(zone_names)}
    for c in release["cities"]:
        m = c["event_method"]
        method = {"parameters": parameters(m["parameters"]), "high_latitude": night_rules(m["high_latitude"]),
                  "adhan": {k: v for k, v in m["adhan"].items() if v}, "polar": m["polar"]}
        method = {k: v for k, v in method.items() if v}
        countries.setdefault(c["iso2"], [c["country"]] + ALIASES.get(c["iso2"], []))
        assert c["city_id"].startswith(c["iso2"] + "/")
        cities.append([c["city_id"], c["city"], c["lat"], c["lon"], zone_index[c["tz"]], index(methods, dump(method)),
                       index(bases, m["basis"]), index(sources, dump([m["source"], m["source_name"]])),
                       index(assumed, dump(m["assumed"])), m["parameters"].get("elevation_m") or 0])
    polar = meta["event_method"]["polar_rules"]
    head = {
        "format": FORMAT, "name": meta["name"], "version": meta["version"], "generated": meta["generated_at_utc"][:10],
        "url": "https://github.com/hosam95/world-prayer-methods",
        "license": "CC BY 4.0, https://creativecommons.org/licenses/by/4.0/",
        "credit": f"Prayer-time methods: {meta['name']} {meta['version']} by Hosam Saeed (github.com/hosam95/world-prayer-methods), CC BY 4.0, "
                  "converted to a compact format. City names, coordinates and time zones: GeoNames (geonames.org), CC BY 4.0.",
        "tzdata": __import__("importlib.metadata").metadata.version("tzdata"),
        "polar_default": polar["default"],
    }
    rows = lambda items: "[\n" + ",\n".join(items) + "\n]"
    parts = [f"{dump(k)}:{dump(v)}" for k, v in head.items()]
    parts.append('"polar_rules":{\n' + ",\n".join(f"{dump(k)}:{dump({x: y for x, y in v.items() if x != 'note'})}" for k, v in polar["rules"].items()) + "\n}")
    parts.append('"bases":' + dump(list(bases)))
    parts.append('"assumed":' + rows(assumed))
    parts.append('"sources":' + rows(sources))
    parts.append('"countries":{\n' + ",\n".join(f"{dump(k)}:{dump(v)}" for k, v in sorted(countries.items())) + "\n}")
    parts.append('"zone_patterns":' + rows(map(dump, patterns)))
    parts.append('"zones":' + dump([[k, v] for k, v in zone_names.items()]))
    parts.append('"methods":' + rows(methods))
    parts.append('"cities":' + rows(map(dump, cities)))
    text = "{\n" + ",\n".join(parts) + "\n}\n"
    json.loads(text)
    out = argv[1] if len(argv) > 1 else DEFAULT_OUT
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print(f"{len(cities)} cities, {len(methods)} methods, {len(patterns)} zone patterns, {len(text.encode()):,} bytes: {os.path.normpath(out)}")


if __name__ == "__main__":
    main(sys.argv[1:])
