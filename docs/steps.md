# The steps: the game concept in the order it is built

[The game concept](game-concept.md) says what the game is and nothing about order. [The hand-over](ai-handover.md)
says how a step is built and judged. This file is the order: the concept broken into steps small enough that each
is one feature through the flow of the hand-over (section 9), with one sentence the owner plays.

It is a draft for the owner's review. Nothing in it changes a rule of the concept. Where a step needs something
the concept has not said, it stands under *Asked first* at its stage and is not guessed.

## How to read a step

| Column | What it says |
|---|---|
| **#** | The stage's letter and the step's number. **The number is a name:** it is never changed and never used again, and a new step takes the next free one in its stage. The order of building is the order of the rows. |
| **Step** | What exists afterwards that did not exist before. |
| **The owner plays** | A draft of the sentence (hand-over, section 7). The owner writes the real one; a step with no sentence that can be played is not a step. |
| **Concept** | The sections the step is read from. A rule named there, or first under a stage's heading, is one of the concept's fourteen. |
| **Where it stands** | The stages begun only: `done: played <date>, #NN, sentences/<name>.feature`, `played, sentence not on main: played <date>, #NN, sentences/<name>.feature`, `does not hold: <date>, #NN`, `partly: <what holds>, #NN; <what is left>`, `built, not yet played: #NN`, `held: <date>` where nothing of the game is played, or `—`. A played row keeps the words it was played with; where a later step changes them, the later row says so. Only the owner's own reply on the step's pull request makes a step played; the AI's report never does. A played step is `done` only once its sentence file is in `sentences/` on `main`, put there by the owner's own hand; until then it is `played, sentence not on main`. `tools/sentences-missing.sh` lists every row that needs a change, and the status pull request after each play session runs it. |

**Eight rules of the order.**

1. **Everything is built on two cell servers and through the ledger.** No step is made on one server or with a
   thing that is not booked, to be mended afterwards (16.1, 16.9).
2. **A rule comes before its content.** One weapon before thirteen, one chip before eighteen, one town before four,
   one planet before five. A stage ends with a step that widens, and the widening is the part that can wait.
3. **The expedition closes early.** Stage E is the first time the six legs of 2.1 are played end to end, on a
   small piece of ground with one job and one buyer. Everything after it makes that loop deeper or wider, and is
   played in it as soon as it can be.
4. **No step waits for a look, and no look for its step.** A kind of thing may be drawn ahead of its trial (17.2),
   as a draft that the owner sees and can refuse. It promises no rule that does not exist, and it is approved only
   at its trial. Where nothing is drawn, a plain box does.
5. **A measurement is a step.** Each measurement of 18.2 sits at a step, whose row in this file names it, and is
   read by the owner there.
6. **A verdict of *No* or *Partly* is tried on paper again before its stage** (section 15), and the stage says
   which.
7. **A step is done when the owner has played its sentence** on the target machine, of CI's build.
8. **There is always something worth doing alone.** Each step says how one player does it, or says openly that it
   takes several. While the owner plays both windows, a step that needs two may wait for its answer (F30).

**The small world.** Stages A to I are played on one piece of the Fjord World, about 4 by 4 km: a small outpost
where a town's peace holds, a valley, a ridge and the border between two cell servers through the middle of it. The
starting district comes in J. The world widens in stages J, N and P.

## The stages

The column *Where it stands* exists only for the stages begun (0 and A to F); stages G to Q get it when they are begun. After each of the owner's play sessions the AI proposes a pull request that updates the column from the owner's reply comments, and the owner merges it.

| Stage | What it adds | Steps | The first time the owner can |
|---|---|---|---|
| 0 | The foundation of the hand-over | 8 | see another player walk across a server border |
| A | A body on real ground | 11 | walk the valley with a friend |
| B | Signature | 9 | sneak past a sensor |
| C | Things, cells and the ledger | 9 | carry a thing home and own it |
| D | Field work | 12 | open a silo quietly or fast |
| E | The first expedition | 15 | play all six legs, be paid, and still own it the next evening |
| F | Combat | 30 | win a fight by position, and fear the way home |
| G | Chips, gear and role | 12 | choose a role before leaving |
| H | Vehicles and cargo | 15 | drive home heavy and worth robbing |
| I | Prospecting and harvesters | 9 | own something that works while away |
| J | Town, zones and customs | 14 | choose the gate or the way around |
| K | The living economy | 18 | read why a contract exists |
| L | Crafting | 13 | make a thing that carries a name |
| M | Structures, village, town, guild | 22 | put a point on the map |
| N | Seasons and the wilderness | 18 | meet something that learns |
| O | The beginner | 6 | hand the game to a stranger |
| P | The world grows | 10 | travel to another planet |
| Q | Operation | 10 | run it for others |

241 steps. Stages 0 to E are 64 steps: the path to the first expedition, and what makes it last more than one evening.
The expedition itself (E7) was played whole on 26 December 2026, and the owner then let combat follow. What must be
there before F, and what may be built beside it, stands under stage E.

**Looks, sound and screen, drawn ahead of their steps** (rule 4). None of it counts toward a step.

| What | Where it stands on 26 December 2026 | Approved at | Files | Its lock |
|---|---|---|---|---|
| Weapons: a family of carbines and a rifle, from an open library of parts | seen on the bench, #131 to #138; feeds and grips #142 | A2 (the first), F17 | `src/Gametest.Generators/CarbineLibrary.cs`, `src/Gametest.Generators/CarbineTarget.cs`, `src/Gametest.Generators/RifleFrame.cs` | `measures/weapons.tsv` and `baselines/sheets/weapons` |
| People, and suits kept in a bank where none replaces another | two people and the hunter's coat in the evening, #143, #158; three combat suits chosen in form, being painted | G9 | `client/people`, `client/suits` | asked again at G9, and with it the bank of approved pictures and the three sifting scripts (those at H13, if that comes first) |
| The highland, its weather and its light | seen on the bench, #140; played in the evening, #143, #158 | N4, N6 | `client/rocks`, `client/surfaces`, `client/materials` | the ground and the plants: asked again at N4, since such a picture needs a machine with a graphics card; the weather and the seasons: asked again at N6 |
| The outpost's houses; the silo and the crate | played in the evening, #143, #158; the owner asks for rooms to walk into | J1 | `client/outpost`, `src/Gametest.Generators/Outpost`, `src/Gametest.Generators/SiloForm.cs`, `src/Gametest.Generators/CrateForm.cs` | the silo and the crate: `baselines/scenes/silo`; the houses: asked again at J1 |
| Sound | played in the evening, #143, #158: the timing is good; the sounds are placeholders, to be gone through | Q8 | `client/sounds` | asked again at Q8 |
| The quiet screen: little on it, and a card where something can be done | chosen 22 December 2026, #139; played in the evening, #143, #158 | here: it is stage E's interface | `client/Gui` | asked again at F28 |

---

## 0. The foundation

