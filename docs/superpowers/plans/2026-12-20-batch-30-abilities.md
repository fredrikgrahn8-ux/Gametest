# Batch 30: the tool in hand gives two named abilities (D5) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two tools go in the tool hand: the **breaching tool** (batch 26's test tool, renamed) and a new **cutting
torch**, both plain boxes. The tool in the tool hand gives two named abilities, shown as two buttons at the bottom
right of the screen; when the tool in hand changes, the two buttons change. A press is heard by the cell server, which
checks that the tool is in hand, logs it and answers; the button reads "used" for two seconds. What an ability *does*
against a disturbance is D6 (batch 31): here it does nothing else. The owner's sentence: *two buttons change when I
change tools* (D5).

**Architecture:**
- **What exists today (batch 29, on this branch).** `Gametest.Logic.Things` has `ThingKind` (crate 0, pack 1, cassette
  2, `Tool` 3, `Suit` 4), told from the recipe by `CellThings.KindOf`; `GearThings.TestTool` (400, 200, 150, 10, 800,
  seed 5) and `TestSuit`; `GearPlaces` (seventeen places; `PlacesFor(Tool)` = [`GearPlace.Tool`], 17) and a per-player
  `Gear` (one move at a time, 3 s into or out of a hand; a thing counts as where it was until its move ends).
  `Cell.TryPlace` answers a `PlaceThing` (tag 21) with a `BackpackNow` (tag 20; `Places`, the move under way, a
  `ThingRefusal` 0–10). The client's `hand` (H, pad 0) sends `ThingPick.ForHand(carried, places)`: the thing in the
  tool hand back to the backpack, or thing 0 into place 17, the server taking the first tool in the backpack.
  `GearText` writes the hands, worn and backpack lines (bottom left, up to y −264, x 16–516); `CrateLook.Name` says
  "test tool". Wire version 18 (`JobNow.Ore`). Preset recipe names: first, heavy, pack, cassette, tool, suit.
  Keys in use: W A S D C E G R L H U F Q 1, Shift, Ctrl, Tab, F1, Escape; pad buttons 0–4 and 6–15 and axes 0–5 (none
  free); `way` (Q) has no pad control of its own (pad: work held + left stick), the one `ComboActions` entry of
  `InputMapTests`. The steps panel (right edge, font 18, offsets −130/200 about the middle) and the work line (centre,
  y ≈ 210) are the silo's; the channels panel is on the left (to x ≈ 480).
- **This batch, one pull request.** A sixth kind, `Torch` (5), with its recipe `GearThings.CuttingTorch` (seed 7),
  going in the tool hand only; the test tool's words become "breaching tool". A pure `ToolAbilities` (new,
  `Gametest.Logic.Things`) holds the owner's approved first-draft table: each tool's two abilities in slot 1 and 2.
  A client message `UseAbility(thing, slot)` (tag 23) is answered by `AbilityUsed(thing, slot)` (tag 24) or a
  `BackpackNow` refusal (`NotInHand` 11, `NoSuchAbility` 12); wire version 19. `Cell.TryUseAbility` checks; `CellHost`
  logs. The client gets `ability_1` (key 2) and `ability_2` (key 3), on the pad the D-pad left and right while the work
  button is held; a pure `AbilityText` writes the bar; H with an empty tool hand takes the *next* tool in the backpack
  after the one last held, so H, H changes tools. A new preset `silo-tools` lays the two tools by the silo.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), the row "30 | D5 | the
