# Planet Size on Paper

A paper test of risk 10 in section 18.1 of [the game concept](../game-concept.md): is 60 × 60 km (3,600 km²) per
planet enough, as section 17.6 says? The test also takes item 8 in section 15 (*The world is the right size*) once
more, now with a map that has an edge.

- The model: [`planet_model.py`](planet_model.py). Run with `python3 docs/model/planet_model.py`.
- The output the text builds on: [`output-planet.txt`](output-planet.txt).
- Population, harvesters and NPCs are read from [the economy model](economy-and-scale.md), so that the numbers can
  be compared with item 8.

## What this is and is not

**This is counting on assumed numbers, not a measurement.** The concept does not say how large the megacity is, how
large a plot is, how fast a vehicle drives off-road or at what distance two parties notice each other. I have set
those numbers, and they stand under *Assumptions*. The model shows what follows from the concept's own minutes and
player counts, and which conclusions stand when my numbers change. No randomness: areas are counted on a grid,
encounters as expected values.

## The question

Does what the concept puts on a planet of 60 × 60 km fit: megacity, three hub towns, corridors, wilderness with
sub-biomes, minor factions and the players' settlements, at 50, 500 and 5,000 concurrent players? And if not, what
size is needed?

## The answer

**Partly.** 60 × 60 km holds from 50 up to about 1,500 concurrent players on the planet. It does not hold for
5,000, which section 16.3 gives as the upper guideline. For 5,000 about 150 × 150 km is needed.

| Question | Answer |
|---|---|
| Do the megacity and three hub towns fit? | Yes, with a good margin. A quarter of an hour at 60 km/h is 12.5 km. |
| Is the wilderness deep ("goes on for hours", 4.5)? | Yes, if the megacity lies on the coast: 53 km to the deepest point, just under two hours off-road. With the megacity in the middle of the map: 34 km, an hour. |
| Do players meet on the routes without crowding? | The map does not decide that. The routes are equally long on every map, because the minutes between the towns set them. At 5,000, 24 towns are needed instead of four. |
| Are there long, quiet stretches? | At 50: yes. At 500: borderline. At 5,000: no. |
| Is it possible to be alone? | At 500: on half of the far wilderness. At 5,000: nowhere. |

Three numbers carry the answer:

1. **60 × 60 km carries about 1,450 concurrent players** before less than a quarter of the far wilderness is free
   of buildings within a kilometer.
2. **At 5,000 on 60 × 60 km** no place in the far wilderness has an empty area of a kilometer around it, and a
   party on the move meets another five times per quarter of an hour.
3. **The routes carry 19 vehicles per kilometer at 5,000** with four towns, whatever the size of the map. The 24
   towns that are needed cover the whole of 60 × 60 km.

This agrees with item 8: the economy model found that the world was the right size for 50–1,500 and not for 5,000.

---

## What the concept says

Everything in the concept that gives a distance, an area, a travel time or a density.

