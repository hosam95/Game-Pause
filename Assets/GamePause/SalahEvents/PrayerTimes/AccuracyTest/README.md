# Prayer Time Accuracy Test

A general, data-driven accuracy test for the prayer-time calculation module
(`GamePause.SalahEvents.PrayerTimes`). It computes all six prayer times with the **real
C# calculation module** for **4,048 reference records** (24,288 prayer-time
comparisons) taken from a trusted online source (the AlAdhan API) and compares the
results against the reference.

The dataset is bundled as a Unity asset (`Resources/prayer_times_dataset.json`), so the
test runs **fully offline** — no network access is needed at test time.

---

## Running the test

### 1. Inspector button (single click)
1. Add the `PrayerTimeAccuracyTester` component to any GameObject.
2. Press the **Run Accuracy Test** button in the Inspector.

The result counters populate on the component, a full report is logged to the
Console, and the `onTestingDone` UnityEvent fires (wire it to your own UI if needed).

### 2. Editor window
Menu **Game Pause → Prayer Time Accuracy Test** → **Run Full Accuracy Test**.
Shows the same report in a scrollable window, plus **Save Outlier CSV** which writes
every deviation of ≥2 minutes to `Temp/prayer_accuracy_outliers.csv`.

### 3. PlayMode tests (CI / headless)
Seven NUnit PlayMode tests in `Tests/PrayerTimeAccuracyPlayModeTests.cs` assert the
accuracy thresholds (they fail the build if accuracy regresses):

```
"…/Unity.exe" -batchmode -quit -nographics -projectPath "F:/Unity Projects/Game Pause" \
  -runTests -testPlatform playmode -assemblyNames GamePause.SalahEvents.PrayerTimeAccuracyTests -logFile -
```

(Use `-assemblyNames` to run only this suite and skip unrelated tests in the project.)

### 4. Plain function call
```csharp
var dataset = PrayerTimeAccuracyTester.LoadDataset();          // Resources.Load + JsonUtility
var report  = PrayerTimeAccuracyEngine.Evaluate(dataset);      // 4048 records, ~40 ms
Debug.Log(PrayerTimeAccuracyTester.FormatReport(report));
```

---

## The dataset

**Source:** AlAdhan API v1 (`https://api.aladhan.com/v1/timings`). Its internal engine
is the Meezaan/PrayerTimes.org algorithm family — the same reference family most Islamic
apps use. Downloaded for the year **2026**, one sample every **4 days**.

**Shape:** 4,048 records = 44 (city × method × Asr-school) combinations × 92 dates.
Each record stores the reference times for six prayers (Fajr, Sunrise, Dhuhr, Asr,
Maghrib, Isha), so the full test performs **24,288 comparisons**.

### Record schema

| Field | Meaning |
|---|---|
| `city`, `country` | Location name |
| `lat`, `lon` | WGS-84 coordinates (degrees) |
| `tz` | IANA timezone identifier |
| `date` | Gregorian date `YYYY-MM-DD` |
| `method` | Calculation method name (enum name, see below) |
| `method_id` | AlAdhan numeric method id |
| `asr_school` | `Standard` (Shafi, 1× shadow) or `Hanafi` (2× shadow) |
| `hijri_day`, `hijri_month_number` | Hijri date (day, month 1–12) |
| `utc_offset` | UTC offset **at local noon** of `date`, in hours |
| `fajr` … `isha` | Reference times, `HH:MM` 24h local wall clock |
| `ramadan` | `true` for UmmAlQura records in Hijri month 9 (Ramaḍān) |

### Reference conventions (important)

- **Timezone / DST:** the reference local times follow the UTC offset **at local noon**
  of the record date. This was verified empirically against the API on all 6
  DST-transition days inside the date range, so the engine must apply the same
  per-record offset (stored in `utc_offset`) rather than a fixed zone offset.
- **Rounding:** the reference rounds each computed time by **+30 s then truncates** to
  the minute (PrayTimes `modifyFormats` behavior). The engine replicates this so the
  comparison isolates astronomical accuracy, not rounding.
- **High-latitude rule:** the reference uses `ANGLE_BASED` (the API default). In winter
  at high latitudes the Fajr/Isha angle is sometimes unreachable (326 records); the
  engine applies the same `ANGLE_BASED` clamp (portion = angle/60 × night) so those
  records are still comparable.
- **UmmAlQura Ramadan:** during Ramaḍān UmmAlQura sets **Isha = Maghrib + 120 min**
  (instead of the 90-min interval). These 32 records are flagged `ramadan: true` and the
  engine applies the same rule, so the comparison again measures astronomy only.

### Locations (21 cities, 20 IANA timezones)