tool in hand gives two named abilities | 1" and "What the owner is asked" points 1 (the table of the tools' abilities),
3 (new things as plain boxes, no look and no approve) and 5 (no locked path), approved by the owner on 20 December
2026. The table itself is the owner's approved first draft in `docs/next-roadmap-proposals.md` section 2 (on `main`),
**not** in the concept, and this batch does not put it there. Also `docs/steps.md` D5 (the owner's sentence above) and
its "Asked first" note; concept 3.2 ("The work uses the same eight places as combat … The tool in hand gives two
abilities in the same way as the weapon"), 3.7 "Eight abilities" (the weapon or tool in hand: 2; the suit's modules:
2; the chips: 4) and 3.8 ("The tools answer the disturbances. The tool in hand gives two named abilities … the player
swaps tools from the backpack in a few seconds"; the example's *Freeze the Counter*). Batch 26's plan (Rulings 9, 12
and 13: the test tool does nothing but be held until batch 30; H takes into an empty hand; the kind from the recipe).

## Global Constraints

- **Branch.** PR 30.1 = Tasks 1–5 on `batch30/pr1-abilities`, stacked on `batch29/pr1-price` (PR 29.1).
- **The PR stands on its own and keeps the bot check green**, small and full form, every line as in PR 29.1. No bot
  holds a tool or sends `UseAbility`, and no bot preset is changed; the bot check gains no line (Ruling 10).
- **Only D5.** An ability changes nothing in the world: no disturbance, alarm or countdown (D6), no sound or
  vibration, no draw on a cell, no wear, no change to the job, the silo's ore or the ledger; no cooldown. Tools are
  changed with batch 26's H (out, then in); a one-press swap is D7 (batch 32). Who sees what is held stays as batch 26
  built it (others do not).
- **The table of the tools' abilities, the owner's approved first draft of 20 December 2026** (labelled so in
  `ToolAbilities`' doc comment, in the PR body and in the report, with "first draft, the AI's; approved as a draft by
  the owner on 20 December 2026; not in the concept"):

  | Tool (`ThingKind`) | Slot 1 (key 2) | Slot 2 (key 3) | Answers (D6; doc comment only) |
  |---|---|---|---|
  | Breaching tool (`Tool`, 3) | *Freeze the Counter* (`FreezeTheCounter` 1) | *Read the Lock* (`ReadTheLock` 2) | the lock's countdown to an alarm |
  | Cutting torch (`Torch`, 5) | *Cool the Cut* (`CoolTheCut` 3) | *Brace* (`Brace` 4) | pressure rising; a casing that binds |

- **The AI's first figures of 20 December 2026, one table** (labelled so in `GearThings`' and `AbilityText`'s doc
  comments, in the PR body and in the report):

  | Figure | Value |
  |---|---|
  | The cutting torch's recipe (width, depth, height, wall mm, kg/m3, seed) | 500, 150, 150, 10, 900, 7: 2824 g, 11 250 ml, 750 cm2 ("cutting torch, 2.8 kg") |
  | Where it goes | the tool hand (`GearPlace.Tool`, 17) only, as the breaching tool |
  | "used" on a button after the server's answer | 2 s (`AbilityText.UsedMs` = 2000) |
  | Cooldown, effect, sound, charge drawn by a press | none (D6 sets them) |

- **The wire, version 18 → 19** (`Protocol.Version`):
  - `UseAbility([Key(0)] int ThingId, [Key(1)] byte Slot) : IMessage`, union tag 23, client to server, reliable.
  - `AbilityUsed([Key(0)] int ThingId, [Key(1)] byte Slot) : IMessage`, union tag 24, server to the presser only,
    reliable.
  - `ThingRefusal` gains `NotInHand = 11` (the thing is not in the tool hand) and `NoSuchAbility = 12` (slot not 1 or
    2). A refusal is sent as today's `BackpackNow` with it.
  - `PlayerState`, `HandOver`, `BackpackNow`'s fields and every other message are not touched (the ≤ 24-byte test of
    `PlayerState` stays exactly as it is).
- **The cell server's log lines**, exactly: heard, `ability: player <id> used <ability> of the <tool>` (e.g. `ability:
  player 1 used Freeze the Counter of the breaching tool`); refused, `ability: player <id> pressed <slot>, refused:
  <BackpackText.Refusal words>`; a non-member, nothing.
- **The input actions:** `ability_1`: key 2 (`physical_keycode` 50); `ability_2`: key 3 (`physical_keycode` 51); no pad
  control of their own. On the pad, D-pad left (button 13, `put_down`) and right (button 14, `give`) are the two
  abilities **while the work button is held**, and put down and give act on neither key nor pad while work is held
  (Ruling 7). `InputMapTests.ComboActions` = `way`, `ability_1`, `ability_2`. The input map is not a locked path.
- **The new HUD:** one label, `abilityBar`, anchored bottom right (`AnchorLeft`/`AnchorRight` 1, `AnchorTop`/
  `AnchorBottom` 1, `OffsetLeft` −760, `OffsetRight` −16, `OffsetTop` −44, `OffsetBottom` −16, right-aligned, font 20),
  visible only while a tool is in the tool hand. It overlaps neither the steps panel (ends 560 px down at 720), the work
  line, the channels panel nor the bottom-left lines (x ≤ 516; the suit line x ≤ 416).
- **Unchanged:** the two-close frames (nothing carried, so the bar stays hidden); every committed preset file (a new
  one is added); the bot check's lines, floors and standing faults; `PlayerState`; the job, its ways, prices and
  sounds; the ledger; the hand-over and the save (abilities hold no state); batch 26's move times.
- **Every build and test:** TDD; no `==` on floats in tests; no `System.Random`; no underscores in test names; strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true` with 0 warnings; coverage ≥ 80 %; Stryker
  ≥ 80 % on the changed `Gametest.Logic` files (`Things/ToolAbilities.cs`, `Things/GearThings.cs`,
  `Things/GearPlaces.cs`, `Things/CellThings.cs`; the enums have no mutants), with a temporary config whose `mutate` is
  limited to them (never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. None is needed: `recipes/` holds only the carbine's look
  table (`carbine.tsv`); a thing's recipe is a `CrateRecipe` in code, as the crate, cells, test tool and test suit are
  (Ruling 1). If one turns out to be needed, the PR stops there and asks. Never `git add -A`; every commit names its
  paths.
- **The PR body** starts with `## What the owner plays, and answers` (numbered Given/When/Then sentences and a fenced
  reply form ending with a figures line). The sentences are below Task 5.

## Review Focus

1. **A press is credited to the tool it names, and only while that tool is in the tool hand.** A press racing a change
   of tools (thing moving into the hand, already back in the backpack, given away) is refused `NotInHand`, never heard
   as the other tool's ability; a tool on its way *out* of the hand still counts as in it (batch 26's Ruling 4) (Task 3,
   `APressNamesTheToolInHand`, `APressDuringAChangeIsTheToolStillInHand`).