| Section | What it says | What it means here |
|---|---|---|
| 17.6 | "60 by 60 km. A loaded crawler at 60 km/h crosses it in an hour. With cells of 2 km that is nine hundred cells." | The measure being tested. 60 km/h is the only speed the concept gives. |
| 17.6 | "sea, or barren land that no vehicle can cross" | The map has a fixed edge. |
| 17.6 | "A ridge or a mast is visible for miles." | Flat and open: what is built is seen from far away. |
| 4 | "three smaller port and mining towns, 10–15 minutes' travel away" | 10–15 km at 60 km/h, 11.7–17.5 km at 70 km/h. |
| 14.2 | "three port and mining towns 10–15 minutes' travel away in different sub-biomes" | Four towns in at least three sub-biomes. |
| 3.1 | "a quarter of an hour between two towns is a quarter of an hour of decisions" | The travel time, not the map, sets the distance. |
| 15, item 1 | "Is a quarter of an hour from A to B interesting the fiftieth time?" | The same quarter of an hour. |
| 15, item 8 | "Do players meet on the routes without crowding?" | The question being tested again. |
| 4.5 | "A quarter of an hour is the distance between two neighbors in the net of towns, not the size of the world." | The net must be able to grow. |
| 4.5 | "Beyond the hub towns it goes on for hours. The farther out, the more free land, the richer deposits and the fewer patrols." | A requirement of depth. The density falls off outward. |
| 4.5 | "New hub towns arise." "The frontier moves outward" | More towns with more players. Clashes with a fixed edge. |
| 4.2 | "Long stretches are quiet and grand." | A requirement of sparse encounters in the wilderness. |
| 4.2 | The Fjord World has "four sub-biomes" | Four landscapes must fit. |
| 14.3 | "Its own raw material, its own danger and at least one minor faction that belongs there." | Each sub-biome is large enough for a faction. |
| 14.3 | "The transitions are places of their own." | Border zones between sub-biomes. |
| 3.3 | Four zones: town, corridor ("Maglev, main roads, shipping lanes, customs stations"), charter land ("The protection zone around player towns"), free land ("Everything else") | Corridor and charter land take area from the free land. |
| 3.3 | Free land: "Here are the richest deposits, the shortest smuggling routes and the ruins." | The free land must remain. |
| 3.7 | "No one can be invisible within a few tens of meters" | The nearest scale. |
| 3.7 | "Many in the same place are seen and heard from afar" | Density raises signature. |
| 7.3 | Weapon ranges 0–3 m to 100–800 m (missile weapons) | All under a kilometer. |
| 3.8 | "Done fast it takes two and is heard three kilometers away." | Hearing distance for a loud job: 3 km. |
| 3.8 | "A crawler is seen on the ridge, four minutes away." | A vehicle is noticed at a few km. I set 2 km. |
| 3.8 | A *Breaching Charge* "is heard across the whole valley" | A valley is a few km. |
| 5 | The harvester "is seen on rivals' long-range sensors" | Harvesters are seen from afar. |
| 5 | "a hard cap of 2–3 active harvesters" | Number of harvesters per player. |
| 12.4 | The Deep Diggers "feel vibrations several kilometers away" | A nest notices harvesters at distances of km. |
| 14.4 | The Ice World: "In the cold, heat is seen for many miles." | Signature can reach tens of km. |
| 16.4 | "What stands built is sent to everyone within 1 km" | I use 1 km as the limit for "alone". |
| 18.1, risk 11 | "A cheat program can show every base within a kilometer." | The same kilometer. |
| 10.3 | "Restricted is the land near megacities, routes, ruins and outposts." | Restricted land around towns, routes and ruins. |
| 10.3 | "Ten plot rights"; village "At least five households", town "At least twenty-five households" | The size of the settlements. |
| 10.3 | "The grid reaches a certain distance from the power plant, and what lies within that distance is the village." | The village's area. The distance is not set. |
| 10.3 | "A village is seen from afar" and "whoever wants to be left in peace lives alone" | It must be possible to live alone. |
| 10.4 | "A town has three to five nodes"; the attacker holds "a majority of them for ten minutes in a row" | The siege takes place inside the town. |
| 10.5 | "Around the megacity and along the main roads there are 6–8 strategic control nodes" | Points, no area. |
| 12.5 | "each region or biome holds a limited number" and "The number follows the activity" | More players give more threats, which need territory. |
| 14.5 | A hub town "has one industry, two or three districts" | The hub towns are small. The megacity's size is not given. |
| 4.1 | The megacity grows "around a natural deep harbor, a river delta and a landing field" | The megacity lies by water. |
| 4.4 | "The mountain passes snow in", "Fords disappear", "The sensor range shrinks" | The season closes roads. Detours need land. |
| 4.4 | "A day is four hours." | An evening holds day and night. |
| 2.2 | "Half an hour to an evening: a whole expedition" | The deepest wilderness must be reached and left in one evening. |
| 2.4 | "Alone, an hour now and then" | The short player must reach something in an hour. |
| 14.1 | "a sparsely populated planet is frontier for those who want to be left in peace" | The sparseness exists on some planet. |
| 16.3 | "A cell is 2 km at the largest ... down to 250 m" and "Concurrent players per planet: 500–5,000" | The upper guideline being tested. |
| 18.1, risk 10 | "3,600 km² must hold megacity, three towns, wilderness, routes, up to 5,000 players and tens of thousands of structures." | The question. |
| The economy model, finding 3 | "Twelve and a half minutes at 70 km/h is 14.6 km. Three spokes and a ring between the hub towns is 120 km of main road." 30% of players in town, 30% on routes, 40% in wilderness. Wilderness as a circle with a radius of 25 km (1,963 km²) or 80 km (20,106 km²). | Item 8's assumptions. 60 × 60 km lies between them, as a circle with a radius of 34 km. |