| City | Country | Lat | Timezone | Method(s) |
|---|---|---:|---|---|
| Auckland | New Zealand | −36.9° | Pacific/Auckland | MuslimWorldLeague |
| Cape Town | South Africa | −33.9° | Africa/Johannesburg | MuslimWorldLeague |
| Sydney | Australia | −33.9° | Australia/Sydney | MuslimWorldLeague |
| Singapore | Singapore | +1.4° | Asia/Singapore | Singapore |
| Kuala Lumpur | Malaysia | +3.1° | Asia/Kuala_Lumpur | MuslimWorldLeague |
| Mecca | Saudi Arabia | +21.4° | Asia/Riyadh | UmmAlQura |
| Jeddah | Saudi Arabia | +21.5° | Asia/Riyadh | UmmAlQura |
| Karachi | Pakistan | +24.9° | Asia/Karachi | Karachi |
| Cairo | Egypt | +30.0° | Africa/Cairo | EgyptianAuthority |
| Tokyo | Japan | +35.7° | Asia/Tokyo | MuslimWorldLeague |
| Tehran | Iran | +35.7° | Asia/Tehran | Qom, Tehran |
| New York | USA | +40.7° | America/New_York | ISNA |
| Istanbul | Turkey | +41.0° | Europe/Istanbul | MuslimWorldLeague |
| Toronto | Canada | +43.7° | America/Toronto | ISNA |
| Paris | France | +48.9° | Europe/Paris | MuslimsOfFrance |
| London | UK | +51.5° | Europe/London | MuslimWorldLeague |
| Moscow | Russia | +55.8° | Europe/Moscow | Russia |
| Stockholm | Sweden | +59.3° | Europe/Stockholm | MuslimWorldLeague |
| Oslo | Norway | +59.9° | Europe/Oslo | MuslimWorldLeague |
| Helsinki | Finland | +60.2° | Europe/Helsinki | MuslimWorldLeague |
| Reykjavik | Iceland | +64.1° | Atlantic/Reykjavik | MuslimWorldLeague |

### Calculation methods (all 10 supported by the module)

| Method | Records | Tested in |
|---|---:|---|
| MuslimWorldLeague | 2,024 | 11 cities (the API default, globally used) |
| ISNA | 368 | New York, Toronto |
| UmmAlQura | 368 | Mecca, Jeddah |
| EgyptianAuthority | 184 | Cairo |
| Karachi | 184 | Karachi |
| MuslimsOfFrance | 184 | Paris |
| Qom | 184 | Tehran |
| Russia | 184 | Moscow |
| Singapore | 184 | Singapore |
| Tehran | 184 | Tehran |

Each method is tested in the country that actually uses it (MuslimWorldLeague in 11
countries, since it is the common default). The **Asr school is exactly 50/50**
(2,024 Standard + 2,024 Hanafi records), so both shadow factors (1× and 2×) are
equally stress-tested.

### Deliberate edge-case coverage

- **Seasons** — 92 evenly spaced dates across 2026 (sun declination −23°…+23°).
- **High latitudes** — Reykjavik 64.1°N (Fajr/Isha unreachable in winter → 326
  records exercise the high-latitude clamp), Helsinki/Oslo/Stockholm 59–60°.
- **Equator** — Singapore 1.4°N, Kuala Lumpur 3.1°N (day ≈ 12 h year-round).
- **Southern hemisphere** — Auckland, Cape Town, Sydney (seasons inverted).
- **Longitude/timezone span** — −79.4° (Toronto) to +174.8° (Auckland), 20 timezones,
  several with DST transitions inside the range.
- **UmmAlQura Ramadan policy** — 32 records (2026-02-18 → 2026-03-18, Hijri month 9).

### Regenerating / extending the dataset

`Tools/regenerate_dataset.py` is self-contained and reproduces the bundled dataset
byte-for-byte (validated). It downloads fresh data from the AlAdhan API and rebuilds
the JSON with the exact schema above.

```
python Tools/regenerate_dataset.py                    # download + build (~10 min)
python Tools/regenerate_dataset.py --from-raw DIR     # build from cached raw responses
python Tools/regenerate_dataset.py --out FILE         # custom output path
```

Requires Python 3.9+ and `requests` (on Windows without system tz data: `pip install
tzdata`). Cached raw responses are written to `Tools/raw/` and skipped on re-runs.
To add cities, methods, or a finer date step, edit `CITIES`, `METHODS`, `ASR_VARIANTS`
or the `YEAR/STEP_DAYS/N_DATES` constants at the top of the script, then overwrite
`Resources/prayer_times_dataset.json` and re-run the test.

---

## Accuracy results

From the C# engine with the World Prayer Methods sun formulas. The old column is the engine before them (NOAA formulas).

| Metric (4,048 records, 24,288 comparisons) | Old | Now |
|---|---:|---:|
| Within ±1 min | 93.56% | **97.84%** (23,763) |
| Within ±2 min | 98.56% | **99.03%** |
| Within ±5 min | 99.93% | **99.88%** |
| Mean absolute error | 0.431 min | **0.141 min** |
| Max absolute error | 11 min | **12 min** |
| Fajr, Sunrise, Dhuhr, Maghrib, Isha | 83.0–100% within ±1 min | **Every one equal to the reference** |
| Asr within ±1 min | 92.84% | **87.03%** |

