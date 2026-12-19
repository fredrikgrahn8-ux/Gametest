# Batch 16: time of day and weather (B7) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The world has weather (clear, fog, rain) that turns about once an hour. The time of day and the weather
change how far every channel carries, through one table, for the buoys and for players. The client shows fog and rain
plainly. The same walk past the valley buoy goes unnoticed in fog and is noticed on a clear night.

**Architecture:**
- **One table in `Gametest.Logic`** (`Conditions`): a percent per channel for the night and for each weather. Their
  product scales a sense's reach. `Sensing` and `Perceiving` take it; every existing call without it means "a clear
  day" (100 %), so nothing that exists changes.
- **The weather is kept by the world module like the clock:** a pure function of the `WorldClock` (its origin and the
  preset's start weather), so every cell server works out the same weather with no new message between servers. The
  cell sends it to the client next to the time of day (protocol version 8).
- **The client** looks the weather up in a small table in the rule library (`WeatherLook`): fog thickens the scene's
  fog, rain darkens the light and draws plain falling streaks. Clear is exactly today's scene.

**Tech Stack:** .NET 10, MessagePack, xUnit, Godot 4.7.1 .NET.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 16 (approved 19 December 2026, point 3:
"batch 16 pins the weather in the presets, so they change nothing"; point 4: the weather table is the AI's first
figures, in one table, labelled); concept 4.4 ("The weather turns about once an hour. The day is shared by the cluster")
and 6 (signature depends on "weather … time of day"); `docs/steps.md` B7. It builds on batch 11 (the clock), 12–13
(channels, sightline) and 15 (the filter).

## Global Constraints

- **Branch.** PR 16.1 = Tasks 1–3, on `batch16/pr1-weather`, stacked on `batch15/pr1-filter`. One pull request.
- **`Weather`** (`Gametest.Logic`, an enum of byte): `Clear = 0`, `Fog = 1`, `Rain = 2`.
- **`ChannelPercents`** (`Gametest.Logic`, a readonly record struct `(int Heat, int Sound, int Vibration, int Light)`)
  with `Of(Channels channel)` (one channel; throws on a set of more than one or None) and
  `static ChannelPercents Neutral` = 100 each.
- **The table** (`Conditions`, the AI's first figures, labelled so in its doc comment), in percent:

  | | Heat | Sound | Vibration | Light |
  |---|---|---|---|---|
  | night (over day) | 130 | 150 | 100 | 300 |
  | clear | 100 | 100 | 100 | 100 |
  | fog | 60 | 80 | 100 | 30 |
  | rain | 50 | 50 | 100 | 60 |

  `Conditions.Of(bool night, Weather weather)` = the weather's row, times the night row over 100 when night (integer,
  floored): a foggy night's sound is 120.
- **The reach:** `Sensing.ReachCm(strength, acuityPercent, conditionPercent)` = `strength × acuityPercent ×
  conditionPercent / 100`, floored (long arithmetic). The two-argument `ReachCm` stays and equals condition 100. The
  blocked-line weakening (sound 50 %, vibration 70 %) is applied to the strength first, as now; the condition scales
  the reach after.
- **New overloads, old ones unchanged in behaviour:** `Sensing.Notices(IReadOnlyList<Sense>, ChannelStrengths, int
  distanceCm, bool clearLine, ChannelPercents conditions)` and `Sensing.Notices(Sensor, …, ChannelPercents)`;
  `Perceiving.Perceives(ChannelStrengths, int distanceCm, bool clearLine, ChannelPercents conditions)`. The near rule
  (10 m) ignores the conditions.
- **Night:** `DayClock.IsNight(uint dayMs)` is true when `dayMs < SunriseMs || dayMs >= SunsetMs` (before 06:00 or
  from 18:00 on the 24-hour face).
- **The world's weather:** `WorldClock` gets `[property: Key(3)] Weather StartWeather = Weather.Clear` and
  `[property: Key(4)] bool WeatherTurns = false`. A reply from before the weather decodes as clear, not turning.
  - `WorldClock.WeatherAt(long nowUnixMs)`: the start weather when `WeatherTurns` is false. Otherwise the time since
    the world started (`OriginUnixMs + StartAtMs`) in whole turns of `WeatherTurnMs = 3_600_000`; turn 0 (and any
    time before the start) is the start weather; turn n ≥ 1 is `(StartWeather + Mix(OriginUnixMs, n)) % 3`, where
    `Mix` is a fixed 64-bit integer mixer (the SplitMix64 finaliser over `origin ^ (n × 0x9E3779B97F4A7C15)`). No
    `System.Random`.
  - `AssignmentReply.IsValid` refuses a start weather above 2.
- **The preset's "weather":** `"weather": { "is": "fog", "turns": false }`. `is` is `clear`, `fog` or `rain` (anything
  else is refused, as a bad clock is); `turns` defaults to false. A preset without "weather" is clear and does not
  turn: every existing preset is unchanged. `PresetClock` gets `Weather StartWeather` and `bool WeatherTurns`, with
  the default clear/false.