The concept gives no speeds in section 6, only words: tracks are "quiet but slow", VTOL "is seen from afar".

---

## Finding 1: The towns fit, and the wilderness is deep enough

A megacity and three hub towns 12.5 km away (a quarter of an hour at 60 km/h). Two positions: the megacity on the
coast, where the deep harbor is (4.1), and in the middle of the map.

| Side | 40 km | 60 km | 100 km | 150 km |
|---|---|---|---|---|
| Area | 1,600 km² | 3,600 km² | 10,000 km² | 22,500 km² |
| Crossing the map at 60 km/h | 40 min | 60 min | 100 min | 150 min |
| **Megacity on the coast** | | | | |
| Deepest point from the nearest town | 31 km | 53 km | 98 km | 154 km |
| The same off-road, 30 km/h | 63 min | 107 min | 196 min | 307 min |
| Round trip there off-road | 2.1 h | 3.6 h | 6.5 h | 10.2 h |
| Land more than 15 km from a town | 34% | 65% | 88% | 94% |
| Land more than 30 km from a town | 0% | 32% | 70% | 87% |
| **Megacity in the middle of the map** | | | | |
| Deepest point from the nearest town | 21 km | 34 km | 62 km | 97 km |
| The same off-road, 30 km/h | 42 min | 69 min | 124 min | 195 min |
| Land more than 30 km from a town | 0% | 2% | 51% | 78% |

- **The towns fit at every size.** The minutes in 4 and 14.2 require only 25–30 km.
- **"Goes on for hours" holds at 60 km if the megacity lies on the coast**: just under two hours off-road to the
  deepest point. With the megacity in the middle it is an hour, and only 2% of the land lies more than 30 km from a
  town. The position in 14.2 thus decides as much as the size.
- **An evening is enough** to reach the deepest point and get home at 60 km (3.6 hours). At 150 km it is not (10
  hours).
- **40 km is too small**: no land lies more than 30 km from a town.

## Finding 2: The routes depend on the minutes, not on the map

The same count as item 8: 30% of players on the main road, 100 NPC haulers there.

| Concurrent players | 50 | 500 | 1,500 | 5,000 |
|---|---|---|---|---|
| 70 km/h, megacity in the middle (item 8): 120 km of route, vehicles per km | 1.0 | 2.1 | 4.6 | 13.4 |
| Oncoming vehicle every | 53 s | 25 s | 11 s | 4 s |
| 60 km/h, megacity on the coast: 84 km of route, vehicles per km | 1.4 | 3.0 | 6.5 | 19.0 |
| Oncoming vehicle every | 44 s | 20 s | 9 s | 3 s |
| Towns needed for at most 2.5 vehicles per km | 4 | 6 | 10 | 24 |

- **The size of the map changes nothing here.** The routes run between the towns, and the distance between the
  towns is set in minutes. Nor does the speed change how often one meets someone: faster vehicles give longer
  routes at the same rate.
- **On the coast the routes become shorter**, because the hub towns lie closer to each other. At 500 it is 3
  vehicles per km, against the 2.1 that item 8 called "dense but reasonable".
- **The only thing that helps is more towns** (4.5). At 5,000, 24 are needed. On a net with 12.5 km between
  neighbors they take about 3,250 km², nearly all of 60 × 60 km. Then no deep wilderness is left (finding 5).

## Finding 3: The area is enough at 500 but not at 5,000

What takes land, in km². The megacity on the coast, four towns.

