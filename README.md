# Game Pause
A Unity package for pausing games at scheduled events. Each kind of event is its own feature module.

**Salah Events – Accurate Prayer Times for Unity** is the first feature: it calculates the adhan times
that the local mosques use, for 1,537 cities, so a game can pause or react at each prayer. It picks the city's method from the player's location.

## Layout

```
Assets/GamePause/
├── SalahEvents/                    feature: prayer-time events
│   ├── Runtime/          GamePause.SalahEvents      PrayerPlaceSelector: the city's method from the player's location
│   ├── Tests/            GamePause.SalahEvents.Tests
│   ├── UI/                             optional: the screen where a player sees and changes the times (uGUI + TextMeshPro)
│   │   ├── Prefabs/                    Prayer Times Screen, Prayer Times List, and the parts they are made of
│   │   ├── Themes/                     Plain Light, Plain Dark, Sky, Pixel Game; the words (English); the list of parts
│   │   ├── Demo/                       a scene with only a camera and the screen
│   │   ├── Model/        GamePause.SalahEvents.UI.Model   pure C#: times, changes, undo, every sentence
│   │   ├── Runtime/      GamePause.SalahEvents.UI         the screen
│   │   └── Tests/        GamePause.SalahEvents.UI.Tests, …UI.PlayModeTests
│   └── PrayerTimes/
│       ├── Runtime/      GamePause.SalahEvents.PrayerTimes        pure C# (no UnityEngine): calculator + astronomy
│       │   ├── CityPrayerCalculator.cs     entry point: Calculate(date, place) → PrayerDay, by the city's own method
│       │   ├── PrayerTimeCalculator.cs     one of 10 presets chosen by hand: Calculate(date, coordinates) → DailyPrayerTimes
│       │   ├── RamadanCalendar.cs          Ramadan by the calculated Umm al-Qura calendar
│       │   ├── Astronomical/               Julian dates, solar position
│       │   ├── Calculation/                the engine: sun times, night rules, whole-day calendars, polar rules, settings
│       │   ├── Data/                       method database, city, place, user settings, results
│       │   ├── Enums/                      CalculationMethod, AsrJuristicMethod, HighLatitudeRule, PolarEstimationRule, ShiaMarja, PrayerType
│       │   ├── Json/                       small JSON reader and writer
│       │   ├── Methods/                    calculation-method presets + factory
│       │   └── Validation/                 coordinate / parameter validators
│       ├── Unity/        GamePause.SalahEvents.PrayerTimes.Unity  loads the method file, saves the user's settings
│       │   └── Resources/GamePause/world-prayer-methods.json          the methods of 1,537 cities
│       ├── Tests/        GamePause.SalahEvents.PrayerTimes.Tests  EditMode unit tests + the Python reference times
│       ├── Tools/                          Python scripts that make the method file and the reference times
│       └── AccuracyTest/                   4,048-record accuracy check against the AlAdhan API
├── Location/                       shared: where the player is
│   ├── Runtime/          GamePause.Location         LocationManager (MonoBehaviour) + Data/Providers/Persistence
│   ├── UI/               GamePause.Location.UI      ManualLocationUI (uGUI + TextMeshPro)
│   ├── Tests/            GamePause.Location.Tests
│   └── Editor/           GamePause.Location.Editor  LocationManager inspector
└── Debugging/            GamePause.Debugging        shared: on-screen DebugLogger (TextMeshPro)
```

Features live under `GamePause.<Feature>` and may use the shared modules. Dependencies point one way:
`Location.UI → Location → Debugging`. `SalahEvents.PrayerTimes` depends on nothing;
`SalahEvents.PrayerTimes.Unity` depends only on it. `SalahEvents` sits above these and `Location`,
and `SalahEvents.UI` above all. Nothing depends on the UI, so its folder can be deleted.

## Prayer times by city