These were the hand-over's first steps, and this section is where they stand, so that the numbering is whole.
Nothing of the game is in them.

| # | Step | The owner plays | Hand-over | Where it stands |
|---|---|---|---|---|
| 0.1 | The facts read again, the machine account made, the components' licences looked up | — | 4, 11 | held: 16 December 2026 |
| 0.2 | An empty project with CI, the judges and the deny list; the lock set by the owner | the drill rows of the first day go red | 5, 8 | held: the drill of 16 December 2026, #1 to #12 |
| 0.3 | The walking skeleton: gateway, one cell server, a client built by CI, the test-match button | two players see each other move | 4 | done: played 17 December 2026, #13, #14, #25, sentences/the-border.feature |
| 0.4 | The renderer chosen (measurement 11); the scene frames kept or struck | the same scene in both renderers on the target machine | 4, 7.4 | partly: the full renderer chosen by the owner 16 December 2026 and the scene frames kept 18 December 2026, #16; the two renderers were never compared on the target machine, #15 |
| 0.5 | The second cell server, the ownership registry, shadows and hand-over | a player walks across the border while the other watches, and neither sees a break | 4 | done: played 17 December 2026, #25, sentences/the-border.feature |
| 0.6 | The bot and the bot check; measurements 4, 5, 6 and 7 | the bots' figures, started from the target machine | 7.1 | done: played 17 December 2026, #26, sentences/the-border.feature (measurement 7 half read: no comparison of the two routes is recorded) |
| 0.7 | A cell server under load: 300 bots, ten turns a second (measurement 1) | the bots' figures, started from the target machine | 4 | done: played 19 December 2026, #54, sentences/load.feature, sentences/sending.feature |
| 0.8 | The weekly full form: every module a program of its own, three cell servers, the ledger's sum | the weekly line | 4 | done: played and read 18 to 22 December 2026, #28, #30, #113, sentences/cell-server-replaced.feature |

Step 0.7 can be run before the game exists only with bots that walk. It is run again at the end of stages F and K,
when a turn costs what the game costs.

## A. A body on real ground

A character of our own on generated ground, checked by the server.

| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| A1 | **The pilot** of the hand-over: the signature of a walker as numbers in the rule library (speed and sound, one sensor's range), shown as one line of text; Stryker joins | the line says "the buoy hears you" when I run and "does not hear you" when I creep | 3.1; hand-over 4 | done: played 18 December 2026, #33, sentences/signature-on-foot.feature |
| A2 | **The first generator**: the carbine's trial; the sheets, the telephone, the bench and the frozen measures join | I approve or refuse the carbine's stills on the target machine | 17.1, 17.2; measurement 3 | done: played 19 December 2026, #43, #44, sentences/carbine-bench.feature |
| A3 | The ground's chain baked to a coarse map for the small world, and height and passability in the rule library | the same height on Windows and Linux for the test points (measurement 2) | 14.2, 16.6 | done: played 19 December 2026, #49, sentences/ground-numbers.feature |
| A4 | Terrain3D draws that ground, at 1 m, 1.5 m and 2.3 m between its points | I walk from the ridge to the valley floor at each spacing and say whether 2.3 m holds (measurement 9) | 17.6, 18.1 risk 10 | done: played 19 December 2026, #53, sentences/ground-drawn.feature |
| A5 | The server checks a walker against the ground: top speed, slope, corrected back | I cannot run up the cliff, and a client that claims to is put back | 16.6 | does not hold: 19 December 2026, #58 (the sinking fixed in #63, seen fixed 19 December 2026; sentence 1 of #58 not played again) |
| A6 | The camera in third person with free rotation and zoom, on keyboard and mouse and on a gamepad | I walk and look around with both, and neither lacks a control | 2.5 | partly: keyboard and mouse hold 19 December 2026, #60, #61; the free pointer and the camera on the two mouse buttons hold, played 30 December 2026, #179, sentences/mouse-and-windows.feature; the gamepad is not tried, and waits by the owner's word of 26 December 2026 |
| A7 | The base body and one skeleton with walking, running and standing | another player is a person who walks, not a capsule that slides | 17.3 characters, movements | done: played 19 December 2026, #62, #63, sentences/a-person-walks.feature |
| A8 | The world clock and a day of four hours, from the world server | dusk falls at the same moment in both windows | 4.4 | done: played 19 December 2026, #64, #65, sentences/dusk.feature |
| A9 | The filter by distance: an entity is sent when it is near and taken away when it is not | a player beyond the range is not in my client, and appears whole when near | 16.4, 16.5 | built, not yet played: #52, #54 |
| A10 | The states at three rates, and others shown 150 ms behind | a distant walker moves smoothly on a line with 100 ms delay and lost packets added | 16.5, 17.10 | built, not yet played: #51, #54 |
| A11 | Steps in every direction, also with the weapon aimed, and a calm walk on a key of its own; one jogs backward but does not run | I walk sideways and backward and the legs go that way; one key makes me stroll, and I am heard less than at a jog | 3.1, 17.3 characters, movements | partly: the directions played 27 December 2026, #159, sentences/steps-all-ways.feature, and with the body sharing the turn and the weapon aimed at a jog, played 1 January 2027, #190, #191, sentences/body-turn.feature; the calm walk played 26 December 2026, #143, on main with #158, is in no sentence yet |

## B. Signature

Rule 1. Nothing else in the game works without it, and it is also what the network sends.

| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| B1 | The channels for a person on foot — heat, sound, vibration, light — from speed, load and ground | creeping, walking and running give three different answers from the same sensor | 3.1 | done: played 20 December 2026, #66, sentences/creeping.feature |
| B2 | A sensor as a thing in the world with senses and a range: the test buoy | I find the distance at which the buoy stops hearing me, and it is farther when I run | 3.1, 12.1 | done: played 20 December 2026, #67, sentences/buoy.feature |
| B3 | Line of sight against the coarse height map, with a couple of seconds of memory | behind the ridge the buoy loses me, and I do not blink at the crest | 16.4 | done: played 20 December 2026, #68, sentences/line-of-sight.feature |
| B4 | The one assessment on the screen: who notices you | I read "the buoy does not see you" without opening anything | 3.1 | done: played 20 December 2026, #69, sentences/notice-line.feature |
| B5 | The channels one keypress away | I open them and see which channel gave me away | 3.1 | done: played 20 December 2026, #70, sentences/channels.feature |
| B6 | The filter by signature: the server sends a mover only to a client whose senses it reaches | a creeping player at 200 m is not in my client at all; when they run, they are | 16.4 | done: played 20 December 2026, #71, sentences/signature-filter.feature |
| B7 | Time of day and weather change every signature: fog, rain, a clear night | the same walk past the buoy succeeds in fog and fails on a clear night | 3.1, 4.4 | done: played 20 December 2026, #72, sentences/weather.feature |
| B8 | Traces that fade with time and weather, read fresh by anyone | I follow a friend's track across the valley ten minutes after they ran it, and rain takes it | 3.1 | done: played 20 December 2026, #73 (rain takes the track; the ten minutes without rain not waited out), sentences/traces.feature |
| B9 | A distant strong signature as a coarse marker at a low rate | I see that something is working beyond the ridge before I can see what | 16.4 | done: played 20 December 2026, #74 (the marker is to stay until the box is in sight), sentences/coarse-marker.feature |

## C. Things, cells and the ledger

Rule 5 in code, before anything is worth anything.

| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| C1 | The ledger: double entry in one transaction, a key against double delivery, sources and sinks named | the weekly line shows the sum of all that exists equal to sources minus sinks | 16.2, 3.5 | done: read 20 December 2026, #75, #76, sentences/ledger.feature |
| C2 | A thing as a recipe with frozen measures: size, weight, footprint | a crate lies on the ground with the weight its recipe gives, the same in both windows | 17.1 | done: played 20 December 2026, #77, sentences/crate.feature |
| C3 | The backpack: weight and volume; pick up, put down, hand over, each a booked change of owner | I give a crate to a friend and it is in one backpack, never two and never none | 16.9, rule 11 | done: played 21 December 2026, #78, #79 (two players reaching at the same moment cannot be played by hand; the machine tests cover it), sentences/crate-give.feature. Players no longer put anything down from #173, where the silo stands beside the bag (played 28 December 2026, #173; with the silo standing open, 2 January 2027, #192, sentences/inventory-slots.feature): a thing goes into what is open beside the bag, or is thrown away for good; the bots still put down |
| C4 | Carried weight is heard: load raises the signature and lowers the speed | the buoy hears me sooner with a full backpack | 3.1, 7.3 | done: played 22 December 2026, #89, sentences/backpack-load.feature |
| C5 | Cells as things: the 1-cell pack and the 10-cell cassette, with a charge that is their value | I hold a cassette and read its charge | 8.2 | done: played 22 December 2026, #90, #91, sentences/cassette-charge.feature |
| C6 | Burning a cell is a sink: a tool that draws charge destroys money, booked in a lump every few seconds | a hand tool runs down a cell, and the ledger's sum falls by exactly that | 8.2, 16.9 | done: played 22 December 2026, #92, sentences/lamp-burns-cell.feature |
| C7 | The saving service; a cell server killed and replaced from the last saved state | a server is killed while I carry a crate; I lose a few seconds and nothing else (measurement 6) | 16.9, 16.10 | done: played 22 December 2026, #93, #94, #95 (that the economy keeps its crates when restarted is not read by the owner), sentences/cell-server-replaced.feature |
| C8 | A hand-over with things carried, and the fencing number refusing a stale server | bots cross the border with crates for an hour while servers are frozen; the sum holds | 16.3, 16.10; measurements 4, 5 | done: played 22 December 2026, #96, #97, #98, #113, sentences/cell-server-replaced.feature |
| C9 | The seventeen places for gear and the three in the hands, with one tool and one suit to put in them | I take a tool in hand from the backpack in a few seconds | 7.3 | done: played 22 December 2026, #99, #100, sentences/gear-hands.feature |

## D. Field work

Rule 2, and the smaller of the two core mechanics: it needs no enemy.

| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| D1 | A job is steps that belong to the thing; the steps are shown before the work begins | I read four steps, their times and what each will be heard as, before touching the silo | 3.8 | done: played 22 December 2026, #101, #102, sentences/silo-work.feature |
| D2 | Hold to work, and look around meanwhile; the step stays where it was | I hold the key, turn the camera, and the seconds go on; I let go, and go on from where I was | 3.8 | done: played 22 December 2026, #102, sentences/silo-work.feature, by the rule of then; looking round meanwhile: built, not yet played |
| D3 | Three ways in every step — fast, quiet, safe — each with its time and its signature | fast is done in seconds and the buoy across the valley hears it; quiet takes minutes and it does not | 3.8, 3.2 | done: played 22 December 2026, #103 (the gamepad not yet tried), sentences/silo-work.feature |
| D4 | Fast has a fixed price shown in advance, and the price is booked | the screen says a tenth of the ore is lost, I choose fast, and a tenth is lost | 3.8, rule 9 | done: played 22 December 2026, #104, sentences/silo-work.feature |
| D5 | The eight places: the tool in hand gives two named abilities | two buttons change when I change tools | 3.2, 3.7 | done: played 22 December 2026, #105 (the gamepad not yet tried), sentences/silo-work.feature |
| D6 | Disturbances that come from the thing's own numbers and the chosen way | the lock starts counting toward an alarm; I answer with the tool's ability, or the alarm goes off | 3.8 | done: played 22 December 2026, #106, #107, sentences/silo-work.feature |
| D7 | Tools swapped from the backpack; what is packed is the choice | I meet a disturbance my tool cannot answer and wish I had packed the other one | 3.8 | done: played 22 December 2026, #109, sentences/silo-choices.feature |
| D8 | The progress lies in the thing: anyone can go on, and a half step is done over | a friend finishes the job I began | 3.8 | done: played 22 December 2026, #110, sentences/silo-choices.feature |
| D9 | Do it all safely, until something disturbs it | with no one near I start the job and watch the ridge instead | 3.8 | done: played 22 December 2026, #112, sentences/silo-choices.feature |
| D10 | Several hands: steps done side by side, and one that needs two | two of us do in six minutes what takes one eleven, and the lift waits for both | 3.8 | done: played 23 December 2026, #114, #115, sentences/silo-together.feature |
| D11 | **Breaching** whole, as the first kind: the abandoned harvester's silo of the example in 3.8 | I play the example from casing to vessel | 3.8, 3.2 | done: played 23 December 2026, #116, sentences/silo-together.feature (the crawler that comes over the ridge was parked 21 December 2026 and has not been played: F28) |
| D12 | **Repair** as the second kind: a damaged thing brought back in steps, with its maximum lowered | I repair the silo's lock I broke, and it is not what it was | 3.8, 8.7 | done: played 23 December 2026, #117, sentences/silo-together.feature |

*Asked first.* **The table of the tools' abilities** (3.8 says it is not written): at least the two tools of D5
and D7, with two named abilities each and the disturbances they answer. *Salvage and loading* waits for a crane
(H6) and *survey* for probes (I2).

## E. The first expedition

The six legs of 2.1, once, with what stages A to D built. This is the first thing that is a game.

**The interface is settled.** What stood here as *Asked first* is answered by the quiet screen: a card where something
can be done, one key for the work, the abilities on keys of their own. An inventory like the one an MMO player knows is
E9 to E13. The measure stays the owner's: a second person understands what to do and why.

| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| E1 | Two zones, shown always: a corner of town and free land | the screen tells me which I am in, at every step across the line | 3.3 | done: played 26 December 2026, #158, sentences/first-expedition.feature |
| E2 | A buyer in town with a treasury of its own in the ledger | I sell ore and the buyer's cells become mine; when its treasury is empty it does not buy | 8.3, 8.5 | done: played 26 December 2026, #143, #158, sentences/first-expedition.feature |
| E3 | A purchase order as a contract with a Because line: take, deliver, be paid | I read why the foundry wants ore, take the order, and am paid on delivery | 9.1, 9.4, rule 12 | done: played 26 December 2026, #143, #158, sentences/first-expedition.feature (that the order says why is in no sentence yet) |
| E4 | The bank: a sealed cell deposited is an account credit, and a withdrawal always goes through | I deposit, carry nothing home, and withdraw the same | 8.2 | partly: taking a cell out played 26 December 2026, #158, sentences/first-expedition.feature; handing a full cell in is built, and is in no sentence yet |
| E5 | A locker in town: gear up before leaving | I choose which two tools go with me and leave the rest | 2.1, 7.2 | done: played 26 December 2026, #143, #158, sentences/first-expedition.feature |
| E7 | **The expedition**: read, gear up, out, the work, home with the loot, turn it into value | I play all six legs in half an hour with a friend, and the way home is the tense part | 2.1 | done: played 26 December 2026, #143, #158, sentences/first-expedition.feature (the way home is not tense yet: F28) |
| E9 | The slotted bag: one thing, one slot, and a line for the weight (after this C3's volume is gone) | I lift with a full bag, get what fits, and see the rest wait until I have made room | 7.3 | done: played 27 December 2026, #165 (two of its four did not hold), and 2 January 2027, #192, #193, sentences/inventory-slots.feature (the silo then stood open, stacks split; wished: **E** takes all, and a typed number can be typed over, both under way) |
| E10 | A world that is kept between the evenings and knows who I am | I earn cells, close everything, start again another evening, and both windows have what they had | 16.9 | — |
| E11 | You beside your bag: what you wear, your weapon and what it can do | I see my carbine and what it does, and put the suit on from the bag | 7.3 | — |
| E12 | The tool hangs on the belt and comes out at the job (after this the keys of C9 and D7 are gone) | I hold the work key at the silo, the right tool comes out, and it hangs again when I step away | 3.8, 7.3 | — |
| E6 | Logging out: thirty seconds, the button shows the time, and the clocks run | I log out in the valley and come back in the same place, unable to work for thirty seconds | 3.4 | done: played 28 December 2026, #170, sentences/log-out.feature |
| E13 | What I own is mine, and no rule says how much I may bring (after this E5's two are gone) | I take every tool I have, and feel it in how much ore I can carry and how far I am heard | 3.4, 7.3 | — |
| E14 | The money goes round: ore and an order each new day, and a ship that buys every seventh | the second evening there is ore, an order and pay again, and on the seventh day the ship has bought what the buyer had taken in | 8.3, 8.4 | — |
| E15 | A trader with a shelf: tools bought, worn, mended and sold back | the evening's cells buy the tool I did not have; when it is worn I have it mended, or sell it back | 8.3, 8.7 | — |
| E8 | The economy bot: bots with a trade play a week of expeditions in an hour | the ledger's sum holds, and I read where the cells went | 16.14 | partly: part one, one evening of two bots, played 30 December 2026, #166, sentences/economy-bots.feature; the week in an hour is left |

**Before F, and beside it.** Every row down to E6 is played before the first fight, and so is A11. The rows after it may
be built beside F's first part, and are played before F28, for a way home is tense only with something to lose.

**What the stop after E said.** The owner played the evening on 26 December 2026. It holds in the small: the work, the
sharing and the pay. The way home past the buoys was not exciting, because nothing out there is a threat yet, and the
owner chose to go on rather than mend it with less than a real fight. So assumption 1 of section 15, *the journey
carries the game*, is still not proven. It is asked again at F28.

## F. Combat

Rule 7. **An opponent comes before anything is judged, on real ground, and both move:** no part of a fight is judged on
two figures who stand still. *Asked first:* when one is in a fight and what is locked then (3.7 does not say), before
F25; what machines feel (3.7 and 12.4 differ), before F15; how far weapons reach (7.3 and 16.3 differ), before F17.

| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| F1 | Marking is locking: the lock grows from 0 to 100 % by the target's signature and the distance | the lock on a runner fills in seconds, and on a creeper it crawls | 3.7 | partly: first form played 18 December 2026, #34, sentences/sensor-lock.feature; to be faster, by the owner's word, and to follow all that is heard and seen |
| F23 | **An opponent for one who plays alone:** it moves and shoots back, by the same rules, on the valley's own ground; from F6 on it takes cover too | alone in one window I fight someone who does not stand still | 3.7, 16.14 | — |
| F3 | A shot is a chosen press, never a held key, and an event the target's server decides; the hit picture follows the lock | a shot on a half lock does half the harm | 3.7, 16.3 | partly: first form played 18 December 2026, #36, sentences/aimed-shot.feature; every shot a chosen press is left |
| F24 | Fighting on the move: quick shots and quick answers at a walk and a jog, heavy ones standing for about a second and seen by the other | I fire while I go round them, and see them stop before the heavy one in time to do something about it | 3.7 | partly: the heavy shot that stops and is seen, and aiming at a jog, played 1 January 2027, #191, sentences/two-shots.feature, sentences/body-turn.feature (wished: no tones, a thin bar for an aim, unmarking breaks it off, softer shots; under way); the quick answers are left, and a quick shot on the move is in no sentence yet |
| F4 | The suit takes the damage first; then damaged, then downed | I see the suit spent before the body is touched | 3.7, 7.6 | done: first form played 18 December 2026, #36, sentences/aimed-shot.feature; a suit that lasts a whole fight played 1 January 2027, #191, sentences/two-shots.feature (wished: a hit and a graze told apart by the hit itself; under way) |
| F5 | Whoever is hit loses lock; switching target costs and starts from zero | the one who shot first keeps the upper hand for a while | 3.7 | partly: first form played 18 December 2026, #36, sentences/aimed-shot.feature; switching target is left |
| F6 | Cover without a keypress, from the direction it faces and by what it is, with the arc shown | behind the wall I last, longer than behind a crate; flanked, I do not, and the arc told me so | 3.7 | — |
| F7 | Open ground under a full lock costs, no more for the one who moves than for the one who stands; a shot at one who has not locked back does more | I run from cover to cover under fire and get there; the one who stays in the open does not last | 3.7 | — |
| F9 | Heat: every ability but those that cool heats the suit, a quick one least, and heat worsens the hit picture | if I press everything I have it stops paying; if I plan I hardly notice it, and no weapon ever refuses | 3.7 | — |
| F16 | The suit's two modules: *Smoke* and *Cooling Pulse* | smoke breaks every lock through it, theirs and mine | 3.7, 7.3 | — |
| F25 | In a fight: clothes and what lies in the bag stay where they are until it is over | I am hit and cannot change my suit, and one press closes the bag and shoots | 3.7 | — |
| F26 | The sidearm: a pistol always near, with two small abilities of its own | someone comes close, two keys light up, and I use them even while I run | 3.7, 7.3 | — |
| F27 | **Two ready-made sets of ten abilities:** weapon two, sidearm two, suit two, chips four. One press does one thing, and one sees at once what; built one set at a time | I win with one set and then with the other, in two different ways, and want one more fight | 3.7, 7.1 | — |
| F2 | The signature sets the lock's ceiling | a cool, still target at long range never passes half | 3.7 | partly: first form played 18 December 2026, #34, sentences/sensor-lock.feature; night, fog and distance are left |
| F8 | Shooting shows: every shot raises the shooter's signature | after my salvo I am locked faster than before it | 3.7 | built, not yet played: #36 |
| F10 | The helmet's warning: the plain one at about half, saying only that someone locks | the ambusher has a head start, and the ambushed is not dead before knowing | 3.7 | done: played 18 December 2026, #35, sentences/helmet-warning.feature |
| F15 | An enemy of the game's own with a body and the same rules: the sentry drone, whose senses are its lock | I get past a drone by knowing what it perceives | 3.7, 4.3, rule 13 | — |
| F11 | The emergency repair of fifteen seconds, and limping home at 70 % | I stop a bleed with the field kit and walk home, slow and useless in a fight | 7.6 | — |
| F30 | A second pair of hands for one who is alone: a drone or a hired hand, slower than a friend and for a price | alone in one window I open the silo, lift, get home and am paid | 2.4, 3.8 | — |
| F28 | **The expedition again, with something to fear** and something of one's own to lose | alone, with my second pair of hands, I carry the ore home past what hunts me, and the way home is the tense part | 2.1, 15 | — |
| F12 | Downed for three minutes; the distress signal | a friend reaches me in time, or does not | 7.6 | partly: the signal played 26 December 2026, #143, #158, sentences/distress-signal.feature; a friend who raises me comes with G3 |
| F13 | Death: the clinic, the backpack left at the place, ten minutes of neural shock, thirty of immunity; a new plain tool free in town for one who has none | I wake in town, my backpack is where I fell, and I can fetch a plain tool to work with | 7.6, 7.5, 3.4 | partly: waking and the backpack that stays played 26 December 2026, #143, #158, sentences/distress-signal.feature; the clinic, the shock (it waits by the owner's word), the immunity and the plain tool are left |
| F14 | The loss rule in a fight: what is carried can be taken; logging out under threat takes five minutes | I am robbed of my ore and keep my suit; the button said "5 min" | 3.4 | partly: a fallen one's backpack is open to anyone, built, not yet played: #158; the five minutes are left |
| F17 | Each weapon owns its range: the pistol and the precision rifle beside the carbine | each of the three wins at its own distance and loses at the others' | 7.3 | — |
| F20 | Four kinds of damage against four kinds of protection; three weight classes | no suit is best against all four, and the heavy one is heard in the ground | 7.3 | — |
| F19 | The blade, in the sidearm's place: cramped and quiet, *Silent Takedown*, and the tenth of cutting damage that passes the plate | I take a drone that never noticed me | 3.7, 7.3 | — |
| F29 | A group: who is in it is seen, and ore and an order's pay are shared as it has agreed | two of us fill an order together and both are paid (it takes two) | 2.5, 6.2, 9.1 | — |
| F18 | Fighting across the border: a target on the neighbour's side, and a party with an anchor | a fight on the server border looks like any other | 16.3 | partly: a shot across the border lands once, by a test only; a whole fight and a party are left |
| F21 | The clump held back: a group's signature, a shared lock that worsens, an area weapon that hurts everyone | five of us spread out, because standing together was worse | 3.7 | — |
| F22 | **The fight measured**: bots fight two against three for a night | a fight on foot lasts 30 to 90 seconds; no set wins everywhere (assumptions 15 and 16) | 15 | — |

**Two stops in F.** After F27: does the owner want one more fight? If not, how one fights is thought through again before
anything is built on it. After F28: is the way home tense now, and has one who plays alone an evening worth having? If not,
the fault is mended there, before there is more to lose.

*The widening, which can wait:* the other ten weapon types, accessories, special ammunition, stun, the sensor
helmet, more abilities that strike several at once than F21 needs. Each is a step of its own on the rules above.

## G. Chips, gear and role

Rule 8. The first sets are F27's; here the chips become the player's own.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| G1 | Four neural slots; a chip is a basic function and one ability | I choose the four myself, and the ten places are full: two, two, two and four | 7.1, 3.7 |
| G2 | A chip is changed only at a fixed terminal | out in the valley I cannot change my mind | 7.1, 2.1 |
| G3 | *Field Mechanics* and *Field Surgery*: 95 % in the field, *Emergency Repair*, *Raise* | with a medic along, going down is not the end of the evening | 7.1, 7.6 |
| G4 | *Encryption Breaching* and a chip that warns when a disturbance is coming | everybody sees which steps can be disturbed; with the chip I also see when | 7.1, 3.8 |
| G5 | Every ability that hides has one that reveals: *Douse* and *Mark*, smoke and *Sensor Pulse*, *Draw Fire* and *Jamming* | each pair is played from both sides | 7.1 |
| G6 | No one takes control from a player | *Draw Fire* and a sleep dart hinder me, and my character is always mine | 3.7 |
| G7 | The gear locker's saved profiles, chips included where a terminal is connected | one press makes me a breacher instead of a medic | 7.2 |
| G8 | Wear on the chips at death, and the fail-safe | at zero the chip keeps its basic function and nothing else | 7.6 |
| G9 | **The suit's trial**: the generators for one suit in three weight classes, on the body | I approve or refuse the suit's stills | 17.2, 17.3 |
| G10 | Appearance tells: class and weapon read from the silhouette at a distance | I name a stranger's class and weapon before the first shot | 7.3, 17.5 |
| G11 | A crowd: 30, 100 and 300 dressed characters in a square | the ceilings of 17.10 hold or are lowered (measurement 10) | 17.5, 17.10 |
| G12 | A whole suit of one class seals tight | gas stops the unsealed and not the sealed | 7.3 |

*The widening:* the remaining chips of the three tables, a group at a time; licensed and pirated chips (J13).

## H. Vehicles and cargo

*Asked first:* the numbers of the first crawler — load, speed, consumption, signature — as guideline values.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| H1 | A crawler driven with the engine's physics, checked by rule, at twenty turns a second | I drive the valley; a client that claims too much speed is put back | 16.6, 6 |
| H2 | The vehicle's signature: speed, load, radiators that glow | fast is hot and seen; slow is quiet | 3.1, 6.1 |
| H3 | Cassettes are the fuel, and wear comes only under load | the drive home costs cells I can count, and standing still costs nothing | 6.1, 8.7 |
| H4 | Terrain surface: time, signature and wear weighed against each other | the shortcut saves five minutes and costs an axle's worth of wear | 3.1 |
| H5 | Cargo aboard: load capacity and volume; *heavy* rules out soft ground | loaded, I cannot take the marsh I took empty | 6.3 |
| H6 | **Salvage and loading** as the third kind of field work: crane, anchor points, one or two | fast is one anchor point, and I may not drive hard on the way home | 3.8, 3.2 |
| H7 | The vehicle is the party's anchor, and crosses the border as one | four aboard cross the server border without a break | 16.3 |
| H8 | A vehicle as a target: armour first, knocked out, emptied, never taken | my crawler is robbed and is still mine | 3.7, 3.4 |
| H9 | Salvage home for a fee, as a mission another player can take | I order it home, and a stranger earns the fee | 3.4, 8.7 |
| H10 | The seats: sensor operator, gunner, crane; every vehicle driven alone, poorer | each of three has decisions the whole way; alone I manage, worse | 6.2 |
| H11 | Logging out with a vehicle | it follows me only when it is mine and empty | 3.4 |
| H12 | The other cargo properties: chilled, fragile, hot, radiating | two jobs of "a container from A to B" are two different drives | 6.3 |
| H13 | **The vehicle's trial**: chassis from cargo and axles, hull between frames, modules on points | I approve or refuse the crawler's stills | 17.2, 17.3 |
| H14 | Modules: propulsion, power and cooling, mission modules | I build for cargo, speed or quiet, and cannot have all three | 6.1 |
| H15 | Vehicle against vehicle by rule; abandoned after 48 hours | a ramming is decided by weight and speed; a wreck left out calls salvagers | 16.6, 8.7 |

*The widening:* tracks, hover skirts, barges, VTOL, each with the season that needs it (N).

## I. Prospecting and harvesters

The first thing a player owns that works while they are away.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| I1 | A deposit generated from the geology, with properties, that runs dry through the delta layer | the vein I emptied is empty for everyone | 8.6, 14.2 |
| I2 | **Survey** as the fourth kind of field work: probes, and the answer drawn on the map | the better I set the probes, the sharper the vein is drawn | 3.8, 9.8 |
| I3 | A structure is four things — plot, power, signature, upkeep — and the harvester is the first | I place one on free land and load its cassettes | 10.3, 5 |
| I4 | What runs unattended is worked out afterwards | I come back after a day to exactly the ore a day gives, or a full silo and nothing lost | 16.8, 3.6 |
| I5 | The round: cassettes out, ore home, bulk sold by weight | extraction follows my visits, not my ownership | 5, 8.6 |
| I6 | The harvester shows, and can be robbed: the silo breached and operation shut off, the core never | a friend empties my silo with the job of stage D, and my harvester is still mine | 5, 3.4 |
| I7 | Ten plot rights, the cap of two or three harvesters, the lease | the fourth is refused, and the screen says why | 5, 10.3 |
| I8 | Care as a contract another takes | I pay a stranger to do my round | 5 |
| I9 | Dry: taken down and moved | I move it to the next vein | 5 |

## J. Town, zones and customs

The small world becomes a town with a gate, and a second town to trade with.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| J1 | **The house's trial**: the plan is the truth, the form is dressing | I approve or refuse a house's stills, and walk through every door of its plan | 17.2, 17.3 |
| J2 | The starting district generated: two gates and a main street, a landmark seen from afar | I find the gate in a district I have never seen by looking up | 14.5 |
| J3 | Town: no open violence in the streets; the inside of a facility follows its owner | I cannot be shot in the square, and can in a vault I broke into | 3.3 |
| J4 | The corridor: the patrol comes, but not at once; the robbed is made good | I am robbed on the main road, and get my cargo or a share back | 3.3 |
| J5 | Identity as the sixth channel: transponder, waybill, declaration | the gate reads who I claim to be as the buoy read my heat | 3.1 |
| J6 | The customs gate: declare, pay, perhaps be inspected; *hot* cargo shows unless shielded | through the gate costs cells; around it costs the valley at night | 6.5, 13 |
| J7 | A forged waybill holds until someone reads more carefully than it was made for | my forgery passes the gate and fails the inspection | 3.1, 6.5 |
| J8 | The clinic and the neural terminal as premises | I wake at my registered clinic and change chips there | 7.6, 10.1 |
| J9 | Premises leased, with a display case and a clerk who sells goods around the clock | a stranger buys my goods while I am logged out | 10.1 |
| J10 | The regional trade network: where goods are, never across the planet, never teleported | I look up who sells cassettes and walk there | 10.2 |
| J11 | A second town a quarter of an hour away, with its own prices | the same thing costs differently, and hauling it earns the difference | 4, 10.2 |
| J12 | Maglev freight: per container, on a schedule, with a cap, never hijacked | I send a container and wait, or drive it and earn the difference | 6.4 |
| J13 | Licensed and pirated chips | the pirated one is cheaper, visibly worse, and shows in a customs scan | 7.1, 13 |
| J14 | Services with customers; an order as a contract when the player is away | I order a chip implanted, and the surgeon does it when they are next in | 10.1 |

*Asked first.* Assumption 14 (*procedural cities hang together*, Partly) tried on paper again with the decisions
after it, before J2.

## K. The living economy

Rule 13 and section 9: the world acts when no player does.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| K1 | A persistent actor on three levels: a record, a journey, a body near a player | the hauler I met on the road is the same one, with the same treasury, in town | 16.7, 8.5 |
| K2 | Players have first pick; an actor takes a contract left untaken, at its own cost | the order I ignored is delivered by a hauler who paid for the fuel | 8.5 |
| K3 | A supply chain: a shortage makes an order, and the price rises | the yard runs out of copper and I see the price move | 9.1 |
| K4 | The Because line on every event, followed backward step by step | I follow a contract back to a hijacking, and it says what happened and not who | 9.4 |
| K5 | The Harbor Bulletin, written by the simulation, with yesterday's prices elsewhere | my deed is in it by name | 9.4 |
| K6 | Episodic memory, spread in the cantina; rumours show their source and age | a robbed hauler's story reaches the bartender, marked "heard in the tavern" | 9.3, 9.4 |
| K7 | Reputation with each power and each actor, from agreements kept and broken | the inspector I paid looks away; the one I cheated does not | 9.3, 11 |
| K8 | The freight contract says who carries the risk; a robbery that can be shown harms no reputation | I am robbed with a black box running, and keep my name | 9.4 |
| K9 | Sealed and unsealed cells; exchanging costs and leaves traces | a container of cash is a problem a legal hauler never has | 8.2 |
| K10 | Meridian charges to hold the price level, and keeps a stock that can be blockaded | bots burn more than the reactors charge for two weeks, and prices hold | 8.2; assumption 17 |
| K11 | Real balance sheets; bankruptcy is an auction; the shipping line buys last | a depot changes owner, and the customs rate with it | 8.3 |
| K12 | Shuttle day: the weekly ship buys the surplus and sells what cannot be made | prices move in the days before, and the road to town is crowded | 8.4 |
| K13 | The customs war: patrols are paid by a share of customs | where smuggling grows the patrols thin, until the haulers go back to the road | 9.2 |
| K14 | The lease depot and risk memory; the escort contract | a robbed hauler avoids the pass until someone posts an escort | 8.5 |
| K15 | Crime as a career: the bounty, the refused ports, the open harbours | wanted, I am turned away at the gate and welcome in the tunnels | 9.5 |
| K16 | Wear to scrap, the smelter, and recycled material | I drag a wreck to the smelter and am paid its scrap value | 8.7 |
| K17 | The strike | the cranes stop, and every container goes by hand | 9.6, 13 |
| K18 | **A week with no players, and a week with thousands**, by bots | the chain yard, order, ore, freight works at both (assumptions 2, 3) | 15 |

*Asked first.* Assumption 7 (*the simulation is noticed*, Partly) and assumption 4 (*builders and robbers share a
world*, Partly) tried on paper again before K4 and K15.

## L. Crafting

Rules 9, 10 and 11.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| L1 | Material becomes component, in a workshop: two steps and no more | I make a barrel from the vein I mined | 7.7 |
| L2 | The blueprint is a data core with slots, each wanting a property | I see what each slot weighs before filling it | 7.7, 7.4 |
| L3 | The prototype: the outcome shown before anything is built; the same materials always give the same thing | the workshop shows the carbine I will get, and I get it | 7.7, rule 9 |
| L4 | The tolerance budget, from chip, workshop and kind of blueprint | I move the carbine toward lighter and pay in toughness | 7.7 |
| L5 | The prototype tested, and the template with its band | a narrow band gives every piece like the first, and dies with the vein | 7.7 |
| L6 | The factory: a series unattended; a full output stops the line; the line's tools wear | overnight it makes what its materials and power allow | 7.7, 16.8 |
| L7 | The maker's mark, series and serial number; the form budget and the stamp | a stranger reads my name on what they carry | 7.3, 17.4 |
| L8 | Material is surface: steel from a vein has its own tone | two carbines from two veins can be told apart | 17.2 |
| L9 | Orders instead of shelves | I answer an order for twenty carbines and live on it without a shop | 7.7 |
| L10 | Data cores: original, copy, copy of a copy, licensed and cracked | I sell a copy good for ten makes | 7.4 |
| L11 | Taking apart: destroyed, for a limited copy and the statement of its materials | I learn what a rival's carbine is made of | 7.7 |
| L12 | Research, unattended, consuming materials | a new blueprint is mine after days and materials | 7.4, 7.7 |
| L13 | The guarantee: a bond the buyer gets out | my piece fails its figures and the buyer is paid | 7.7 |

*Asked first.* That a skilled maker ends at about half again above the standard build (7.3) with the real numbers
of F22: assumption 16 read again.

## M. Structures, village, town and guild

Rule 14. The largest stage, and the one whose end is least proven.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| M1 | The dwelling and the depot: storage, locker, garage, charging | I have a door of my own on free land | 10.3 |
| M2 | Build freely, except where it is barred | the ground near the road refuses me, and says why | 10.3 |
| M3 | When upkeep fails: stopped, locked, then packed into a container at the depot | I stay away a month and lose the place, not the things | 10.3, 3.6 |
| M4 | A free-standing structure plundered of silo and loading bay; storage and core protected | I am robbed of what stood out, and of nothing built | 10.3, 3.4 |
| M5 | The power plant and the grid: a third of the cost of cassettes, within a reach | living next to each other is cheaper, and I can see why | 10.3 |
| M6 | The farm: what is grown has properties, and sowing and harvest have windows | my fibre is better than my neighbour's, from the soil | 10.3 |
| M7 | Seed stock refined, and soil that tires | I keep the best of each harvest, and rotate | 10.3 |
| M8 | The village: five households, a grid, an assembly with one vote a household | nobody appointed it; it is on the map | 10.3, rule 14 |
| M9 | Residents move in, shop, eat, and can be hired | my factory is filled by a hired hand while I am away | 10.3 |
| M10 | The signature grows with the place | the village draws what a lone farm never did | 10.3, 12.3 |
| M11 | Wall, gate, tower and sensor mast | the village sees what moves in its hinterland | 10.3, 9.8 |
| M12 | The guild: registered, a treasury, named powers, the book | every withdrawal is in the book with a name | 10.6 |
| M13 | Large withdrawals delayed over a rolling day; an unused power goes to a vote | a treasurer who empties the treasury is stopped, or known for good | 10.6 |
| M14 | Contracts with bonds between guilds; the feud | two guilds fight on the road for a week, and the town's peace holds | 10.6 |
| M15 | The town: twenty-five households, a wall, a control core, and a charter or a letter of freedom | the choice between the two is felt in taxes and in who comes | 10.3, 13 |
| M16 | The town's four incomes and its hinterland | I read what the town earns and from what | 10.3 |
| M17 | Charter-guaranteed delivery to the gate | haulers come to a chartered town and not to an unregistered one | 10.2 |
| M18 | The thresholds are sluggish | a town a season under its threshold loses its status, and gets it back at once | 10.3 |
| M19 | Phase 1: blockade at any time | a blockaded town earns nothing and enters the window with what it has | 10.4 |
| M20 | Phase 2: the window the defender chose, three to five nodes, a majority for ten minutes | the siege is won at the nodes, not in one clump | 10.4 |
| M21 | The declaration and the bond; after the conquest | the attacker stakes something, and the residents keep what is theirs | 10.4 |
| M22 | The moving border nodes around the megacity | a node changes hands, and the customs rate changes with it | 10.5 |

*Asked first.* **Assumption 9 — a siege is worth the effort — stands at *No*.** M19 to M21 are not begun before
it is written out again from declaration to aftermath and answered yes. Also the charter's tax (13) as a share
of the town's income, and the guild and town services' *Partly* tried again.

## N. Seasons and the wilderness

The small world becomes the open ground: 60 by 60 km.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| N1 | The open ground whole: nine hundred cells, cells split and joined by load | I drive an hour across it and pass servers without knowing | 17.6, 16.3 |
| N2 | The emergency brake, shown | in an overfull cell time slows for all who can reach each other, and I see by how much | 16.3 |
| N3 | Four sub-biomes and the places where they meet | the forest edge is a place of its own | 4.2, 14.3 |
| N4 | **The plants' trial**: a species as a grammar, drawn in bulk | I approve or refuse a conifer wood's stills | 17.3 |
| N5 | The year of eight weeks; winter: the ice carries crawlers past the buoys | a road exists in winter that does not in summer | 4.4 |
| N6 | Spring, summer and autumn: flood, fog, storm | the map is not the same in February as in July | 4.4 |
| N7 | The weather turns about once an hour | I wait for the fog, and it comes | 4.4, 14.4 |
| N8 | **The animals' trial**: one rig template, a gait worked out from the legs | I approve or refuse a pack animal walking | 17.3, 18.1 risk 3 |
| N9 | A population with territory and prey: the Dusk Pack, which learns | the pack that took cargo at the ford comes back to the ford | 4.3, 12.4 |
| N10 | A minor faction by its seven things, with a stance that moves and is unknown until met | first contact is a discovery I can sell | 12.1, 12.2 |
| N11 | An outlaw crew with a treasury: it grows from what it takes | where we haul much and guard little, the robbers are many | 12.3, 12.4 |
| N12 | The lifeline can be cut | a crew is starved out without a shot | 12.3 |
| N13 | The heart, reached only in a window | the raid is known in advance, and the heart taken is taken, by name in the Bulletin | 12.5 |
| N14 | A ruin: finite, guarded, with a master blueprint | the ruin I cleared is cleared for everyone | 4.3, 9.7 |
| N15 | The fallout: an impact with a place, and a race | three crews drive for the same wreck | 8.1, 9.8 |
| N16 | Relay masts and planted transmitters: the network decides what shows on the map | I see what customs sees | 9.8 |
| N17 | The ten mission forms, each shown to be made of what exists | each of the ten is played once, and none needed a system of its own | 9.7, 9.8; assumption 5 |
| N18 | The other minor factions, one a step: the Works, the Deep Diggers, the Silent Ones, the Cordon Company | each is read by its senses and its drive | 12.4 |

*Asked first.* Assumption 12 holds "after decisions"; the number of minor factions a region holds, as a guideline
value.

## O. The beginner

Placed late on purpose: the first evening can only be built from what exists.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| O1 | Creation: looks and name, and nothing that can be regretted | I make a face and am in the world | 2.5 |
| O2 | The apprentice contract: a plain set of one's own for a role, from a faction's actual stock; a new contract gives only the new role's plain tool and chips, and the old ones are handed in | I never see seventeen slots the first evening | 7.5 |
| O3 | A master and three expeditions: corridor, charter land, free land in a party, which a drone or a hired hand fills for one who is alone | each teaches a few things, and I play the third with a hired hand or with a friend | 7.5 |
| O4 | The plain set is swapped part by part for what is bought, made or earned | I buy one better part and wear it, and keep the rest of the set | 7.5 |
| O5 | A crew place from the first day; the crew notice with a binding share | I join a stranger's crawler with one click and am paid on delivery | 7.5, 6.2 |
| O6 | **A stranger's first evening**, watched and not helped | someone who has not read this understands what to do (assumption 10) | 15 |

## P. The world grows

| # | Step | The owner plays | Concept |
|---|---|---|---|
| P1 | Ground that is not opened has no wall | I drive out of the open ground and lose signal, roads and rescue | 17.6 |
| P2 | A player town becomes a hub town, and the ground around it opens | whoever settled first lives in the middle of the world | 4.5 |
| P3 | The megacity builds a reactor step, by what is burned and what is saved; players speed it up | the shortage is real, and delivering to the build shortens it | 4.5 |
| P4 | A world can shrink | a hub town whose trade dries up is a village again | 4.5 |
| P5 | The shuttle: a cell that travels, five minutes, no loading screen | I walk around on board and watch the planet come near | 6.6, 16.11 |
| P6 | Cargo and vehicles between planets as containers; the chartered freighter | what one world sells lands on another | 6.6, 8.4 |
| P7 | The Canyon World: base data, weather, building language | a skilled smuggler of the fog is a beginner in the canyon's night | 14 |
| P8 | The Tide World | a road that is sea floor now is sea in an hour | 14 |
| P9 | The two outposts | everything beyond the outpost is free land | 14.7 |
| P10 | **A year of trade between three worlds**, by bots | no world is emptied (assumptions 11, 13) | 15 |

## Q. Operation

What must exist before anyone but the owner plays. Q1 and Q2 are needed the day a stranger is let in; none of it
is needed to play stages A to N.

| # | Step | The owner plays | Concept |
|---|---|---|---|
| Q1 | Accounts, one character an account, tickets, encryption packet by packet | I log in over the internet, and a wrong version is refused | 16.12 |
| Q2 | Rate and size limited at the gateway; what reveals cheating is logged | a flooding client is cut off | 16.12 |
| Q3 | Game-master tools: see, correct, review; everything booked | I move a stuck character, and it is in the ledger with my name | 16.15 |
| Q4 | Backups, and a restore practised on a copy | the whole world comes back from last night | 16.13 |
| Q5 | The update: an announced stop a planet, no new fight before it | I am logged out by the rule of 3.4 and lose nothing | 16.10 |
| Q6 | If the gateway falls the world freezes | I kill the gateway, and nothing happened while it was down | 16.10, 3.4 |
| Q7 | Orleans beside load (measurement 8), when a service is first moved out | the bots' figures | 16.1, 18.2 |
| Q8 | Sound put together from layers, by the recipe; sound is signature | two carbines sound different, and the loud one is heard far | 17.7 |
| Q9 | Icons and previews drawn from the recipe | the shop shows the copy, not the type | 17.8 |
| Q10 | More machines, k3s | a planet runs on more than one machine | 16.1 |

---

## What this order decides, and what it leaves

**Decided here, for the owner to confirm or change:**

- Field work was built before combat, so that the first expedition (E) needed no enemy. It showed that the way home
  needs one: hence F28.
- Looks are drawn ahead as drafts and approved kind by kind (A2, G9, H13, J1, N4, N8).
- The inventory and a world that is kept come before combat, the trader and the day's round beside it.
- PC comes first. The gamepad must be possible, and is tried when the owner says so.
- One who is alone gets help (F30) before the expedition is judged again (F28). A group that shares comes after it (F29).
- The beginner's start is built late (O), from what exists, and the owner is the only player until then.
- Sieges are the last part of stage M and wait on assumption 9.
- The second and third planets come after everything on the first.

**Not decided here:** dates. The hand-over gives the milestones dates of their own (stop rule 5). The third, set
by the owner on 30 December 2026, in the conversation, is the first stop in step F27, play evening 5 of the first
fight, played with the whole set of one role, the Assaulter's, the first of F27's two sets, by 17 January 2027, set on
30 December 2026 in place of 10 January 2027. The date is firm: if it passes unplayed, the work stops until the owner
has set the next date. No other step has a date.

**What the concept must say before its stage**, gathered:

| Before | What |
|---|---|
| D | The table of the tools' abilities (3.8): played as a first draft, not yet written into the concept |
| F | When one is in a fight, and what is locked then (F25); what machines feel (F15); how far weapons reach (F17) |
| G | What each chip does in a fight (7.1), when F27 has been played; then also whether *Demolitions* and the power tool still remove a cover, since cover holds (3.7) |
| H | The first crawler's guideline values |
| J | Assumption 14 tried again |
| K | Assumptions 4 and 7 tried again |
| M | Assumption 9 answered yes; the charter's tax as a share of income; guild and services tried again |
| N | How many minor factions a region holds |
