# Batch 20: a thing, and the backpack (C2, C3) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A crate is a recipe of a few numbers that a generator turns into frozen measures (size, weight, volume,
footprint). It lies on the ground and both windows see it with the weight its recipe gives. A player picks it up,
puts it down and hands it to a friend; each is one booked change of owner in the ledger, and the backpack holds a
limited weight and volume. A bot run checks that a crate is never in two backpacks or in none, while cell servers
hand players over and one is frozen and replaced.

**Architecture:**
- **Pure rules in `Gametest.Logic`** (`Things/`): `CrateRecipe` → `CrateMeasures` (the generator, rounded once),
  `Backpack` (limits and what fits).
- **PR 20.1:** crates from the preset lie on the ground in every cell server; the cell sends what lies near each
  member (protocol version 11, the recipe on the wire, not the form); the client draws a plain box of the measured
  size with a weight label.
- **PR 20.2:** the ledger books things as well as cells (an asset per thing, amount 1). A crate's owner is the
  `ground` or a player; the ledger keeps where on the ground it lies. Cell servers ask the ledger every two seconds
  where the things are; pick up, put down and hand over are each one booking, checked first by the cell for reach and
  for the backpack's limits. A player's carried things travel in the hand-over between cell servers.
- **PR 20.3:** the bots pick up crates, hand them over and put them down while crossing the border; the bot check
  reads the ledger and the bots' records and goes red when a crate is in two places, in none, or astray.

**Tech Stack:** .NET 10, MessagePack, NATS.Net, Npgsql 11.0.0, PostgreSQL 17, xUnit, Godot 4.7.1 .NET.