- **The cell:** `Cell.SetDay` also sets `Cell.Weather` from `clock.WeatherAt(nowUnixMs)`. Every sensing in the cell —
  the buoys' decisions, the filter (batch 15), and anything else that calls `Sensing` or `Perceiving` — passes
  `Conditions.Of(DayClock.IsNight(DayMs), Weather)`.
- **The wire, version 8:** `Protocol.Version = 8`. `Welcome` gets `[property: Key(7)] byte Weather = 0`; `WorldState`
  and `Positions` get `[property: Key(4)] byte Weather = 0`, everywhere `DayMs` is sent. The client refuses nothing
  new: an unknown value above 2 is drawn as clear.
- **`WeatherLook`** (`Gametest.Rules`, the AI's first look): `FogDensity` (clear = exactly the scene's 0.0002f; fog
  0.02f; rain 0.002f), `LightScale` (clear 1f, fog 0.8f, rain 0.6f: the sun's and the sky's energy are multiplied by
  it), `Rain` (true only for rain). Clear is exactly today's scene, so a clear-weather frame is byte-identical.
- **The presets `buoy-fog.json` and `buoy-night.json`:** one walk past the valley buoy (id 1, x = −120 000, z = 0).
  Places `(-100000, 2200)` heading −9000 and `(-100000, 2700)` heading −9000 (heading −9000 walks towards −x, as in
  `buoy-valley`). Walking forward passes the post at 22 m. `buoy-fog`: clock `"10:00"` fixed, weather fog, not
  turning. `buoy-night`: clock `"02:00"` fixed, weather clear, not turning. The figures that make it work: walking on
  soft ground gives sound 24, the buoy hears at 100 %, so 24 m by a clear day, 19 m in fog (unnoticed at 22 m), 36 m on
  a clear night (noticed); vibration 7 at 150 % is 10 m in every weather. Task 3 checks the ground along the walk is
  soft and the line clear, in a test.
- **The client** shows the weather plainly: fog by the fog density, rain by a plain particle rain around the camera
  (grey streaks, no texture) and the darker light. No word on the screen.
- **Unchanged:** strict build 0 warnings; coverage ≥ 80 %; Stryker ≥ 80 % on `Conditions.cs`; no locked path; no
  `sentences/` file (the owner adds `weather.feature`); the two-close frames stay byte-identical (no "weather": clear).

## Review Focus

1. **A clear day changes nothing:** with `ChannelPercents.Neutral` every reach equals the old one, at the exact edge
   (a body at exactly the reach is noticed; 1 cm beyond is not).
2. **Exactly 06:00 is day and 05:59 is night; exactly 18:00 is night.**
3. **The weather after a long run:** at the start plus exactly one hour the weather is turn 1's; one millisecond
   before it is still the start weather; a time before the world started gives the start weather; a world that does
   not turn keeps its weather after ten hours.