```csharp
using GamePause.SalahEvents.PrayerTimes;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Unity;

PrayerMethodDatabase database = PrayerMethodFile.Load();                 // parses the file: load once and keep it
PrayerPlace place = database.PlaceOf(database.FindCity("TR/istanbul"));   // database.Cities lists them all
var calculator = new CityPrayerCalculator(database);                     // or with PrayerSettings
PrayerDay day = calculator.Calculate(localDate, place);                  // the date at the place, not at the device

DateTime maghribUtc = day.Adhan.Maghrib;                                 // when the mosques call; always present, UTC
DateTime fajrBegins = day.Start.Fajr;                                    // when the prayer's time begins
DateTime maghribLocal = day.GetLocalAdhan(PrayerType.Maghrib);           // clock time at the place
```

`Adhan` and `Start` differ where mosques call later (or, seldom, earlier) than the time begins, for example at a fixed clock time. A fixed clock time
before the prayer's time, or after the next prayer has begun, is not used.

**How sure a method is.** `place.City.Basis` says it. Show it to the user. 569 cities have a method checked against a local
timetable (`OwnSource`), 1 has stated values (`Stated`), 635 use another source of their country (`SameCountry`), and 332
only a regional convention, with **no evidence of what local mosques do** (`Convention`).

For a place outside a listed city, pass its own coordinates and clock: `new PrayerPlace(city, coordinates, database.FindClock("Europe/Istanbul"))`.
Use a city's method only near that city: seasonal rules follow its own hemisphere, and Norway's calendar fits only Norway.

### Selected by location

Add `PrayerPlaceSelector` to the GameObject with the `LocationManager`. It selects a city when the location is first known
and again after a move:

```csharp
PrayerPlace place = selector.Current;                                    // null while the location is unknown or invalid
selector.Changed += newPlace => { /* recalculate; newPlace may be null */ };
var calculator = new CityPrayerCalculator(selector.Database, userSettings);
```

| `place.Match` | The city is the nearest listed one |
|---|---|
| `SameCountry` | in the player's country |
| `SameTimeZone` | in the player's time zone, because the country is unknown or not listed. A zone without a city within 1,000 km is ignored. |
| `NearestAnywhere` | of all. The method may be another country's. |

`place.DistanceKm` is the distance to it; far away the method is only an estimate. Within 30 km the times are for the city's
own point, because its mosques share one timetable; further away for the player's. Both distances are our choice.
The selection never touches the user's `PrayerSettings`: a method chosen there stays in use after a move.
The IP lookup gives the country. **GPS does not**, so phones match by time zone.

**What the user can change** (`PrayerSettings`; the defaults change nothing):