2. **A client's bad values never throw in the cell server**: slot 0, 3 or 255; thing 0, negative, not carried, a crate
   or a suit, a pending thing (Task 3, `EveryBadPressIsARefusal`).
3. **A press does nothing else**: no `JobNow`, no change to the signature, the job, the silo's ore, a charge or the
   ledger; the only messages are one `AbilityUsed` to the presser, or one `BackpackNow` refusal (Task 3,
   `AnAbilityChangesNothingYet`).
4. **The torch is a tool, not a cell**: it never lights the lamp, shows no charge, books no charge, and goes in no place
   but the tool hand (Task 1, `TheTorchIsNotACell`, `TheTorchGoesOnlyInTheToolHand`).
5. **The pad's combo does not steal the backpack's buttons away from the silo**: D-pad left and right put down and give
   as before while work is not held; while it is held they are the abilities and nothing is put down or given (Task 4,
   `AbilitiesArePressedByKeyOrByThePadWhileWorking`; the controller's run B).

## Rulings (the AI's, recorded for the owner's morning report)

1. **The cutting torch is a new kind with a recipe in code, a plain box.** `ThingKind.Torch` (5) and
   `GearThings.CuttingTorch` (500, 150, 150, 10, 900, seed 7), told from the recipe as every kind is (batch 26's Ruling
   13); preset recipe name `torch`. `recipes/` is not used: it holds the carbine's look, and no thing's recipe lives
   there. No look, no trial, no approve (roadmap point 3). *If wrong:* the recipe's figures, or a look later with a
   trial.
2. **The test tool becomes the breaching tool.** Same recipe, same kind value; only its words change ("breaching
   tool"), so `gear-valley` (file unchanged) now shows "breaching tool". The code names `ThingKind.Tool` and
   `GearThings.TestTool` stay, with doc comments saying so, to keep batch 26's code and tests untouched; the preset
   name `tool` still means it. A third, ability-less test tool would be one more box for nothing. *If wrong:* a new
   kind for the breaching tool and the test tool kept as it was.
3. **The table lives in code as `ToolAbilities`, labelled the AI's first draft approved as a draft by the owner on
   20 December 2026; it is not put in the concept.** The "Answers" column is only in the doc comment until D6 builds the
   disturbances. Names are words in `AbilityText.Name` (Rules), as places' words are in `GearText`. *If wrong:* one
   table to change; the owner moves it into the concept after stage D (proposals file, section 2).
4. **A press is heard, checked, logged and answered, and does nothing else.** The server checks the named thing is in
   the presser's tool hand and the slot is 1 or 2, logs `ability: …`, and answers `AbilityUsed`; the client marks the
   button "used" for 2 s after the answer. No cooldown: every press is heard (the client sends one per key press, edge
   detected). *If wrong:* D6 gives each ability its effect, its cooldown and its signature.
5. **An ability is heard anywhere the tool is in hand**, not only beside the silo: the buttons are the tool's, and D6
   decides where each one does something. On the pad the combo needs the work button, which holds only beside the silo
   (Ruling 7), so away from it only the keys press them. *If wrong:* `Cell.TryUseAbility` refuses out of the silo's
   reach with a new refusal.
6. **Two of the eight places are built: the tool hand's two.** Concept 3.7's eight are 2 for the weapon or tool in
   hand, 2 for the suit's modules and 4 for the chips; no module or chip with abilities exists yet, and an eight-button
   bar with six always empty adds HUD for nothing. The bar shows only while a tool is in the tool hand, named:
   `breaching tool · 2: Freeze the Counter · 3: Read the Lock`. *If wrong:* question 3.
7. **Keys 2 and 3; on the pad, the D-pad left and right while the work button is held.** Key 1 is `fire`, so the hand's
   two follow it, leaving 4 to 9 for the modules and chips. No pad control is free (batch 28's Ruling 6); the work
   button already stands the player still, so putting down and giving are not wanted while it is held, and they act on
   neither key nor pad then. *If wrong:* question 1 and 2.
8. **H, H changes tools; a one-press swap is D7.** With an empty tool hand, H now takes the first tool in the backpack
   *after the one last held* in carried order (wrapping), so the client sends that thing's id instead of thing 0. Two
   tools carried, one in hand: H puts it back (3 s), H takes the other (3 s). *If wrong:* `ThingPick.ForHand` takes the
   first again, and changing tools waits for D7.
9. **The wire changes once (version 19): two messages and two refusals.** The press names the thing and the slot, not
   the ability, so the server decides what slot 1 of the tool in hand is and a stale press cannot be credited to another
   tool. `PlayerState`, `HandOver` and `BackpackNow` are not touched. *If wrong:* an ability enum on the wire.
10. **The bots need nothing, and the bot check gains no line.** No bot carries a tool; a line would always read 0. `Gametest.Bot`
    and `Gametest.BotCheck` change only where the build makes a message `switch` take the two (ignored). *If wrong:* a bot that
    takes a tool and presses, and a line counting presses heard, once D6 gives presses an effect.
11. **The bar is at the bottom right**, below the steps panel, clear of the work line, the channels panel and the
    bottom-left lines; only while a tool is in hand, so the two-close frames stay byte-identical. *If wrong:* four
    offsets.
12. **A new preset, `silo-tools`**: `silo-valley`'s silo and places, with the breaching tool 100 cm and the cutting torch
    150 cm from the first window (as `gear-valley` lays its boxes), so E picks the breaching tool first. No committed
    preset changes. *If wrong:* two crate lines.

---

## PR 30.1: the tool in hand gives two named abilities (`batch30/pr1-abilities`)

### Task 1: the cutting torch and the table of abilities (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Things/ToolAbility.cs`, `src/Gametest.Logic/Things/ToolAbilities.cs`
- Modify: `src/Gametest.Logic/Things/ThingKind.cs` (`Torch = 5`; `Tool`'s doc: the breaching tool, batch 26's test
  tool), `GearThings.cs` (`CuttingTorch`; the figures table gains its column), `CellThings.cs` (`KindOf`, `CapacityWh`),
  `GearPlaces.cs` (`PlacesFor`)
- Test: create `tests/Gametest.Logic.Tests/Things/ToolAbilitiesTests.cs`; modify `GearThingsTests.cs`,
  `CellThingsTests.cs`, `GearPlacesTests.cs`, `LampTests.cs`

**Interfaces:**
- Produces:
  - `public enum ToolAbility : byte { None = 0, FreezeTheCounter = 1, ReadTheLock = 2, CoolTheCut = 3, Brace = 4 }`.
  - `public static class ToolAbilities`: `public const int PerTool = 2;` `public static IReadOnlyList<ToolAbility>
    Of(ThingKind kind)` — [FreezeTheCounter, ReadTheLock] for `Tool`, [CoolTheCut, Brace] for `Torch`, [] for the rest;
    `public static ToolAbility InSlot(ThingKind kind, byte slot)` — slot 1 or 2 of `Of(kind)`, else `None` (never
    throws); `public static bool HasAbilities(ThingKind kind)`. The doc comment holds the table of the Global
    Constraints with its label.
  - `GearThings.CuttingTorch { get; } = new(500, 150, 150, 10, 900, 7)`.
  - `CellThings.KindOf(CuttingTorch)` = `Torch`; `CapacityWh(Torch)` = 0; `IsCell(Torch)` false.
  - `GearPlaces.PlacesFor(Torch)` = [`GearPlace.Tool`].
- Every `switch` on `ThingKind` in the solution handles `Torch` (the implementer greps `ThingKind.` in `src` (with
  `Gametest.Bot` and `Gametest.BotCheck`) and `client`; the words are Task 4's).

- [ ] **Step 1: Write the failing tests.**
  - `ToolAbilitiesTests`: `TheBreachingToolFreezesTheCounterAndReadsTheLock` (`Of(Tool)` in that order);
    `TheTorchCoolsTheCutAndBraces`; `NothingElseHasAbilities` (crate, pack, cassette, suit: empty, `HasAbilities`
    false); `TheSlotsAreOneAndTwo` (`InSlot(Tool, 1)` FreezeTheCounter, `(Tool, 2)` ReadTheLock, `(Torch, 1)`
    CoolTheCut, `(Torch, 2)` Brace); `AnyOtherSlotIsNone` (0, 3, 255 for both tools; any slot for a crate);
    `EveryToolHasExactlyTwo` (`PerTool` 2; the four abilities are distinct and none is `None`).
  - `GearThingsTests`: `TheTorchMeasuresAsItsTableSays` (2824 g, 11 250 ml, 750 cm2 by `CrateMeasures.Of`);
    `TheTorchIsNotTheTestToolOrTheSuit`.
  - `CellThingsTests`: `TheTorchIsNotACell` (`KindOf` Torch, `CapacityWh` 0, `IsCell` false).
  - `GearPlacesTests`: `TheTorchGoesOnlyInTheToolHand` (`Goes(Torch, Tool)` true; every other place false).
  - `LampTests`: `ALampNeverDrawsFromATorch` (a torch carried before a pack: the lamp draws from the pack).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  FullyQualifiedName~Gametest.Logic.Tests.Things` — fails to compile on the new names.
- [ ] **Step 3: Implement** the signatures above.
- [ ] **Step 4: Run all test projects, the strict build, and Stryker** on the four Logic files (temporary config).
  Expected: green, 0 warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "The cutting torch, and each tool's two abilities as the owner's first draft".

### Task 2: the wire, version 19

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 19; `UseAbility`, `AbilityUsed`, their union tags and doc
  comments; `ThingRefusal.NotInHand`, `NoSuchAbility`; `ThingRefusal`'s summary names `UseAbility`)
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `SavingCodecTests.cs`

**Interfaces:**
- Produces: exactly the wire of the Global Constraints.

- [ ] **Step 1: Write the failing tests.** `ProtocolVersionIsNineteen` (replaces `ProtocolVersionIsEighteen`) and `TheProtocolVersionIsStillNineteen` (replaces
  `SavingCodecTests.TheProtocolVersionIsStillEighteen`);
  `UseAbility(7, 2)` and `AbilityUsed(7, 1)` round trip as `IMessage` with their fields; their union tags are 23 and
  24 (the first byte after the array header, as the other tag tests read it); `ThingRefusal` values 11 and 12; the
  `PlayerState` size test passes unchanged.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~Codec`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots; a `switch` over messages in
  the bots or the client that must be total gains the two, ignored). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A press of a tool's ability and its answer, protocol version 19".

### Task 3: the cell hears a press, and the host logs it

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/CellHost.cs`
- Test: create `tests/Gametest.Rules.Tests/CellAbilityTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces on `Cell`:
  - `public readonly record struct AbilityPress(ThingRefusal Refusal, ThingKind Tool, ToolAbility Ability)` (in
    `Cell.cs`'s namespace, beside `Shot`).
  - `public AbilityPress? TryUseAbility(int playerId, int thingId, byte slot)` — null for a player that is not a
    member. Otherwise, in this order: `slot` not 1 or 2 → `NoSuchAbility`; `thingId` < 1 or not carried → `NotYours`;
    pending → `NotFree`; its place (as `PlaceOf`, so a thing moving out of the hand is still in it, and one moving in is
    not yet) not `GearPlace.Tool` → `NotInHand`; else `None` with the tool's kind and `ToolAbilities.InSlot`. Changes no
    state at all. Never throws on a client's values.
- `CellHost`, in the client-message loop beside `PlaceThing`: `else if (fromClient is UseAbility use)`: when the answer
  is not null — `None`: log `ability: player <id> used <AbilityText.Name(ability)> of the <CrateLook.Name(tool)>` and
  `toPlayers.Add((envelope.PlayerId, true, new AbilityUsed(use.ThingId, use.Slot)))`; a refusal: log `ability: player
  <id> pressed <slot>, refused: <BackpackText.Refusal((byte)refusal)>` and add `cell.BackpackOf(envelope.PlayerId,
  refusal)` as `PlaceThing` does. The comment naming what comes on the client subject gains `UseAbility`.
  (`AbilityText.Name` and the refusal words are Task 4's; until then the host uses the enum names, and Task 4 changes
  the two calls. Or do Task 4 before Task 3: both orders build.)

- [ ] **Step 1: Write the failing tests** (`CellAbilityTests`, with the helpers of `CellGearTests`: a cell, a member,
  a breaching tool and a torch picked up, turns run until a move ends; 10 turns a second, so a hand move is 30 turns).
  - `TheBreachingToolInHandGivesItsTwo`: the breaching tool in the tool hand: slot 1 → (None, Tool, FreezeTheCounter);
    slot 2 → (None, Tool, ReadTheLock).
  - `TheTorchInHandGivesItsTwo`: (None, Torch, CoolTheCut) and (None, Torch, Brace).
  - `APressNamesTheToolInHand`: the breaching tool in hand, the torch in the backpack: a press naming the torch →
    `NotInHand`; one naming the breaching tool → heard.
  - `APressDuringAChangeIsTheToolStillInHand`: H back to the backpack started (turn t): a press of the breaching tool at
    t + 10 is heard; at t + 30 (move ended) → `NotInHand`; the torch on its way in, at t + 40 → `NotInHand`; at its end
    → heard as the torch.
  - `EveryBadPressIsARefusal`: slots 0, 3, 255 → `NoSuchAbility`; things 0, −1, 99 (not carried) → `NotYours`; a crate
    carried in the backpack and the suit worn → `NotInHand`; a thing whose give is pending → `NotFree`; none throws; a
    non-member → null.
  - `AnAbilityChangesNothingYet`: beside the silo, working fast, ten presses over ten turns: `JobOf`, `SiloOre`, the
    member's state and signature inputs, `Carried`, the places and the move under way equal those of a twin cell given
    the same turns without presses; no `JobNow` is sent the twin did not send.
  - `ThePressHoldsNothingAcrossAHandOver`: a member handed over with the tool in hand and adopted by a second cell: a
    press there is heard as the same ability (places carry, abilities hold no state).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  FullyQualifiedName~CellAbility`.
- [ ] **Step 3: Implement** in `Cell`, then `CellHost` (no unit tests for the host; the scratch runs check its lines).
- [ ] **Step 4: Run all test projects and the strict build** (every older `Cell*Tests` passes unchanged). Expected:
  green, 0 warnings.
- [ ] **Step 5: Commit** "The cell server hears a tool's ability pressed and says which, from the tool in hand".

### Task 4: the words, the pick of the hand, and the preset (pure)

**Files:**
- Create: `src/Gametest.Rules/AbilityText.cs`, `cluster/presets/silo-tools.json`
- Modify: `src/Gametest.Rules/CrateLook.cs` (`Name`), `BackpackText.cs` (`Refusal`), `ThingPick.cs` (`ForHand`),
  `Preset.cs` (`ParseRecipe`: `torch`, and its error message)
- Test: create `tests/Gametest.Rules.Tests/AbilityTextTests.cs`, `SiloToolsPresetTests.cs`; modify
  `CrateLookTests.cs`, `BackpackTextTests.cs`, `ThingPickTests.cs`, `GearTextTests.cs`, `PresetTests.cs` (texts that
  said "test tool" now say "breaching tool")

**Interfaces:**
- Produces:
  - `CrateLook.Name(Tool)` = `breaching tool`; `Name(Torch)` = `cutting torch` (labels `breaching tool, 2.5 kg`,
    `cutting torch, 2.8 kg`).
  - `BackpackText.Refusal(11)` = `not in hand`; `Refusal(12)` = `no such ability`.
  - `public static class AbilityText` (invariant culture):
    - `public const int UsedMs = 2000;` (doc: the AI's first figure of 20 December 2026).
    - `public static string Name(ToolAbility ability)` — `Freeze the Counter`, `Read the Lock`, `Cool the Cut`,
      `Brace`; `None` or another value throws `ArgumentOutOfRangeException`.
    - `public static string Bar(ThingKind? inHand, int usedSlot)` — empty for null or a kind with no abilities; else
      `<CrateLook.Name(kind)> · 2: <Name(slot 1)> · 3: <Name(slot 2)>`, with `, used` after the ability whose slot is
      `usedSlot` (0 for none; another value marks nothing).
    - `public static bool Pressed(bool keyPressed, bool workHeld, bool padPressed)` — `keyPressed || (workHeld &&
      padPressed)` (Ruling 7).
    - `public static bool BackpackKeysAct(bool workHeld)` — `!workHeld` (Ruling 7; one name for the client's rule).
  - `ThingPick.ForHand(IReadOnlyList<int> carried, IReadOnlyList<CrateRecipe> recipes, IReadOnlyList<byte>? places,
    int lastHeld)` — the thing in the tool hand → (it, 0); else the first carried thing in no place whose kind goes in
    the tool hand, searching from just after `lastHeld` in carried order and wrapping (from the start when `lastHeld`
    is 0 or not carried) → (it, 17); none → (0, 17), so the server answers `NothingGoesThere` as today. `recipes` shorter
    than `carried` throws `ArgumentException`.
  - `Preset`: recipe `torch` → `GearThings.CuttingTorch`; the message lists `first, heavy, pack, cassette, tool, suit or
    torch`.
  - `cluster/presets/silo-tools.json`: `silo-valley`'s seed, clock, weather, `"silo": true` and two places; crates
    `{ "xCm": -110100, "zCm": 0, "recipe": "tool" }` and `{ "xCm": -109850, "zCm": 0, "recipe": "torch" }`; one
    checkpoint `{ "frame": 120, "name": "silo-tools" }`.

- [ ] **Step 1: Write the failing tests.**
  - `AbilityTextTests`: `TheFourNames`; `NoneHasNoName`; `TheBreachingToolsBar` (`Bar(Tool, 0)` exactly `breaching
    tool · 2: Freeze the Counter · 3: Read the Lock`); `TheTorchsBar` (`cutting torch · 2: Cool the Cut · 3: Brace`);
    `AUsedAbilitySaysSo` (`Bar(Tool, 1)` `breaching tool · 2: Freeze the Counter, used · 3: Read the Lock`; `Bar(Torch,
    2)` `cutting torch · 2: Cool the Cut · 3: Brace, used`; `Bar(Tool, 3)` as unused); `NoToolNoBar` (null, crate,
    suit: empty); `AbilitiesArePressedByKeyOrByThePadWhileWorking` (the truth table of `Pressed`: key alone true; pad
    alone false; pad with work held true); `TheBackpackKeysRestWhileWorking`.
  - `CrateLookTests`: `TheToolsAreNamed` (`breaching tool`, `cutting torch`, and their labels); the test tool's old
    expectations updated.
  - `BackpackTextTests`: `TheAbilityRefusalsHaveWords`.
  - `ThingPickTests`: `HandPutsBackTheToolInHand` (as before, with recipes); `HandTakesTheNextToolAfterTheLastHeld`
    (carried [crate, breaching, torch], none placed: last held 0 → breaching; breaching → torch; torch → breaching
    (wraps)); `HandWithOneToolTakesIt` (last held that same tool → it); `HandWithNoToolAsksTheServer` ((0, 17));
    `AStaleLastHeldStartsFromTheTop` (last held 99 → the first tool).
  - `GearTextTests` / `PresetTests`: the words `breaching tool` where `test tool` was; `torch` parses; an unknown name's
    message lists torch.
  - `SiloToolsPresetTests`: loads; `Silo` true; the two crates are the breaching tool and the cutting torch, each
    within pick-up reach of place 1 and outside the silo's footprint, the breaching tool the nearer; place 1 is within
    `Silo.InReach`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~AbilityText|FullyQualifiedName~CrateLook|FullyQualifiedName~ThingPick|FullyQualifiedName~Preset|FullyQualifiedName~GearText|FullyQualifiedName~BackpackText"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build** (the client's `ForHand` call passes its recipes and a
  `lastHeld` of 0 until Task 5). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words for the two tools and their abilities, and H takes the next tool".

### Task 5: the client shows the two buttons and presses them

**Files:**
- Modify: `client/project.godot` (input actions `ability_1`, `ability_2`), `client/Match.cs`
- Test: modify `tests/Gametest.Rules.Tests/InputMapTests.cs`

**Interfaces:**
- Consumes: Tasks 2 and 4.
- `project.godot`: `ability_1` with key 2 (`physical_keycode` 50) and `ability_2` with key 3 (51), no pad event.
- `Match.cs`:
  - `abilityBar` as the Global Constraints say, added to the HUD with the gear lines and listed with them where the HUD
    is hidden (the `foreach` over `inBackpackLine, handsLine, …`).
  - From each `BackpackNow`: `toolInHand` = the carried thing whose place is 17 (id and kind), or none; when one is
    seen, `lastHeld` = its id (kept, reset in `OnWelcome`). The bar is `AbilityText.Bar(kind, usedSlot)`; when its text
    changes, print `match: abilities <text>` (or `match: abilities none` when it empties).
  - The `hand` press sends `ThingPick.ForHand(ids, recipes, places, lastHeld)`.
  - A press: `AbilityText.Pressed(key edge of ability_n, workHeld, padAbilityN)` (edges kept as for `way`; the pad's
    D-pad left/right caught in `_Input` beside `run`, as flags read and cleared each frame), while the window has the
    controls, is not smoke, and a tool is in hand: send `UseAbility(toolInHand, n)` and print `match: ability <n>`.
    With no tool in hand nothing is sent.
  - `AbilityUsed` for the thing still in hand: `usedSlot` = its slot until `UsedMs` has passed (then 0), and print
    `match: <name> used`. One for another thing is ignored.
  - `BackpackKeys`: put down and give act only when `AbilityText.BackpackKeysAct(workHeld)`; their `…WasDown` edges
    are still kept every frame, so letting go of work does not fire a press made while working.
- No test project reads `Match.cs`; the scratch runs and the strict build with the client check it.

- [ ] **Step 1: Write the failing tests** (`InputMapTests`): `ComboActions = ["way", "ability_1", "ability_2"]`; new
  `TheAbilitiesAreTwoAndThreeWithThePadsDPadWhileWorking`: `ability_1` has `"physical_keycode":50,`, `ability_2`
  `"physical_keycode":51,`, both with no gamepad control; `put_down` is still `button 13`, `give` `button 14`, `work`
  `button 15`. `NoTwoActionsShareAGamepadControl` passes unchanged.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~InputMap`.
- [ ] **Step 3: Implement** `project.godot`, then `Match.cs`.
- [ ] **Step 4: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "Two buttons at the bottom right name the abilities of the tool in hand".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form, and the full form once: green, every line as in PR 29.1;
- draws the two-close frames: byte-identical (nothing carried, the bar hidden); checks coverage;
- draws three scratch runs of `silo-tools` with scratch timelines (not committed), 60 frames a second, a fresh ledger
  each (the frame numbers are a guide; the controller sets them from the first run's log):
  - A, the buttons change: checkpoint 120 (no bar); `pick_up` at 150 and 210; `hand` at 270: checkpoint 480 (the hands
    line `… tool breaching tool`, the bar `breaching tool · 2: Freeze the Counter · 3: Read the Lock`); `ability_1` at
    500: checkpoint 540 (`… Freeze the Counter, used …`) and 660 (no `used`); `hand` at 700 and 900: checkpoint 1120
    (`cutting torch · 2: Cool the Cut · 3: Brace`, the hands line `… tool cutting torch`); `ability_2` at 1140:
    checkpoint 1180 (`… Brace, used`); the log lines `ability: player 1 used Freeze the Counter of the breaching tool`
    and `ability: player 1 used Brace of the cutting torch`, and `match: abilities …` twice;
  - B, pressing while working changes nothing: as A to frame 480, then `way` at 500 and 530 (fast), `work` down at 560
    and held to 3200, `ability_1` at 1200 and `ability_2` at 1300, `put_down` at 1400: checkpoint 3150 (step 1 `·
    done`, the same text as a twin run without the presses; the hands line still `… tool breaching tool`); the log has
    the two ability lines and no put-down; the done-step lines are those of the twin;
  - C, no tool, no press: `ability_1` at 150 with nothing carried: no bar, no `ability:` line, no `match: ability`;
  the frames and log lines go in the PR body; the bar overlaps neither the steps panel, the work line, the channels
  panel nor the bottom-left lines at 1280 × 720, and its longest text (`breaching tool · 2: Freeze the Counter, used ·
  3: Read the Lock`) stays inside the window;
- opens PR 30.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset silo-tools`, the silo beside the first window and two boxes at
   my feet, *when* I press **E** twice, *then* the backpack line names the breaching tool and the cutting torch, and the
   bottom right of the screen is empty.
2. *Given* that, *when* I press **H**, *then* after about 3 seconds the hands line says "tool breaching tool" and the
   bottom right says "breaching tool · 2: Freeze the Counter · 3: Read the Lock".
3. *Given* that, *when* I press **2**, *then* the button reads "Freeze the Counter, used" for two seconds, and the cell
   server's log says "ability: player 1 used Freeze the Counter of the breaching tool"; **3** does the same for "Read the
   Lock".
4. *Given* the breaching tool in hand, *when* I press **H**, wait, and press **H** again, *then* after about 6 seconds in
   all the hands line says "tool cutting torch" and the bottom right says "cutting torch · 2: Cool the Cut · 3: Brace":
   two buttons change when I change tools.
5. *Given* the cutting torch in hand by the silo, *when* I hold **F** to work and press **2** and **3** meanwhile,
   *then* the log names "Cool the Cut" and "Brace" of the cutting torch, and the steps, the silo's ore and what the buoy
   hears are as they would be without the presses: what an ability does comes in batch 31.
6. *Given* the pad, *when* I hold the work button by the silo and press the D-pad left and right, *then* the two
   abilities are pressed as with 2 and 3, and nothing is put down or given; away from the silo the D-pad puts down and
   gives as before.
7. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every line
   reads as in batch 29's pull request, and the last line is `bot check: green`.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
6. holds / does not hold: …
7. holds / does not hold: …
The table and the figures feel: … (breaching tool: Freeze the Counter, Read the Lock; cutting torch: Cool the Cut, Brace; keys 2 and 3; "used" shown 2 s; the torch 2.8 kg)
```

Below the sentences: the scratch frames, the ability lines of the log, the table of the tools' abilities (labelled the
AI's first draft, approved as a draft by the owner on 20 December 2026, not in the concept), the table of the AI's
first figures, the Rulings, the questions, and "No locked path; nothing to approve."

---

## Questions only the owner can answer (for the morning report)

1. **The keys of the hand's two abilities (Ruling 7).** (A) 2 and 3, after `fire` on 1, leaving 4 to 9 for the modules
   and chips — the AI's recommendation; (B) 1 and 2, with `fire` moved (it is the carbine's, and the carbine is a
   weapon in hand with two abilities of its own later); (C) two letters, such as Z and X.
2. **The pad's two abilities (Ruling 7).** No pad control is free. (A) The D-pad left and right while the work button is
   held, as built — the AI's recommendation, since the abilities answer disturbances during work; (B) a shoulder button
   held as a modifier for all eight abilities (a layer for the pad), decided now for modules and chips too; (C) the
   owner names them.
3. **Two buttons or eight (Ruling 6).** (A) Only the tool hand's two, shown while a tool is in hand, as built — the
   AI's recommendation; (B) the bar of all eight places now, six of them "empty" until modules and chips come.
4. **The table** is the owner's first draft and the figures are the AI's first: the reply form's last line asks.