4. **The walk:** in `buoy-fog` a walker at 22 m from the valley buoy is not noticed; in `buoy-night` the same walker
   is; at 10:00 in clear weather the same walker is.
5. **A preset with a bad "weather"** (`"is": "snow"`, or `"is"` missing) is refused with a message naming the value,
   like a bad clock.

---

### Task 1: the table (rules)

**Files:**
- Create: `src/Gametest.Logic/Signature/Weather.cs`, `src/Gametest.Logic/Signature/Conditions.cs`
  (`ChannelPercents` and `Conditions`)
- Modify: `src/Gametest.Logic/Signature/Sensing.cs`, `src/Gametest.Logic/Signature/Perceiving.cs`
- Test: `tests/Gametest.Logic.Tests/Signature/ConditionsTests.cs`, and new cases in the existing Sensing and
  Perceiving tests

**Interfaces:**
- Produces: `Weather`, `ChannelPercents` (with `Of`, `Neutral`), `Conditions.Of(bool night, Weather weather)`,
  `Sensing.ReachCm(int, int, int)`, the new `Notices` and `Perceives` overloads, as in Global Constraints.

- [ ] **Step 1: Write the failing tests**
  - `ConditionsTests`: every cell of the table (clear day 100s; fog day 60/80/100/30; rain day 50/50/100/60; clear
    night 130/150/100/300; foggy night sound 120, heat 78, light 90; rainy night sound 75, heat 65, light 180);
    `ChannelPercents.Of` for each channel and throwing on `None` and on `Heat | Sound`.
  - `Sensing`: with `Neutral`, the result equals the old overload's at a reach's exact edge and 1 cm beyond (Review
    Focus 1); walking sound 24 at acuity 100: fog noticed at 1920 cm, not at 1921; clear night noticed at 3600, not
    3601; a blocked line at night: sound 24 → 12 × 150 % = 18 m.
  - `Perceiving`: within 10 m perceived in any weather; a standing person (heat 20) at 90 m is perceived on a clear
    night (104 m) and not by a clear day (80 m).
- [ ] **Step 2: Run them to see them fail** (`dotnet test tests/Gametest.Logic.Tests`): they do not compile.
- [ ] **Step 3: Implement** as in Global Constraints. The old overloads call the new ones with `Neutral`.
- [ ] **Step 4: Run the Logic tests**, then Stryker on `Conditions.cs` (≥ 80 %), with a temporary config and a test
  filter, as in earlier batches.
- [ ] **Step 5: Commit** "One table says how the night and the weather change each channel's reach".

### Task 2: the world's weather, in the cell and on the wire (rules)

**Files:**
- Modify: `src/Gametest.Rules/DayClock.cs` (`IsNight`), `src/Gametest.Rules/WorldClock.cs`,
  `src/Gametest.Rules/Preset.cs`, `src/Gametest.Rules/Protocol/Internal.cs` (`IsValid`),
  `src/Gametest.Rules/Protocol/Messages.cs` (version 8, the weather keys), `src/Gametest.Rules/Cell.cs`, and wherever
  the cell server and the world module build `Welcome`, `WorldState`, `Positions` and the `WorldClock`
- Test: `DayClockTests`, `WorldClockTests`, `PresetTests`, `CodecTests`, and a new `CellWeatherTests`

**Interfaces:**
- Consumes: Task 1's `Weather`, `Conditions`, the new overloads.
- Produces: `DayClock.IsNight(uint)`, `WorldClock.WeatherAt(long)`, `WorldClock.WeatherTurnMs`,
  `PresetClock.StartWeather` / `WeatherTurns`, `Cell.Weather`, the keys in Global Constraints. Task 3 reads the weather
  from `Welcome.Weather`, `WorldState.Weather` and `Positions.Weather`.