| Side | 40 | 60 | 60 | 60 | 100 | 150 |
|---|---|---|---|---|---|---|
| Concurrent players | 500 | 50 | 500 | 5,000 | 5,000 | 5,000 |
| Water and steep ground (15%) | 240 | 540 | 540 | 540 | 1,500 | 3,375 |
| Megacity with restricted land | 64 | 64 | 64 | 64 | 64 | 64 |
| Three hub towns with charter land | 151 | 151 | 151 | 151 | 151 | 151 |
| Corridors along the main roads | 168 | 168 | 168 | 168 | 168 | 168 |
| Ruins with restricted land | 14 | 31 | 31 | 31 | 87 | 196 |
| Minor factions' areas | 240 | 240 | 240 | 240 | 240 | 240 |
| Nests' territories | 90 | 90 | 90 | 714 | 714 | 714 |
| Player towns with charter land | 66 | 7 | 66 | 663 | 663 | 663 |
| Villages within the power grid | 37 | 4 | 37 | 368 | 368 | 368 |
| Lone farms and depots | 38 | 4 | 38 | 375 | 375 | 375 |
| Harvesters on own plots | 54 | 16 | 54 | 432 | 432 | 432 |
| **Free land left** | **27%** | **63%** | **59%** | **−4%** | **52%** | **70%** |
| If the players' areas are half | 34% | 64% | 62% | 21% | 62% | 74% |
| If the players' areas are double | 15% | 63% | 54% | −55% | 34% | 62% |

- **At 5,000 what is built takes all the land at 60 km.** With plots half as large, a fifth is left as free land.
  That is 30,000 accounts, about 12,000 built places and 21,000 player-owned harvesters.
- **The nests grow with the players.** The economy model found that a nest withstands about 105 concurrent players
  before it is hunted out (finding 6). At 5,000, 48 nests are needed, and their territories take 714 km².
- **The sub-biomes are large enough at 60 km.** Each sub-biome gets 765 km² of buildable land. As one patch it is
  28 km wide, 55 minutes off-road. Split into three patches, each is 16 km wide, a good half hour. That is enough
  for a place with its own faction and its own detours when a pass snows in again (4.4).

## Finding 4: The wilderness at 50, 500 and 5,000

The *near zone* is land within a quarter of an hour (15 km) of a town. The *far wilderness* is everything beyond.
The density there is a quarter of the near zone's ("the farther out, the more free land", 4.5). An *encounter* is
two parties coming within 2 km of each other, for a party driving at 30 km/h. Four towns, the megacity on the
coast.

**60 × 60 km** (near zone 1,246 km², far wilderness 2,354 km²):

| Concurrent players | 50 | 500 | 1,500 | 5,000 |
|---|---|---|---|---|
| Built places on the planet | 316 | 1,356 | 3,669 | 11,762 |
| Near zone: encounters per quarter of an hour | 2.0 | 3.7 | 7.4 | 20 |
| Far: harvesters per km² | 0.13 | 0.43 | 1.1 | 3.5 |
| Far: nearest party | 4.1 km | 3.0 km | 2.1 km | 1.3 km |
| Far: encounters per quarter of an hour, driving quiet (0.5 km) | 0.13 | 0.23 | 0.46 | 1.3 |
| Far: encounters per quarter of an hour, vehicle (2 km) | 0.51 | 0.93 | 1.9 | 5.1 |
| Far: quarters of an hour with no encounter | 60% | 39% | 16% | 1% |
| Far: parties that hear a fast job (3 km) | 0.4 | 0.8 | 1.5 | 4.2 |
| Far: land with no building within 1 km | 85% | 51% | 16% | 0% |
| Far: land with no building within 2 km | 53% | 7% | 0% | 0% |
| Share of players among the parties (the rest NPC) | 9% | 50% | 75% | 91% |

The same rows for other sizes, far wilderness:

| | 40 km | 60 km | 100 km | 150 km |
|---|---|---|---|---|
| Encounters per quarter of an hour (vehicle), 500 | 1.4 | 0.93 | 0.50 | 0.26 |
| Encounters per quarter of an hour (vehicle), 5,000 | 7.9 | 5.1 | 2.7 | 1.4 |
| Land with no building within 1 km, 500 | 35% | 51% | 69% | 83% |
| Land with no building within 1 km, 5,000 | 0% | 0% | 4% | 19% |

- **At 50 the wilderness is quiet at every size**, but almost only because of NPCs: nine of ten parties there are
  NPC. Two player parties meet in the far wilderness about once in five hours. That does not depend on the map.
  Finding 3 in item 8 saw the same on the routes: the NPC haulers carry the empty end.
