"""Write the expected times of the reference tests with the dataset's own Python code.

    python build_reference.py <path of the world-prayer-methods repository> [output.txt]

It imports methods/events.py of that repository, and takes every method and polar rule from the release that the package's
method file was built from. The output explains its own format in its first lines; Tests/Reference/ReferenceTests.cs reads it.
Run it again after build_method_data.py. Needs Python 3.9+ and the same `tzdata` package. The result does not depend on
the run: "random" days come from a hash.
"""
import collections
import datetime as dt
import functools
import hashlib
import json
import os
import sys

sys.dont_write_bytecode = True                      # leave the other repository as it is

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "..", "Unity", "Resources", "GamePause", "world-prayer-methods.json")
DEFAULT_OUT = os.path.join(HERE, "..", "Tests", "Reference", "reference_times.txt")
PRAYERS = ("fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha")
YEARS = range(2027, 2037)
# First days of Ramadan by the calculated Umm al-Qura calendar; two of them are in 2030
RAMADAN = [dt.date(*d) for d in ((2027, 2, 8), (2028, 1, 28), (2029, 1, 16), (2030, 1, 5), (2030, 12, 26), (2031, 12, 15),
                                 (2032, 12, 4), (2033, 11, 23), (2034, 11, 12), (2035, 11, 1), (2036, 10, 20))]

# Fajr angle, Isha angle, Isha minutes: Runtime/Methods. The Shia presets have no counterpart in the Python code.
PRESETS = {"EgyptianAuthority": (19.5, 17.5, None), "UmmAlQura": (18.5, None, 90), "MuslimWorldLeague": (18, 17, None),
           "ISNA": (15, 15, None), "Karachi": (18, 18, None), "MuslimsOfFrance": (12, 12, None), "Russia": (16, 15, None),
           "Singapore": (20, 18, None)}
PRESET_MAX_LAT = 48         # further north the presets have guards of their own, which the Python code does not know

CHANGED = {"when": "day_length", "method": "latitude", "from_latitude": 60, "min_day_h": 7.5, "max_day_h": 17, "latitude": 48}
CHANGED_MECCA = {"when": "day_length", "method": "mecca", "from_latitude": 50, "min_day_h": 5, "max_day_h": 19, "latitude": 50}
POLAR = [{"polar": p} for p in ("mwl", "short_days", "nearest", "egypt", "diyanet", CHANGED, CHANGED_MECCA)]

SETTINGS = [
    {"parameters": {"fajr_angle": 15}},
    {"parameters": {"isha_angle": 15}},
    {"parameters": {"fajr_angle": 19.5, "isha_angle": 17.5}},
    {"parameters": {"isha_interval_min": 90}},
    {"parameters": {"asr_school": "hanafi"}},
    {"parameters": {"asr_school": "standard"}},
    {"parameters": {"fajr_angle": 16, "isha_interval_min": 75, "asr_school": "hanafi"}},
    {"night_rule": "None"},
    {"night_rule": "MiddleOfNight"},
    {"night_rule": "SeventhOfNight"},
    {"night_rule": "AngleBased"},
    {"night_rule": "NightFractionAt45"},
    {"parameters": {"fajr_angle": 17, "isha_interval_min": 100}, "night_rule": "SeventhOfNight"},
    {"parameters": {"isha_angle": 14}, "night_rule": "NightFractionAt45"},
    {"mosque_habits": False},
    {"mosque_habits": False, "parameters": {"asr_school": "hanafi"}, "polar": "short_days"},
    {"minutes": {"fajr": 2, "sunrise": -3, "dhuhr": 5, "asr": 4, "maghrib": 1, "isha": -6}},
    {"minutes": {"asr": 60, "maghrib": -40, "isha": -60}},
    {"polar": "nearest"},
    {"polar": CHANGED, "minutes": {"isha": 7}},
    {"city": "RU/ufa"},
    {"city": "BE/bruxelles-brussels", "night_rule": "SeventhOfNight"},
    {"city": "GB/birmingham", "parameters": {"fajr_angle": 14}},
    {"city": "SA/ar-riyad-riyadh", "minutes": {"isha": 10}},
] + [{"preset": p} for p in PRESETS] + [
    {"preset": "UmmAlQura", "parameters": {"fajr_angle": 17}},
    {"preset": "UmmAlQura", "night_rule": "SeventhOfNight"},
    {"preset": "Karachi", "night_rule": "MiddleOfNight", "parameters": {"asr_school": "hanafi"}, "minutes": {"dhuhr": 3}},
    {"polar": "diyanet", "parameters": {"fajr_angle": 12, "isha_angle": 12, "asr_school": "hanafi"}},
    {"polar": "diyanet", "night_rule": "SeventhOfNight"},
    {"polar": "diyanet", "night_rule": "AngleBased", "parameters": {"isha_interval_min": 100}},
]
SETTINGS_CITIES = (
    "ID/bandung", "BE/bruxelles-brussels", "NO/oslo", "NO/troms", "FI/helsinki-helsingfors", "GB/birmingham", "PK/karachi",
    "ZA/durban", "AU/melbourne", "SA/ar-riyad-riyadh", "RU/ufa", "TR/istanbul", "FR/paris", "IR/tehran-tehran")