| Setting | Choices |
|---|---|
| `MethodCityId`, `Preset` | Another city's method (in another country without its mosques' fixed clock times), or one of the presets. A preset keeps the city's Asr school. |
| `FajrAngle`, `IshaAngle`, `IshaMinutes`, `Asr` | Own values. Each replaces the city's special rules for that prayer, also in Ramadan; the other prayers keep theirs. |
| `NightRule`, `PolarRule`, `CustomPolarRule` | See [High latitudes](#high-latitudes). A night rule also replaces a whole-day calendar. |
| `ShiaMarja` | For the presets Tehran and Qom |
| `UseMosqueHabits` | False: the start of each prayer's time instead of the mosques' habits |
| `Minutes` | Minutes added to single prayers at the end |
| `Ramadan`, `RamadanShiftDays` | See below |

`PrayerSettings.ToJson` / `FromJson` serialise them. `PrayerSettingsStore` saves and loads them in `PlayerPrefs`; the screen uses it.

**Ramadan** changes Isha or Fajr in some cities (120 instead of 90 minutes in Saudi Arabia, for example). It follows the
calculated Umm al-Qura calendar. Countries announce it a day or two apart, so the user can shift it by up to two days
either way, or switch it by hand.

### The method file

The methods come from **[World Prayer Methods](https://github.com/hosam95/world-prayer-methods) 1.0.1**, licensed
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). A game that ships the file must give this credit;
`database.Credit` and `database.License` hold the text. The dataset records practice and gives no religious rulings.
Its `DECISIONS.md` has the evidence for every method.

- **New release:** `python Tools/build_method_data.py <world-prayer-methods-X.Y.Z.json>` (in `PrayerTimes/`) rebuilds the
  file. No code change is needed unless the release adds a new kind of rule or field; the script or the calculator then refuses it.
  Turkey's winter dawn dates change every November, so update at least once a year.
- **Time zones:** the file also holds the UTC offsets of every time zone for 2020–2045 (tz database 2026.5), because Unity's
  runtime on Windows does not know names such as `Europe/Istanbul`, and devices with old data have wrong clocks for
  western Canada. Countries that change their clocks later need a new file.

### Checked against the Python reference

`Tools/build_reference.py` runs the dataset's own Python code and writes `Tests/Reference/reference_times.txt`; `ReferenceTests`
compares the calculator with it. The code is release 1.0.1 with its corrections D-176 to D-184. They change default times only
in seven Russian cities, on a few days next to the polar days, and in Dakar, where Asr is a minute later on about 11 days a year.
All 36,450 days (every city, every method through a year, polar rules, user settings; 2027–2036)
match to the minute, except 36 days with polar rules at made-up places, where Python gives Fajr or sunrise out of order
(the other four times match). The calculator gives six times in order there too.

Where the calculator differs from Python on purpose:

- Fajr is never after sunrise, nor sunrise after Dhuhr. No listed city needs this with the default settings.

## The prayer-time screen

Drag `SalahEvents/UI/Prefabs/Prayer Times Screen` into a scene. It works alone: it uses the scene's `LocationManager`,
`PrayerPlaceSelector` and `EventSystem`, or makes them. `Show()` and `Hide()` open and close it. The player sees today's times, how sure
they are and why, moves one prayer to their mosque's time, picks another method, and can undo each change. It shows no notifications.
After a journey the new city's times appear, and the player's changes stay on, marked.

`Prayer Times List` is a small list for a game's own menu. Put it under any Canvas; its button opens the screen.

| To change | Do this |
|---|---|
| Colours, images, font | Duplicate a theme in `UI/Themes` and put it in the prefab's `Theme` field |
| Words, language, clock format | Duplicate `English`. `Right To Left` mirrors the screen; TextMeshPro does not join Arabic letters by itself. |
| A row, button or card | Make a variant of its prefab and put it in a duplicate of `Default Parts` |
| Everything | Build your own screen on `PrayerTimesSource.FindOrCreate().Model`; `PrayerTexts` has the sentences |

To react to prayers with the player's changes in them, use the same model: `Model.Day` holds today's times and `Model.Changed` says when
they change. A city chosen by hand stays after a restart. The credit that the data's licence asks for is at the end of "More settings";
a screen of your own must show it too.

Not tested on real phones yet.

## Prayer times by a preset

```csharp
var calculator = new PrayerTimeCalculator(CalculationMethod.EgyptianAuthority);
DailyPrayerTimes times = calculator.Calculate(DateTime.Today, new GeographicCoordinates(30.0444, 31.2357));

DateTime maghribUtc = times.Maghrib;                                     // always present, UTC
DateTime maghribLocal = times.GetLocal(PrayerType.Maghrib, TimeZoneInfo.Local);
bool estimated = times.IsEstimated(PrayerType.Maghrib);                  // true at polar / high latitudes
if (times.TryGetNext(DateTime.UtcNow, out PrayerType next, out DateTime at)) { /* schedule pause */ }
```

### High latitudes

Every prayer always gets a time, because a missing time would be a missing in-game event.
Times that had to be estimated are flagged with `DailyPrayerTimes.IsEstimated`.
These rules follow published rulings where we could find them; anything marked
*provisional* is an extrapolation, pending a source.

**Twilight that never ends while the sun still rises and sets (about 48–66°).** Each city has its own rule, read from its
mosques' timetable where one was found. The kinds of rule in the method file:

| Rule | What it does | Source |
|---|---|---|
| Angle-based | At most angle/60 of the night. Also the default where a city has no rule. | PrayTimes.org |
| Angle | That angle alone, without a limit; where the sun does not reach it, angle/60 of the night | The city's timetable |
| Share of the night, fixed minutes | At most that share, or that many minutes | The city's timetable |
| Share at a reference latitude | The share of the night that the angle has at that latitude, usually 45° | Islamic Fiqh Council (MWL), 1406 AH, decree 8, region 2 |
| Moonsighting | At most seasonal minutes; at most 1/7 of the night above 55° | Moonsighting Committee Worldwide |
| Seasonal curve, seasons | Minutes fitted to a printed timetable, or per season | The city's timetable |
| Diyanet's calendar | All six times | Diyanet's calendar for Europe |
| Norway's calendar | All six times | Norway's joint timetable |

The user, or a preset, can choose a `HighLatitudeRule` instead:

| Rule | What it does | Source |
|---|---|---|
| `AngleBased` (default, but for the Muslim World League preset) | Limits Fajr/Isha to angle/60 of the night | PrayTimes.org; used by AlAdhan (our accuracy reference). No institutional ruling found. |
| `NightFractionAt45` (default of the Muslim World League preset) | Where the sun does not reach the angle, Fajr/Isha take the same fraction of the night as at 45° on the same meridian | Islamic Fiqh Council (MWL), 9th session, Rajab 1406 AH, decree 8, region 2 |
| `SeventhOfNight` | Limits Fajr/Isha to 1/7 of the night | Hanafi authorities (Ashraf Ali Thanwi, Ibn ʿĀbidīn); Moonsighting Committee |
| `MiddleOfNight` | Limits Fajr/Isha to half the night | Bulghār practice reported by Ibn ʿĀbidīn / al-Marjānī. No institutional ruling found. |
| `None` | No limit. An unreached Fajr or Isha takes the same fraction of the night as at 45°, or as at the nearest latitude that has both when the polar rule looks for the nearest place | As `NightFractionAt45` |

**No sunrise or sunset (polar day or night).** `PolarEstimationRule`, or `CustomPolarRule` with the user's own numbers:

| Rule | When | Times | Source |
|---|---|---|---|
| `ReferenceLatitude` (default) | Days without sunrise or sunset | Latitude 45° on the same longitude | Islamic Fiqh Council (MWL), 9th session, 1406 AH, decree 8. The decree gives no dates; that it covers only these days is our reading. |
| `NearestNormalLatitude` | The same days | The nearest latitude (not below 45°) with dawn, sunrise, sunset and nightfall | Saudi Council of Senior Scholars, [decision 61](https://binbaz.org.sa/fatwas/12038/x). Searching whole degrees on the same longitude is our simplification. |
| `Egypt` | Also days under 6 or over 18 hours | The local Fajr, then the intervals between Mecca's prayers | Dar al-Ifta of Egypt, [fatwa 2347](https://www.dar-alifta.org/ar/fatwa/details/12366/x). Where there is no local dawn the fatwa is silent; 45° gives it (*provisional*). |
| `Diyanet` | All year from 66°; further south on days without sunrise or sunset | Diyanet's calendar: no day or night under five hours. What the user changed in `PrayerSettings` stays where the sun rises and sets; `PrayerTimeCalculator` takes all six times from the calendar | Diyanet and the European Council for Fatwa and Research, [final declaration](https://kurul.diyanet.gov.tr/tr/duyuru/final-declaration-of-the-international-congress-for-prayer/0193c03a-b64f-7d90-fa67-7ea9abc7410d) |
| `ShortDays` | Also days under 6 or over 18 hours, from 66° | Latitude 45° | A combination of ours, **no body's rule** (*provisional*). It fits Murmansk's timetable best. |

In Tromsø the joint Norwegian timetable has its own polar days, so they are used unless the user chooses a rule.
`Egypt` replaces the former rule `Mecca` (Mecca's latitude).

**Other rules**

- **Fixed-interval Isha (Umm Al-Qura's 90/120 min) that would fall after Fajr:** combined with Maghrib.
  Source: European Council for Fatwa and Research, read only in secondary reports (*provisional* for this exact case).
- **A preset is plain angles.** In Saudi Arabia, Singapore and Russia the city's own method is closer to the printed timetable: it has the
  calendar's rounding, its margins of a minute or two and, in Russia, about 18° for Fajr instead of the preset's 16°.
- **Isha before Maghrib:** never allowed; such an Isha is moved to Maghrib.
- **Precaution minutes:** the MWL decree's ±2 minutes are not applied by default, because they move
  results away from the published timetables (MWL within ±1 min fell from 90.3% to 19.0%).
  Use `PrayerTimeAdjustments` to apply them.

**Shia methods (the presets Tehran and Qom):** for these, `ShiaMarja` gives the polar rule. A `PolarRule` in
`PrayerSettings` wins over it; `PrayerTimeCalculator` ignores its polar rule for these two. Maghrib is the local astronomical time, never shortened.

| `ShiaMarja` | Polar day/night | Source |
|---|---|---|
| `Khamenei` (default) | Own horizon. Where there is no sunset, 45° on the same meridian (*provisional*) | Ajwibat al-Istiftaʾāt, q. 357 |
| `Sistani` | Nearest latitude on the same meridian with a day and night within 24 h | Minhaj al-Ṣāliḥīn 1/469, m. 88 (obligatory precaution) |
| `Makarem` | Temperate regions on the same meridian, taken as 45° (*provisional*) | Istiftāʾāt Jadīd 2/73, q. 139 |

When twilight never ends but the sun rises and sets, the general `HighLatitudeRule` is used for Fajr and Isha (*provisional*).
For short nights Sistani says: Maghrib and Isha after sunset, Fajr shortly before sunrise
([9080](https://www.sistani.org/arabic/qa/0268/), [11604](https://www.sistani.org/arabic/qa/11604/)). He gives no minutes there.
On fasting where it never gets dark: from when the light grows again ([23759](https://www.sistani.org/arabic/qa/23759/)). With the default
`AngleBased`, Isha and Fajr take about a quarter of the night, so they come closer to sunset and sunrise as nights get shorter:
in a night of three hours, about 45 minutes. We keep that, because no body gives minutes. Where the sun does not reach Maghrib's angle, Maghrib takes the share of the night at 45° (*provisional*).

**Known limits**

- `NightFractionAt45`, the default of the Muslim World League preset, starts and ends abruptly: on the first night that the sun does not
  reach the angle, the time jumps. In London in 2027 Fajr moves by 97 minutes on 23 May and Isha by 109 on 15 July; in Oslo by up to
  149. This is the decree as we read it. `AngleBased` changes by a few minutes a day.
- `GetLocalAdhan` and `GetLocalStart` are an hour off for a time before the clock change on the day of the change; the UTC times are right.
- On very short nights a city's Isha can fall after the next day's Fajr, for example in Tromsø in mid-May with the rule
  `ReferenceLatitude`. No listed city does this with its default settings. We know of no ruling, so it stays as in the dataset.
- Paris: with a `NightRule` of the user's own, Isha is 3 minutes early. The dataset has corrected this after release 1.0.1.
- `MiddleOfNight` places Isha and the next Fajr together at midnight. They can differ by up to
  0.6 min to latitude 65.5°, and by a few minutes next to the midnight sun.