- **At 500, 60 km is borderline.** Four quarters of an hour in ten go without an encounter, and half the far
  wilderness has no building within a kilometer. Whoever drives quiet meets almost no one.
- **At 5,000 there is no quiet stretch and no lone place.** Every quarter of an hour gives five encounters. A fast
  job is heard by four parties, so the choice between fast and quiet (3.8) has only one answer. Not even whoever
  drives quiet gets peace.
- **With even density** (no falling off outward), as the worst case at 60 km, it is 1.9 encounters per quarter of
  an hour at 500 and 10 at 5,000.

## Finding 5: How many players each side carries

Here the hub towns may become more numerous with the players (4.5), so that the routes never have more than 2.5
vehicles per km. The table shows the largest player count where each requirement holds, in steps of 50.

| Side | 40 | 60 | 80 | 100 | 120 | 150 |
|---|---|---|---|---|---|---|
| The towns the routes require fit | 1,500 | 4,850 | > 6,000 | > 6,000 | > 6,000 | > 6,000 |
| Deep wilderness (at least 30 km from a town) | 350 | 3,300 | > 6,000 | > 6,000 | > 6,000 | > 6,000 |
| Quiet stretches, strict (at most 0.7 encounters per quarter of an hour) | 0 | 250 | 650 | 1,150 | 1,700 | 2,800 |
| Quiet stretches, if one drives quiet | 1,200 | 4,650 | > 6,000 | > 6,000 | > 6,000 | > 6,000 |
| Quiet stretches, mild (at most 1.5 encounters per quarter of an hour) | 850 | 1,700 | 2,950 | 4,300 | > 6,000 | > 6,000 |
| Quiet stretches, strict, with half the off-road speed | 700 | 1,550 | 2,500 | 3,900 | 5,500 | > 6,000 |
| Lone place (a quarter with no building within 1 km) | 900 | 1,450 | 2,200 | 3,200 | 4,200 | > 6,000 |
| Lone place, if the players build half | 1,200 | 4,350 | > 6,000 | > 6,000 | > 6,000 | > 6,000 |

- **60 km carries about 1,500.** That is where the lone place disappears (1,450) and where the quiet stretches run
  out with the mild requirement (1,700).
- **5,000 requires about 150 km**: there the lone place and the quiet stretches with the mild requirement hold.
  With the strict requirement, 200 km is needed.
- **100 km carries about 3,000.**
- **The strict requirement is the most sensitive number in the model.** It depends on my signature distance, my
  off-road speed and on 100 NPC parties in the wilderness. Therefore the answer rests on the lone place and on the
  mild requirement.
- **Two requirements with different assumptions give the same limit for 60 km.** The lone place depends on how
  much the players build, the quiet stretches on how they move. If the players build half as much, the lone place
  holds to 4,350, but then the quiet stretches run out at 1,700, and the deep wilderness at 3,300 when the towns
  have become more numerous. 5,000 does not fit on 60 km with any of my numbers.

## Too crowded and too empty

| Players | 40 × 40 | 60 × 60 | 100 × 100 | 150 × 150 |
|---|---|---|---|---|
| 50 | Quiet, but no deep wilderness | Quiet | Quiet. Players seldom see each other outside the routes. | Empty of players outside the routes, but that is so at every size at 50 |
| 500 | Crowded, no deep wilderness, 27% free land | Dense but reasonable, borderline for quiet stretches | Good | Good. The far wilderness is mostly the NPCs'. |
| 1,500 | Too crowded | Borderline: the lone place disappears | Good | Good |
| 5,000 | Does not fit | Too crowded: no lone place, five encounters per quarter of an hour, no free land left | Crowded: the lone place runs out at 3,200 | Holds with the mild requirement |

The table assumes that the hub towns become more numerous with the players, as in finding 5. With only four towns,
the routes are too crowded at 1,500 and 5,000 at every size.

## What else is affected

- **The fixed edge clashes with 4.5.** "The frontier moves outward" does not work on a map with sea all around,
  unless the edge is moved. That is a decision whatever the size.