PLACES = {
    "longyearbyen": (78.22, 15.65, "Arctic/Longyearbyen"), "alert": (82.5, -62.35, "America/Toronto"),
    "mcmurdo": (-77.85, 166.67, "Antarctica/McMurdo"), "circle_north": (66.6, 25.7, "Europe/Helsinki"),
    "circle_south": (-66.6, 110.5, "Antarctica/Casey"), "murmansk_area": (69.2, 33.5, "Europe/Moscow"),
    "utqiagvik": (71.29, -156.79, "America/Anchorage"), "ushuaia": (-54.8, -68.3, "America/Argentina/Ushuaia"),
    "lat_60.8": (60.8, 24.0, "Europe/Helsinki"), "lat_50": (50.0, 40.0, "Europe/Moscow"),
    "lat_48": (48.0, 44.0, "Europe/Moscow")}
# In turn: rules by latitude and the sun at day start; rules by latitude with windows; Isha in minutes with a Ramadan change;
# Diyanet's calendar; Norway's calendar; a Maghrib angle; elevation; mosque habits; a curve; a window
PLACE_METHODS = ("RU/ufa", "FI/oulu", "SA/ar-riyad-riyadh", "BE/bruxelles-brussels", "NO/oslo", "IR/tehran-tehran",
                 "ID/bandung", "GB/birmingham", "GB/london", "CA/edmonton")


def pick(n, *key):
    """A number under n that depends only on the key."""
    return int.from_bytes(hashlib.sha256("|".join(map(str, key)).encode()).digest()[:6], "big") % n


def year_days(year):
    first = dt.date(year, 1, 1)
    return [first + dt.timedelta(i) for i in range((dt.date(year + 1, 1, 1) - first).days)]


def month_day(year, md):
    md = md.replace("-", "")
    m, d = int(md[:2]), int(md[2:])
    return dt.date(year, m, d) if (m, d) != (2, 29) or year % 4 == 0 else dt.date(year, 2, 28)


