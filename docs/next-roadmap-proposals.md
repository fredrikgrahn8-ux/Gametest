# Proposals for the next roadmap

This file collects what should go into the **next** roadmap, so that nothing the owner has said yes to is lost in a
morning report or a commit message. Apart from *Waiting for the concept* and *Done since*, nothing in it is built,
and nothing in it is approved until the owner approves the roadmap it ends up in. *Waiting for the concept* holds
what is decided already.

A small fault or wish that is not mended in the pull request where it was found is written here in that same pull
request, or in the next status pull request. `tools/owner-notes.sh` says which of the owner's notes are missing.

## Three levels, kept apart

| Level | What it is | Where it is |
|---|---|---|
| **The running chain** | What is built now: combat's first fight (stage F), parts 5a and 5b played, and beside it one side track at a time: the trade window, then the belt | `docs/superpowers/specs/` and `docs/superpowers/plans/`, and each pull request |
| **The current order of steps** | The whole game concept broken into steps, stage 0 to Q | `docs/steps.md` |
| **Proposals for the next roadmap** | What the owner has said should come, and small faults and wishes, none of them in the running chain unless the line says so | this file, `docs/next-roadmap-proposals.md` |

A proposal moves out of this file when a roadmap that holds it is approved. Its line here then names that roadmap.
What has been done moves to *Done since* at the end, with the pull request that did it.

## Waiting for the concept

[The game concept](game-concept.md) is locked and is changed only by a pull request of its own. A decision that
changes it is written here in the same pull request that builds it, or in the next status pull request. The rows are
decided already: they wait only for the concept's words. A row marked *perhaps* may turn out to need none. When the
concept has taken a row in, the row moves to *Done since*.