### Per method

| Method | mean\|d\| | ±1 min | max |
|---|---:|---:|---:|
| EgyptianAuthority | 0.074 | 100.0% | 1 |
| ISNA | 0.077 | 100.0% | 2 |
| Karachi | 0.077 | 100.0% | 1 |
| MuslimWorldLeague | 0.184 | 96.5% | 12 |
| MuslimsOfFrance | 0.128 | 97.9% | 2 |
| Qom | 0.106 | 99.5% | 2 |
| Russia | 0.214 | 94.3% | 4 |
| Singapore | 0.073 | 100.0% | 1 |
| Tehran | 0.106 | 99.5% | 2 |
| UmmAlQura | 0.072 | 100.0% | 1 |

### Asr

Every remaining difference is an Asr, and Asr is further from AlAdhan than before. The evidence says that AlAdhan is the one that is
off, so the formula stays as it is in World Prayer Methods:

- **NASA/JPL agrees with this engine.** Against 1,272 records from the DE421 ephemeris (8 cities up to 63° N, both Asr schools, night
  rule `None`), within ±1 min: Sunrise, Dhuhr, Asr and Maghrib 100%, Isha 99.1% (max 2), Fajr 98.7% (max 6). The file,
  `prayer_times_dataset_jpl.json`, is on the branch `3-accuracy-test-more-data` and not in this folder yet.
- **It is not a different definition of Asr.** The JPL file sets the shadow angle by the sun at noon, this engine by the sun at Asr.
  In all these records that changes Asr by at most 0.4 min.
- **AlAdhan's Asr fits an old position of the sun better.** With the sun of 24 hours earlier, 94.9% of its Asr times are within ±1 min;
  with the sun at Asr, 85.3% (a simple formula, only for this comparison). That it uses an old position is our inference. It does not
  explain the largest differences, up to 12 min in Reykjavik in winter, where the shadow angle is very shallow.

---

## File layout

```
Assets/GamePause/SalahEvents/PrayerTimes/AccuracyTest/
├── README.md                          ← this file
├── Runtime/                           asmdef: GamePause.SalahEvents.PrayerTimeAccuracyTest.Runtime
│   ├── PrayerTimeAccuracyEngine.cs    core: real module → 6 times per record + report
│   ├── PrayerTimeAccuracyModels.cs    JsonUtility-compatible POCOs (public fields)
│   ├── PrayerTimeAccuracyTester.cs    MonoBehaviour, [Button], counters, events
│   ├── PrayerButtonAttribute.cs       local [Button] (not built into Unity 6000.x)
│   └── GamePause.SalahEvents.PrayerTimeAccuracyTest.Runtime.asmdef
├── Editor/                            asmdef: …Editor
│   ├── PrayerTimeAccuracyTestWindow.cs  menu window + run + CSV export
│   ├── PrayerButtonDrawer.cs            inspector button rendering
│   └── GamePause.SalahEvents.PrayerTimeAccuracyTest.Editor.asmdef
├── Tests/                             asmdef: GamePause.SalahEvents.PrayerTimeAccuracyTests (PlayMode)
│   ├── PrayerTimeAccuracyPlayModeTests.cs  7 threshold tests
│   └── GamePause.SalahEvents.PrayerTimeAccuracyTests.asmdef
├── Resources/
│   └── prayer_times_dataset.json      1.7 MB, 4,048 records (loaded via Resources.Load)
└── Tools/
    └── regenerate_dataset.py          self-contained dataset (re)generator
```

## Technical notes

- **Engine isolation:** the engine calls the public calculator API
  (`PrayerTimeCalculator.Calculate`) configured like the reference: the `AngleBased`
  high-latitude rule and the dataset's UmmAlQura Ramadan flag. Only reporting concerns
  (+30 s rounding, noon UTC offset) live in the engine, so the test measures the same
  code the game uses.
- **JsonUtility:** the model POCOs use public fields with exact JSON key names
  (no nullables, no dictionaries) to stay compatible with `JsonUtility`.
- **`[Button]`:** Unity 6000.2.10f1 has no built-in `UnityEngine.Button` attribute;
  `PrayerButtonAttribute` + `PrayerButtonDrawer` provide it.
- **PlayMode test asmdef:** must **not** set `includePlatforms: ["Editor"]` — the test
  framework classifies EditorOnly assemblies as EditMode and silently skips them in
  `-testPlatform playmode` runs. The test asmdef uses `includePlatforms: []` +
  `defineConstraints: ["UNITY_INCLUDE_TESTS"]` + `overrideReferences` + precompiled
  `nunit.framework.dll` (same shape as the project's existing calculator test asmdef).
- **Unity 6000.x C# caveat:** interpolated-string alignment takes a plain integer
  (`{x,6}`); a `>` prefix (`{x,>6}`) is a compile error (CS1525).