class Reference:
    """The times by the Python code, and the lines of the output."""

    def __init__(self, repo):
        with open(DATA, encoding="utf-8") as f:
            self.data = json.load(f)
        path = os.path.join(repo, "release", f"world-prayer-methods-{self.data['version']}.json")
        with open(path, encoding="utf-8") as f:
            release = json.load(f)
        self.cities = {c["city_id"]: c for c in release["cities"]}
        sys.path.insert(0, os.path.join(repo, "methods"))
        import events
        import norway
        self.events, self.norway = events, norway
        rules = release["meta"]["event_method"]["polar_rules"]
        events.polar_rules = lambda: rules          # the release's, not the repository's working copy
        self.lines, self.lists, self.settings = [], {}, {}
        self.odd = collections.defaultdict(list)
        self.count = collections.Counter()

    def base_and_user(self, city_id, settings):
        """The settings JSON of PrayerSettings in the words of events.customise(). None where there is no counterpart."""
        place = self.cities[city_id]
        r = self.cities[settings.get("city", city_id)]["event_method"]
        if "preset" in settings:
            if abs(place["lat"]) >= PRESET_MAX_LAT and settings["preset"] != "MuslimWorldLeague":
                return None
            fajr, isha, minutes = PRESETS[settings["preset"]]
            p = {"fajr_angle": fajr, "isha_angle": isha, "isha_interval_min": minutes,
                 "asr_school": r["parameters"]["asr_school"]}
            if settings["preset"] == "UmmAlQura":
                p["seasonal"] = [{"name": "Ramadan", "isha_interval_min": 120}]
            own = self.night_rule("NightFractionAt45", p) if settings["preset"] == "MuslimWorldLeague" else None
            r = {"parameters": p, "high_latitude": own, "adhan": {}, "polar": "mwl"}
        user = {k: settings[k] for k in ("parameters", "minutes", "polar") if k in settings}
        if isinstance(user.get("polar"), dict) and user["polar"]["method"] == "mecca":  # its place is the fatwa's, not a setting
            user["polar"] = dict(user["polar"], mecca=self.events.polar_rules()["rules"]["egypt"]["mecca"])
        if settings.get("mosque_habits") is False:
            user["adhan"] = {p: [] for p in PRAYERS}
        if "night_rule" in settings:
            p = self.events.customise(r, {"parameters": settings.get("parameters") or {}})["parameters"]
            user["high_latitude"] = self.night_rule(settings["night_rule"], p)
            user["parameters"] = dict(user.get("parameters") or {}, formula=None)       # no whole-day calendar beside it
        return r, user

    @staticmethod
    def night_rule(name, p):
        rule, value = {"AngleBased": ("angle_based", None), "SeventhOfNight": ("night_share", 1 / 7), "MiddleOfNight": ("night_share", 0.5),
                       "NightFractionAt45": ("ref_share", 45), "None": ("ref_share", 45)}[name]
        out = {"fajr": {"rule": rule, "value": value, "angle": p["fajr_angle"]}}
        if p.get("isha_interval_min") is None:
            out["isha"] = {"rule": rule, "value": value, "angle": p["isha_angle"]}
        return out

    def cell(self, where, r, user, day, ramadan, lat, lon, tz):
        note = lambda kind, what: self.odd[kind].append(f"{where} {day}{' Ramadan' if ramadan else ''}: {what}")
        try:
            t = self.events.compute(r, day.isoformat(), lat, lon, tz, ramadan, user)
        except (TypeError, ValueError, ArithmeticError, UnboundLocalError) as e:
            note("raised", f"{type(e).__name__}: {e}")
            return "-"
        minutes = [int(t[k][:2]) * 60 + int(t[k][3:]) for k in PRAYERS]
        text = "".join(t[k].replace(":", "") for k in PRAYERS) + ("*" if t["estimated"] else "")
        if any((b - a) % 1440 > 720 for a, b in zip(minutes[:2], minutes[1:3])):
            note("disordered", " ".join(t[k] for k in PRAYERS[:3]))
            text += "!"
        return text

    def section(self, name, title):
        self.name = name
        self.lines += ["", f"section {name}  {title}"]

    def list_name(self, days):
        """days: {(date, ramadan)}. Writes the list before its first use."""
        days = tuple(sorted(days))
        if days not in self.lists:
            self.lists[days] = f"d{len(self.lists)}"
            text, year = [], None
            for d, ramadan in days:
                if d.year != year:
                    year = d.year
                    text.append(f"{year}:")
                text.append(f"{d:%m%d}" + ("r" if ramadan else ""))
            self.lines.append(f"dates\t{self.lists[days]}\t{' '.join(text)}")
        return self.lists[days], days

    def settings_name(self, settings):
        if not settings:
            return "-"
        key = json.dumps(settings, separators=(",", ":"))
        if key not in self.settings:
            self.settings[key] = f"s{len(self.settings)}"
            self.lines.append(f"settings\t{self.settings[key]}\t{key}")
        return self.settings[key]

    def row(self, city_id, days, settings=None, place=None):
        both = self.base_and_user(city_id, settings or {})
        if both is None:
            return
        c = self.cities[city_id]
        lat, lon, tz = PLACES[place] if place else (c["lat"], c["lon"], c["tz"])
        s = self.settings_name(settings)
        name, days = self.list_name(days)
        where = f"{self.name} {city_id}" + (f" at {place}" if place else "") + (f" {json.dumps(settings)}" if settings else "")
        cells = [self.cell(where, *both, d, ramadan, lat, lon, tz) for d, ramadan in days]
        self.count[self.name] += len(cells)
        self.lines.append("\t".join((city_id, place or "-", s, name, " ".join(cells))))