- [ ] **Step 1: Write the failing tests**
  - `DayClockTests`: Review Focus 2 (`Parse("06:00")` is day, `"05:59"` night, `"18:00"` night, `"17:59"` day).
  - `WorldClockTests`: Review Focus 3; a turning world gives a fixed sequence for a fixed origin (pin the first six
    turns' values in the test, worked out once); the start weather for turn 0; not turning keeps the start weather
    after ten hours; the default `WorldClock` is clear and not turning.
  - `PresetTests`: `"weather": {"is": "rain", "turns": true}` reads; no "weather" gives clear/false; Review Focus 5.
  - `CodecTests`: the version is 8; `Welcome`, `WorldState`, `Positions` and `AssignmentReply` round-trip the weather;
    a reply without keys 3–4 of the clock decodes clear and not turning; a start weather of 3 is invalid.
  - `CellWeatherTests`: Review Focus 4 at the rule level, with the walk's places: a walking member at (−120 000,
    2200), 22 m from the valley buoy, on soft ground (the test asserts `GroundKind.Soft`), not
    noticed in fog at 10:00, noticed at 02:00 clear, noticed at 10:00 clear; the filter: a standing other at 90 m is
    in a receiver's `WorldState` on a clear night and not on a clear day; `Welcome` and `WorldState` carry the
    cell's weather.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** as in Global Constraints. Find every call of `Sensing` and `Perceiving` in the cell and
  pass the conditions; the old `SetDay` callers (cell server start, re-registration) need no change beyond it.
- [ ] **Step 4: Run all three test projects** and the strict build of the whole solution (the client and the bots
  compile against the new messages).
- [ ] **Step 5: Commit** "The world module keeps the weather like the clock, and the cell hears through it".

### Task 3: the weather on the screen, and the two presets (client and cluster)

**Files:**
- Create: `src/Gametest.Rules/WeatherLook.cs`, `cluster/presets/buoy-fog.json`, `cluster/presets/buoy-night.json`
- Modify: `client/Match.cs` (apply the look where `DayLight` is applied: fog density, the light scale on the sun and
  the sky, a rain particle node made in code, following the camera)
- Test: `tests/Gametest.Rules.Tests/WeatherLookTests.cs`, `tests/Gametest.Rules.Tests/BuoyWalkPresetTests.cs`

**Interfaces:**
- Consumes: Task 2's weather on `Welcome`, `WorldState`, `Positions`; `DayLight` as it is applied now.
- Produces: `WeatherLook.Of(byte weather)` returning `(float FogDensity, float LightScale, bool Rain)`; an unknown
  value gives clear.

- [ ] **Step 1: Write the failing tests**
  - `WeatherLookTests`: clear is exactly 0.0002f / 1f / false (compare with a tolerance, never float `==`), fog and
    rain as in Global Constraints, 3 and 255 give clear.
  - `BuoyWalkPresetTests`: both presets load; their places and headings as in Global Constraints; their clock and
    weather; along the walk from x = −100 000 to −140 000 at z = 2200 every 10 m is `GroundKind.Soft`; the line from
    the valley buoy to (−120 000, 2200) is clear (`Sightline.Clear` on the baked map); the walker's sound reach in fog
    is under 22 m and on the clear night over it.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** `WeatherLook`, the presets, and the client. The client applies the look whenever the
  weather it last had changes (and once at the start), never by comparing floats. Rain is a `GPUParticles3D` (or
  `CPUParticles3D` if the headless frame kit cannot draw GPU particles) with plain grey quads, made in code, not in
  `Match.tscn`.
- [ ] **Step 4: Run all three test projects and the strict build** (with the client).
- [ ] **Step 5: Commit** "Fog and rain on the screen, and two walks past the valley buoy".

The controller then draws the two-close frames (byte-identical) and scratch frames of the two presets and of rain, runs
the bot check (version 8), and writes the pull request.