- **Terrain3D.** The tool draws at most 65.5 × 65.5 km with a meter between vertices
  ([the research](../research/procgen_environments.md)). According to the same research, the distance between
  vertices can be increased. Then it carries 100 km with 1.5 m and 150 km with 2.3 m, with coarser ground near the
  camera. That is not tested. Otherwise several joined terrains or a renderer of our own are required. Measurement 9
  in 18.2 should test the size that is chosen.
- **The server does not care about the size.** Cells without players have no server (16.3). 150 km is 5,625 cells
  of 2 km instead of 900, but only those with players cost anything.
- **The siege does not depend on the size.** How fast a defender comes back is set by the minutes between the
  towns, not by the map.
- **Speed does not solve the crowding.** Half the off-road speed gives more quiet stretches (1,550 at 60 km against
  250), but does not change how dense what is built stands or how full the routes are.

## Alternatives for the owner

1. **Keep 60 × 60 km and lower the guideline in 16.3 to about 1,500 concurrent per planet.** More players go to
   more planets, as item 8 already proposed. Terrain3D is enough with a meter between vertices. The consequence:
   the three developed planets together carry about 4,500, and planets number four and five are needed earlier.
2. **Make the planet 150 × 150 km from the start, and let the hub towns become more numerous with the players
   (4.5).** That carries 5,000. The consequence: Terrain3D with 2.3 m between vertices, or a renderer of our own.
   The map takes 2.5 hours to cross. At 50–500 players the far wilderness is almost only the NPCs'. 100 × 100 km is
   a middle position that carries about 3,000.
3. **Generate 150 × 150 km but open only 60 × 60 km at first.** The barren land at the edge withdraws when a new hub
   town is founded. That is 4.5's "the frontier moves outward" made literal. The consequence: the same technical
   price as alternative 2, and a rule for when the edge moves. The density at 50–500 becomes as at 60 km.

---

## Assumptions

Mine, unless otherwise stated. All are at the top of `planet_model.py`.

| Assumption | Value | What hangs on it |
|---|---|---|
| Crawler on a route | 60 km/h (17.6) | The distance between the towns, 12.5 km. |
| Vehicle off-road | 30 km/h | The depth in minutes and the encounters. Halved: see finding 5. |
| Accounts per concurrent player, harvesters | 6; 40% own 2.5, 70% in operation (the economy model) | Everything built. |
| Players in town, on routes, in wilderness | 30, 30 and 40% (the economy model) | Routes and encounters. |
| NPC | 100 haulers on routes (the economy model), 100 parties in the wilderness, 600 NPC harvesters | The empty end. |
| Party | 2 players; half move | The encounters. |
| Signature distance | Quiet 0.5 km, vehicle 2 km, fast job 3 km (3.8), loud 4 km | The encounters. |
| Households in the wilderness | One per two accounts; half alone, a quarter in villages of 8, a quarter in towns of 40 | Lone place and area. |
| Harvesters | Half stand free, three per vein | Lone place. |
| Areas | Megacity radius 2.5 km plus 2 km restricted land; hub town with charter land radius 4 km; corridor 2 km wide; player town radius 1.5 km; village radius 0.5 km; farm 0.05 km²; harvester 0.02 km² | Finding 3. |
| Minor factions | Three per sub-biome, 20 km² each; nests max(6, N/105), 15 km² territory | Finding 3. |
| Water and steep ground | 15% | Finding 3. |
| Near zone | 15 km (a quarter of an hour) from a town; density beyond is a quarter | Findings 4 and 5. |
| Requirements | Route at most 2.5 vehicles per km; depth at least 30 km; quiet at most 0.7 encounters per quarter of an hour (a quarter of an hour with no encounter at least every other time), mild 1.5; lone at least 25% with no building within 1 km | The answer. |

## Limitations

- **What is built lies at random**, in clusters only as far as village, town and vein count as one place. In the
  world it follows fault lines, water and roads. That leaves larger empty pockets than the model sees.
- **The towns lie on a regular net.** Real hub towns grow where player towns happen to lie.
- **The density falls off in one step** at 15 km, not evenly.
- **Terrain is missing.** A ridge hides, a valley gathers. The signature distances are a number, not a line of
  sight.
- **What is fun is not counted.** How dense it may be is a question of taste. The requirements above are mine and
  can be changed at the top of the model.
- **The model is run, not reviewed.**