def random_day(year, month, *key):
    n = (dt.date(year + month // 12, month % 12 + 1, 1) - dt.date(year, month, 1)).days
    return dt.date(year, month, 1 + pick(n, *key))


@functools.lru_cache(None)
def spread_days(i):
    """One day in every month, and two Ramadan days: one in a real Ramadan, one in any season."""
    days = {(random_day(2027 + pick(10, "year", i, m), m, "day", i, m), False) for m in range(1, 13)}
    days.add((RAMADAN[pick(len(RAMADAN), "ramadan", i)] + dt.timedelta(pick(29, "ramadan day", i)), True))
    days.add((random_day(2027 + pick(10, "other", i), 1 + pick(12, "other month", i), "other day", i), True))
    return days


def every_city(ref):
    ref.section("a", "Every city: a day in every month and two Ramadan days, spread over 2027 to 2036")
    for city_id in ref.cities:
        ref.row(city_id, spread_days(pick(60, "list", city_id)))    # 60 date lists keep the file small


def season_edges(method, norway):
    """MMDD of the first and last days of every season the method knows."""
    out, calendar = set(), False
    def walk(x):
        nonlocal calendar
        if isinstance(x, dict):
            if "from" in x and "to" in x:
                out.update((x["from"], x["to"]))
            for k, v in x.items():
                calendar |= k in ("rule", "formula") and v in ("eurotakvim", "norway")
                walk(v)
        elif isinstance(x, list):
            for v in x:
                walk(v)
    walk({k: method[k] for k in ("high_latitude", "adhan")})
    walk({"formula": method["parameters"].get("formula")})
    if '"norway"' in json.dumps(method["high_latitude"]):
        out |= {f"{x:04d}" for row in norway.POLAR + norway.POLAR_TWILIGHT for x in row[:2]}
        out |= {f"{c['line'][i][j]:04d}" for c in norway.CITIES.values() for i in (0, 1) for j in (0, 2)}
        out |= {"0315", "0320", "0621", "0920", "0930"}
    return out, calendar


def every_method(ref):
    ref.section("b", "One city of every method through one year, denser where the method has seasons")
    by_method = collections.defaultdict(list)
    for c in ref.data["cities"]:
        by_method[c[5]].append(c[0])
    chosen = []
    for index, ids in sorted(by_method.items()):
        chosen.append(ids[0])
        latitudes = []                              # below_lat: also one city on each side
        h = ref.cities[ids[0]]["event_method"]["high_latitude"] or {}
        while h.get("below_lat"):
            h = h["below_lat"]
            latitudes.append(h["lat"])
        band = lambda i: sum(abs(ref.cities[i]["lat"]) < x for x in latitudes)
        seen = {band(ids[0])}
        for i in ids:
            if band(i) not in seen:
                seen.add(band(i))
                chosen.append(i)
    chosen += [i for i in ("NO/trondheim", "NO/bergen", "NO/troms", "NL/the-hague") if i not in chosen]
    for city_id in chosen:
        m = ref.cities[city_id]["event_method"]
        year = YEARS[pick(len(YEARS), "method year", city_id)]
        all_days = year_days(year)
        edges, calendar = season_edges(m, ref.norway)
        text = json.dumps([m["high_latitude"], m["adhan"]])
        seasonal = bool(edges) or any(x in text for x in ("seasonal_curve", "moonsighting", "weekday"))
        step = 6 if calendar else 10 if seasonal else 24
        days = set(all_days[pick(step, "start", city_id)::step])
        for md in edges:
            days |= {month_day(year, md) + dt.timedelta(i) for i in (-1, 0, 1)}
        if "weekday" in text:
            monday = pick(350, "week", city_id)
            days |= set(all_days[monday:monday + 7])
        if calendar:
            days |= {month_day(year, md) + dt.timedelta(i) for md in ("0621", "1221") for i in range(-2, 3)}
        days = {(d, False) for d in days if d.year == year}
        start = next(d for d in RAMADAN if d.year == year)
        days |= {(start + dt.timedelta(i), True) for i in (0, 14)}
        if '"ramadan"' in text or "seasonal" in m["parameters"]:
            days |= {(random_day(year, x, "habit", city_id), True) for x in (2, 4, 6, 7, 9, 12)}
        ref.row(city_id, days)


def polar_days(ref, name, lat, lon, tz):
    """Both solstices, the days around every change of the polar rules' conditions, and Ramadan."""
    year = YEARS[pick(len(YEARS), "polar year", name)]
    days, last = set(), None
    for d in year_days(year):
        h = ref.events._span(d.isoformat(), lat, lon, tz)
        kind = "none" if h is None else "short" if h < 6 else "long" if h > 18 else "normal"
        if last and kind != last:
            days |= {(d - dt.timedelta(1), False), (d, False)}
        last = kind
    days |= {(dt.date(year, m, x), False) for m, x in ((3, 20), (6, 21), (10, 5), (12, 21))}
    start = next(d for d in RAMADAN if d.year == year)
    return days | {(dt.date(year, 6, 24), True), (dt.date(year, 12, 18), True), (start + dt.timedelta(9), True)}


def polar(ref):
    ref.section("c", "The polar rules, in the northern cities and at made-up places")
    for city_id, c in ref.cities.items():
        if abs(c["lat"]) < 58:
            continue
        days = polar_days(ref, city_id, c["lat"], c["lon"], c["tz"])
        if c["event_method"]["polar"] == "source":
            ref.row(city_id, days)
        for i, s in enumerate(POLAR):
            if abs(c["lat"]) >= 65 or i in (3, 5):          # the other rules change nothing further south
                ref.row(city_id, days, s)
    for place, (lat, lon, tz) in PLACES.items():
        ref.lines.append(f"place\t{place}\t{lat}\t{lon}\t{tz}")
        days = polar_days(ref, place, lat, lon, tz)
        for i, city_id in enumerate(PLACE_METHODS):
            if ref.cities[city_id]["event_method"]["polar"] == "source":
                ref.row(city_id, days, None, place)
            turn = pick(len(POLAR), place, city_id)
            for k, s in enumerate(POLAR):
                if i == 0 or (k - turn) % len(POLAR) in ((0, 3) if i < 5 else (0,)):
                    ref.row(city_id, days, s, place)


def settings(ref):
    ref.section("d", "The user's settings in different cities")
    for city_id in SETTINGS_CITIES:
        year = YEARS[pick(len(YEARS), "settings year", city_id)]
        start = next(d for d in RAMADAN if d.year == year)
        days = {(random_day(year, m, "settings", city_id, m), False) for m in (1, 3, 5, 6, 10)}
        days |= {(start + dt.timedelta(5), True), (random_day(year, 6, "settings Ramadan", city_id), True)}
        for s in SETTINGS:
            ref.row(city_id, days, s)


def main(argv):
    if not argv:
        raise SystemExit(__doc__)
    ref = Reference(argv[0])
    for part in (every_city, every_method, polar, settings):
        part(ref)
    head = [
        f"Expected adhan times for ReferenceTests.cs. Made by Tools/build_reference.py with the Python code of World Prayer Methods {ref.data['version']}.",
        "Do not edit. Columns are separated by tabs.",
        "  dates     name, days: a year and then MMDD; r = calculated as a day of Ramadan",
        "  settings  name, JSON of PrayerSettings",
        "  place     name, latitude, longitude, time zone: a made-up place that uses the method of the row's city",
        "  other     city, place (- = the city's own), settings (- = none), dates, one cell for each date",
        "A cell is Fajr, sunrise, Dhuhr, Asr, Maghrib, Isha as HHMM in local time. * = a day that follows another place.",
        "! = the Python code gives Fajr, sunrise and Dhuhr out of order; the C# guard moves the first two back.",
        "- = the Python code fails; the C# must still give six times in order.",
        "Entries: " + ", ".join(f"{k} {v}" for k, v in ref.count.items()),
    ]
    for kind in ("disordered", "raised"):
        found = ref.odd[kind]
        head.append(f"{kind.capitalize()} in Python: {len(found)}" + (". Some of them:" if found else ""))
        head += [f"  {x}" for x in found[::max(1, len(found) // 8)][:8]]
    text = "\n".join(["# " + x for x in head] + ref.lines) + "\n"
    out = argv[1] if len(argv) > 1 else DEFAULT_OUT
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print("\n".join(head[9:]))
    print(f"{len(text.encode()):,} bytes: {os.path.normpath(out)}")


if __name__ == "__main__":
    main(sys.argv[1:])