**Spec:** the roadmap, `origin/batch/7-roadmap:docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, section
"Batch 20: a thing, and the backpack (C2, C3)", approved by the owner on 19 December 2026; `docs/steps.md` C2 and C3;
concept 17.1, 16.9 and rule 11.

## Global Constraints

- **Branches.** PR 20.1 = Tasks 1–2 on `batch20/pr1-crate` (stacked on `batch19/pr2-trial`); PR 20.2 = Tasks 3–5 on
  `batch20/pr2-backpack`; PR 20.3 = Tasks 6–7 on `batch20/pr3-bots`. Each stacked on the one before.
- **The crate's recipe** (`CrateRecipe`, the AI's first figures, labelled; no trial, no `recipes/` or `measures/`
  file: those are the sheets' and need the owner): `WidthMm` 200–1200, `DepthMm` 200–1200, `HeightMm` 150–1000,
  `WallMm` 6–30 (less than half of each side), `DensityKgM3` 300–900, `Seed` ≥ 0. `CrateRecipe.First` = 500, 350,
  300, 12, 600, 1 (a plywood crate). Out-of-range values throw, as `CarbineRecipe` does.
- **The frozen measures** (`CrateMeasures.Of(recipe)`, worked out once, never changed): `WidthMm`, `DepthMm`,
  `HeightMm` as given; `VolumeMl` = W × D × H / 1000 (outer); `WeightG` = (outer − inner volume) × density, with
  inner = (W − 2·wall)(D − 2·wall)(H − 2·wall), in integer arithmetic, rounded half away from zero once to whole
  grams; `FootprintCm2` = W × D / 100, rounded the same way. For `First`: 5803 g, 52 500 ml, 1750 cm².
- **The backpack** (`Backpack`, the AI's first figures): at most 30 000 g and 65 000 ml. `Fits(carried, thing)`
  when both sums stay within. One `First` crate fits; two do not (105 000 ml).
- **Reach:** a player picks up a crate whose centre is within 200 cm of their feet (ground plane); hands over to a
  player within 300 cm on the same cell server; puts down at their feet.
- **The wire, version 11** (`Protocol.Version = 11`; tags continue from 15):
  - 16 `ThingsNear([Key(0)] uint Turn, [Key(1)] ThingSeen[] Things)`, server → client, unreliable, every 10 turns,
    also when empty; `ThingSeen([Key(0)] int Id, [Key(1)] int XCm, [Key(2)] int ZCm, [Key(3)] CrateRecipeWire
    Recipe)` for each crate on the ground within `Outbox.RangeCm` of the member, the nearest 24 at most (`Cell.MaxThingsSent`); `CrateRecipeWire` carries the six
    recipe numbers (`short` mm, `short` density, `int` seed). The client works out the measures with the same
    generator.
  - 17 `PickUp([Key(0)] int ThingId)`, 18 `PutDown([Key(0)] int ThingId)`, 19 `GiveThing([Key(0)] int ThingId,
    [Key(1)] int ToPlayer)`: client → server, reliable.
  - 20 `BackpackNow([Key(0)] ThingSeen[] Carried, [Key(1)] byte Refusal)`: server → client, reliable, sent to a
    member whenever their carried things change or an action is refused. Refusals: 0 none, 1 out of reach,
    2 too heavy, 3 too big, 4 not yours, 5 not free (someone else has it), 6 no one to give to.
  - `HandOver` gains `[property: Key(9)] int[] Carried` (default empty).
- **The ledger, PR 20.2** (extends batch 19; batch 19's rows and checks keep working):
  - Every transfer, entry and balance has an **asset**: `cells` (the default, all of batch 19) or `crate-<id>`. The
    tables gain `asset text not null default 'cells'`; `ledger_balances`' key becomes `(account, asset)`. A thing
    asset's amount is always 1, and no account may hold more than 1 of it (`Invalid` otherwise).
  - A new holder account `ground`, and a new named source `world-placed`. A crate is created by booking 1 of
    `crate-<id>` from `source:world-placed` to `ground` with key `place-crate-<id>`; every cell server books the
    preset's crates at start, the first wins, the rest are `Duplicate`.
  - A booking to `ground` carries the place: `BookRequest` gains `[Key(5)] string Asset = "cells"`, `[Key(6)] int
    XCm = 0`, `[Key(7)] int ZCm = 0`; table `ledger_places(asset text primary key, x_cm int, z_cm int)` is written
    in the same transaction whenever a thing goes to `ground`, and deleted when it leaves.
  - `service.economy.things` (`Subjects.EconomyThings`): `ThingsRequest()` → `ThingsReply([Key(0)] ThingOwner[]
    Things)` with `ThingOwner(string Asset, string Owner, int XCm, int ZCm)` for every thing asset whose balance is
    1 somewhere.
  - Keys: pick up `pick-<thing>-<player>-<turn>`, put down `drop-<thing>-<player>-<turn>`, hand over
    `give-<thing>-<from>-<to>-<turn>`.
- **The cell's copy:** a cell server asks `service.economy.things` every 20 turns when the preset has crates; the
  answer replaces its ground list and its members' carried lists. Its own booked changes apply at once when the reply
  says `Booked`. The ledger decides: a refused booking changes nothing and sends a `BackpackNow` with the refusal.
- **The client:** a crate is a plain light-brown box of its measured size on the drawn ground, with a `Label3D`
  "crate, 5.8 kg" (kilograms to one decimal) above it; the HUD line "backpack 5.8 of 30 kg, 53 of 65 l" (litres
  rounded half up), hidden while empty. Keys: pick up **E** (gamepad button 2), put down **G** (button 13), give **R**
  (button 14); each acts on the nearest crate in reach, the first carried crate, and the nearest player in reach.
- **Presets:** key `"crates": [ { "xCm": …, "zCm": … } ]` (default none), each a `First` crate, ids 1, 2, … in order.
  A preset without it has no crate, so every older preset and frame is unchanged.
- **Unchanged:** strict build 0 warnings; coverage ≥ 80 %; Stryker ≥ 80 % on `src/Gametest.Logic/Things/` and on
  changed `src/Gametest.Logic/Ledger/` files; no locked path (`recipes/`, `measures/`, `sentences/`, `thresholds/`,
  `.github/` and the rest); the two-close frames stay byte-identical; batch 19's bot-check ledger lines still green.

## Review Focus

1. **Two players grab the same crate at once** (on the same or on two cell servers): one gets it, the other is
   refused "not free", and the crate is in exactly one backpack.
2. **A second crate does not fit** (65 l): refused "too big", nothing booked.
3. **A player carrying a crate crosses to another cell server:** the crate is still theirs on the new server at once
   (in the hand-over) and in the ledger; it is never on the ground and in the backpack at the same time.
4. **A crate handed to a player out of reach, or on another server,** is refused "no one to give to"; nothing moves.
5. **Batch 19's money ledger still holds:** cells and things in one ledger, the `cells` sum unchanged by things, and
   the ledger lines green.

---

### Task 1: the crate's recipe, its frozen measures, and the backpack (pure)

**Files:**
- Create: `src/Gametest.Logic/Things/CrateRecipe.cs`, `CrateMeasures.cs`, `Backpack.cs`
- Test: `tests/Gametest.Logic.Tests/Things/CrateRecipeTests.cs`, `CrateMeasuresTests.cs`, `BackpackTests.cs`

**Interfaces:**
- Produces: `sealed record CrateRecipe(int WidthMm, int DepthMm, int HeightMm, int WallMm, int DensityKgM3, int Seed)`
  with `static CrateRecipe First`; `sealed record CrateMeasures(int WidthMm, int DepthMm, int HeightMm, int WeightG,
  int VolumeMl, int FootprintCm2)` with `static CrateMeasures Of(CrateRecipe r)`; `static class Backpack` with
  `MaxWeightG = 30_000`, `MaxVolumeMl = 65_000`, `static BackpackFit Fits(IReadOnlyList<CrateMeasures> carried,
  CrateMeasures thing)` → `Fits`, `TooHeavy`, `TooBig` (weight checked first).

- [ ] **Step 1: Write the failing tests:** each recipe bound at both edges, and the wall rule; `First` gives exactly
  5803 g, 52 500 ml, 1750 cm²; a half-gram case rounds away from zero once; Review Focus 2 (`First` + `First` is
  `TooBig`); weight over 30 000 g is `TooHeavy` even when it also is too big.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects, the strict build, and Stryker** on `src/Gametest.Logic/Things/`
  (temporary config, not committed); ≥ 80 %.
- [ ] **Step 5: Commit** "A crate is a recipe, its measures are frozen, and a backpack has room for one".

### Task 2: crates lie on the ground and both windows see them (PR 20.1)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 11, `ThingsNear`, `ThingSeen`, `CrateRecipeWire`; only
  tag 16 in this PR), `src/Gametest.Rules/Preset.cs` (`"crates"`), `src/Gametest.Rules/Cell.cs` (`GroundThings`,
  `ThingsToSend(uint turn)` like `TracesToSend`), `src/Gametest.CellServer/CellHost.cs` (send, unreliable),
  `src/Gametest.Rules/BotCheck/BotTally.cs` (ignore), `client/Match.cs`
- Create: `client/CrateView.cs` (a pool of boxes with labels, like `TraceView`), `src/Gametest.Rules/CrateLook.cs`
  (`static string Label(CrateMeasures m)` → "crate, 5.8 kg"), `cluster/presets/crate-ground.json` (places
  (-110000, 0) and (-110000, 500) heading -9000, which faces -x, 10:00 fixed, clear, crates 3 m ahead at (-110300, 0) and (-110300, 500); one
  checkpoint `{ "frame": 120, "name": "crate-ground" }`; the valley floor of batch 17's trail presets)
- Test: `CodecTests` (version 11; round trip; the nearest `Cell.MaxThingsSent` = 24 crates at their widest fit `Outbox.MaxPacketBytes` (64 do not; ruling)), `CellThingsTests` (a member
  gets the crates within range every 10 turns, nothing on other turns, none beyond range, an empty message without
  crates), `PresetTests` (crates parsed; an older preset has none), `CrateLookTests`

**Interfaces:**
- Consumes: Task 1.
- Produces: `Cell.GroundThings` (`IReadOnlyList<(int Id, int XCm, int ZCm, CrateRecipe Recipe)>`, settable as a whole
  by Task 4), `Cell.ThingsToSend(uint turn)`.

- [ ] **Step 1: Write the failing tests.**
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** The client box is `BoxMesh` of the measured size in metres, on `OnGround`, light brown;
  the label a `Label3D` (billboard, fixed size, outline 8, white) 0.4 m above the box's top, drawn within 30 m.
- [ ] **Step 4: Run all three test projects and the strict build** (with the client).
- [ ] **Step 5: Commit** "A crate lies on the ground with the weight its recipe gives, in both windows".

The controller then runs the bot check (small form), draws the two-close frames (byte-identical) and a scratch frame
of `crate-ground`, and opens PR 20.1. The owner plays: "A crate lies on the ground with the weight its recipe gives,
the same in both windows."

### Task 3: the ledger books things (PR 20.2)

**Files:**
- Modify: `src/Gametest.Logic/Ledger/*` (asset on `Transfer`, `ground` account kind, `world-placed` source, a thing
  asset `crate-<id>` with amount 1 and holders ≤ 1, the sum per asset), `src/Gametest.Rules/Protocol/Internal.cs`
  (`BookRequest` Keys 5–7, `ThingsRequest`, `ThingsReply`, `ThingOwner`), `src/Gametest.Rules/Protocol/Subjects.cs`
  (`EconomyThings`), `src/Gametest.Rules/Ledger/*` (stores), `src/Gametest.Services.Economy/*` (schema with asset and
  `ledger_places`, the things endpoint), `src/Gametest.ServiceHost/ServiceEndpoints.cs`,
  `src/Gametest.Rules/BotCheck/LedgerCounts.cs` and `src/Gametest.BotCheck/LedgerReader.cs` (the batch 19 checks
  per asset; the printed `cells` line unchanged)
- Test: `TransferTests`, `LedgerBookTests` (Review Focus 1 and 5: a thing booked to a second holder is refused;
  `ground` to player and back; the `cells` sum ignores things), `EconomyModuleTests` (things query),
  `CodecTests`, `LedgerCountsTests`

- [ ] **Step 1: Write the failing tests.** - [ ] **Step 2: Run them to see them fail.** - [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects, the strict build, and Stryker** on the changed ledger files.
- [ ] **Step 5: Commit** "The ledger books things: one crate, one owner, and where it lies".

### Task 4: the cell picks up, puts down and hands over (PR 20.2)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (tags 17–20), `src/Gametest.Rules/Protocol/Internal.cs`
  (`HandOver` Key 9), `src/Gametest.Rules/Cell.cs` (carried things per member; `Release`/`Adopt` carry them;
  `TryPickUp`, `TryPutDown`, `TryGive` returning the booking to make or the refusal), `src/Gametest.CellServer/CellHost.cs`
  (create the preset's crates at start through the booking outbox; ask the things every 20 turns; book the actions;
  apply `Booked`, answer refusals with `BackpackNow`), `src/Gametest.Rules/BotCheck/BotTally.cs` (decode)
- Test: `CellThingsTests` (Review Focus 1 with two members and one crate; 2; 3 through `Release`/`Adopt`; 4; a stale
  things answer does not undo a booking the cell made after asking), `CodecTests`

- [ ] **Step 1: Write the failing tests.** - [ ] **Step 2: Run them to see them fail.** - [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects and the strict build.**
- [ ] **Step 5: Commit** "Pick up, put down and hand over, each one booked change of owner".

### Task 5: the backpack on the screen, and a preset to give a crate (PR 20.2)

**Files:**
- Modify: `client/project.godot` (actions `pick_up` E/button 2, `put_down` G/button 13, `give` R/button 14),
  `client/Match.cs` (send on the key's edge, as mark and fire do; the HUD line; nearest crate and player in reach from
  what the client sees), `tests/Gametest.Rules.Tests/InputMapTests.cs` only if it lists actions by name
- Create: `src/Gametest.Rules/BackpackText.cs` (the HUD line and the refusal words: "out of reach", "too heavy", "too
  big", "not yours", "someone else has it", "no one to give to"), `cluster/presets/crate-give.json` (as `crate-ground`,
  players 2 m apart, one crate between them)
- Test: `BackpackTextTests`, `InputMapTests` green, `PresetTests`

- [ ] **Step 1–5** as above; commit "The backpack on the screen, and E, G and R to pick up, put down and give".

The controller then runs the bot check (small and full form), the two-close frames and a scratch frame of
`crate-give`, and opens PR 20.2. The owner plays: "I give a crate to a friend and it is in one backpack, never two and
never none."

### Task 6: the bots carry crates (PR 20.3)

**Files:**
- Create: `cluster/presets/bots-crates.json` and `bots-crates-corner.json` (the places of `across-the-border` and
  `three-corner`, with one crate at each even bot's start place: the 15 even places of 30, by `Preset.PlaceFor`)
- Modify: `src/Gametest.Rules/BotCheck/BotTally.cs` (a bot actions list beside `Next`: at 2 s after the welcome an even
  bot picks up the crate at its feet; at 6 s it gives it to bot index + 1 if that bot is within 300 cm, else keeps it;
  at 45 s whoever carries a crate puts it down; the record line gains `carried` at leave, from the last `BackpackNow`),
  `src/Gametest.Bot/Program.cs` (send the actions reliably), `tools/bot-check.sh` (`export PRESET=bots-crates`, or
  `bots-crates-corner` in the full form)
- Test: `BotTallyTests` (the actions at their times; the record line round trip)

- [ ] **Step 1–5**; commit "The bots pick up, give and put down crates while crossing the border".

### Task 7: the bot check sees every crate in one place (PR 20.3)

**Files:**
- Modify: `src/Gametest.Rules/BotCheck/LedgerCounts.cs` (per thing asset: holders summing to 1 — "in two places" when
  more, "nowhere" when 0), `src/Gametest.Rules/BotCheck/Verdict.cs` (a line `bot check: things: crates N, picked up P,
  given G, put down D` and red reasons `things in two places N`, `things nowhere N`, `things astray N`), a pure
  `ThingCounts` comparing the bots' last `carried` with the ledger's owners (astray: a crate a bot believed it carried
  that the ledger gives to someone else, or the reverse), `src/Gametest.BotCheck/Program.cs`
- Test: `ThingCountsTests`, `VerdictTests`

- [ ] **Step 1–5**; commit "The bot check sees every crate in exactly one place".

The controller then runs the bot check in both forms (expected green, with crates given across the freeze), draws
the two-close frames, and opens PR 20.3.