| What was decided | When and where | Concept | Built? |
|---|---|---|---|
| The breaching tool and the cutting torch each have two named abilities, a first draft (proposal 2 below) | Approved on 20 December 2026 with the roadmap of batches 21 to 37; said in the conversation | 3.8, which says the table is not written | Yes, batches 30 and 32 |
| Players put nothing down on the ground: a thing goes from the backpack into an opened box, to another player by trade, or is gone. The exceptions: the backpack stays where someone falls, and big loads may be set down once there are vehicles | [The owner's reply on #165](https://github.com/fredrikgrahn8-ux/Gametest/pull/165#issuecomment-8129335674), 27 December 2026, and said in the conversation on 27 December 2026 | 7.3, perhaps | Yes, #173; trade is not built |
| A thing can be thrown away for good, after a question that only a click can confirm | The same reply on #165, 27 December 2026 | 3.5 (where does the thing end?), perhaps | Yes, #173 |
| Players trade in one window: both lay things in and both press a button that turns green. A gift is a trade with one side empty. No trade in a fight | Said in the conversation on 27 December 2026 | 7.3 or 8, perhaps | No |
| When the silo is fully open nothing moves to the players by itself: it stands open and each takes what they want | [The owner's reply on #173](https://github.com/fredrikgrahn8-ux/Gametest/pull/173#issuecomment-8163616839), 28 December 2026 | 3.8, perhaps | Yes, #192, played 2 January 2027 |
| A weapon cannot be drawn while one is busy with something: a person in town, a box, the bank, the silo, the board or a trade | Said in the conversation on 28 December 2026 | 3.7 or 3.8, perhaps. 3.8 says only "Whoever releases can listen or draw a weapon"; no line says the rule as a whole | Yes, #179: nothing is fired at the silo, and in town no shot goes. The trade window is not built |
| *Covering Fire* slows whoever it hits to a walk for three seconds. The owner doubted that every heavy shot of every weapon should slow, so which others do is asked for each. One who was just slowed cannot be slowed again at once | Said in the conversation on 29 December 2026 | 3.7 | Partly, #191, played 1 January 2027: the long burst slows, and whoever was just slowed is not slowed again; which other shots slow is still asked for each |
| One fires at a walk and a jog, not at a run. At a run the only shots are the pistol's two small ones | Said in the conversation on 26 December 2026 | 3.7, *One fights on the move* | Partly, #174: a run is refused; the pistol is not built |
| Something high stops every shot. Something low helps the one who stands close behind it | Said in the conversation on 26 December 2026 | 3.7, *Cover holds, and protects by what it is*, perhaps | Partly: high things stop every shot; what low things take is not built |
| There is chance in combat: what a hit takes varies by up to 35 per cent either way. (The fixed rule against chance names crafting, field work and gear, not combat) | Said in the conversation on 26 December 2026 | 3.7, *The damage* | Yes, #174 |
| Critical hits come after the first fight. A critical hit needs a full lock, and is then a throw, likelier against one who is overheated or is hit from the side or behind. It hits harder. The figures are first values | Said in the conversation on 26 and 27 December 2026 | 3.7, *The damage* | No |
| Falling costs nothing where one practises: one stands up again and is whole | Said in the conversation on 26 December 2026 | 7.6, perhaps | Yes, #172 |
| In a fight one's own suit is always shown, and the warning "Someone aims at you" goes away after some seconds | Said in the conversation on 28 December 2026 | 3.7, the helmet's warning, perhaps | Yes, #175 |
| Nobody runs backward: going backward one walks or jogs | Said in the conversation on 26 December 2026 | 3.1, the paces, perhaps | Yes, #159 |
| Telling players apart at long range is not a goal | Said in the conversation on 26 December 2026 | 7.3, *Appearance tells*, 17.4 and 17.5, perhaps | Nothing to build |
| The light, medium and heavy suits are built on the same base suit; weight is shown by more and heavier plates | [The owner's reply on #168](https://github.com/fredrikgrahn8-ux/Gametest/pull/168#issuecomment-8145500728), 28 December 2026 | 7.3, *Three weight classes*, and 17.3, *Suit and clothes*, perhaps | No |
| Clothes are an open library of garments that can be mixed and put on anybody. No colour and no outfit belongs to one of the powers; tones are chosen from outside, for each person too | Said in the conversation on 1 January 2027 | 7.3, *Appearance tells*, and 17.3, *Suit and clothes*, perhaps | No |
| Everybody may show a bare face, soldiers too | Said in the conversation on 1 January 2027 | 7.3, *Appearance tells*, perhaps | No |
| A person's body and clothes may have 18 000 triangles near by in place of 12 000, weapon apart. It is tried first, with twelve people near by on the owner's computer | Said in the conversation on 1 January 2027 | 17.10 | Not yet. Measured by #198 with twelve people near by: yes, answered 2 January 2027 |
| Letting go of the mark breaks off an ability that is being aimed; Esc and a step cost the same | Said in the conversation on 1 January 2027 | 3.7, perhaps | No: being built in quiet shots, pull request to come |
| In the peaceful parts weapons stay down: choosing somebody is not threatening them, and a click on a friend marks as today while the weapon goes down when the trade opens. The plan is approved, to be built after the first evening of the fight | Said in the conversation on 2 January 2027 | 3.7, perhaps | No |

## Proposals the owner has said yes to

### 2. The table of the tools' abilities, a first draft

- **Where it comes from:** the roadmap of batches 21 to 37 (`docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md`),
  approved by the owner on 20 December 2026 with this table as a first draft. Concept 3.8 says the table "is not
  written"; the owner chose to keep the draft here, not in the concept, until stage D has been played.
- **The draft:**

  | Tool | Ability 1 | Ability 2 | Answers |
  |---|---|---|---|
  | Breaching tool | *Freeze the Counter* (3.8's example) | *Read the Lock* | the lock's countdown to an alarm |
  | Cutting torch | *Cool the Cut* | *Brace* | pressure rising; a casing that binds |

- **In the running chain:** batches 30 and 32 build it, with its figures labelled in code.
- **Next:** the owner moves the table into the concept, changed as play showed. Stage D has been played (23 December
  2026), and on 29 December 2026 the table was not yet in the concept.

## Found while building, not yet put to the owner

Listed so that they are not lost. Each is a question for the owner when the next roadmap is drafted, not a decision.

### Play and feel

| What it means in the game | Where it was found |
|---|---|
| A window started alone, without a second one, opens at 1152 by 648 and is not placed; for an evening that is small | combat part 6, not merged yet |
| The cable's hanging lines break up, and the planet looks smeared beside the rest. Both are the game's own look | the still scene of the silo, 30 December 2026 |
| The earth heaps at the silo's legs go black in its shadow and look like holes on plain sand (`highland_ground.gdshaderinc`, about line 402) | the still scene of the silo, 30 December 2026 |
| When only some of a pile of cells would fit, the pile's line still gives the charge of the whole pile | the silo as a box, #173 |
| In a world without the fight, after a click that the server refuses, the old mark stays on the screen for up to a second, and 1 then fires at it without a sound | the mouse, #177 |
| Seeing and hearing the burst: where cover ends, one's own line stops at the thing while the other one still sparks; a shot at a mark that is not yet answered has a flash and no line; the puff of a spent suit sits over the head; two unseen shooters in one picture are one bang; a first look up to a second late gives a burst with no flash; a hurt body that comes into sight can be heard to lose its suit | combat part 4b (#175) |
| Words and signs in the fight that come late or are hidden: while one aims, the aim's words hide the sparks of a graze from the right; in a great crowd a far shot at oneself can lose its light to a near one; in a world with the call for help, "You are down" comes late | combat part 4b (#175) |
| Before the server has named whom one fires at, turning the camera past a certain angle during one's own burst still makes the flash jump between its two forms; once named it keeps one form to the burst's end | combat part 5a (#190) |
| Once the long burst has done something, all nine of its lines go all the way, also through what the one aimed at has since stepped behind | combat part 5b (#191); combat part 10 is about cover |
| The warning of the long burst: the tone, which goes out in quiet shots, does not say at whom it is aimed; an alarm lowers it; an aim that is let go of for being late says "No clear shot"; and while a hand-over between two servers is held, the one aimed at may not be warned before the burst | combat part 5b (#191) |
| Fog should break a lock, and the helmet's "notices you" line ignores night and weather | #72 (batch 16); still left (`docs/steps.md`, F2) |
| Traces are kept by each cell server for itself, so a border or a taken-over server breaks a trail | #73 (batch 17) |
| The crate's label shows through the ground within 30 m | #77 (batch 20) |
| Closing the game window hangs about one time in three | #58 (batch 8); not checked again on 29 December 2026 |
| The land stops no shot: one behind a rise is told that aim is taken at them, and is hit, and sees nobody where it comes from. Belongs with cover, combat part 10 | combat part 5b, not merged yet |
| All being made whole, ten seconds after a fall, ends an aim that is under way, and the shooter is told nothing: they press the long burst, and no burst comes | combat part 5b, not merged yet |
| One whose weapon turns away to the back just as the long burst goes (they put their hands to the silo) still has the last flashes and lines beside them for about 0.3 s, where the weapon no longer is | combat part 5b, not merged yet |
| While one takes aim, the key of the long burst does not count: it says how long the wait after the burst would be, and not how far the aim has come | combat part 5b, not merged yet |
| After a change of target the first one, who is no longer aimed at, goes on hearing the tone if they see the shooter; and when two aim at one and the second stops, nothing says that the first still aims | combat part 5b, not merged yet |
| With a lock under half, the shooter can be gone from the target's window for up to 0.4 s just as the long burst goes | combat part 5b, not merged yet |
| The sentences call one who has fallen "downed"; the screen says "You are down" and never the word itself | combat part 5b, not merged yet |
| Two windows and the key N: the window that is heard is at full loudness also with a third program in front; what has begun to sound plays out in the window that was just made silent; there is no single key that makes both silent; and the plain line "the other window has the keys" beside a weapon's card is no longer among the checked pictures | combat part 5b, not merged yet |
| A burst of one's own sounds about 2.4 dB louder than before | combat part 4 |
| The very cell the lamp is burning can be put in the silo; the lamp then takes the next one or goes out. That was decided while building; the owner has not been asked | #173 |
| With four people in view a picture takes longer than the middle graphics setting allows, on `main` too | found while building |
| With two windows open by the silo a picture takes 41 ms while the pointer sweeps and 45 ms in a turn, more than the 40 of the middle graphics setting. Pointing adds nothing to it. Measured on the development machine's Intel graphics, not compared with `main` | the mouse's cost, #177 |
| A player too full to take the rest of the ore is shown the way to the board, not "Open the silo" (B still opens the box) | #173; it is by the plan |
| Closing the second window makes the first say "Something went wrong" | found while building |
| In a test world without the call for help, one who is down for good does not wake in town. Should they? | found while building |
| Small flaws in the combat suits' drawing: an arm goes straight for a moment as the weapon comes up, a stock can sit a few millimetres too deep, a wedge behind one ear; a third and fourth player's weapon goes into the suit | #168 |
| Whoever stops from a jog to the right while aiming, in a combat suit, has the stock in the chest plate for a moment: seen with the medium man and the standard weapon, 8.7 mm at the plate's edge where 5 is allowed. It was 7.3 mm before the barrel was made to keep to the mark. No check asks it | combat part 5a |
| After a server has stood still for a moment, a shot counts as fired earlier than it was | #174 (combat part 4) |
| After a server falls in a fight, a few shots some seconds old are shown as new. To mend before combat part 7 | #175 (combat part 4) |
| One who wakes after calling for help might be held in place; reasoned out, never seen | combat part 3 (#172) |
| One who falls in a half-metre strip far from where one wakes can be put back where they fell (every fifth player); reckoned, not tried | combat part 3 (#172) |
| The name of a thing that lies on the ground is drawn right through the line of key 1, as the torch's in `silo-two` | the weapon rule's two windows |
| The words at the top of the screen lie over the frame of the one who is marked, when the camera looks steeply down on somebody far off | the weapon rule's two windows |
| For about half a second after the work is let go the others see the weapon at the eye with the torch still in the other hand | the weapon rule's two windows |
| Whoever holds F at a step another is at sees himself cut with a torch; the others see him stand there with empty hands, which is what the server counts | the weapon rule's two windows |
| Mouse controls: one Esc with the log-out card up also drops a held thing; a click counts while the right button is still held from a press on a window | the mouse's reviews |
| Mouse controls: with two backpacks in reach E takes the nearest; with a thing marked, a held E does not go on to one's own next step | the mouse's reviews |
| A square of the bag holds 250 ore, by the owner's word of 30 December 2026. The figure was told to them and is theirs to change | #192 |
| The owner's presses of 30 December 2026 (drag, *Take all*, Shift + click, Ctrl + click for a part) are for every window with things: the trade window, the locker and the trader are to take them over | #192 |
| Splitting a pile inside one's own bag is not built: the bag's ore is one number. It wants its own plan, with a new form of the save | #192 |
| *Take all* has no key. When the trade window has made **R** free it can be asked again whether it gets that key | #192 |
| The fast lift's one anchor point is taken away, since nothing read it. It comes back in step H6, with something to carry it | #192, `docs/steps.md` H6 |
| With a full bag, **E** on the ore does nothing while a tool is still on its way from the bag into the silo; a click on the ore does it | #192, review of the quick presses |
| While a tool is on its way from the hand into the bag, *Take all* reckons without it: the ore can then take its room, and the tool stays in the silo. Nothing is lost | #192, review of *Take all* |
| An answer from the server that takes over three seconds lets go of the square of ore, which then looks full and can be thrown away: up to 250 ore would be gone for good, while the first part still went into the silo | #192, the last review |
| While it is asked how many of a stack, or whether to throw away, a comrade's countdown card still says **[1]** stops it, while 1 types a digit or does nothing: the countdown goes on and nothing says why. **Esc**, then 1. To ask: hide the key on the card while such a window stands, or leave it | #193, review |
| The window that asks how many takes away whole every name and number it touches, so half names stand beside it: "Cutting" without "torch", "tool" without "Breaching" | #193, review |
| The window that asks how many can go by itself while one types, when a comrade takes the last or the silo shuts: the digits typed after it go to the game, where 2 uses an ability and 1 takes out the tool or fires | #193, review |
| On a French keyboard the row of digits types nothing into the number without **Shift**: a key that gives a sign is never read by its name. The number pad works | #193, review |
| The window that asks how many says what lies in the square, not what there is room for: with room for 225 a typed 300 becomes 225 under "of 550 ore". Proposed, if it puzzles: "of 550 ore, room for 225" | #193, review |
| With the backpack already open, **E** does nothing about a silo (`client/MatchGui.cs:372`, on main since #173): seen after a server takeover and after **Esc** at the box. **B**, then **E**, opens it. The mend: **E** opens the box beside an open backpack | #193, review |
| A press on squares that have just moved is ignored without a word, for about half a second (`PointerRests`), as when "You took ..." goes and the boxes move up | #193, review |
| A part laid down while the server is silent, or a second quick part of the same square, can be let go without a word (`CrossingLine.cs:297-304`). Nothing is lost | #193, review |

| `DragIsLetGo` leaves the slider's state as it was, held or not. Hardly reachable | #193, review |
| A node with its own `_UnhandledKeyInput` can forget the silence while a number is asked for: the wiring test does not look for it. To see to before new keys are added | #193, review |
| The bench figure is pale at night | found while building |
| The longest way for the *Rush*, with the outpost in the place, is to be looked at | combat part 17, not merged yet |
| In a fall on a slope the body jumps 23 cm (`PlaceholderBody.cs:346`) | found while building |
| The salvager falls toward north | combat part 13, not merged yet (its review, N1) |
| The skirt of the coat counts as a hit on everybody, up to 27 cm out | found while building |
| **Esc** says nothing while a trade is being booked | the trade window, not merged yet |
| The body's turn costs 1.36 ms a picture when one stands still | combat part 5a (#190) |

### Server and saves

| What it means in the game | Where it was found |
|---|---|
| One who is handed over between two servers is missing from the new side's picture for 1 to 3 turns, body, line and spark. Proposed: keep them shown until they are taken up | combat part 7, the first task, not merged yet |
| When somebody was last hit (`HitAt`) is not part of what one server hands to the other | found while building |
| Lines in the log name "player 2147483647" | found while building |
| One who did not fall and then crosses to a server that never saw the fallen one lie there can have their keys lit up to 7 seconds early | found in combat part 5b; the cause is older, in the message of the practice world |
| If one server ever had more shots, or a larger harm, to tell its neighbour in one turn than a message may hold, the neighbour would refuse the whole list. Today's figures are far from that, and nothing holds them back before they are sent | combat part 4a (#174) |
| A player outside the world's edge makes their cell server throw | #71 (batch 15) |
| There are two known ways for a changed client to gain, noted privately. To mend before play against strangers | found while building |
| In a rare case a saved place is lost for one who has logged out; if the database is away and the same player leaves twice, only the first is kept | #170 (logging out) |
| The heat of a fighter's turn is one number with two meanings (`HeatAdded`: what is to be added, and afterwards what was changed), and the long burst's 1.3 is multiplied on a number already rounded, so that the same hit can differ by a tenth of a point between one server and a border | combat part 5b, not merged yet |
| Two abilities that both slow, with different rests after it, are not reckoned with: today only the long burst slows | combat part 5b, not merged yet |
| After a stall of the server, what one has moved is counted over the whole stall: whoever stopped and pressed the long burst during it can have the aim refused or broken. If it stalls for more than five turns, a window can call an aim over that is not | combat part 5b, not merged yet |
| Whoever presses the long burst just as they are put back to an earlier place waits longer for the aim to begin | combat part 5b, not merged yet |
| On the worst line that is reckoned with, one who is slowed comes near the limit where the server puts them back. Not seen in play | combat part 5b, not merged yet |
| A logout that the server takes no notice of (it has just handed the player over) ends the aim in the own window only | combat part 5b, not merged yet |
| A silo step finished before the saved silo has been read back after a start is refused, and the old save is written over; needs a saving service silent for 20 s or more | the silo's save |
| Two economy (bank) services started at the same moment can lock each other while making their tables | found while building |
| In the preset `outpost-distress` the silo's first ore is counted as taken out, so 900 ore is gone at the next start of a kept world | #169 (the kept world) |
| Each player is meant to be sent at most 3 000 bytes a turn, but sounds, traces, coarse markers and things on the ground are not counted in it. The most seen was 3 017; what a crowd comes to is not measured | a test that was red once on GitHub, 30 December 2026 |
| Ten times a second the server runs a turn and takes the turn's number from the clock. If its turns begin at the very edge of a tenth of a second, two turns can get the same number and a number beside it is passed over. Measured on 100 bare timers, not on the server: 2 of 100 starts on a quiet machine, and then about one turn in eleven for the 90 seconds watched. Only read in the code, never seen: the save of everybody can then be ten seconds apart and not five, and the mark that shows one's own hit can be missing (the suit and the body are right a turn later). Proposed, neither built nor tried: start each turn in the middle of its tenth of a second | the same test; the timers were measured and the rest reasoned out, 30 December 2026 |
| If saves are held up and two players leave in two turns with one number, the last save of the first one is not sent. Tried with the world server not answering and the turn's number set by hand (4 of 8 times), and with the clock at the edge (1 of 8). Only read in the code: with the database not answering, that save is sent once and not again. Lost: where they stood, how hurt they were and what they had on, since the save before. Safe: what they own, in the bank's books. The smallest mend, neither built nor tried: keep the owed saves by player as well as by turn | the same test; shown with the world server not answering, 30 December 2026 |
| Ore taken, put back and taken again within one repeated turn number gets the first booking's key again: nothing moves, and the player reads "Somebody else was at it first", which is untrue. Rare, and no test holds it | #192, review of the lift's share-out |

### Tests that race, and gaps in tests

| What it means in the game | Where it was found |
|---|---|
| Nobody has seen the flash, the line or one's own sparks on a body in a combat suit: no preset has both a fight and the suits | combat part 4b (#175) |
| `TheHostTellsSavesAndBooksNothing` failed once when all tests ran together | found while building |
| Some tests of the world server wait a fixed 50 ms (`QueuedAsync`) and fall on a slow machine | combat part 4 |
| No test holds the order in which the bank locks its rows, which keeps two bookings from blocking each other | found while building |
| The silo box: eight cases share one test, so one failure hides the rest, and no test reads the card where the preset `silo-freed` puts the player | #173 |
| No test of a second mouse button on a window before the first has become a drag | the mouse's reviews |
| One measure in the interface check asks the code about itself, so it cannot fail (`GuiCheck.cs`, about line 348) | the mouse's reviews |
| `TheCar.cs`, `BuoyLine.cs`, `OutpostSolids.cs` and `Buoy.cs` are green in the weekly run only through timeouts with no covering test, so they are not tested as well as their figures say | the weekly run of 29 December 2026 |
| The play guide's `Markup.Loose` misses a mark left open inside `*...*` | found while building |
| `WeaponHands.LeftMiss` fails with an error when `raising` or `lowering` is asked for alone | found while building |
| The stock check (`--stock-check`) has ended on signal 11 | found while building |

### Tools and CI

| What it means in the game | Where it was found |
|---|---|
| `docs/steps.md`, *Two stops in F*, names the stop after F27 and not the first stop inside F27, which is the third milestone | #181 |
| The weekly run of 28 December 2026 was cut off by its time limits (mutation testing at 60 minutes, the planted faults at 90), since the rule library has grown threefold since 22 December 2026. The limits were raised by the owner's hand on 29 December 2026, to 300 minutes for each of the two jobs; a run by hand was started the same day, and its result is not known yet. Later, drill 11 could test only its own two files | the weekly run |
| The carbine's sheets, the frozen measures and the scene pictures guard only the first carbine and the old look. A plan of its own is being written, by the owner's yes of 29 December 2026 | the review of 29 December 2026 |
| The scene picture check has failed by itself more than once, on `main` too. One cause was mended on 27 December 2026; whether it was the only one is not known | #158 |
| The plan of the outpost calls north what the game's compass calls south, so a guide can send a player the wrong way | #158 (part 14 of the evening) |
| A mend for a crash at start in the engine's library is ready on a branch and not taken in; the advice is to wait | the start crash |
| Two small faults in what the check of the body's turn (a developer's tool) prints | the body's turn |
| The economy bots: two gaps in their tests, their page calls thrown-away ore "lost", and one name in the code misleads | #166 |
| About 400 old places in the code are not laid out as the formatting tool would have them | found while building |
| Wording in the play guide: "därför kommer det först" (`src/Gametest.PlayGuide/Page.cs:77`), and in `plays/193.json` "ett vitt streck" should be "ett streck" | found while building |

## Noted by the owner while playing, not blocking

The owner's notes from the reply comments: things that hold, but should be put right later. When one is put right,
it moves to *Done since*, with the pull request that did it.

| What the owner saw | Where | What has become of it, or what it probably is (the AI's reading) |
|---|---|---|
| The bots move with a small stuttering; the players do not. The owner asked whether bots are like that by themselves, or whether it is the load | #25, [the owner's reply of 17 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/25#issuecomment-7818337019) | Answered by reading the code on 30 December 2026, not measured: it is the bots, not the load. A bot sends where it is at most 10 times a second, and a little more seldom than the server's 10 turns, so now and then a turn has nothing new from it and it is seen to stand still for a tenth of a second. A player's window sends 15 times a second. How often it happens is only reckoned: about once a second when the bots run on Windows. To settle it: let a bot count how many times a second it really sends |
| At dusk there is a visible gap between the horizon of the ground and the sun's disk: the sun does not meet the horizon cleanly | #65, [the owner's reply of 19 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/65#issuecomment-7876190571) | The sky sets the sun at the true horizon, at the eye's height. The drawn ground is lower, and it ends at the edge of the small world, so sky shows between them. Two ways out: ground or haze out to the horizon, or the sun set against the ground's horizon. No step in `docs/steps.md` covers the far horizon yet. Not checked again on 29 December 2026. |
| The camera's zoom and its correction against the ground feel jerky and would benefit from smoothing | #60, [the owner's reply of 19 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/60#issuecomment-7874528932) (written in the reply, without "Note:") | The camera jumps to its new distance in one frame; a short easing (a tenth of a second or two) would smooth both. Not checked again on 29 December 2026. |
| For future balancing, locking should be much faster; now it feels a bit arcade-like, and faster locking would give combat more sense of action | #35 (the helmet's warning), [the owner's reply](https://github.com/fredrikgrahn8-ux/Gametest/pull/35#issuecomment-7849157041) | A figure, not a fault: the time to lock is one of the AI's first figures. It belongs with stage F (combat), where the lock's figures are set. Still left on 29 December 2026 (`docs/steps.md`, F1). |
| Tracks should be drawn as real footprints that follow the ground beneath (asphalt and buildings keep no lasting tracks, so towns are not trampled to pieces); jogging and creeping should leave tracks too, much shorter-lived than a sprint's, so fast movement is not over-punished | #73, [the owner's reply of 20 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/73#issuecomment-7892602694) | Today a track is one mark per sprint, the same on every ground. Footprints need the ground's kind under each step, and the gait chooses how long a mark lives. Belongs with B8's next round. Not checked again on 29 December 2026. |
| The coarse marker should be more discreet, perhaps a simple symbol instead of text | #74, [the owner's reply of 20 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/74#issuecomment-7893187349) | The marker is drawn as a text line ("something working, about 1250 m"). A small symbol in the direction, with the distance left out or shown faintly, would do it. Not checked again on 29 December 2026. |
| The coarse marker is to stay until the box is in sight, not go quiet within 1 km | the owner's answer when playing #74, 20 December 2026 | Not built: on 29 December 2026 a marker is still sent only beyond the sending range of 1 km |
| Wear on things: the owner wants repairs, rust, mud and weather kept for later, beside the wear now tried on the carbine | said in the conversation on 22 December 2026, after [the reply on #131](https://github.com/fredrikgrahn8-ux/Gametest/pull/131#issuecomment-7944970948) ("no signs of wear or use") | Wear is drawn as a list of causes, so each can join as one more. What decides a thing's condition is its history in the ledger (concept 8.7, 17.3). Waits for its turn (inventory 3). |
| The weapons' parts are an open library: the four factions are inspiration for parts, not a limit of four makers in the long run, and a faction need not keep strictly to its own set of modules | said in the conversation on 22 December 2026, with the yes to the carbine family | The library names each part for what it is, not for who makes it. Which parts a faction favours, and why, is not decided. A wish for later, nothing to mend. Not checked again on 29 December 2026. |
| The sounds need going through; keep the placeholders for now. Their timing is at least good | #158, [the owner's reply of 26 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/158#issuecomment-8102753392) | Placeholders stay; a later round. The owner has a page with sounds to choose from |
| The inventory is a step the right way, but the silo is confusing: it should open as a "backpack" one drags from. No keys for equipping: slots for main weapon, sidearm and tool in the inventory. No key for dropping, and perhaps no free dropping at all: players hand over by trading, so no litter. Dragging a thing to a delete button removes it for good. To be fitted to what is already planned | #165, [the owner's reply of 27 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/165#issuecomment-8129335674) | The silo as a box, and deleting for good: done in #173. No free dropping: the trade window, planned. No keys for equipping: the belt, planned after the trade window |
| The stock goes through parts of the model on all the suits. The heavy one looks fat: the base suit should be the same, and weight shown by more and heavier plates. No large rework that does not carry over to the new way of making people (G9): these are placeholders | #168, [the owner's reply of 28 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/168#issuecomment-8145500728) | Answered in the plan for clothes (same base suit for all, weight by more plates). Paused until after the belt. The clipping of the stock is all fixed, by [the owner's reply of 29 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/168#issuecomment-8181881141); the heavy suit's look is still open |
| Esc closes windows such as the silo and the trade window. Removing a thing asks Confirm or Decline; Esc is Decline, and nothing risky (trade, delete) ever has a key for Confirm. The pointer is free, also in the backpack and in the world. Hovering tells what a thing or player is, a click marks it, beside TAB. Holding the left button turns the camera and it stays; the right button turns the character too | #173, [the owner's reply of 28 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/173#issuecomment-8163616839) | Built in #177 and played with #179 on 30 December 2026. The trade window's part comes with the trade window |
| The way home past the buoys is not particularly exciting: nothing out there is a threat yet | #143, [the owner's reply of 26 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/143#issuecomment-8090165886) | Asked again at step F28 (`docs/steps.md`), the expedition with something to fear |
| A slightly lower frame rate is noticeable, without stuttering | the same reply, [#143](https://github.com/fredrikgrahn8-ux/Gametest/pull/143#issuecomment-8090165886) | Not checked again on 29 December 2026 |
| The graphics are impressive but a draft: work is needed, especially on characters and on buildings (walking inside them) | the same reply, [#143](https://github.com/fredrikgrahn8-ux/Gametest/pull/143#issuecomment-8090165886) | Better clothes and the first house with rooms are paused |
| A proper inventory: a slotted backpack, slots to equip a main weapon, a sidearm and a tool, and a button to switch between them | the same reply, [#143](https://github.com/fredrikgrahn8-ux/Gametest/pull/143#issuecomment-8090165886) | The slotted backpack: #165. The places for weapon, sidearm and tool, and the switching, are not built |
| The light suit is not a soldier of today: this holds, but it is a borderline case, since some of the extra equipment makes the model stand out and could be a bit science fiction | #168, [the owner's reply of 28 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/168#issuecomment-8145500728) | Whatever is done to the suits must keep what sets them apart from today's soldier; the suits are placeholders |
| With a player marked, E still picks up the nearest tool. The owner wondered whether E might in time do something when a person is marked, and asked whether that would work | #179, [the owner's reply of 30 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/179#issuecomment-8229746821) | Not now, and it does not hold up the fight. To be settled in the plan of the trade window, where a clicked person should come before a tool on the ground |
| Esc should in time open a menu with settings and so on, where logging out is one choice: one presses a button to log out, instead of holding E | the same reply, [#179](https://github.com/fredrikgrahn8-ux/Gametest/pull/179#issuecomment-8229746821) | Not now, and it does not hold up the fight. Today Esc closes what is on top, then shows "Log out" |
| Seen from straight behind, going sideways, one's own fire seems to come from the shoulder and not from the barrel | #191, [the owner's reply of 1 January 2027](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739) | Being built in quiet shots (fire from the muzzle), pull request to come |
| The fire and the lines look cheap and sharp at the edges, the hits land on the same spot of the body every time, and the smoke adds nothing | the same reply, [#191](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739) | Being built in quiet shots: softer shots, hits spread over the body, no smoke on hits |
| A hit shall read as a hit on the body, and a graze by the hit itself: a smaller impact, a less vital part, or a miss beside. Against a broken suit the impact shall differ discreetly; it does not matter if it takes a trained eye to see it | the same reply, [#191](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739) | Being built in quiet shots: hits spread over the body, a graze is smaller, a near miss strikes what is beside, and a spent suit looks the same unless the difference is discreet |
| The beeps that mark hits and the whistle of the charge must go, and no such tones are to come back: subtler things instead | the same reply, [#191](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739) | Being built in quiet shots |
| A discreet progress bar for the time an ability takes to charge | the same reply, [#191](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739) | Being built in quiet shots: a thin bar for an aim |
| Letting go of the mark should break off the ability, or it is confusing | the same reply, [#191](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739) | Being built in quiet shots |
| **E** at the silo should be "Take all" and nothing else; the fine work is the mouse's | #192, [the owner's reply of 2 January 2027](https://github.com/fredrikgrahn8-ux/Gametest/pull/192#issuecomment-8304291271) | Being built, in the trade's pull request to come |
| A number typed in the window that asks how many should be possible to type over, without dragging the slider | #193, [the owner's reply of 2 January 2027](https://github.com/fredrikgrahn8-ux/Gametest/pull/193#issuecomment-8304421362) | Being built, in the trade's pull request to come |
| One must in practice always aim beforehand. Perhaps the lock should start at 50 to 80 %, by the weapon | said in the conversation on 2 January 2027 | To be judged in play |

## Done since

- A cell server woken after it was replaced books nothing (the fencing number, proposal 1, step C8): #96, #97.
- A restarted economy service made its tables again and did not place the crates again (#78, #79): #94.
- An inventory and a real interface are needed ([#78](https://github.com/fredrikgrahn8-ux/Gametest/pull/78#issuecomment-7923926941), [#78 again](https://github.com/fredrikgrahn8-ux/Gametest/pull/78#issuecomment-7924030171), [#92](https://github.com/fredrikgrahn8-ux/Gametest/pull/92#issuecomment-7942857260)): the quiet screen #139, #156, #158; the backpack #165, #173.
- The silo's work is confusing without a proper screen ([#107](https://github.com/fredrikgrahn8-ux/Gametest/pull/107#issuecomment-7947450776)): #139, #156, #158.
- The figures for two at the silo cannot be judged without a screen and models ([#120](https://github.com/fredrikgrahn8-ux/Gametest/pull/120#issuecomment-7987940752)): #158.
- The game does not say that two people do different steps (#120): #156, the card now says so.
- Sideways one moves the legs as if forwards, and the jog looks floaty ([#143](https://github.com/fredrikgrahn8-ux/Gametest/pull/143#issuecomment-8090165886)): the sideways walk was mended by #159, and the owner said it holds. #159 also made a new jog, but the owner gave it no words of its own in that reply.
- One looks round while holding the work button: the words are in the concept (3.8, *Hold to work, and look around meanwhile*), and it is built: #177, played with #179 on 30 December 2026.
- Going sideways and on the slant looked unnatural with only the legs turning, and should one not aim while jogging ([#159](https://github.com/fredrikgrahn8-ux/Gametest/pull/159#issuecomment-8118074030)): the body shares the turn and aims at a jog, #190, #191, played and holding on 1 January 2027.
- The silo, fully open, moves nothing to the players by itself ([#173](https://github.com/fredrikgrahn8-ux/Gametest/pull/173#issuecomment-8163616839)): #192, played 2 January 2027.
- The long burst's aim is not seen on the body alone at 20 m, and a knee was named for later (combat part 5b): the owner finds it seen by a trained eye and wants no more conspicuous movements, [#191](https://github.com/fredrikgrahn8-ux/Gametest/pull/191#issuecomment-8290276739), 1 January 2027.
