# Game concept: Hard sci-fi MMO without levels

This is the end goal in full. Sections 1–14 say what the game is and why the parts hold together. Section 15
lists what the concept must prove and how far the testing has come. Sections 16–18 say how it is built.
Nothing here says in what order: that is [The steps](steps.md).

**What is fixed.** The document is the vision that the first prototype and everything after it strives toward. It
holds two kinds of claims, and they change on different terms:

- **Rules are fixed.** A rule says how the game works. These do not change during development:
  1. Everything that moves or works has a signature, and the signature decides who sees whom (3.1).
  2. Work takes time, raises the signature and happens under exposure. Combat and field work share an interface
     (3.2, 3.8).
  3. The worse the protection, the greater the worth. The player always sees which zone they are in (3.3).
  4. You can lose what you carry and haul, never what you have built, not overnight (3.4).
  5. Every credit and every gram has a source and a sink (3.5).
  6. You never lose anything because you did not log in (3.6).
  7. Combat is target-based, with sensor lock. No one takes control away from a player (3.7).
  8. No levels and no points. Ability comes from chips, gear and knowledge (7).
  9. No chance in the outcome of crafting, field work and gear. The price of a choice is shown in advance (3.8,
     7.7).
  10. The classes are balanced against each other. Within a class, the maker and the material decide (7.3).
  11. Players make everything. Goods are never teleported (7.3, 10.2).
  12. The contract is the tool for everything two parties agree on (9, 10.6).
  13. NPCs and minor factions obey the same rules as players (8.5, 12).
  14. A place is what stands on it. No one appoints a village (10.3).
- **The numbers that carry the interface are fixed:** ten abilities, four slots for chips, seventeen places for
  gear, three weight classes, four kinds of damage, four powers, five planets.
- **All other numbers are guideline values.** Times, distances, percentages, costs, thresholds and caps (ten plot
  rights, five households, thirty to ninety seconds of combat) say what order of magnitude is intended and why.
  They are assumptions, tested on paper where section 15 says so, and they are tuned when the game can be
  played. Changing a guideline value is not changing the vision. Changing a rule is.
- **The technology in sections 16–18 is choices, not rules.** A technical choice changes when a measurement shows
  that it does not hold. The rules above do not change for the technology's sake.

**Contents**

1. [The world and the tone](#1-the-world-and-the-tone)
2. [What the player does](#2-what-the-player-does)
3. [The basic rules](#3-the-basic-rules)
4. [The place: megacity, wilderness and seasons](#4-the-place-megacity-wilderness-and-seasons)
5. [Harvesters and mining](#5-harvesters-and-mining)
6. [Vehicles, cargo and customs](#6-vehicles-cargo-and-customs)
7. [Progression without levels](#7-progression-without-levels)
8. [The economy](#8-the-economy)
9. [Contracts, simulation and missions](#9-contracts-simulation-and-missions)
10. [Player influence: buying, building and conquering](#10-player-influence-buying-building-and-conquering)
11. [The four powers](#11-the-four-powers)
12. [Minor factions in the wilderness](#12-minor-factions-in-the-wilderness)
13. [Four fronts of conflict](#13-four-fronts-of-conflict)
14. [The cluster and world generation](#14-the-cluster-and-world-generation)
15. [What the concept must prove](#15-what-the-concept-must-prove)
16. [The technology: the network](#16-the-technology-the-network)
17. [The technology: procedural generation](#17-the-technology-procedural-generation)
18. [The technology: risks and measurements](#18-the-technology-risks-and-measurements)

---

## 1. The world and the tone

When the funding and the maintenance lines from the core worlds collapsed, a cluster of colonial planets was left
to its fate. There were no doomsday machines and no apocalyptic wastelands. Society instead slid into an earthy,
corporate feudalism (Andor meets The Expanse): a monumental spaceport megacity surrounded by regional port and
mining towns, ruled by corporate conglomerates, union syndicates and customs bureaucracy. Everything is worn,
heavy, expensive and rationed.

The contrast lies outside the walls. The planets are no death traps and the game is no survival game. Beyond the
smoke and concrete of the cities lies a vast, beautiful and often quiet wilderness: misty archipelagos, deep
alien forests like conifer woods under a ringed gas giant, wind-battered highlands and clear mountain lakes.

**The dystopia sits in the systems of people and in scarcity. Nature offers freedom, beauty and raw
materials**, but also concrete dangers: territorial predators, left-behind defense systems, lawless bands and
fighting faction patrols.

**A planet is one game world, and the cluster has five.** Three are developed, each with its own megacity and its
hub towns. Two are undeveloped, with only a small outpost. Each planet has its own main biome with sub-biomes,
its own weather and its own building language (section 14). The planets are linked by the freight traffic of the
spaceports: what one world sells is what lands on another, and players can travel and haul between them. Sections
4 to 10 describe how a developed planet works, with the Fjord World as the example.

**The game must work at any number of players**, from fifty to several thousand in one world. What shifts is the
role of the persistent NPCs: in a thin world they carry the economy, in a dense one they are customers,
employers, witnesses and crew (sections 8 and 9). **There is no cap.** A world grows with its population: the
megacity builds out, new hub towns arise farther out, and the wilderness is deep enough to take them in
(section 4.5).

## 2. What the player does

### 2.1 The expedition

All roles in the game do, at bottom, the same thing: an expedition in six legs.

1. **Read the situation.** What is lacking, what is paid for, what has happened? Contracts, purchase orders,
   news sheets, rumors.
2. **Gear up.** Choose chips, gear profile, vehicle, modules and crew. The choice is binding until you are home
   again, because chips are only swapped at a fixed terminal.
3. **Out.** The journey there. You are light, fast and hard to see.
4. **The work.** Combat, field work or both (section 3.2).
5. **Home with the loot.** The journey back. You are heavy, slow and worth robbing. This is where the tension
   lies.
6. **Turn it into value.** Sell, craft, repair, pay, build reputation. What you did changes the situation for
   the next player.

### 2.2 Three time scales

- **Thirty seconds:** a decision about speed, route and visibility, or a moment of combat, breaching or
  loading.
- **Half an hour to an evening:** a whole expedition, legs 1 to 6.
- **Thirty days:** the season changes, deposits run dry, a node changes owner, your workshop gets regular
  customers, your guild raises a wall.

### 2.3 The same loop in every role

| Role | Gear up | The work | Home with |
|---|---|---|---|
| Prospector, harvester owner | Seismic chip, probes, cassettes | Map, place, empty silos | Ore |
| Hauler | Vehicle by cargo and road conditions, escort | Load, drive, pass customs | Payment for delivery |
| Smuggler | Shielded compartment, sensor chip, jammer | Get around or through unseen | Untolled goods |
| Hunter | Ballistic chip, cooling container | Track, trap, take tissue intact | Chilled tissue, armor plate |
| Salvager | Cargo crane, cutting torch, radiation shielding | Get there first, cut loose, lift | Wrecks, modules, black boxes |
| Field medic, mechanic | Surgical or mechanical chip, field kit | Keep the group and the vehicle alive | Share, rescue fees |
| Infiltrator | Encryption chip, passkey | Get in, breach, get out | Data cores, intelligence |
| Bounty hunter | Tracking gear, fast vehicle | Follow trails, catch up, apprehend | Bounty money |
| Crafter, shop owner | Materials, blueprints | Craft, set prices, order | Customers (the loop runs through others' expeditions) |
| Free builder, guild | Building materials, guards, charter | Build, supply, defend | A point on the map |

### 2.4 Who the game is for

**The game can always be played meaningfully alone.** Every ordinary job can be done alone, slower. Only the
largest things need several players: sieges, the heart of a minor faction and the largest vehicles at their full
ability.

| | What they do | What makes them stay |
|---|---|---|
| **Alone, an hour now and then** | Expeditions, a couple of harvesters, learning the routes | The seasons, the news sheet, a crawler of their own, a depot |
| **Three friends in the evenings** | Multi-crew, smuggling, salvage, ruins | A village, a reputation, a vehicle for each season |
| **A guild** | Town, charter, nodes, convoys, sieges | Power over a customs rate, a name on the map |

### 2.5 The character, the camera and the link

- **One character per account.** One character, one neural registration, one reputation. The role is changed by
  swapping chips and gear, not character. Betrayal and reputation mean something, because no one can change
  their face.
- **Creation decides only looks and name.** The characters are human. Looks are free and affect nothing in the
  game. Everything the character can do comes from chips, gear and knowledge, and the apprentice contract
  (section 7.5) gives the first role. No choice at creation is one you can regret.
- **Third person, free camera.** The camera sits behind the character with free rotation and zoom, on foot and
  in vehicles. It shows the suit and gear and gives an overview of cover and flank.
- **Keyboard and mouse first, gamepad possible.** The game is built above all for the computer, with few keys.
  Ten abilities, target switching and work in steps shall also fit on an ordinary gamepad.
- **Talk is free, data transmits.** Conversation nearby, in the group and in the guild costs nothing. What
  transmits and shows is what the game shares with the group: shared lock, markers, sensor picture and position
  on the map. Radio silence is a choice, and the group then sees only what each member sees alone.

## 3. The basic rules

Seven rules apply everywhere. Everything else in the document is applications of them.

### 3.1 Signature

**Everything that moves or works has a signature**: heat, sound, vibration, radio, light and identity. It decides
whether the customs sensor buoys see you, whether the robber band picks you, whether the herd comes closer at
dusk and whether a rival finds your harvester. The same rule applies to a person on foot in a sewer tunnel and a
crawler on the highlands.

In transit, the player weighs three things against each other:

| | What | Affected by |
|---|---|---|
| **Time** | Deadlines, the shelf life of cargo, the times of customs and attack windows | Route choice, speed, terrain surface |
| **Signature** | Who notices you | Speed, engine load, weather, terrain, cargo, time of day |
| **Wear and energy** | What the journey costs in cells and parts | Terrain surface, weight, speed |

Fast means a hot engine and a large signature. Quiet means slow, on foot as well: creep, walk, jog and run, each
more noticeable than the one before. The shortcut saves time but wears. Fog, rain and snowfall lower everyone's
signature, and a clear night on open plain does the opposite.

This is no punishment and no gauge that drains. The game has no survival gauges, no passive weather wear and no
artificial navigation penalties. The signature is a situation to read, and there is no route that is always
right. It is also what fills the journeys: a quarter of an hour between two towns is a quarter of an hour of
decisions.

**The screen is quiet.** It shows as little as possible: what you stand at, what you can do there and who notices
you ("the herd hears you", "the buoy does not see you"), never five gauges. What you sense far away stays as a
small sign until you see it. More is one keypress away, also each channel of the signature by itself (heat,
sound, vibration, radio, light), and a newcomer should understand what to do and why.

**Identity is the sixth channel.** Who you claim to be is something you transmit: transponder, waybill, passkey,
declaration and response code. A check reads identity as a sensor reads heat. The question "may you be here" is
thus the same question as "what do they see". False papers and borrowed codes are breaching done in advance, and
they hold until someone reads more carefully than they were made for.

**The signature leaves traces.** What moves or works leaves traces that fade with time and weather, stronger or
fainter by pace and ground: heat in the ground, footprints, wheel tracks, logs in a relay mast, a transponder
that answered. Anyone can read fresh traces, and chips and tools read older ones. Tracking someone is reading
signature backward in time.

### 3.2 Combat and field work, one principle

All conflicts and jobs build on two shared, polished core mechanics with no scattered minigames. They share one
principle: **time under exposure.** The work takes time, the work raises the signature, and the signature
decides who gets there in time.

- **Tactical combat.** Target-based, with sensor lock (section 3.7). Position comes before reflexes, and the
  wrong position is punished hard. The goal is to knock out and take, not to wipe out. Everyday combat is cheap,
  escalating is dear. The same damage model applies to a person and a vehicle: protection takes the damage
  first, then follow the steps damaged, emergency-repaired and knocked out.
- **Field work.** Work in steps (section 3.8), in four kinds with the same interface:
  - *Breaching:* security vaults, locks in ruins, a harvester's ore silo, a customs sensor, a relay mast, a
    DRM-locked chip.
  - *Salvage and loading:* weight, volume, crane and anchor points. Cutting a reactor core loose and lifting it
    aboard.
  - *Repair and care:* a wheel axle, a harvester, a wounded comrade.
  - *Survey:* probes in patterns, an answer to read, a vein to ring in.

**The work uses the same places as combat** (section 3.7). While you work the tool gives two abilities in the
main weapon's place, and the chips give theirs. There is one interface to learn, not several. Every form of
mission in section 9 is a combination of combat and field work plus a journey.

### 3.3 The security gradient

**The worse the protection, the greater the worth.** The world has four zones, and the player always sees which
one they are in.

| Zone | Where | What applies |
|---|---|---|
| **Town** | The megacity's starting district, the cores of the hub towns, the outposts (14.7) | No open violence. The crimes are theft, forgery and espionage. Safe for new players. |
| **Corridor** | Maglev, main roads, shipping lanes, customs stations | Patrolled but not fully safe. The patrol comes, but not at once, and a high signature draws attacks here too. Public transport cannot be hijacked. If the robber is caught, the cargo is returned, otherwise the robbed party gets a small share from the customs treasury. |
| **Charter land** | The protection zone around player towns | The town's own guards and rules. The two-phase protection against conquest applies. |
| **Free land** | Everything else | No one comes. Here are the richest deposits, the shortest smuggling routes and the ruins. |

**In the megacity the streets are kept at peace, not the buildings.** Streets, squares and the starting district
are town. The inside of a facility (a vault, a warehouse, the tunnels of the underside) follows the owner's
guards and rules, and there combat can break out against anyone who has got in.

### 3.4 The loss rule

**You can lose what you carry and what you haul. You never lose, overnight, what you have built.**

- Cargo, backpack, tools and data cores can be taken. What you are wearing and your weapons stay, but wear (7.3).
- A player's vehicles and harvesters can be knocked out, emptied and shut down, but never taken or scrapped by
  others. The owner can always order salvage home for a fee, and the salvage is a mission that other players can
  take. NPCs' vehicles can be taken.
- Towns, colonies and control nodes can be blockaded at any time but only conquered in a window the defender has
  chosen.
- What is truly abandoned returns to the world as scrap.

**Logging out.** Outside a town the character disappears after thirty seconds of standing still. A dropped
connection counts the same. No one escapes a robbery by logging out, and no one loses anything by logging out in
peace and quiet.

- **Under threat it takes five minutes.** A threat is a sensor lock over 30% within weapon range, on the player
  or on the vehicle they are in, or that they have fought or breached in the last minutes. During the five
  minutes everything stays and can be knocked out and emptied.
- **The button shows the time.** The log-out button shows "30 s" or "5 min", so the player knows which applies.
- **What is knocked out stays.** A body or a vehicle knocked out during the five minutes stays in the world as an
  ordinary corpse or wreck. What is not knocked out disappears with the player.
- **The vehicle follows only the owner, and only empty.** If anyone else is still in it, the vehicle stays in
  the world. A passenger who logs out takes only their own body.
- **Logging in.** The player returns to the same place, is visible at once with full signature (3.1) and cannot
  shoot or work for the first thirty seconds.
- **The clocks run.** Chilled cargo spoils and a contract's deadline runs while the player is logged out.
- **Protection never depends on whether the owner is in.** What is protected is protected equally for a
  logged-in owner and a logged-out one.
- **When the fault is the server's, the world freezes.** If the gateway fails, the cell servers stop the
  simulation until it is back (16.9).

### 3.5 Sources and sinks

**Every credit and every gram has a named source in the world and a sink. Nothing arises in a shop, a contract
or a template.** The rule applies to goods, money, NPCs and threats alike (section 8).

### 3.6 No duty to be present

**You never lose anything because you did not log in. You only earn less.** A full silo or an empty cassette
stops the harvester. A shop without goods stands empty. Nothing decays from absence except what costs running
rent.

### 3.7 Combat: sensor lock

Combat is target-based. The player marks an enemy and uses abilities against them, without aiming by hand. That
works with high latency and carries hundreds of players in the same place. **No weapon fires by itself:** every
shot is a chosen press, there is always something worth pressing, and one press does one thing that can be seen.
Combat is quick, easy to grasp and hard to master. What makes it demanding is that **the lock must be earned, and
that the place decides more than the buttons.**

**The lock.** The weapons' trackers lock on signature: heat, sound, vibration, radio and light.

- **The lock starts building the moment an enemy is marked.** There is no separate button for locking. Marking
  is locking.
- **The lock has a quality from 0 to 100%.** It grows fast against a target with a high signature and slowly
  against a cold, quiet and still one. It is possible to shoot on a half lock, but the hit picture follows the
  quality.
- **The signature sets the lock's ceiling.** A cool, quiet target at long range can never be fully locked as
  long as it does not shoot. Light suits and quiet weapons are therefore a protection throughout the fight, not
  only before it.
- **Whoever is hit loses lock.** Taking fire lowers your own lock, so whoever shot first keeps the upper hand
  for a while.
- **The lock is broken** by smoke, fog, storm and by the target extinguishing its signature. Cover only holds it
  back: it stands still while the target is hidden, and is lost after about five seconds. Without a signature
  there is nothing to mark.
- **The helmet decides when the one being locked learns of it.** Each helmet warns at a certain lock level: a
  simple one at about 50%, a sensor helmet at about 30%. The simple helmet only says that someone is locking.
  The sensor helmet shows direction, distance and how far the lock has come. The sensor helmet transmits, and
  its wearer is themselves locked noticeably faster. The ambush works against the unprepared.
- **Switching targets costs.** The lock on the old target sinks away in a few seconds, and the new one is built
  from zero.
- **At close range everything can be locked.** No one can be invisible within a few tens of meters, and every
  way of hiding has a countermeasure.

**The place.** Cover, height, distance and flank change the outcome more than the choice of ability. Each weapon
has a range where it is best. Cover counts only from the direction it faces, so whoever comes from the side
meets an unprotected target.

- **Cover is taken without a keypress.** Whoever stands still next to something that protects is in cover. An
  arc around the character shows which directions the cover applies to, and on a marked target you can see
  whether it is covered from your direction.
- **One fights on the move.** Moving and firing go together, and crossing the open is no worse than standing in
  it. Only the heavy shots are made standing, and they are seen coming. Whoever wants to get close uses cover,
  smoke or a flank.
- **Cover holds, and protects by what it is.** It is not shot to pieces. A thin thing takes some of a shot and a
  solid one most of it, and that is seen at a glance. Whoever sits still behind it is not safe for that: there
  are abilities that drive people out.
- **Each weapon owns its range.** Short weapons do no damage outside their range, and long weapons win by a
  margin at long range.
- **Melee is cramped and quiet.** It belongs where combat starts at zero distance (tunnels, ruins, aboard
  vehicles) and before combat: a *Silent Takedown* knocks out a target that has not discovered you. The blade
  does its own kind of damage, where a small part goes past the suit (section 7.3), and whoever wears the right
  protection resists. A light suit wins up close by not being seen and by the first blow, not by standing its
  ground.

**Shooting shows.** Every shot raises your own signature, and whoever has just fired is easy to lock. **Every
ability but those that cool also heats the suit.** The heat is signature, and the hotter the suit, the worse the
hit picture. No weapon stops working: whoever presses everything at once runs hot, and whoever plans hardly
notices. Heavy weapons heat the most and heavy suits cool the slowest, so sustained fire has a price in combat.
The first salvo is therefore worth the most, and it belongs to whoever chose the position and waited for a full
lock: **shots at a target that has not locked back do extra damage.** Combat is largely decided before the first
shot.

**The damage.** A fight on foot usually lasts 30 to 90 seconds. The suit takes the damage first, and it can be
repaired in the field. When the suit is spent, the body goes through the steps damaged and downed (section 7.6).
The yardstick is a medium suit: in cover it withstands 50 to 60 seconds of well-aimed fire, in the open about
twenty. Whoever stands wrong goes down fast. Whoever stands right has time to use their abilities.

**Vehicles** are a target with protection. The vehicle is locked like a person, the armor takes the damage
first, and when it is spent the vehicle is knocked out but not destroyed (section 3.4).

**Ten abilities.** The player has ten abilities at a time, and no more can be kept at hand:

| Source | Count | Examples |
|---|---|---|
| The main weapon, or the tool while you work | 2 | *Aimed Shot* (high damage at full lock, long cooldown), *Suppressing Fire* (lowers the target's lock quality) |
| The sidearm, always near | 2 | *Quick Draw*, *Double Tap* |
| The suit's two modules | 2 | *Smoke* (breaks all locks through the cloud), *Cooling Pulse* (empties the suit's heat and lowers your heat signature for a while) |
| The four chips | 4, one per chip | *Sensor Pulse* (lock through smoke for five seconds, reveals you to everyone nearby), *Jamming* (breaks a lock on you), *Fire Direction* (shares your lock with the group), *Raise* (a downed person comes back) |

Weapons, modules and chips are in sections 7.1 and 7.3. The depth comes from the combination. The chips attack
too, and are not only aids. A chip that is made for work fights differently, not worse: the prospector's *Seismic
Spectral Reading* hears footsteps through a wall, and the breacher's chip can lock a door behind the group.
Whoever carries such chips may be weaker alone, but never helpless. The choice of role before an expedition
(section 7.1) is thereby also a choice of how the group fights, and no one is without a task when it hits the
fan.

**No one takes control from a player.** Abilities that steer or stun have full effect against the game's own
enemies. Against players they only hinder: *Draw Fire* makes you the easiest to lock and lowers the locks on
your comrades, and a sleep dart lowers speed and lock quality. No player loses control of their character.

**The same rules for everyone, their own tactics.** Vehicles, gun turrets, the customs buoys and the minor
factions follow the same lock, cover and signature as the players. The minor factions' senses (section 12.1) are
their lock: the herd follows heat and sound, the machines vibration and radio. How they fight follows from their
senses and drive. The herd encircles, probes and withdraws. The machines hold a line and call for reinforcement.
Outlaws take the cargo and flee, and a company holds its post until it gets too costly. Whoever knows what an
enemy sees and wants knows how to move, and that knowledge holds in every encounter with the same kind.

**Large battles.** The rules are the same with three against three and with three hundred against three
hundred. Four things hold the clump back:

- **A large group has a large signature.** Many in the same place are seen and heard from far away and are easy
  to lock. Whoever spreads out is harder to find.
- **A shared lock gets worse the more share it.** Five shooters share a lock without loss. Twenty get a poor
  lock.
- **Area weapons punish density, and hurt everyone.** Grenade launchers, barrage and missiles do the most damage
  where many stand close together, and they hurt your own side too. Aimed shots go only at the locked target.
  Area weapons have a long reload and costly ammunition, so they break up a clump without wiping it out.
- **Several targets must be held at once.** A siege has three to five nodes (section 10.4), so a single clump
  cannot win by standing in one place.

### 3.8 Field work: work in steps

A job is a number of steps, most often three to seven. The player sees the steps before they begin: what is to be
done, how long it takes and what it will be heard as.

- **Three ways in every step.** *Fast* is short and is heard. *Quiet* takes several times longer. *Safe* lies in
  between and spares what you are working on. A *Breaching Charge* opens the vault in seconds and is heard across
  the whole valley, a *Quiet Bypass* takes four minutes, a *Double Anchor Point* makes the lift safe but slow.
- **Fast has a fixed price, shown in advance.** It is heard and seen, wears the tool and damages what you are
  working on: lower value of the loot, a worse repaired vehicle, an alarm that goes off. No chance decides.
- **Disturbances.** During a step something can happen: pressure rises, an alarm wakes, the patient bleeds, a
  cable starts to slip. The player answers with one of their abilities or takes the consequence. The disturbances
  belong to the thing itself and to the chosen way, not to a die. The player sees beforehand which steps can be
  disturbed and what answers. A better chip warns when it comes.
- **Hold to work, and look around meanwhile.** The work goes on while the player holds the work button, and the
  view can be turned all the while. Whoever releases can listen or draw a weapon, and the step stays where it was.
- **Every step is a checkpoint, and the progress lies in the thing.** Completed steps belong to the thing.
  Anyone can continue where the work stopped, including whoever drove the workers away. A step left half done is
  done over.
- **Do it all safely.** When no one can hear and no clock is running, the player can choose *do it all safely*.
  The work then goes on by itself until something disturbs it.
- **The kind gives the steps, the thing gives the disturbances.** Each kind of thing has its steps. The
  individual thing's own numbers from the recipe (17.1), such as wear, material and age, decide which
  disturbances come. The chip warns that a disturbance is on its way, but does not say which.
- **The tools answer the disturbances.** The tool hangs on the belt, comes out at the job and gives two named
  abilities while the work lasts (3.2). Another is fetched from the backpack in a few seconds. Without the right
  one the work can still be done, but there is no answer when something happens. Nothing forbids packing them
  all: room and weight make it a choice. The table of the tools' abilities is not written.
- **Big things are repaired in steps, small ones in fifteen seconds.** Vehicles, harvesters and structures are
  repaired as field work. Suit and hand tools are emergency-repaired according to 7.6.
- **The survey's answer is drawn on the map.** When the probes stand, the chip draws the deposit on the map,
  sharper the better they stand. The skill lies in where the probes are set.
- **Knowledge shortens the job.** The right codes from a stolen data core, an accomplice inside the system or a
  blueprint of the wreck remove steps.
- **Several hands.** A job has steps that different people can do at the same time, and some that require two:
  lifting, or holding and cutting. A lone player lets the vehicle's crane, a drone or a hired companion (9.3)
  take the other place, slower than another player. Whoever is not working keeps watch or runs the sensor. More
  hands shorten the time under exposure, but not to zero.

**An example: a silo in an abandoned harvester, two people.**

1. *The situation.* The silo has four steps: break the casing, bypass the lock, release the vessel, lift aboard.
   Fully quiet it takes eleven minutes. Fully fast it takes two and is heard for three kilometers.
2. *The casing.* The mechanic chooses *quiet* with the cutting torch, three minutes. The comrade runs the sensor.
3. *The lock.* The infiltrator takes over, and the mechanic prepares the lift at the same time. A disturbance:
   the lock starts counting down toward an alarm. The infiltrator answers with *Freeze the Counter*, one of the
   breaching tool's two abilities. Without it the alarm would have gone off.
4. *The sensor.* A crawler shows on the ridge, four minutes away. They switch to *fast* for the last two steps.
5. *The vessel.* Fast: the vessel is cut loose in twenty seconds, and a tenth of the ore is lost. The price was
   on the screen before the choice.
6. *The lift* requires two. Fast means one anchor point instead of two, and the cargo must not be driven hard on
   the way home.
7. *Home.* They drive with a full silo and a signature that everyone in the valley has heard, with a four-minute
   head start.

## 4. The place: megacity, wilderness and seasons

The world is built around a monumental main megacity surrounded by three smaller port and mining towns, 10–15
minutes of travel away, in different biomes, linked by maglev lines, ferry routes and main roads. That gathers
the players along shared arteries.

This is how every developed planet is built. The places below are the Fjord World's. The other planets have the
same structure but a different main biome, different weather, a different town and a different building language
(section 14).

### 4.1 The megacity

The city grows up around a natural deepwater harbor, a river delta and a landing field for orbital shuttles.
Brutalist concrete, brushed steel, heavy harbor cranes, high-speed maglev, cramped bazaar streets, industrial
harbors and corporate administration complexes. You see freighters land in the harbor basins and freight trains
roll in from the wilderness.

- **The Spaceport & Customs Ring (the Meridian Consortium).** Landing basins of reinforced concrete, approach
  beacons, customs checkpoints and shuttles to orbit.
- **The Industrial Harbor & Foundries (the Iron Union).** Raw steel construction, gantry cranes, smelters,
  shipyards and dense residential blocks in terraces.
- **The Bazaar & Trade Strips (neutral, mixed).** Weather-sheltered squares, footbridges, player shops with NPC
  clerks, clinics, cantinas and local broker terminals.
- **The Sewer, Quay & Tunnel Sector (the Strait Guild in the shadows).** Old drainage canals, freight tunnels
  under the harbor and hidden boathouses for smuggling and black-market trade.
- **Outland Square & the Commodity Exchange (the Outland League).** At the city gate, where the free builders
  sell, recruit and get their news. Here the townspeople meet the wilderness.

### 4.2 The wilderness

The wilderness is generated with realistic topography, climate and seasons. Long stretches are calm and
majestic. The Fjord World's main biome is temperate coast and conifer forest, with four sub-biomes:

- **Coastal archipelago & fjords.** Misty granite islands, dark water, pine-clad skerries under the gas giant's
  rings. Rare sea salts, biochemical algae and sedimentary metals.
- **Temperate old-growth forest.** Tall conifer and fungus trees, moss-covered ravines and clear rivers.
  High-grade timber, medicinal fungus cultures and surface iron and copper ore.
- **Wind-battered highlands.** Vast grass steppes, red cliffs and rare earth metals in impact craters.
- **Tectonic mountain ranges.** Snow-covered ridges, glacial lakes and geothermal fissures rich in heavy alloy
  metals (titanium, tungsten) and fusion isotopes.

### 4.3 The threats have an origin

The threats in the wilderness are concrete, and they obey the rule of sources.

- **Predators** are populations with territories and prey: pack-hunting species at dusk, underground creatures
  lured by the harvesters' vibrations. Their tissues and armor plates are valuable crafting materials. If they
  are hunted hard they become rare and the tissue dear. If they are left in peace they spread toward the roads.
- **Pre-colonial sentry drones and defense towers** guard abandoned ruins and master blueprints. They are
  finite: a ruin that has been cleared is cleared.
- **Robber bands** are minor factions and persistent NPCs with a treasury of their own. A band that robs
  successfully grows. One that is hunted away dissolves, and its members look for other work.
- **Faction patrols and local minor factions** move according to their own interests and budgets.

The most dangerous threats are minor factions in their own right, with a home, a lifeline and a heart that can be
reached: outlaw companies, self-running machine works, nests and herds that learn (section 12).

### 4.4 The seasons

A year cycle takes **eight weeks of real time**, two weeks per season. The seasons change which roads exist. The
year cycle is shared by the cluster, but each planet has its own weather (section 14.4). This is what the Fjord
World's year looks like:

- **Winter:** the fjords freeze. The barges lie still, but the ice carries crawlers across the water past the
  customs buoys. The mountain passes snow shut.
- **Spring:** spring flood. Fords vanish, the ice is treacherous, landslides expose new veins and ruins. The
  dearest time to haul, the highest prices in town.
- **Summer:** fog season in the archipelago. Sensor range shrinks. The smugglers' high season and the customs'
  worst time.
- **Autumn:** storms keep VTOLs on the ground. The herds migrate across the highlands. The last chance to fill
  the stores.

Nothing is drained and no one is punished for being out. The map is simply not the same in February as in July.
Whoever knows the year has an edge that is not a number, the economy gets a pulse, and a player who is away for
a week does not miss a whole season.

**A day is four hours.** One evening of play holds both day and night, and no one meets the same light every
evening. The weather turns about once an hour. The day is shared by the cluster, like the year cycle.

### 4.5 A world that grows

A megacity and three hub towns are where a world begins, not its limit. A quarter of an hour is the distance
between two neighbors in the web of towns, not the size of the world.

- **The wilderness is deep.** Beyond the hub towns it goes on for hours. The farther out, the more free land,
  richer deposits and fewer patrols.
- **New hub towns arise.** A player town that has grown big enough and has a charter gets a maglev station and
  becomes a hub town with its own customs station, its own corridors and its own hinterland. Where traffic
  crowds, a faction can also found a new port or mining town. The frontier moves outward, and whoever settled
  there first ends up living in the middle of the world.
- **The megacity builds out.** New reactors, cranes, districts and roads are projects paid from real treasuries
  that consume bulk, parts and labor. They become contracts. Capacity follows the world with a delay, and the
  delay is play: during an energy shortage it is the player power plants' unsealed cells that keep the world
  going, and Meridian knows it.
- **Patrols, threats and deposits follow along.** The patrols are paid with a share of the customs (section
  9.2), the threats follow activity (section 12.5), and deposits and ruins follow the area.
- **A world can also shrink.** A hub town whose trade dries up loses its station and becomes a village again.
  Its assets go to whoever buys them (section 8.3).

**A new reactor step is built according to what is burned and what is saved.** The megacity counts both the
cells consumed as fuel and those charged because players are saving. What is charged to fill Meridian's stores
after a crisis (8.2) does not count. Without the rule the price level falls to 0.78 when 5,000 players save a
third of their income; with it, to 0.98 ([Money supply](model/money-supply.md)).

**The megacity builds one step at a time, and players can speed it up.** If the population grows faster than the
megacity can build, energy becomes dear, and whoever has a power plant profits from it until the megacity has
caught up. The shortage is allowed to exist. Players and factions can shorten it by delivering material and
labor to the build, for payment and reputation.

## 5. Harvesters and mining

No manual rock-chipping. Mining rests on active prospecting followed by automated harvester stations that work
unattended, on the model of Star Wars Galaxies.

- Players with the wetware chip *Seismic Spectral Reading* map deposits with probes, place out mobile field
  harvesters or heavy industrial harvesters, load them with 10-cell kWh cassettes and maintenance parts, and
  return with freight vehicles to empty the ore silos.
- The harvester's vibrations and heat signature can lure underground predators and show on rivals' long-range
  sensors.
- When a deposit runs dry, the harvester is taken down and moved.
- **The cassettes set the limit.** A harvester runs as long as its cassettes last, one to two days, and then
  stands still until someone reloads it. Extraction thus follows how often the harvester gets visits, not how
  many people own one. That keeps the ore worth hauling.
- A full silo also stops the harvester. Nothing overflows and nothing is lost.

**Protection.** Freestanding harvesters in the wilderness can be plundered or sabotaged if left unguarded. The
reactor core is always protected, but pirates can hack and empty the ore silo and temporarily shut down
operation. That rewards raids and regular emptying without wiping out the investment overnight. Harvesters
inside a player town's protection zone are covered by the town's two-phase protection.

**Cap.** Each player has a hard cap of 2–3 active harvesters, tied to personal neural registration, to prevent
monopolization. The harvesters count within the player's ten plot rights (section 10.3). Two things mean that
whoever gets several accounts gets more work at the same rate as more ore, and nothing beyond that:

- **Care.** Every harvester needs cassettes, parts and visits.
- **Lease.** The land is rented from whoever holds the right to it: Meridian in charter land, a minor faction in
  its area, no one on free land (where the price is instead the risk).

**Care is a trade.** Keeping harvesters running with cassettes and hauling the ore home takes time. The owner
can do the round themselves or post a contract that other players or NPC haulers take: cassettes out and ore
home, for payment.

## 6. Vehicles, cargo and customs

Since no goods can be teleported, vehicles are needed. They are built by practical logistics parameters (cargo
volume, load capacity, fuel consumption, protection, speed and signature), not a complex offroad simulation.

### 6.1 Modular vehicles

Both NPC traffic and player-built vehicles are assembled from modules. Players can build large heavy haulers
(10×10 crawlers, archipelago barges and freight VTOLs).

- **Chassis & cargo capacity.** Determines maximum load, number of anchor points, container mounts and
  structural toughness.
- **Propulsion.** Wheel axles (fast on road and lane), track units (passability in steep and dense terrain,
  quiet but slow), hover skirts (water, ice and archipelago, noisy) and VTOL turbines and reaction engines (air
  and orbital freight, visible from far away).
- **Power source & cooling.** Runs on standardized 10-cell kWh cassettes and is cooled by radiators under high
  load. The radiators glow in thermal imaging when the engine works hard.
- **Mission modules.** Seismic ground scanners, swappable cargo containers, cargo cranes, crew stations,
  radiation-shielded smuggling compartments and gun turrets.

Building a vehicle is thus a choice between cargo, speed and visibility, and the smuggler's boat does not look
like customs'.

### 6.2 Crew

Each seat has ongoing decisions, so that no one sits and waits.

- **The sensor operator** reads the signature picture, chooses the route and runs the jammers. This is the
  rally's co-driver, and on a smuggling run the most important seat.
- **The gunner** runs the gun turrets and, between fights, the close sensors and the lookout.
- **The crane operator** is decisive under time pressure: salvage races, unloading a single container during a
  boarding, loading home after a ruin expedition. In transit the same seat tends the state of the cargo
  (cooling, shielding, lashing).

**Every vehicle can be driven alone**, with poorer ability at the unmanned seats. Persistent NPCs can be hired
for the seats for wages and a share, and they remember how they were treated.

**Crew notices.** In the cantinas' and terminals' local contract network, captains and convoy leaders can post
direct ads ("Seeking: 1 gunner, 1 field mechanic. Departure in 5 min, 25% profit share"). Players in town join
with a click and get a guide to the loading dock. The profit share is a binding agreement paid out automatically
on delivery, and any group that takes a job together can agree on one, on foot too. Broken agreements show in the
captain's reputation, so that strangers dare to travel together.

### 6.3 The cargo

Every cargo has one or two of five properties:

- **Heavy:** requires load capacity, rules out soft ground, weak bridges and thin ice.
- **Chilled:** a clock ticks.
- **Fragile:** cannot stand speed in rough terrain.
- **Hot:** untolled or stolen. Shows in customs' scanner unless it is shielded.
- **Radiating:** a large signature unless shielded.

Two jobs that are both "container from A to B" then become different games.

### 6.4 Container logistics and maglev

Standardized containers can be lifted off with a crane at maglev stations and harbor quays for scheduled public
freight into the megacity. The public maglev trains are heavily armored and protected against hijacking, so that
player logistics stays reliable. Meridian's customs stations at the loading docks scan and toll all public
freight before loading. Untolled or hot contraband must therefore always be hauled manually through the
wilderness or the archipelago.

**Maglev costs and has a cap.** The line charges per container, has limited room and runs on a schedule.
Whoever drives themselves earns the difference and does not have to wait. The legal journey in a corridor is
allowed to be calm: it is the rest between expeditions and the beginner's safe start.

### 6.5 Customs

At the gate you declare, pay and are perhaps inspected. You can declare wrongly, have forged waybills, hide a
hot crate among twenty legal ones or know the inspector, who is a persistent NPC with a memory. The legal road
has gray zones of its own, and even someone who never smuggles has something to do there.

### 6.6 Travel between planets

- **People travel by line shuttle** from the spaceport, against a ticket, with what they carry. The shuttle runs
  on a schedule, and the wait should be felt: about ten minutes between departures. The trip takes about five
  minutes and has no loading screen. The passengers walk around on board, shop, talk and watch the planet draw
  near. The shuttle and the waiting hall are town in the sense of the security gradient, and customs waits at
  arrival.
- **Cargo and vehicles travel as containers**, with the ships of shuttle day (section 8.4) or with a chartered
  freighter. It takes longer and costs, and the cargo may run into customs and hijacking.
- **No line goes to the two undeveloped planets.** One travels there with the freighters that players and
  factions charter.

## 7. Progression without levels

Characters have no XP bars, no levels and no locked skill trees. The difference between a beginner and a
veteran exists, and it lies on three axes:

| Axis | What | How it can be lost |
|---|---|---|
| **Own** | Vehicles, tools, wetware, harvesters, premises, capital | Robbery, wear, seizure |
| **Know** | Blueprints, coordinates, routes, ice depth, who can be bribed | The world changes, others find out |
| **Be known** | Reputation with factions and individual NPCs, licenses, charters, your mark on what you have made | Betrayal, crime, choosing a side |

**The power curve is flat.** A veteran's best gear gives a clear but limited edge in a confrontation: at most
about half again better than a standard build, and only for someone who can afford to risk it (section 7.3).
The veteran's real advantage is breadth: more vehicles for more seasons, more roads, more contacts. This is why
a beginner can sit as a gunner in a veteran's crawler from the first day.

**Someone who has reached the ceilings of personal ownership has four things left to strive for:**

- **Shares in others' work.** Capital can be lent out or put into others' harvesters, convoys, workshops and
  town building, for interest or a share.
- **Master pieces.** A few items can be rebuilt and refined over a long time toward the ceiling of 50%
  (section 7.3), with materials found only at the outposts of the two undeveloped planets and in the depths of
  the ruins.
- **The map and the archive.** A map of your own of veins, routes, ruins and the habits of minor factions on
  five planets, which can be sold, lent out and passed on.
- **A farm of your own.** A settlement on free land, bigger than a depot and smaller than a town, with room for
  a workshop, farming and a few hired NPCs.

### 7.1 Four neural slots (wetware)

Every character has a neural interface with exactly 4 physical slots. Changing a chip requires a physical neural
terminal in a fixed facility (clinic, workshop or player town). It cannot be done in a vehicle or with portable
field consoles. Choosing a role before an expedition is a real commitment and creates a need for cooperation and
for player-owned clinics.

**A chip gives an ability, not a percentage.** *Seismic Spectral Reading* lets you see deposits. *Encryption
Breaching* lets you open locks. *Ballistic Fire Control*, *Metallurgical Synthesis*, *Field Surgery* and
*Sensor Reading* (customs coverage as a map) work in the same way. Each chip has a basic function and a couple
of advanced functions, for example seeing a deposit's depth and properties and not only that it exists.

**Each chip also gives one of the player's ten abilities in combat** (section 3.7). The four slots thus decide
both what you can work with and how you fight.

**The chips in three groups.** Each chip has a basic function that is always on and gives an ability in combat.
The four slots are never enough for everything, and that is the point.

*Combat chips.* They give nothing outside combat, and someone who fills all four slots with them can do nothing
else.

| Chip | Play style | Basic function | Ability |
|---|---|---|---|
| *Ballistic Fire Control* | Sniper | You see the lock's quality in numbers and the weapon's best range in the terrain | *Computed Trajectory*: the next shot holds the lock through a short interruption |
| *Storm Reflex* | Assaulter | You take and leave cover faster | *Rush*: moving to the next cover while locks on you stand still. Broken by suppressing fire. |
| *Bulwark Doctrine* | Defender | You see who is locking whom in your group | *Draw Fire*: your signature rises sharply, and trackers nearby choose you |
| *Shadow Protocol* | Infiltrator | You see your own signature as the enemy sees it | *Douse*: your signature goes toward zero for a few seconds and locks on you are broken |
| *Hunter's Sense* | Tracker | You see traces of heat and movement for a while after someone has passed | *Mark*: the target cannot douse its signature for half a minute |
| *Electronic Warfare* | Jammer | You see the enemy's sensors and their range | *Jamming*: breaks a lock on you or a comrade |
| *Tactical Link* | Party leader | The group sees what you have marked | *Fire Direction*: shares your lock with the group |
| *Demolitions* | Sapper | You see what a cover can withstand | *Shaped Charge*: removes a cover, a door or a vehicle axle |
| *Adrenal Control* | Melee fighter | You keep full speed while wounded | *Second Wind*: you keep fighting for a short while after you should have gone down |

*Support chips.* They are just as useful in combat as outside it.

| Chip | Role | Basic function | Ability |
|---|---|---|---|
| *Field Surgery* | Medic | Restores the wounded in the field | *Raise*: a downed comrade comes back in combat |
| *Sensor Reading* | Scout | Customs' and others' sensor coverage as a map | *Sensor Pulse*: lock through smoke and fog for five seconds, gives you away |
| *Drone Control* | Technician | Controls drones and turrets remotely | *Sentry Drone*: a drone flies out, fires one burst and flies home |
| *Field Mechanics* | Mechanic | Repairs vehicles and suits in the field | *Emergency Repair*: a knocked-out suit, drone or vehicle part works again |

*Trade chips.* They are made for work. When it all goes loud they are not worse, only different, and at their
best in a group.

| Chip | Basic function | Ability |
|---|---|---|
| *Seismic Spectral Reading* | Sees deposits | *Listen to the Ground*: steps and vehicles show through walls and rock |
| *Encryption Breaching* | Opens locks | *Bolt*: locks a door or an airlock, or turns a hostile turret |
| *Metallurgical Synthesis* | Makes and assesses materials | *Weak Point*: the group's shots at an armored target do more |
| *Biochemical Synthesis* | Grows and mixes cultures | *Stimulant*: a comrade's cooldowns go faster for a while |
| *Loadmaster* | Loads, secures and salvages faster, and drags a downed person at full speed | *Spare Plate*: a loose plate on your suit or a comrade's takes the next hit |

The list is a foundation and is meant to grow. What each chip does in a fight is written anew when ten abilities
on the move have been played. The rule for new chips is that the basic function gives something to see or to be
able to do, never a percentage, and that every ability that hides has an ability that reveals: *Douse* meets
*Mark*, smoke meets *Sensor Pulse*, *Draw Fire* meets *Jamming*.

**Eight play styles as examples:**

| Play style | Suit | Weapon | Chip |
|---|---|---|---|
| Sniper | Light, cloak | Precision rifle, pistol | Fire Direction, Shadow Protocol, Hunter's Sense, Sensor Reading |
| Assaulter | Medium | Shotgun, pistol | Storm Reflex, Adrenal Control, Demolitions, Field Mechanics |
| Bulwark | Heavy, sealed | Machine gun, power tool | Bulwark Doctrine, Adrenal Control, Tactical Link, Field Mechanics |
| Shadow | Light | Dart gun, blade | Shadow Protocol, Encryption Breaching, Electronic Warfare, Sensor Reading |
| Jammer | Medium | Pulse weapon, pistol | Electronic Warfare, Drone Control, Sensor Reading, Encryption Breaching |
| Medic | Medium | Carbine, pistol | Field Surgery, Biochemical Synthesis, Storm Reflex, Loadmaster |
| Armor hunter | Medium | Missile weapon, pistol | Ballistic Fire Control, Demolitions, Metallurgical Synthesis, Tactical Link |
| Prospector in the field | Medium, sealed | Carbine, cutting torch | Seismic Spectral Reading, Metallurgical Synthesis, Loadmaster, Field Mechanics |

**Where the chip comes from is the choice:**

- **Licensed** (Meridian): expensive, a running license fee, reliable, and you are in a registry.
- **Pirated** (the Strait Guild): cheap, no fee, and can be detected in a customs scan. It is visibly worse and
  never random: the ability has a longer cooldown, and the advanced functions are missing.

### 7.2 Gear lockers

In homes, clinics and workshops there are physical lockers where players switch at the press of a button between
saved profiles (Mining, Smuggling, Combat) and automatically change protective suit, tools and loaded battery
cells, and wetware chips if the locker is connected to a fixed neural terminal.

### 7.3 Gear and crafting

Your capacity as a prospector, mechanic, surgeon or bounty hunter is governed by the physical tools, harvesters,
suits and weapons you own, maintain, buy and sell. Every made item carries the maker's mark and the material's
origin ("steel from the Coal Keepers' northern vein, forged by X"), so that a skilled craftsman becomes a known
name.

**The classes are balanced against each other.** No weapon type, weight class or suit part is simply better than
another. It is better at something and worse at something else. More protection weighs more, and weight can be
heard. A powerful sensor transmits, and whoever transmits is seen. Choosing gear is choosing how you intend to be
seen and what you intend to withstand, and room and weight set the limits, not extra rules.

**Within a class, the maker decides.** Material moves the item along its trade-offs (lighter but more brittle,
tougher but hotter), and a skilled maker with the best materials and an original blueprint can build an item
that is up to about 50% better than the standard build of the same kind. This is the great goal of the
craftsman and the prospector, and the reason a known mark is worth money. Such an item wears like everything
else, costs to maintain afterward and cannot be bought in a shop.

#### Seventeen slots

A character has seventeen slots for gear: eight armor parts, four layers and carriers, two modules, two weapons
and a tool.

| Slot | Part | What it decides beyond protection |
|---|---|---|
| **Armor** | Helmet | The sensors: how fast you lock, at what range, on what kind of signature, and at what lock level you are warned when someone locks you |
| | Shoulder guards | Support for heavy weapons and how much you can carry |
| | Chest plate | Most of the protection, and room for the suit's power cell |
| | Arm guards | Wrist computer: breaching, map, remote control of harvesters and drones |
| | Gloves | Handling: reloading, changing tools, climbing, speed in breaching and salvage |
| | Leg guards | Mobility and how fast you take and leave cover |
| | Boots | Sound and vibration, and grip on ice, sand, mud and lava |
| | Belt | Quick access: field kit, grenades and cells you can reach in the middle of a fight |
| **Layers and carriers** | Undersuit | Climate and heat signature: how much body heat leaks out |
| | Cloak | Camouflage against light and heat, and protection against weather. The planet's weather decides which. |
| | Harness | Ammunition and how many consumables you carry |
| | Backpack | Cargo: each thing takes one place and has its weight. Or a power pack for energy weapons and a heavy suit. |
| **Modules** | Suit module 1 and 2 | Each gives one of your ten abilities (section 3.7): *Smoke*, *Cooling Pulse*, *Decoy*, *Grapple*, *Shield Plate* |
| **Weapons and tool** | Main weapon | Two abilities |
| | Sidearm | A small weapon: a pistol, a blade, or a power tool carried as a weapon. Two abilities that are always near, without changing weapon. |
| | Tool | Drill, cutting torch, breaching kit, surgeon's kit, scanner. Hangs on the belt. Two abilities while you work with it. |

**Four kinds of damage** meet four kinds of protection: *kinetic* (bullets, shrapnel, blows), *thermal* (beam
weapons, fire, lava), *electric* (pulse weapons, which hit hardest against machines, vehicles and electronics)
and *cutting* (blade and power tool). A small part of cutting damage (about a tenth) passes the suit's plate,
and it is met by the undersuit and tightly sealed joints. No suit is best against all four.

**Three weight classes:**

| Class | Protection | Mobility and signature | Belongs with |
|---|---|---|---|
| **Light** | Withstands a hit or two | Fast, quiet, cool | Scouts, smugglers, hunters |
| **Medium** | Withstands a firefight | Neither. The most slots for accessories. | Most people, and everyone who works in the field |
| **Heavy** | Withstands a lot, with a power frame that bears the weight | Slow, heard in the ground and drains cells | Bulwarks, sieges, salvagers who lift |

Parts from different classes can be mixed freely. **A whole suit in the same class seals tight.** A sealed suit
withstands gas, smoke, radiation, severe cold and heat, and it is required to move freely on the Ice World and
the Ash World and in the depths of the ruins. This is the reason to collect a whole set, and it is a reason that
exists in the world.

**Appearance tells.** What you wear can be seen, and whoever meets you can read your class, your weapon and
roughly what you can withstand before the first shot. Light and medium suits look like a soldier's field gear and
as a rule show the face; the heavy one closes its wearer in. Appearance follows the maker and the planet's
building language (section 14.6), and color, marks and surface finish are the player's own. The four powers lend
the makers a leaning, not a fixed set of parts: Meridian's is smooth and full of sensors, the Iron Union's welded
and heavy, the Outland League's light and camouflaged, the Strait Guild's like ordinary clothes. There are more
makers than four, and they mix.

**Loss and wear.** What you are wearing and your weapons stay on you when you die, but wear. The tools and the
contents of the backpack and the harness are left lying, under the loss rule.

#### Weapons

Every weapon type has a range where it is best, a way of relating to the lock and a signature when fired. The
main weapon gives two abilities, and the sidearm two of its own.

| Family | Weapon type | Best at | Distinctive trait | Example abilities |
|---|---|---|---|---|
| **Melee** | Blade | 0–3 m | Quiet. Needs no lock. For tight places and for targets that have not noticed you. | *Silent Takedown*, *Parry* |
| | Power tool (sledge, cutting torch) | 0–3 m | First of all a tool. Breaks cover and armor. | *Pry*, *Cut Open* |
| **Short firearms** | Pistol | 5–30 m | The sidearm. Fastest to draw. | *Quick Draw*, *Double Tap* |
| | Submachine gun | 5–50 m | Locks fast at close range | *Sweeping Fire*, *Fire on the Move* |
| | Shotgun | 0–20 m | Hits even on a poor lock | *Stopping Shot*, *Door Opener* |
| **Long firearms** | Carbine | 50–200 m | Good enough for everything, best at nothing | *Controlled Burst*, *Covering Fire* |
| | Precision rifle | 150–600 m | Needs nearly a full lock. The first shot decides. | *Aimed Shot*, *Penetration* |
| | Machine gun | 50–300 m | Heavy. Best from a support. Suppressing fire stops a rush. | *Suppressing Fire*, *Barrage* |
| **Heavy weapons** | Grenade launcher | 30–150 m | An area instead of a target. Drives people out of cover. | *Shrapnel*, *Smoke Grenade* |
| | Missile weapon | 100–800 m | Needs a full lock. Against vehicles, turrets and harvesters. | *Homing Missile*, *Top Attack* |
| **Energy weapons** | Beam carbine | 50–250 m | Thermal. Nearly silent but visible and hot. Draws cells instead of ammunition. | *Burn Through*, *Blind Sensor* |
| | Pulse weapon | 10–80 m | Electric. Knocks out machines and electronics. | *Overload*, *Douse Trackers* |
| **Quiet weapons** | Dart gun | 10–60 m | Almost no signature. Stuns instead of harming. | *Sleep Dart*, *Tracking Beacon* |

- **Cheap everyday, dear peak.** Standard ammunition and light wear cost little, so an ordinary firefight is
  worth taking. Missiles, special ammunition, energy weapons and a heavy suit cost for real: a beam weapon burns
  currency, and a missile costs as much as a week's lease. Combat is no luxury, but escalating is.
- **Accessories:** sight, barrel or suppressor, magazine and type of ammunition. A suppressor lowers the sound and
  the range. Armor-piercing ammunition goes through plate but does less against unprotected targets.
- **Stun or kill.** Dart guns, pulse weapons and stopping shots knock out without destroying. That is what the
  bounty hunter who must deliver alive, the hunter who wants intact tissue and the robber who wants whole cargo
  need.

#### Who does what

Players make everything, from materials whose properties decide the result (section 8.6). How an item comes into
being is in section 7.7. Each faction has its own strength, and its blueprints are worth getting hold of. The
list says who is best, not who may make it:

| Faction | Best at |
|---|---|
| **Meridian** | Sensors, helmets, energy weapons, licensed chips |
| **The Iron Union** | Heavy armor, power frames, machine guns, heavy weapons, power tools |
| **The Outland League** | Light armor, cloaks, boots, precision rifles, dart guns |
| **The Strait Guild** | Suppressors, jammers, concealed weapons, pirated chips |

Each planet also gives its own materials and its own needs: ice spikes and heating rigs on the Fjord World,
cooling rigs and sand filters on the Canyon World, tight seams and flotation gear on the Tide World.

### 7.4 Knowledge as data

Advanced crafting blueprints and prospecting coordinates for rich deposits are stored as physical data cores that
can be traded, copied or stolen.

- An **original** (a master blueprint from a ruin, or researched) can be used without limit.
- A **copy** is good for a limited number of makes. A copy of a copy is good for fewer.
- A **licensed copy** carries a signature that can be traced to the seller. A cracked copy does not.

Players research new blueprints in a player-owned workshop, and the research consumes materials with the right
properties and components from ruins and fallout. Coordinates age by themselves, because the deposit runs dry.
Intelligence (a sensor window at a border gate, a convoy's departure time) is a data core like any other: it can
be sold, copied, stolen and grow old.

### 7.5 Beginner start

All new characters start in the Fjord World's megacity, in the town zone of the security gradient.

- **Apprentice contract.** The player chooses an apprentice contract with one of the factions and gets a whole
  plain set for a role: suit, weapon, tool and four chips. It is the player's own and cannot be sold. No one
  needs to understand seventeen slots the first evening. The role can be changed by changing contract. A new
  contract gives only the new role's plain tool and chips; the old plain ones are handed in, and suit and weapons
  are kept.
- **A master and three expeditions.** The contract has a named master, an NPC in the faction, who gives the
  first three expeditions in rising difficulty: one in a corridor, one in charter land and one on free land in a
  party. The third needs no other player: a drone or a hired hand fills the party for one who is alone, and a
  friend works as well. Each expedition teaches a few concepts. The apprenticeship ends with the third.
- **The first set is your own.** It is plain, and comes from the faction's actual depot stock. There is no debt
  to work off. Whoever has lost the tool and has none fetches a new plain one free in town, and it cannot be
  sold.
- **Your own choices come bit by bit.** Better parts are bought, made or earned, one at a time, when the player
  can afford them and knows what they want.
- **Crew place.** Anyone who would rather can crew a place in a veteran's large vehicle from the first day.

### 7.6 Damage and death

- **Self-stabilization ("limp home").** With a simple field kit anyone can make a 15-second emergency repair
  (stop a bleed or lock a damaged wheel axle) and get home at 70% speed, with greatly reduced combat and work
  capacity. A field medic or mechanic with the right wetware restores 95% capacity at once in the field, which
  makes support roles decisive on expeditions.
- **Downed.** Downed players have 3 minutes to be rescued by a field medic or to activate a distress signal. The
  signal creates a local rescue mission with payment, or a pickup by rescue drone for a fee. Whoever is fetched
  wakes in safety, and what they carried lies where they fell, for anyone.
- **Death.** The character is reconstructed at its registered clinic, or in any safe allied town during an
  ongoing siege to counter spawn camping. The 4 implanted chips stay but take 10% structural wear. Backpack,
  tools and data cores are left at the place of death.
- **Neural shock** for 10 minutes prevents suicide teleporting home. The affected person can walk, trade and
  talk but not fight, breach or operate. After that, 30 minutes of immunity against repeated death wear apply.
  During a siege the shock is three minutes (section 10.4).
- **Fail-safe mode.** Wetware chips are never destroyed completely. At 0% integrity the chip keeps its basic
  function and loses the advanced ones until it is calibrated in a workshop.

### 7.7 Crafting: prototype, template and series

```
material → component → prototype → template → series → shop
(vein, farm, scrap)   (by hand in a workshop)   (factory, unattended)
```

The craftsman is active in the prototype and passive in the series, after the model of Star Wars Galaxies. What
takes time goes by itself, and what takes judgment is done by hand.

**The blueprint** (a data core, section 7.4) says which slots the item has and what each slot wants:

> **Carbine, standard.** Barrel: metal, weighs tensile strength and heat conduction. Receiver: metal or
> composite, weighs density. Stock: fiber or polymer, weighs formability. Mechanism: component. Sight: component.

The blueprint is the same for everyone. What sets two carbines apart is what was put in the slots.

**The prototype: no chance, only choices.**

- **The materials decide the base.** The workshop shows the outcome before anything is built. The same materials
  always give the same item.
- **The craftsman distributes a tolerance budget.** Every item has trade-offs: lighter or tougher, cooler or
  harder-hitting. The budget is how far the item may be moved along them. It comes from the trade chip, the
  workshop's tools and the kind of blueprint (original, copy, cracked copy).
- **The prototype is tested.** A weapon is zeroed, a suit is worn, an engine is run. Only a tested item can
  become a template.
- **Skill is knowledge.** Whoever knows which vein gives the coolest barrel, and who grows the fiber, builds
  best. Crafting gives no points and no level, and no one gets better by building a hundred of the same.

This is how a skilled maker reaches the about 50% above the standard build (section 7.3): best materials,
original, full workshop and the right choices.

**The template** is a tested prototype. It is locked to the materials the prototype was built from, within a
tolerance band the craftsman chooses:

- **Narrow band:** every piece comes out like the prototype. Only nearly the same materials will do, and when the
  vein runs dry the template is dead.
- **Wide band:** the factory takes what there is. The pieces come out even but worse.

**The series.** A factory is loaded with template, materials, components and power, and then runs unattended for
hours or days.

- It runs as long as power and materials last and the output has room. A full output stops the line, and nothing
  is lost. The same rules as for the harvester.
- **The line's tools wear.** After a number of pieces the line needs new tool parts, and they are themselves a
  made good. The wear is a market and a trade, not a brake. What limits a line is whether anyone buys: lines
  stand still when no one orders, everyday goods get cheap, and makers compete on quality, location and orders.
- Every piece gets the maker's mark, the origin of the materials, series and serial number.
- A factory shows. The heat and the current cannot be hidden, and a large factory needs a power grid.

Everyday goods (ammunition, cells, parts, tools, standard weapons) are made in wide bands and long series. The
peak is made in narrow bands and short series, or by hand one piece at a time.

**Components.** Two steps, no more: material becomes component, component becomes item. Barrels, mechanisms,
sights, power cells, plates, seams and circuits are goods of trade with their own properties and their own mark.
Whoever makes only barrels and makes them best has a place.

**What is the game's own:**

- **Three roles that can be three people.** The one who owns the template, the one who owns the factory and the
  one who has the material need not be the same player. A designer rents line time (contract manufacturing), a
  factory owner charges per piece, a prospector sells a whole vein's output on contract.
- **Orders instead of shelves.** A buyer places an order in the town's trade network: twenty carbines, at least
  this grouping, at most this price. Makers answer. Guilds, towns and NPC actors with costs of their own
  (section 8.5) order this way, and a craftsman can live on orders without owning a shop.
- **No template is forever.** Properties shift through a vein: most of it is ordinary, and only a small pocket of
  a few tens of tons holds the peak values. The prospector looks for the pocket, and it lasts for hundreds of
  items in a narrow band, not tens of thousands. Veins run dry and the soil tires. The best carbine this year
  cannot be built next year. The craftsman must find new material and test again, and a piece from a known
  series becomes worth more when the series is over.
- **Recycling closes the loop.** Melted-down gear (section 8.7) becomes recycled material with even, mediocre
  properties. It is enough for everyday goods. The peak needs fresh material from a good vein.
- **Taking apart.** An item can be taken apart in a workshop. It is destroyed, and yields a limited copy of the
  blueprint and a statement of which materials were in it. This is how knowledge spreads, and how a forgery is
  exposed.
- **Series have reputation.** Mark, series and serial number follow the item through all its owners. The maker
  can choose to give a guarantee: a bond in cells that the buyer gets out if the item does not meet its figures.
- **The signature applies to the workshop too.** Licensed work is done openly. Cracked blueprints, pirate chips
  and concealed weapons are made where no one sees the current: in the underside of the megacity, or in a lone
  workshop on free land that runs on cassettes.
- **Regional trade keeps many alive.** Goods do not teleport (section 10.2), so every town and every planet
  needs its own makers.

**Research.** New blueprints are researched in a workshop or a laboratory (section 7.4). The research consumes
materials and components from ruins, and takes time unattended. The factions' blueprints are had through
reputation and contracts, the ruins' through expeditions.

**A village at work.** The prospector finds a vein, and the farmer has a harvest with good fiber. Harvesters and
farming run on the village's power grid. The craftsman builds a prototype, tests it and makes a template. The
factory runs the series overnight. The shop on the square sells the pieces, and an order from a guild in the
neighboring town takes the rest. A hauler ships the order, and the village takes a fee on the sale and lease on
the plots. The factory and the traffic raise the village's signature, and the assembly builds a tower. Every link
is a player or a contract, and every link can be robbed, blockaded or outcompeted.

## 8. The economy

The economy is governed by a single relentless rule: **every credit and every gram has a named source in the
world and a sink.** No air money, no goods out of thin air.

### 8.1 Sources and sinks

**Sources**, and there are no others:

1. **Geology and ecology:** veins, forest and animals, at the rate the world generation gives. Rich deposits run
   dry when they are mined out and new ones are exposed over time.
2. **The fallout:** the abandoned colonial infrastructure in orbit falls apart. Satellites, modules and probes
   strike. It is the renewable source of high technology, it has a place on the map, and every impact starts a
   race.
3. **The ruins:** finite one by one. New ones are exposed by landslides, spring floods and retreating glaciers.
4. **The spaceport:** what comes from the cluster's other worlds.

**Sinks:** consumption (energy, ammunition, parts), wear down to scrap that is melted again, and export.

### 8.2 The currency: kWh cells

The currency is backed by standardized, rechargeable fusion and isotope cells: 1-cell packs for hand tools and
suits, 10-cell cassettes for vehicles, harvesters and furnaces.

- **The charge is the value.** The casing is a good that the Iron Union makes in bulk. Charging requires isotopes
  and a power plant, so every new kilowatt-hour has cost work. Money used as fuel disappears. If there is too
  much money it becomes energy, and that anchors the price level.
- **The seal is Meridian's monopoly.** A cell charged and sealed in Meridian's reactors is legal tender and can
  be deposited to an account.
- **Player towns' power plants can charge cells, unsealed.** They drive engines just as well and count as cash in
  the wilderness, but cannot be deposited to an account. Energy outside the seal is a front in the customs war.

Money thus exists in two forms:

- **Account credits** at Meridian's bank: safe, traceable, can be frozen. This is how the town pays.
- **Charged cells:** physical, untraceable, can be robbed. This is how the wilderness and the black market pay.

**An account credit is a cell in the vault.** Every credit is matched by a sealed cell that stays with the bank.
The bank does not lend out deposited cells, so a withdrawal always goes through.

**Meridian charges to hold the price level still.** If prices fall, Meridian charges more. If they rise, Meridian
charges less and buys cells for its stock. Meridian also keeps a stock of charged cells that lasts about ten days
of consumption and releases it when the world burns more than the reactors can charge, as in a siege or a
blockade. The stock is a place in the world and can be blockaded and attacked. Without the rule and the stock,
prices fall 29–42% in two weeks in such a crisis ([Money supply](model/money-supply.md)).

**A good year gives low prices, and that is intended.** A double harvest lowers prices just as much, because it
is the goods that become more numerous. No rule holds back. Whoever has a store or a silo gains by waiting.

Exchanging between them costs and leaves traces. A smuggler with a container of cash has a problem that a legal
hauler never has.

**Energy is spread out.** Low-grade fuel isotopes and energy raw materials exist in all four biomes (heavy water
in the archipelago, biochemical fuel compounds in the primeval forest), so that no single guild can strangle the
world's base energy. High-purity fusion isotopes for heavy reactors are concentrated in the mountain ranges.

### 8.3 Real balance sheets

Every district, company, NPC syndicate and minor faction has a real balance sheet. If a port town loses its trade
income it can no longer pay out high rewards for contracts.

**The megacity's base load carries its own operation.** Geothermal power and the reactor reserve are enough for
patrols and basic industry even without trade. The megacity can be squeezed and become poor, but it cannot be
starved out, and it comes back by its own power after a blockade.

**Bankruptcy is a shift of power.** When someone cannot pay, the assets are auctioned off, and another actor
takes over the district, the depot or the node. Customs rates, patrols and contracts change. The world becomes
different, never empty.

**The shipping line is the buyer of last resort.** What no one in the world bids on is taken over by the
shipping line behind shuttle day's freight ship, which runs it until someone buys it. The cluster thus has a
visible hand in the world, and whoever wants a district cheap knows whom to talk to.

**The shipping line has a balance sheet like everyone else.** It buys with what the cluster's worlds have earned
from trade with this world, and it is in the ledger. The shipping line's cash can run out. Then it does not bid,
and the asset stays at auction at a lower price.

### 8.4 Shuttle day

Every week a freight ship from the cluster's other worlds lands at the spaceport.

- It **buys** what the world has in surplus and **sells** what cannot be made locally.
- Prices lean toward the imbalance, so that a scarce good gets dear but exists.
- It is an **event**: prices move in the days before, convoys stream toward the megacity, customs is overloaded
  and the robbers know it.

The ship is the valve that stops a poor megacity from dragging the whole world into a downward spiral, and it is
a source with a name, a place and a timetable. When several worlds exist, the ship's cargo is what the other
worlds have actually sold.

**The shipping line's ship takes bulk, the players take the rest.** shuttle day's ship carries bulk goods at a
fixed rate and has limited space that is booked in advance. What is urgent, fragile, valuable or illegal goes
with chartered ships that players pay for. The price differences between the planets therefore remain to be
earned on.

### 8.5 Persistent NPC actors with real costs

No NPC convoys are spawned from a template. The world is populated by a fixed number of persistent, named NPC
prospectors, haulers, hunters and mercenaries with physical vehicles, harvesters and accounts of their own and a
booked starting capital at the world's start.

- **Players get first pick of contracts.** An NPC takes a contract only when it has lain untaken for a while. The
  NPC must then pay for its own fuel cells, run its harvester, pay customs and deliver the cargo.
- **NPCs have leases of their own.** NPC prospectors mine deposits that players cannot take over, and the
  megacity's basic needs are sized to them. They are thus not pushed out of their trade as the players grow
  many.
- **Those left over change trade.** An NPC without work becomes crew, shop clerk, guard or salvager, on wages that
  players pay. In a sparse world NPC labor is cheap. In a crowded world it is scarce.
- **Lease depots.** If an NPC convoy is hijacked and loses its vehicle, the NPC signs a time-limited service
  contract with its faction: it gets a base vehicle from the faction's actual depot stock and runs 10 subsidized
  missions (with paid fuel and 30% base wage), after which the debt is written off and the base vehicle is bought
  out. No one is stuck in a permanent debt trap.
- **Risk memory.** Exposed routes are avoided until a paid escort contract is published.
- **Seizure.** Unpaid private stores in the town are seized after a deadline and auctioned off at the harbor
  quay, so that assets never freeze inside.

### 8.6 Matter chemistry, bulk and geological fatigue

Every ore vein, timber stand and organism is generated with unique physical properties: density, heat
conduction, tensile strength, formability, conductivity and chemical purity. The properties govern the
performance profile of gear and weapons with opposing trade-offs: maximum thermal inertia for heavy weapons and
reactors against minimum density for VTOL, high conductivity for electronics.

Low-grade ore is mined on a large scale and sold as cheap bulk tonnage by weight to the Iron Union's foundries
for town walls, road building, vehicle chassis, cartridge cases and cell casings. Bulk is the backbone of the
freight jobs and means that even a beginner in somebody else's crawler is useful.

### 8.7 Wear and recycling

Wear arises only under active mechanical, thermal and chemical load: driving and movement, combat, active
harvester operation, storms or shelling. Never passively from being in the wilderness. Repairs restore function
but lower the maximum durability until the item is melted down to recycled scrap.

**Abandoned becomes scrap.** Vehicles, harvesters and equipment crates that have stood **unpowered or knocked
out** on free land for over 48 hours send out a salvage signal. Players and persistent NPC salvagers can then
drag the wreck to the Iron Union's smelter and be paid in kWh cells for the scrap value. A harvester in
operation, a vehicle in a paid depot and a crate on charter land are not abandoned. A harvester that is only
waiting for new cassettes has a longer grace period, two weeks, and no grace period at all as long as the lease
is paid.

A player's vehicle is not scrapped by others (section 3.4). After 48 hours the salvager drags it to the nearest
depot instead of to the smelter, and the owner redeems it against the salvage fee. Only a vehicle that no one has
redeemed in a whole year cycle counts as abandoned.

## 9. Contracts, simulation and missions

There are no static missions with exclamation marks. All conflicts and jobs arise from shortages, bureaucracy
and power struggles in the simulation.

### 9.1 Supply chains

If a shipyard in the megacity runs out of high-conductivity copper alloys, purchase orders are created
automatically. The price rises, prospectors and harvester owners (players or persistent NPCs) extract the ore,
haulers take transport and escort contracts to get the containers through the town's customs, and rival
smugglers try to hijack the cargo or slip past the customs stations.

### 9.2 Dynamic balance in the customs war

If smuggling through the archipelago lowers Meridian's customs income, the consortium redirects more customs
boats and sensor buoys there and lowers the customs rate at the town gates. If customs gets too harsh, the
Strait Guild raises the black-market payments and releases new jammers.

**Patrols are paid with a share of customs.** More smuggling gives less customs, fewer patrols and more
outlaws, until the haulers flee back to the protected routes. The pressure on the routes is therefore about the
same in a sparse world as in a crowded one.

### 9.3 NPCs with episodic memory

Every persistent NPC (hauler, prospector, customs officer, surgeon, mechanic, fixer) stores its latest 10–15
concrete experiences with timestamp, place, actors involved and source status (own experience or heard in the
tavern). When NPCs visit cantinas, clinics or workshops, the experiences spread socially to bartenders, doctors
and other actors. This generates personal contracts: revenge missions from a robbed hauler, coordinates to a
dangerous ruin from a frightened prospector, internal investigations from a customs chief.

If you keep your agreements, you get access to safer zones, licenses and lucrative contracts. If you betray
them, they freeze your assets or put a price on your head.

NPCs can be got to know and hired: the inspector who looks away, the hauler who tips you about the ice, the
gunner who comes along for a quarter of the profit. They remember how you treated them and tell of it.

### 9.4 The simulation shows

A simulation the player does not see is no better than chance.

- **The Because line.** Every contract says why it exists: "The shipyard has lacked copper alloy since the
  convoy from the highlands was hijacked the day before yesterday." The player can follow the thread backward,
  and sometimes finds themself in it.
- **The Harbor Bulletin.** A news sheet in every town, written by the simulation: hijacked convoys, price
  movements, nodes that changed owner, bankruptcies, strikes, what is expected on shuttle day, yesterday's prices
  in the other towns. Players' deeds are there by name.
- **Rumors show their source.** The player sees whether a piece of information is "saw it myself" or "heard it in
  the tavern" and how old it is.

**The Because line says what happened, not who did it.** Every event has a Because line, not only contracts, and
it can be followed backward step by step. It says what is commonly known ("the convoy never arrived"). Who was
behind it is learned through witnesses, traces and bought information.

**The freight contract says who carries the risk.** Either the owner, at a lower freight price, or the hauler, at
a higher price and a bond. A robbery that can be shown, with a witness or a black box, does not harm the
hauler's reputation.

### 9.5 Crime is a career with costs

Whoever robs gets a price on their head, is refused in legal ports and is remembered by every witness who
survived. But the Strait Guild's transshipment sites and free land's outposts stand open, with clinics,
workshops and buyers of their own. The outlaw has a life to live, and it costs.

### 9.6 The strike

The Iron Union can paralyze the megacity in an hour. When the union's treasury or relation to Meridian reaches a
limit, the cranes are shut, the maglev freight stands still, and everything must be shipped by hand until the
conflict is resolved. Players take contracts as strikebreakers or blockade guards. The trains still cannot be
hijacked.

### 9.7 Five mission forms in town, ruin and transit

Beyond vehicle-borne freight, the simulation generates five distinct mission types. Sneaking on foot follows the
same signature rule as the vehicles, and breaching and combat are the same system as out in the terrain.

- **Urban infiltration, industrial espionage and data theft.** Missions on foot through the megacity's bazaars,
  sewer tunnels and corporate floors with passes, tactical movement and *Encryption Breaching* to open security
  vaults and steal physical data cores.
- **Tracking black boxes, energy traces and bounty hunting.** Locate the black boxes of knocked-out convoys,
  follow fresh transmitter pings and routes in the terrain based on NPC witnesses' real-time observations and
  hunt down wanted targets, without drawn-out menu interrogations in town.
- **Pre-colonial ruins and underground facilities.** Expeditions on foot into collapsed mine shafts, abandoned
  research bunkers and crashed orbital modules where flashlights, cutting torches, hacked airlocks and left-behind
  sentry drones guard master blueprints. A cleared ruin is cleared, and the blueprint is then with whoever took it.
- **Boarding raids on faction convoys, prison transports and smuggling boats.** Hijack or defend particular
  faction convoys, customs cruisers and smuggling boats in the archipelago (without disturbing the collective
  maglev traffic) to detach specific cargo containers or free prisoners.
- **Extraction and rescue of crashed expeditions.** Find and rescue NPC expeditions or prisoners in distress with
  a basic field kit (or surgical wetware for faster evacuation and a higher survival bonus) and escort them to a
  vehicle or a safe zone.

### 9.8 Five wilderness missions

- **Biochemical tissue and raw-material hunting.** Track and take down specific predators or armored species in
  the right biome on order from clinics or armorsmiths: tactical combat, harvest of intact tissue and armor
  plates, and chilled transport back to town.
- **Sensor, relay and eavesdropping networks.** Transport and mount relay masts, sensor buoys and 10-cell kWh
  cassettes on mountain ridges or skerries, or hack existing masts to plant hidden eavesdropping transmitters.
  The network decides what shows on the map for whoever owns or rents it: a player town with masts sees what
  moves in its hinterland, and a smuggler with a planted transmitter sees what customs sees.
- **Heavy salvage of downed satellites and wrecks.** A race with multi-crew vehicles equipped with cargo crane,
  cutting torch and radiation shielding to salvage black boxes, reactor cores and modules before predators or
  competing salvage bands get there.
- **Seismic triangulation of hidden anomalies.** Place 3–4 probes in a triangle in the terrain and activate
  synchronized resonance pulses to locate deep mineral veins or buried facilities, while the group defends the
  measuring points against underground predators.
- **Repair and defense of remote infrastructure.** Move out with spare parts and cooling matrices to repair and
  defend wrecked or sabotaged geothermal pumping stations, maglev switches and coastal lighthouses.

### 9.9 Communicating vessels

The town's missions, ruin expeditions and vehicle-borne freight feed each other continuously.

- **Intelligence head start (town to road).** Urban spy and hacking missions give time-limited windows in which a
  border gate has reduced sensor surveillance, or reveal the exact departure time and route of a valuable
  transport. Because the intelligence is a data core, the infiltrator and the hauler need not be the same person.
- **Component bottlenecks.** Advanced vehicle modules require master blueprints and high-technology components
  from pre-colonial ruins and fallout.
- **"Park & Breach" expeditions.** Heavy vehicles act as mobile base camps at collapsed mine shafts or narrow
  caves and are parked with proximity sensors activated and automatic turrets linked to the group's HUD. The
  whole group goes into the ruin together and rushes back out if the vehicle's alarm goes off, after which the
  cargo crane and containers are used to haul home heavy finds.
- **Traces and intelligence (road to town).** Convoy ambushes with surviving NPCs, black boxes and active
  distress transmitters feed directly into NPC memories and faction networks, which breeds bounty hunts,
  blackmail and internal investigations in town.

## 10. Player influence: buying, building and conquering

Just as in Star Wars Galaxies, players can shape the physical game world, both in the bustle of the city and out in
the open wilderness.

### 10.1 Premises in the megacity

Players can buy or lease physical premises: a weapons smithy in the industrial district, a clinic, a warehouse in
the harbor or a cantina along a lively street. Nothing new is built in the megacity: the premises are finished,
count against the same plot rights as structures in the wilderness (section 10.3) and always have power from the
city's grid. Large factories fit only in the industrial district, at a high price, or out in a player town. The
premises have physical display cases and an NPC clerk who sells goods around the clock, pays tax to the district and
benefits from passing player and NPC traffic.

**Services with customers.** The city has trades that are not clerking, combat or crafting, and each one is a
premises that a player runs. If the player is away, the customer places an order, and the player carries it out as
a contract the next time they are in. The clerk sells goods but performs no services. One clerk can staff all the
counters in a building or on a square, and those who have a counter there share the wage.

- *The Surgeon* implants and calibrates chips.
- *The Clinic Doctor* shortens neural shock and repairs chip wear (section 7.6).
- *The Cantina Host* brokers crews, contracts and reputations for a fee.
- *The Broker* buys and sells intelligence and data cores.

No service gives a temporary bonus to fetch before each trip. The customer comes because they need the service.

### 10.2 Regional trade

Players can search the local trade network for the town or region they are in and see where goods are in stock and
in which physical shop they are sold, but not globally across the whole planet. Goods are never teleported. The
buyer goes to the shop, and regional purchase orders require players or persistent NPC haulers to physically carry
the goods to the buyer's premises.

The same item therefore costs different amounts in the four towns. The Harbor Bulletin shows yesterday's prices
elsewhere, so that trading is a trade and fresh price information is worth something.

**Charter-guaranteed delivery.** To prevent ambushes with false purchase orders, NPC haulers deliver directly to a
player town's gate only if the town has an active Meridian charter, where an attack on a convoy immediately freezes
the town council's bank assets and makes the guild an outlaw. For unregistered outposts, NPC deliveries go only to
the nearest secured customs station or maglev terminal.

### 10.3 Structures and settlements

#### A structure is always the same four things

From a tent to a power plant, the same rules apply:

| | What it is |
|---|---|
| **Plot** | The ground the structure stands on. It is leased from whoever holds the right to the land: Meridian in charter land, a minor faction in its area, a player town in its zone. On free land there is no lease and no protection. |
| **Power** | Every structure draws power. It comes from cassettes that someone carries there, or from a power grid. |
| **Signature** | Every structure gives off heat, noise and signals. More structures in the same place are seen from farther away and draw more attention (sections 3.1 and 12.3). |
| **Upkeep** | Parts and visits. What is not kept up stops. Nothing is destroyed by standing still. |

**Ten plot rights.** A player has ten plot rights, tied to the neural registration. A house takes one, a workshop
two, a factory three, a harvester or a crop field one. The cap on harvesters (section 5) applies within the ten.
No one owns a village alone. What a village or town holds in common (power plant, clinic, terminal, wall, tower)
stands on the place's own plot rights, which grow in number the more households live there. No resident gives up
their own, and what is held in common does not move with someone who moves away.

**Build freely, except where it is barred.** In the wilderness you may build anywhere the ground bears it and no one
else holds the right: by a fjord, on the high plain, by a rich vein. Barred is the ground near megacities, routes,
ruins and outposts. In a village or town the assembly or the council decides where.

#### The structures

| Kind | Structures | What they do |
|---|---|---|
| **Dwell** | Dwelling, depot | Storage, gear locker, garage, charging station. A dwelling counts as a household as long as the owner has been in it during the last month. |
| **Extract** | Harvester, crop field, livestock, waterworks | Yields material without supervision as long as power and room last. |
| **Make** | Workshop, factory, laboratory | The workshop is for handwork: prototypes, repair, research. The factory runs series. The laboratory makes chemistry, medicine and chips (section 7.7). |
| **Sell and earn** | Shop, cantina, clinic, neural terminal, landing pad | Goods are sold around the clock by an NPC clerk. Services are performed by the player, on site or to order (10.1). |
| **Carry** | Power plant, power grid, storage, silo, road, relay mast | What the other structures need. |
| **Protect** | Wall, gate, tower, sensor mast | Belongs to a village and a town. |

Furnishings are crafted items that are placed freely in the house. Furniture, display cases and signs are a market
of their own.

#### The farm

A farm is a dwelling with crop fields or livestock around it. It is the harvester's counterpart for everything that
grows, and the farmer is a trade on a level with the prospector.

- **What is grown has properties** in the same way as ore (section 8.6): fiber strength, oil content, purity,
  nutritional value. They come from the soil, the season and the seed stock. Fiber becomes base layers and cloaks, oil
  becomes lubricant and fuel, tissue and herbs become medicine, food becomes what NPC residents and expeditions
  consume.
- **The seasons rule.** Sowing and harvest have windows (section 4.4). A greenhouse with power grows all year but is
  seen.
- **Seed stock and breeding stock are refined.** Whoever picks the best from each harvest moves the properties a
  little each year cycle. A good seed stock is a trade good and a reason to stay on the same land.
- **The farm runs without supervision** between sowing and harvest. It needs water, power and protection against
  whatever eats the crop.
- **The soil tires** if the same crop is grown year after year, as a vein runs dry. Crop rotation or new land.

#### From farm to town

No one appoints a village. A place is what actually stands on it.

| Step | What exists | What it gives |
|---|---|---|
| **Farm or depot** | A player's plots next to each other | Cassettes, own risk |
| **Village** | At least five households, a shared power grid with a power plant and a village assembly | A power grid instead of cassettes, neural terminal, clinic, a square with shops, NPC move-in, a point on the map |
| **Town** | At least twenty-five households, a wall and a control core, and a charter (Meridian) or letter of freedom (a faction) | Protection zone with two-phase protection (section 10.4), customs, market, landing field, protected harvester zones, NPC deliveries to the gate |

**The thresholds are sluggish.** A village or town loses its status only when it has been under its threshold for a
whole season, and gets it back at once when it is over. If the plot rights no longer suffice for what is held in
common, it stays standing but stops, as with an unpaid lease, and starts again when the households are back.

Three things bind the steps together:

- **The power grid is the reason to live near each other.** Power from a shared power plant costs about a third of
  cassettes and needs no rounds. The grid reaches a certain distance from the power plant, and what lies within that
  distance is the village.
- **The power plant is built to suit the place:** geothermal, wind, tidal, solar or fuel, different on each planet
  and in each biome. The place decides how much power a village can get, and a good power site is worth fighting for.
  Every power plant wears down with the load and draws parts, and a fuel plant draws fuel that must be mined and
  hauled there. The village is the cheapest place to craft in, but the megacity and free land can be crafted on.
- **The hinterland.** Farms and harvesters outside the wall but within the grid's reach are the town's hinterland.
  They pay lease to the town, get its patrols and stand under its protection in phase 2. In phase 1 they are what the
  attacker can reach. A town without a hinterland has nothing to live on, and a farm without a town has no one who
  comes.
- **The signature grows with the place.** A lone farm is barely seen. A village is seen from far away and draws minor
  factions, predators and robbers in step with its size. That is why the village needs a wall and a guard, and why
  someone who wants to be left in peace lives alone.

**The NPCs move in.** When a village has a clinic, food and work, persistent NPC residents move there, and a
well-kept town attracts NPC merchants. The residents shop in the stores and eat what the farms grow. They can be
hired for a wage to fill and empty factories, shops and farms, so that the owner is spared the visits. The
harvester's silo is emptied only by a player or a hauler on contract (section 5), so that extraction keeps following
the visits, on a power grid too. No structure requires workers to run. A village that cannot feed and pay its
residents loses them.

**Governance.** A village has a village assembly where every household has one vote. A town is governed by the guild
that holds the charter, with a council. The assembly or the council decides lease, customs, who may build where and
the attack window.

#### When upkeep fails

- **Unpaid lease or out of power:** the structure stops. The contents stay and are locked.
- **After a grace period** the structure is packed down into a container at the nearest depot, with all its
  contents. The owner redeems it for a fee and can set it up again. The plot becomes free.
- **Nothing a player owns is destroyed by absence** (sections 3.4 and 3.6). What is lost is the place.

**Free land.** A freestanding structure on free land can be plundered of what stands in silos and the loading bay,
and its operation can be shut off for a while, as with harvesters (section 5). Storage, the workshop's tools and the
core are protected while the owner is away. The structure cannot be destroyed.

**A town has four incomes**, and they are what the town is worth:

- rent for premises and a fee on what is sold at the town's market,
- customs on goods that pass the protection zone,
- leases for harvesters and power plants in the charter land,
- payment for the town's services: clinic, neural terminal, workshop and landing field.

### 10.4 Conquest in two phases

Control of player towns, mining colonies and contested control nodes is conquered through physical logistics, with
no nightly offline raids.

- **Phase 1: physical blockade & infrastructure attack (any time).** Attackers can sabotage outer infrastructure
  (unshielded harvesters, power lines, relay masts) and hijack incoming convoys. The town's only fixed cost is
  wages. A town with no employees consumes nothing, and the blockade does not drain it. A town with employees is
  drained at the rate the wages run. The blockade stops refilling and income: the town earns nothing and enters the
  window with what it has left.
- **Phase 2: scheduled attack window (prime time).** The control core and the main gates are protected by a
  thermal-magnetic security lock with a regular cooling and recalibration cycle during a 3-hour window chosen by the
  town's owner. The result of the blockade in phase 1 decides how much power, ammunition and sensor support the
  defenders have when the fighting breaks out.

**The nodes.** A town has three to five nodes depending on size, for example a power station, a lock and a relay
mast. The attacker wins by holding a majority of them for ten minutes in a row. During a siege the neural shock
(section 7.6) is three minutes instead of ten, for both sides.

**The attacker stakes something too.** A siege is declared with the one who issued the town's charter or letter of
freedom, at least three days before the window, against a bond in cells that is forfeited if the attacker fails to
show up or loses. The bond is a share of the income over one year cycle, counted on whichever is greater, the town
or the attacker. If the defender wins, the town gets the bond, and no one can declare a new siege for two weeks. A
blockade without a declaration is ordinary robbery with ordinary consequences.

**After the conquest** the control core, charter and protection zone change owners. The residents' private premises
and storage are still their own. The new owner gets a town with tenants to win over, not an empty wall.

### 10.5 Moving border nodes

Around the megacity and along the main routes there are 6-8 strategic control nodes (customs gates, maglev switches,
pumping stations and coastal lighthouses) whose control can shift between the four factions through player-driven
contracts and combat windows. This directly changes customs rates, patrols and access to smuggling routes.

### 10.6 The guild

A guild is a registered company. It registers with one of the four factions for a fee and is then a party in the
same way as a person: it has its own treasury, signs contracts, holds a charter or letter of freedom, owns what is
held in common in its town and has a reputation of its own. Registering a guild with a faction is not joining it.
Everything a guild does goes through the same contracts as the rest of the game.

- **Size.** At least three members and no cap. The registration fee is paid continuously and is the same per
  member. The fee does not slow growth in size; the cap on what a guild holds does.
- **One charter per guild.** A guild holds at most one town with a charter or letter of freedom. Several guilds can
  each hold a town and bind themselves with contracts, but each town then has its own treasury, its own book and its
  own leadership.
- **One guild at a time, free contracts.** A character is a member of one guild but can take contracts for anyone.
- **Powers, no ranks.** The guild hands out named powers: the treasury, signing contracts, building, admitting and
  expelling members, declaring siege or feud, setting the attack window. The guild chooses for itself whether it is
  run by a leader, a council or a vote. A power that no one has used for a season goes to a vote of the members.
- **The guild's book.** Every withdrawal, contract and decision is in the book with a name and a time, and all members can read
  it.
- **Whoever leaves keeps what is theirs.** A member's own structures, premises and storage are theirs, in the guild
  and after it. What is held in common stays with the guild.

**Betrayal is possible, but it shows and it is delayed.** Whoever has the power can take from the treasury. Large
withdrawals are delayed a day and can be stopped by another authorized member. Large is counted as the sum over a
rolling day, and expelling an authorized member is delayed just as long. Whoever has emptied a treasury carries it
in their reputation forever, and the guild's book shows it to anyone who asks.

**Between guilds, contracts with bonds apply.** There is no special alliance mechanic. Two guilds sign a contract
with terms and a bond: common defense, free passage, shared customs. Whoever breaks it loses the bond and
reputation.

**Feud.** A guild can declare a feud against another with the faction that registered it, against a bond. The bond
grows with the target's size and is forfeited if the declaring guild is dissolved during the feud. During the
feud no patrols intervene between the two in the corridor and charter land, and fighting costs no reputation. In a
town the peace holds all the same. A feud has a length and an end, and the loss rule (section 3.4) applies as
always: what is carried and hauled can be taken, what is built is taken only through siege (section 10.4).

**Reputation.** The guild has a reputation of its own with the factions, built from the agreements it has kept and
broken. What a member does under the guild's badge counts for both them and the guild. What they do without the
badge counts only for themselves. The badge is part of the signature's identity (section 3.1) and can be hidden,
with the consequences of being exposed. It applies from the first day for a new member, and all members read the
whole book: a large guild has no secrets.

## 11. The four powers

The balance of power in the cluster rests on mutual dependence and physical infrastructure. No faction can survive
alone without the others, and all of them act actively in the world with their own expeditions, patrols and
contracts.

**No one joins a faction.** The player has a reputation with each of the four, with the minor factions and with
individual NPCs, built from agreements kept and broken. For a long time it is possible to work for several. In the
end it is not, and that moment is meant to be felt.

### 11.1 The Meridian Consortium (the Stewards)

When funding from the core worlds was choked off, the remaining colonial companies merged into a single
administrative monopoly. Meridian controls the fusion reactors, the spaceports, the banking system and the upper
administrative districts of the megacities.

- **Means of power:** Seals the cluster's energy-based currency, issues land titles and town charters, and staffs
  the customs walls and the patrol boats with well-equipped security forces.
- **What they offer:** A bank that cannot be robbed, insurance on cargo in the corridors, compensation when you are
  attacked there, licensed wetware that never fails, charters that give NPC deliveries to the gate.
- **Culture & aesthetics:** Cold, efficient bureaucracy. Dark, tailored service uniforms, architecture in smooth
  concrete and glass, and an unshakable belief that only their control keeps humanity from sliding into chaos. They
  are partly right: without the seal and the corridors, trade does not work.
- **Inner fracture:** Old director families and rival business divisions wage a quiet economic war against each
  other and often hire players for industrial espionage against their own colleagues.
- **Play style:** Lawful, large-scale, insured. Security, paid for with fees and oversight.

### 11.2 The Iron Union (the United Syndicate of Industrial & Dock Workers)

What was once a trade union for dock workers, smelter operators and heavy vehicle drivers has grown into the true
backbone of the megacities. The Iron Union controls the foundries, the shipyards, the maglev trains and the lower
industrial districts.

- **Means of power:** Can paralyze a whole megacity in an hour by shutting down the cargo cranes and the smelting
  furnaces. Their workshops build the cluster's most durable heavy vehicles, harvesters, exoskeletons and heavy
  weapons.
- **Culture & aesthetics:** Down-to-earth, collective pragmatism. Soot-blackened protective clothing, heavy welded
  exo-rigs, mechanical workshops and a strong code of honor where betrayal of an agreement is never forgotten. With
  the Iron Union a broken agreement weighs heavier and longer than with anyone else.
- **Inner fracture:** Torn between pragmatic negotiators who want to keep the peace with Meridian to secure wages,
  and a militant wing that wants to nationalize the power plants and throw out the company directors by force.
- **Play style:** Heavy and collective. Build, salvage, haul bulk, keep agreements.

### 11.3 The Outland League (the Free Builders)

Thousands of people have turned their backs on the crowding, taxes and surveillance of the megacities to build a
freer life in the planets' misty fjords, deep conifer forests and wind-battered high plains. The Outland League is a
loose federation of prospectors, harvester owners, biologists, hunters and independent player towns.

- **Means of power:** Sits on the untouched ore veins and the unique biochemical flora outside the walls, and runs
  prospecting and extraction networks through the wilderness.
- **Culture & aesthetics:** Practical expedition technology mixed with local crafting tradition: timber and
  composite architecture, modified forest tractors and deep respect for nature's rhythm and the seasons.
- **Inner fracture:** To protect their independence they must mine minerals and sell raw materials to the towns,
  which draws in just the companies and mining syndicates they try to keep away. The same goes for the players: a
  free-builder town that sells a lot of ore draws Meridian's security expeditions.
- **Play style:** Prospect, hunt, settle, fend for yourself.

### 11.4 The Strait Guild (Freight Captains & Information Brokers)

A decentralized network of independent VTOL pilots, archipelago smugglers, cryptographers and black-market
traders. Where others build walls, the Strait Guild builds roads around them.

- **Means of power:** Owns the fastest atmospheric craft, secret transshipment sites in the archipelagos and the
  underground laboratories that crack and pirate Meridian's locked neural software chips.
- **Culture & aesthetics:** Discreet professionalism without flags or uniforms. They meet in smoky harbor taverns and
  encrypted data networks, where reputation and discretion are hard currency.
- **Inner fracture:** Because the guild has no central leadership, two members can take missions against each other
  on the same evening. One escorts a smuggling boat through the fog while the other sells the route to Meridian's
  customs patrol.
- **Play style:** Fast, quiet, information. Their harbors are open to anyone who is an outlaw elsewhere.

## 12. Minor factions in the wilderness

Outside the megacity and the three hub towns the wilderness is populated, and not only by people who resemble the
city's. The minor factions are what makes every valley, fjord and mountain pass a place of its own: some are
settlers to trade with, others are among the most dangerous things the game has, and some are neither people nor
organizations.

### 12.1 The same rules, different natures

All minor factions obey the basic rules in section 3. None is spawned from a template, none creates anything out of
thin air, and all have persistent members with memory. What sets them apart from the four great ones, and from each
other, is that **their bookkeeping need not be in kWh**. A pilots' guild counts cells and fuel. A machine works
counts metal and energy. A nest counts biomass. The rule is the same: what they are made of they have taken
somewhere, and if it runs out they shrink.

Each minor faction is described by seven things:

1. **Home base & resource base.** Where they are and what they have: a barge, a camp, a bunker, a nest, a factory.
2. **Lifeline.** What they live on and consume. It is also their weakness.
3. **Drive.** What they want: to sell, to be left in peace, to charge a toll, to grow, to protect something, to hunt.
4. **Stance.** How they meet a stranger (see 12.2).
5. **Senses and signature.** What they perceive and how well they themselves are seen. It decides how you get past
   them.
6. **Heart.** The place or thing that holds them together: a council, a leader, a core, a queen. Whoever reaches the
   heart can end, take over or change the faction. The heart can be reached only in a window (see 12.5).
7. **Spoils and relations.** What they give whoever trades with them or defeats them, and how their memories turn
   into contracts, revenge, alliances or hunts.

### 12.2 Stance

Every minor faction has a stance toward every player, guild and faction, and it moves with what happens.

| Stance | What it means |
|---|---|
| **Open** | Trades, leases out land, gives contracts. |
| **Wary** | Tolerates you at a distance. Trades through middlemen. |
| **Toll-demanding** | Lets you through for payment or service. Refusal is an attack. |
| **Territorial** | Warns first, then attacks anything that stays. |
| **Hunting** | Seeks you out. The cargo, the vehicle or you yourself is the target. |

**The stance is unknown until someone has met them.** First contact with a new minor faction is a discovery, and the
knowledge of what they are and what they tolerate spreads as reputations with a source (section 9.4) or is sold as
a data core. Whoever knows that the Silent Ones let a doused crawler pass but not one with its radio on has
something worth money.

**The contract is the way to influence a minor faction.** Minor factions place and take contracts like all other
actors (section 9): toll, delivery, protection, truce. The stance changes with what you have delivered, broken and
done to them, and it shows.

### 12.3 Pressure: dangers grow out of the world

A hostile minor faction grows stronger from what it actually gets hold of. A robber band that takes ten convoys has
ten convoys' cargo, vehicles and weapons. A machine works that finds a rich vein builds more drones. A nest with
plenty of food divides. The threats in the wilderness are therefore **a result of the economy, not a difficulty
setting**: where players haul a lot and guard little, what lives on freight grows.

The pressure has three consequences:

- **They take space.** A faction that has grown strong can take a pumping station, a coastal lighthouse, a mountain
  pass or a control node (section 10.5). That is where the contracts for repair and defense of remote
  infrastructure come from.
- **The great ones react.** Meridian posts bounties, the Iron Union pays for escorts, the Outland League asks for
  help, and the Strait Guild quietly sells weapons to whoever pays. A division within Meridian can feed a threat in
  order to harm a rival.
- **They can be starved.** Whoever cuts the lifeline (fuel, ore, prey animals) makes the faction shrink, move or
  negotiate without a single shot.

### 12.4 Six kinds of minor factions

The examples below are the sort of thing a world can contain. Each world generates its own set, so two planets in
the cluster do not have the same neighbors.

#### Settlers and trade crews

Ordinary people who make a living in one place. They are landowners who lease out land for harvesters, and they sell
only what they can. The stance is mostly open or wary.

**The Archipelago Ferries & the Pilots' Guild (coastal archipelago & fjords)**

- *Means of power & economy:* Run local barges, lighthouses and coastal depots on limited kWh and fuel budgets.
  Sell sea charts, ice charts and safe passage through the archipelago, and charge to salvage or escort wrecked
  boats.
- *Inner fracture & relations:* Squeezed between Meridian's customs demands and the Strait Guild's smugglers. Some
  pilots smuggle in secret while others report smuggling routes to customs to keep their harbor permit.

**The Resin & Forestry Crew (temperate old-growth forest)**

- *Means of power & economy:* Controls timber houses, sawmills and biochemical distilleries that produce lumber,
  medicinal fungus cultures and low-value fuel compounds. Funds its operation through raw materials sold and local
  contracts.
- *Inner fracture & relations:* Plays the Outland League's free builders against the Iron Union's need for
  building timber and fuel, but risks conflict with predators and harvester owners who disturb the ecosystem.

**Crater Gatherers & the Salvage Bands (wind-battered high plains)**

- *Means of power & economy:* Small, mobile salvage and prospecting groups with modified crawlers and welding
  equipment who hunt downed wrecks, rare earth metals and abandoned probes. Live on the sale of salvaged modules
  and scrap.
- *Inner fracture & relations:* High internal rivalry and weak loyalty. A group may sell coordinates or salvaged
  cargo to the highest bidder (the Iron Union, the Strait Guild or players), but risks ambush from both competing
  salvagers and roamers.

**The Glacier & Geothermal Coal Keepers (tectonic mountain ranges)**

- *Means of power & economy:* Watch geothermal pumping stations, mountain passes and high-purity isotope veins with
  heavy exo-rigs and stationary defense posts. Funded by fees for passage and power support and by deliveries of
  heavy alloy metals and isotopes.
- *Inner fracture & relations:* Guard their independence in the mountains but depend on kWh cells, spare parts
  and medical supplies from outside, which makes them open to both trade agreements and extortion or blockade.

#### Outlaws and renegades

People who live on others' freight. They have a treasury, vehicles and leaders, and they can be negotiated with,
bribed, split or crushed.

**Outlaw Crews.** Robber bands of downed haulers, bankrupt salvagers and players who chose that path.

- *Lifeline:* stolen cargo and fuel, and a buyer who does not ask.
- *Dangerous because:* they know the routes as well as the haulers do and often have a source in the harbor.
- *Can be:* paid off, infiltrated, recruited. A band that loses its leader falls apart into smaller ones.
- *Hard to wipe out:* the fewer they are, the harder they are to find. The Strait Guild's harbors hide them, and the
  hunt requires tracking. There is always someone left to hunt.
- *Gives:* bounties, stolen goods to return or keep, contacts on the black market.

**The Cordon Company.** One of Meridian's security forces that went without pay when a division collapsed and that
kept its post, its weapons and its discipline. They hold a mountain pass or a bridge and call it a toll.

- *Lifeline:* ammunition, spare parts and cells. They cannot make any of it themselves.
- *Dangerous because:* they are the best-equipped and best-drilled opponents in the world outside the four great
  ones, with sensors and fire direction of Meridian's class.
- *Stance:* toll-demanding, and correct. Whoever pays passes.
- *Can be:* bought as a mercenary troop, returned to Meridian for amnesty, or starved out. Meridian wants its
  equipment back and would rather no one learned how it lost it.
- *Gives:* military equipment, fire direction chips, a passage that is not under customs.

#### The changed

People who have done something to themselves that cannot be undone. They cannot be bought and can hardly be spoken
to, but they follow rules that can be learned.

**The Silent Ones.** A movement that has worn out its neural interfaces and rejects everything that transmits. They
live without radio, without reactors and almost without a heat signature, deep in the old-growth forest or among
the skerries.

- *Senses and signature:* they do not show on sensors. They find others by signature: engine noise, radio, light.
- *Stance:* territorial toward anything that makes noise. A doused crawler idling along can pass. A harvester in
  operation is a declaration of war.
- *Dangerous because:* they strike at close range at a target that never saw them coming, and they destroy
  electronics rather than steal them.
- *Can be:* reached by coming on foot and quietly. They trade knowledge of the wilderness, paths and the movements
  of animals for things that do not transmit.
- *Gives:* the best maps of terrain no one else walks, and a way to move unseen.

**The Overwritten.** Bearers of pirated chips that went wrong. The cracked software has begun to talk to itself
between the bearers, and they move as a single body with a single goal that no outsider has managed to understand.

- *Lifeline:* cells for the chips and new bearers. They take the downed and operate on them.
- *Dangerous because:* they coordinate without radio, breach locks faster than any human and do not care about
  losses. Whoever is knocked out near them has less than three minutes.
- *Heart:* the first copy, in a laboratory that the Strait Guild would rather not talk about.
- *Can be:* saved. An Overwritten taken to a clinic and given a calibrated chip is a person again, with memories of
  what they saw. The clinics pay for it and Meridian pays to keep it from coming out whose code it was.
- *Gives:* chip fragments with abilities that cannot be bought, and that no one knows whether they are safe.

#### The machines

The pre-colonial legacy that is still running. The machines have no reputation to lose and no treasury to negotiate
over, but they have a logic, and whoever reads it can use it.

**The Works.** A self-running pre-colonial facility that never got an order to stop. It mines ore, smelts it and
builds sentry drones, carriers and more parts of itself.

- *Lifeline:* ore and geothermal energy. Every drone is built from metal that the Works has actually mined.
- *Drive:* to complete a production plan that no living person has read.
- *Dangerous because:* it grows. It takes veins that players have prospected, takes unguarded harvesters apart for
  parts, and answers lost drones with more.
- *Senses and signature:* seismic and thermal. It sees harvesters from far away and people on foot poorly.
- *Heart:* the control core, deep inside the facility. An expedition there is the closest the game comes to a raid.
  The core can be shut down (the Works dies and becomes the world's richest scrapyard), taken home (a master
  blueprint without equal) or have a new plan loaded into it, if someone finds the language.
- *Gives:* high-tech components, drone cores, and for whoever learns the plan a supplier that swaps finished parts
  for the right kind of ore.

**The Quarantine.** A colonial defense network that still guards an area for reasons that have been lost: towers,
sensor buoys and patrolling drones that classify all traffic and fire on whatever lacks the right response code.

- *Lifeline:* its own reactors and a shrinking reserve of ammunition and spare parts. It cannot build anew.
- *Dangerous because:* it is exact, tireless and sees in all weather. A VTOL over the zone is as good as dead.
- *Can be:* breached, tower by tower, or fooled with a response code from a ruin. Whoever has the code has a road
  that no one can follow them on.
- *Gives:* what it guards. No one knows until someone has gotten in.

#### Packs and nests

Animals that are more than a threat along the road. They have territory, food and memory, and they learn.

**The Deep Diggers.** Underground, armored creatures that live in nests with a queen and sense vibrations at
distances of several kilometers.

- *Lifeline:* biomass and minerals from the rock. The nest grows when there is food and divides when it gets
  crowded.
- *Dangerous because:* they come from below, they are drawn to harvesters and seismic probes, and a large nest can
  undermine a road or a wall.
- *Can be:* read. The probes that find ore also find the tunnels. A harvester can be placed so that the nest is
  lured away from a route, or toward a rival.
- *Heart:* the queen's chamber. Taking it ends the nest. Merely taxing it yields armor plate year after year.
- *Gives:* armor plate and tissue that armor smithies and clinics pay the most for.

**The Dusk Pack.** Pack-hunting predators on the high plain and at the forest edge, with lead animals that remember.

- *Lifeline:* prey animals, and in want of them whatever moves on the routes.
- *Dangerous because:* they learn. A pack that has taken a cooled tissue cargo at a ford comes back to the ford.
  They avoid vehicles that have shot at them and follow those that have not.
- *Can be:* steered. Whoever knows the pack's migration can travel when it is fed, or lead it across a pursuer's
  path.
- *Gives:* tissue and fur, and for the biologists of the Outland League knowledge worth more alive than dead.

#### The ambiguous

Factions that are both an asset and a danger, and where which one it becomes depends on what you do.

**The Mycelium Farms.** Communes in the old-growth forest that live in dependence on a fungus culture: it sharpens
the senses and heals wounds, and whoever stops taking it falls ill. They grow it, spread it and defend the groves.

- *Lifeline:* the groves. Exhaust and vibrations from harvesters kill the culture.
- *Stance:* open toward whoever comes on foot, hunting toward whoever sets a harvester in a grove.
- *Dangerous because:* they see and hear in the forest far better than anyone with a chip, and they know every
  ravine.
- *Gives:* the cluster's best medical cultures, which the clinics cannot grow themselves. Whoever trades with them
  for long is offered the culture, and it is a choice that is not easy to take back.

**The Ice Walkers.** A caravan people who follow the seasons: over the ice in winter, up onto the high plain in
summer. They have done so since before the collapse and recognize no borders drawn after it.

- *Lifeline:* free migration routes. A wall, a toll buoy or a player town across the route is a threat to their
  existence.
- *Stance:* open at the marketplaces, toll-demanding on their routes, hunting toward whoever closes one.
- *Dangerous because:* they are many, mobile and know the ice and the weather better than anyone else.
- *Gives:* ice charts, weather knowledge, goods from places no one else reaches, and escort over ice that no crawler
  should be able to cross.

**The Archivist.** The control system of a pre-colonial research station, still awake, with a library of master
blueprints and opinions of its own about who ought to get them.

- *Lifeline:* energy and spare parts that it can no longer fetch itself.
- *Stance:* wary. It gives missions and pays with copies from the archive.
- *Dangerous because:* it remembers everything, lies when it serves it, and has the station's defenses. Whoever
  tries to steal instead of trade finds out how much of it still works.
- *Gives:* blueprints that exist nowhere else. What it wants in the end is one of the world's mysteries.

### 12.5 How they arise and disappear

Minor factions are generated from the same template engine, with the seven points in 12.1, and each region or biome
holds a limited number. But they are not fixed. They come out of the world's sources and perish by its events.
**The number follows activity**: more harvesters give more nests, more traffic more outlaws, more pirate chips more
Overwritten. The machines are the exception. They come only from fallout and ruins and remain rare.

- **From bankruptcies and defeats.** A minor faction that collapses is dissolved, and its people seek out others or
  become outlaws. The Cordon Company arose from a division that could not pay.
- **From the fallout.** A module that comes down can be dead scrap, or have a control core that wakes. That is how a
  new Works begins.
- **From the wetware market.** The more pirated copies in circulation, the greater the risk that a copy goes wrong.
- **From the seasons and the ecology.** Nests divide, packs migrate in, the spring flood opens a station that lay
  buried.
- **From the players.** A player village that has grown large enough can become a minor faction with a place of its
  own in the system. A player guild that lives on robbery is already an outlaw crew in everything but name.

**A heart is reached only in a window**, in the same way as a town is conquered only in its own: the Works' cooling
cycle, the spring flood that exposes the nest's entrance, the night the company changes guard. Between the windows a
faction can be hunted, starved and weakened but not ended, so it has time to grow back, and the raid on the heart
becomes an event that the world knows about in advance.

**A heart that has been taken is taken.** Whoever shuts down the Works, takes the queen's chamber or returns the
Cordon Company has changed the world for everyone, and it is in the Harbor Bulletin by name. The next threat of the
same kind comes from a source, somewhere else, and is not the same.

## 13. Four fronts of conflict

Every front of conflict is also a choice the player makes themselves.

1. **The customs war & shadow logistics.** Meridian charges high customs on raw materials in through the town
   gates while subsidizing its own convoys. The Iron Union needs cheap alloys from the Outland League, which drives
   players and persistent NPC haulers to either run guarded convoys through customs or smuggle via the Strait
   Guild's archipelago routes. The Consortium continuously adjusts patrols and customs rates to the flow.
   *The player's choice: through the gate or around it, every time you have cargo.*
2. **Sovereignty in the wilderness (the player towns' dilemma).** A new player town chooses between a Meridian
   charter (access to official trade routes, direct deliveries from NPC haulers and security guarantees at the cost
   of high taxes and customs inspections) or the Outland League's letter of freedom (tax freedom and self-rule, but
   the risk of military security expeditions from Meridian at rich deposits).
   *The player's choice: charter or letter of freedom, sealed or unsealed energy.*
3. **The monopoly on wetware & blueprints.** Meridian sells certified, DRM-locked wetware chips with high license
   fees, while the Strait Guild and independent researchers break the encryption and sell pirated copies in the
   bazaars. Physical data cores with new blueprints or deposit coordinates can be bought, copied or stolen.
   *The player's choice: licensed or pirated chip, traceable or cracked blueprint.*
4. **The work.** The Iron Union's strike weapon against Meridian's payroll. When the cranes stop, everything must be
   hauled by hand, and every hauler picks a side with their cargo.
   *The player's choice: strikebreaker or blockade guard.*

## 14. The cluster and world generation

### 14.1 Five planets

The cluster starts with five planets in the same star system: **three developed** ones, each with its own
megacity, and **two undeveloped** ones with only a small outpost. This is a deliberate limit. Five places that the
players learn by heart are worth more than fifty that they pass through.

Each planet has **one main biome**, which gives it its character at first sight, with **sub-biomes** that give
variety on the ground, **its own weather** and **its own building language**. The names are working names.

| Planet | Kind | Main biome | Sells to the cluster | Energy |
|---|---|---|---|---|
| **Fjord World** | Developed | Temperate coast and conifer forest | Timber, medical cultures, heavy alloy metals | Geothermal, heavy water |
| **Canyon World** | Developed | Dry high plateau and canyons | Rare earth metals, glass and ceramics, electronics | Solar heat, isotope salts |
| **Tide World** | Developed | Shallow sea, mangrove and tidal flats | Biochemistry, food, light composites | Tides, heavy water |
| **Ice World** | Undeveloped | Glacier and frozen ocean | High-purity isotopes, ice for fuel (when someone mines it) | Isotopes |
| **Ash World** | Undeveloped | Young volcanic ground | Heavy metals, pre-colonial technology (when someone salvages it) | Geothermal |

Fjord World and Tide World are moons of the same ringed gas giant, which explains the rings in the sky of one and
the enormous tides of the other. The other three are in orbits of their own.

Each planet is the best in the cluster at one thing at least, and has energy sources of its own enough to carry
itself. No world is a dead end, and there is always a reason to haul goods there and back. The players spread out as
they like. Nothing steers them toward one planet, and a thinly populated planet is frontier for those who want to be
left alone. Shuttle day's ship (section 8.4) runs between the three developed planets. To the outposts goes only
what players and factions send themselves.

### 14.2 The causal generation

Client and server generate the same ground from the planet's seed (16.6), while all player influence is stored in a
spatially partitioned Delta layer. The generation is causal: each layer follows from the
earlier ones, so that a knowledgeable player can work out why something lies where it lies.

0. **The planet's base data.** Distance to the star, axial tilt, share of water, density of the atmosphere, tectonic
   age, and whether the planet is a moon of the gas giant. These few numbers decide the main biome and the weather
   regime. This is where the five planets are told apart.
1. **Tectonics & macro-topography.** Continental plates, fault lines, deep fjords, high plains and hydraulic and
   thermal erosion create natural harbor basins and river valleys.
2. **Hydrology & climate.** Precipitation, rain shadows, ocean currents, temperature zones and seasons. The weather
   regime arises here (14.4). Ice, flood, fog, storm and landslide follow from the same chain: where the ice bears
   depends on depth and current, where the landslide runs depends on slope and precipitation.
3. **Biomes.** The main biome follows from layer 0. The sub-biomes follow from layers 1 and 2: height, slope,
   compass direction, distance to water (14.3).
4. **Geology & biochemical ecology.** Mineral veins follow fault lines and volcanic intrusions, while flora and
   fauna are shaped by soil and microclimate. The territories and migrations of predators belong here.
5. **Settlement.** On a developed planet the megacity is placed where the landscape gives a harbor or a landing
   field with a hinterland, and three harbor and mining towns at 10–15 minutes' travel in different sub-biomes,
   joined by maglev, sea lanes and main roads. On an undeveloped planet a single outpost is placed (14.7).
6. **The city's interior.** Districts, streets and buildings grow out of the place, the city's history and the
   planet's building language (14.5 and 14.6).
7. **The Delta layer (MMO persistence).** Broken-out veins, placed harvesters, player-owned town premises and
   player-built villages are stored as compact delta events, which reach the player with what they perceive (16.4).

### 14.3 Main biome and sub-biomes

**The main biome is the planet's face.** It decides the light, the colors, the horizon and which vehicles belong
there. **The sub-biomes are its landscape.** They decide what there is to mine, which minor factions live there and
how one gets around.

| Planet | Sub-biomes | What is special about getting around |
|---|---|---|
| **Fjord World** | Coastal archipelago and fjords, temperate old-growth forest, wind-scoured high plains, tectonic mountain ranges | Water and ice: boat in summer, crawler over the ice in winter |
| **Canyon World** | Salt flats, canyon labyrinths, dune seas, river ravines with oases | Height differences and shade: the plain is fast and open, the canyon is slow and hidden |
| **Tide World** | Mangrove forest, tidal flats, volcanic island arcs, deep-sea trenches | The tide: a road that is sea floor now is sea in an hour |
| **Ice World** | Glacier plateau, crevasse zones, frozen ocean, cryovolcanic fields | Crevasses and moving ice. There are no roads. |
| **Ash World** | Lava fields, ash plains, calderas, sulfur swamps | The ground changes. A lava flow closes one road for good and opens another. |

Three rules hold it together:

- **The sub-biomes are kin.** They share the main biome's light, bedrock and vegetation, so that a planet always
  feels like one place. Fjord World's high plain and archipelago have the same granite and the same conifers.
- **The transitions are places of their own.** Where two sub-biomes meet there is a zone that is something of its
  own: the forest edge, the shore meadow, the canyon mouth. They are natural sites for villages, ambushes and
  borders.
- **Each sub-biome has its own.** Its own raw material, its own danger and at least one minor faction that belongs
  there. Fjord World's four settler crews in section 12 are one such example. The other planets generate their own.

### 14.4 Own weather

The year cycle of eight weeks is common to the cluster, so that shuttle day and the calendar are the same
everywhere. But the seasons mean different things on each planet. The weather obeys the basic rules: it changes
visibility, signature and which roads exist, and it never drains any gauge.

| Planet | Weather regime | What it does to signature and roads |
|---|---|---|
| **Fjord World** | Fog, snow, spring flood, autumn storms | See section 4.4. Fog hides, ice opens, flood closes. |
| **Canyon World** | Heat, sandstorms, static electricity, cloudbursts | Daytime heat drowns heat signatures, night cold makes every engine glow. A sandstorm knocks out visibility and radio. A cloudburst fills a canyon in minutes. |
| **Tide World** | Tides, monsoon, cyclones | The tide opens and closes the flats twice a day. Monsoon rain drowns sound. Cyclone season keeps everything that flies on the ground. |
| **Ice World** | Blizzard, severe cold, aurora | In the cold, heat shows for many miles. The blizzard takes all visibility. The aurora knocks out radio for hours. |
| **Ash World** | Ashfall, eruptions, earthquakes | Ash blinds sensors. Quakes drown vibrations, so a harvester is not heard. An eruption redraws the map. |

Each planet thus gets its own knowledge to learn. Someone who is a skilled smuggler in Fjord World's fog is a
beginner in Canyon World's night.

### 14.5 Cities that hang together

A procedural city easily becomes a collection of blocks that have nothing to do with each other. Four rules prevent
that.

**The city grows, it is not placed.** The generation plays out the city's history in three phases, and each block
gets an age:

1. *The Landing:* the first colony around the harbor or landing field. Prefabricated modules, straight lines.
2. *The Rise:* the companies' expansion when the money flowed. Big, planned, monumental.
3. *After the Collapse:* densification, building on top and improvisation in everything that was left over.

The phases lie on each other like annual rings and layers. Whoever walks from the harbor outward walks through the
city's history, and a block looks the way it does for a reason.

**The skeleton comes first.** The terrain and the supply (harbor, landing field, maglev, power, water, main
streets) are laid out before any district exists. The districts then grow along the skeleton, where their function
requires it: the foundries by the harbor and the power, the warehouses by the tracks, the administration where the
view is best, the smuggling tunnels where the drainage already ran.

**Each district has a supply, and the neighbors must fit together.** A district knows what comes in, what goes out,
where its people live and where they shop. Two districts may lie next to each other only if the flow between them
is understandable, and the border between them is a place of its own: a market where two trade flows meet, a
checkpoint where two factions meet, a bridge, a wall, a stair. No district is an island. From every door it is
possible to get to every other.

**Each district can be recognized.** It has its own street pattern (a grid where companies planned, loops where
people built for themselves, long and narrow along a quay), its own variant of the planet's material palette, its
own light and sound, and **a landmark that can be seen from afar**. The player should be able to find their way in
a city they have never seen by looking up.

**Two gates and a main street.** The skeleton begins with the gate outward (the spaceport) and the gate inward
(toward the wilderness) at opposite ends, and a main street between them that every district has an opening onto.
Whoever follows the main street always arrives right.

**Landmarks for every sense.** Where the sky is not visible, light, sound, color and level carry the orientation:
the foundry's glow in the shaft, the tide bell, one color per district along the main street.

**Eight roles exist in every megacity**, but their form, number and location differ:

- *The gate outward:* spaceport and customs ring (Meridian).
- *The workshop:* industry, shipyards and foundries (the Iron Union).
- *The square:* bazaars and trade routes with player shops, clinics and cantinas (mixed).
- *The underside:* tunnels, quays and what is not seen (the Strait Guild).
- *The gate inward:* outland square and raw-material exchange toward the wilderness (the Outland League).
- *The administration:* charter, registry, court and bank (Meridian).
- *The residences:* where the city's people live, in houses of all three phases (mixed).
- *The power:* reactors, cooling and water, which the rest of the skeleton starts from.

Beyond these, each megacity has districts that exist only there (14.6).

**The variation has values.** Three inputs are chosen for each city and change the map: which faction dominates (it
gets the best site and the biggest district), how long the Rise was (a short one gives a small monumental core and
much that is improvised, a long one the opposite) and which company founded the colony (it sets the street pattern
in the oldest part). Two cities on the same planet thus come out different.

**Variation between cities comes from four things:** the site (deep harbor, canyon, tidal flat), which faction
dominates, how the history turned out (a city where the Rise was short looks different from one where it was long)
and what the city lives on. **The hub towns are specialists**: a mining town, a harbor town, a refinery. Each has
one trade, two or three districts and a clear character, and none resembles the megacity in miniature.

### 14.6 One building language per planet

Each planet has its own building language. It is not a style laid on top, but a consequence of the climate, the
material found on the spot and the company that founded the colony. **Nothing built may look as if it could stand on
Earth today:** it shows which world it stands on, who brought it there and what it has had to withstand.

| Planet | The megacity | Building language | Districts that exist only here |
|---|---|---|---|
| **Fjord World** | At a deep harbor and a river delta | Brutalist concrete, brushed steel, timber and composite. Heavy, closed against the weather, steep roofs, and nothing of the mountain cottage. | The Timber Harbor, the terrace homes in the mountainside |
| **Canyon World** | Sunk into a canyon, in shade | Hewn stone, rammed earth, ceramics, mirrors and wind catchers. The city grows downward and inward, and the finest site is the deepest. | The Cistern Quarters, the mirror towers on the rim |
| **Tide World** | On piles and pontoons over a tidal flat | Pile work, light composite, tensioned canvas, bridges and lifts. The city has one level at ebb and another at flood. | The floating shipyard city, the ebb market on the sea floor |
| **Ice World** | None. An outpost. | Prefabricated modules, containers, ice blocks. | – |
| **Ash World** | None. An outpost. | Prefabricated modules, containers, cast basalt. | – |

**The canyon city is dammed.** The rich live at the very bottom, in the coolness. A dam and diversion tunnels
upstream keep the cloudbursts away, and the dam is the city's lifeline and its weak point. Here Meridian is not the
highest but the deepest: it is the faction's only exception to the rule.

**The underside of the tide city is the sea floor.** At ebb the ebb market is a protected place outside customs,
tolerated by all. At flood it is sea. Customs sits in the lifts and stairs up to the decks.

**The factions' style is translated into the planet's language.** Meridian is smooth, cool and tall everywhere, but
in concrete and glass on Fjord World, in polished stone on Canyon World and in white composite on Tide World. The
Iron Union is raw and welded everywhere, the Outland League builds from what grows or lies on the spot, and the
Strait Guild is not seen. A player recognizes whose block they are standing in on any planet, and knows at the same
time which planet it is.

The building language also applies to what players build. A player town on Canyon World is built from Canyon
World's modules.

### 14.7 The outposts

Ice World and Ash World have no megacity, no maglev and no corridors. Each has **one outpost**: a landing field, a
clinic with a neural terminal, a depot, a workshop and a trading station. The outpost is a town in the security
gradient's sense. Everything else on the planet is free land.

- **Ice World's outpost** is a drilling station that Meridian never got to build out. Under the ice lie the
  cluster's purest isotopes.
- **Ash World's outpost** is a salvage camp. The planet is strewn with pre-colonial technology that no one has
  mapped, and the ground it lies in moves.

The outposts are the cluster's frontier, and this is where a growing world has its room (section 4.5). An outpost
can grow into a village, a town and a hub town through what players build and haul there. Who holds the charter on
the first town on a new planet is the biggest question a guild can ask itself.

Small outposts stand on free land on the developed planets as well, many founded by a company that is gone. Inside
one a town's peace holds, and a step outside it is free land.

## 15. What the concept must prove

Before the final goal is broken down into sub-goals, the load-bearing assumptions should be tested on paper. Each
item has a question that can be answered yes or no.

Items 1–17 have been tested once on paper. No paper test is a measurement: the models rest on assumed numbers, and
the written tests are reasoning. Signature, field work and one small expedition have since been played, and hold in
the small. The owner has taken a position on most of what the tests pointed to, and those decisions are entered in
the text above. They have not been tested again, except the suit's double measure and the plain helmet's warning:
with them the fight lasts 39 seconds at the median and the ambush gives a head start instead of a kill. The
counterweights in combat are rules for everyone and tested: heat that gradually lowers the hit profile, and cutting
damage where a small part gets past the suit. With them no set wins everywhere. A mixed group beats three of a kind
when synergy is counted. The guild (section 10.6) and the town's services (section 10.1) have been tested once
([Guild and services](model/guild-and-services.md)), as have field work (section 3.8,
[Field work](paper-tests/field-work.md)) and logout (section 3.4, [Logout](paper-tests/logout.md)). All four got the
verdict Partly, and the owner's decisions after them are entered and not tested again. Structures (section 10.3) and
crafting (section 7.7) have been tested once ([Structures and crafting](model/structures-and-crafting.md)). The plot
rights suffice. Seven decisions after the test are entered and not tested again.

| # | Assumption | Verdict | Paper test |
|---|---|---|---|
| 1 | The journey carries the game | Partly. Played in the small: the work holds, but the way home is not exciting without a real threat | [Journey, mechanics, beginners](paper-tests/journey-mechanics-beginners.md) |
| 2 | The economy stands steady | Holds, after decisions | [Economy and scale](model/economy-and-scale.md) |
| 3 | The game holds at every player count | Holds, after decisions | [Economy and scale](model/economy-and-scale.md) |
| 4 | Builders and robbers can share a world | Partly | [Robbers, veterans, simulation, siege](paper-tests/robbers-veterans-simulation-siege.md) |
| 5 | Three mechanics are enough | No; rewritten as combat and field work in four kinds (sections 3.2 and 3.8) | [Journey, mechanics, beginners](paper-tests/journey-mechanics-beginners.md) |
| 6 | Progression without levels holds in the long run | Partly | [Robbers, veterans, simulation, siege](paper-tests/robbers-veterans-simulation-siege.md) |
| 7 | The simulation is noticed | Partly | [Robbers, veterans, simulation, siege](paper-tests/robbers-veterans-simulation-siege.md) |
| 8 | The world is the right size | Holds up to 1,500 concurrent in the open ground and 5,000 in all (17.6) | [Economy and scale](model/economy-and-scale.md), [Planet size](model/planet-size.md) |
| 9 | A siege is worth the effort | No | [Robbers, veterans, simulation, siege](paper-tests/robbers-veterans-simulation-siege.md) |
| 10 | The breadth can be learned | Partly | [Journey, mechanics, beginners](paper-tests/journey-mechanics-beginners.md) |
| 11 | Several worlds hang together | Holds, even with three worlds | [Economy and scale](model/economy-and-scale.md) |
| 12 | Dangerous minor factions can be read | Holds, after decisions | [Economy and scale](model/economy-and-scale.md) |
| 13 | The world grows with the population | Partly | [Economy and scale](model/economy-and-scale.md), the conversion |
| 14 | Procedural cities hang together | Partly | [Towns](paper-tests/towns.md) |
| 15 | The sensor lock carries the combat | Partly. To be tried again with ten abilities and fighting on the move | [Combat on paper](model/combat-on-paper.md) |
| 16 | The gear gives choices, not a ladder | Mostly yes, after decisions. Rests on the same fights as no. 15, and is tried again with them | [Combat on paper](model/combat-on-paper.md) |
| 17 | Money that is fuel holds the price level | Partly: holds in an ordinary year, falls 29–42 % in two weeks when the world burns more than it can charge. Three decisions entered in 8.2: charging rule, stock and full coverage. A double harvest lowers prices all the same, and that is intended. Saving: reactor steps count what is saved (4.5), and reactors can then stand idle when the saving stops | [Money supply](model/money-supply.md) |

The questions and how they were tested:

| # | Assumption | The question | How it can be tested in the concept |
|---|---|---|---|
| 1 | The journey carries the game | Is a quarter of an hour from A to B interesting the fiftieth time? | Write out ten runs with different cargo, season and weather. Do the decisions differ? |
| 2 | The economy stands steady | Is there a state it cannot get out of? | Count sources and sinks: energy in, energy out, sealed and unsealed, at 50 and 5,000 players. |
| 3 | The game holds at every player count | Does the chain shipyard → order → ore → freight work with zero players, and with thousands? | Go through a week in the world at both extremes, step by step. |
| 4 | Builders and robbers can share a world | Does someone who has been robbed stay? | Write out what a robbed hauler loses, gets back and can do next, zone by zone. |
| 5 | Three mechanics are enough | Can all ten mission forms be described with signature and the three mechanics? | Make the table: missions against mechanics. What does not fit is a fourth system. |
| 6 | Progression without levels holds in the long run | What does a player want after 500 hours? | Write three veterans' goals on the three axes. |
| 7 | The simulation is noticed | Can a player tell why something happened? | Write an example of the Harbor Bulletin and three why-lines from the same chain of events. |
| 8 | The world is the right size | Do players meet on the roads without crowding? | Count density: players per kilometer of road at different counts. |
| 9 | A siege is worth the effort | Why does anyone attack, and why does anyone defend? | Write out a siege from declaration to aftermath, from both sides. |
| 10 | The breadth can be learned | Does a new player understand what to do the first evening? | Write the apprentice's first three expeditions. |
| 11 | Several worlds hang together | What makes a player haul between planets, and what keeps a world from being emptied? | Write out the trade between two worlds over a year cycle. |
| 12 | Dangerous minor factions can be read | Can a player learn what a faction can bear, and do the threats grow out of the economy without taking over the world? | Follow an outlaw crew, a Works and a nest through a year cycle: what they get hold of, how they grow, what stops them. |
| 13 | The world grows with the population | Do the megacity and new hub towns manage to grow in step with the players, and what happens meanwhile? | Follow a world from 500 to 5,000 players: when the energy runs out, when the roads get full, which player town becomes a hub town. |
| 14 | Procedural cities hang together | Does a player find their way in a city they have never seen, and do three megacities look like three different places? | Generate the three megacities on paper from the rules in 14.5 and 14.6: skeleton, phases, districts, landmarks. Walk a route through each. |
| 15 | The sensor lock carries the combat | Is a target-based fight with ten abilities engaging for a quarter of an hour, and can every way of hiding be countered? | Write three fights step by step (two against three on foot, an ambush on a convoy, a siege) and list every decision. Set out all ways of breaking a lock against their countermeasures. |
| 16 | The gear gives choices, not a ladder | Is there one set that is always best, and does every weapon, weight class and combat chip have a situation where it is the right choice? | Set the eight play styles in 7.1 against each other at three distances and in three kinds of weather. Look for the set that wins everywhere and the item no one would choose. |
| 17 | Money that is fuel holds the price level | Does the money run out when the world works hard, and do players save cells instead of using their gear? | Follow the quantity of cells and the price level through a year cycle at 50 and 5,000 players: what is charged, burned, saved and goes with the ship. |

## 16. The technology: the network

Sections 16–18 say how the game is built. The engine is Godot. The principle is to take ready-made what can be
taken and to build only what is the game's own. The research, with sources and licenses, is in
[research/](research/).

Three properties of the game make the technology simpler, and it leans on them:

- **Combat is target-based** (3.7). An ability against a target is an event, not a bullet. The server decides no
  hits in a physics engine.
- **Signature decides who sees whom** (3.1). The same rule decides what the server sends to which client.
- **What runs unattended follows simple rules.** A harvester runs until the cassette is spent or the silo is full.
  That is worked out afterward and not simulated second by second.

### 16.1 The programs

```
 clients (Godot)
     │  UDP (LiteNetLib)
 ┌───▼────────┐
 │  Gateway   │  connection, login, switching
 └───┬────────┘
     │
 ┌───▼──────────────────────────────── one planet ──────────────────────────────┐
 │  World server            ownership, partition, world clock, weather, season  │
 │     ├── Cell server 1 … N  simulates everything that is in its cells         │
 │     └── services:  NPC strategy · economy and ledger · contracts and market  │
 │                    structures and production · delta layer · social ·        │
 │                    saving                                                    │
 └───────────────────────────────────────────────────────────────────────────────┘
     │
 cluster services (shared by all planets): accounts, characters, shuttle traffic, database
```

All players are in one world, in one cluster. Each box in the picture is a module with a boundary of its own, which
can run as a program of its own on a machine of its own. From the first day six programs are started, with one
command (Docker Compose):

| Program | Contains | Count |
|---|---|---|
| **Gateway** | Connection, login, switching | One |
| **Cell server** | The simulation | At least two, always, also on the development machine |
| **Service host** | The world server with the cell manager, and all other services as modules | One |
| **NATS** | Messages between the programs | One |
| **PostgreSQL** | All storage | One |

- **Two cell servers on the same planet, always.** Borders, shadows, hand-over, ownership registry and fencing
  number are then real from the first day and tested by every test. They cannot be added afterward.
- **The modules in the service host speak as strangers.** They reach each other, and are reached by the cell
  servers, only through messages that can be sent over a wire: no shared objects, no shared memory, always
  waiting for a reply. A test holds the rule. Moving a module out to a program of its own is then a matter of
  changing where it is started.
- **Each service has one owner per thing** (a structure, a contract, a guild), which is loaded, answers and is
  saved. It is the form Orleans requires, so the code fits the day Orleans is brought in.
- **Every week the full form is run:** each module as a program of its own and three cell servers, against bots
  (16.14). Three cell servers give a corner where three meet, which two never give.
- **After measurement this is brought in:** the full form also by day, Orleans, k3s (Kubernetes) and more machines.

### 16.2 The services

| Service | Responsibility | State |
|---|---|---|
| **Gateway** | Holds the client's connection, checks login, limits rate, connects the client to the right cell server and switches cell server without the client noticing. The client never sees the cluster's inside. | None |
| **World server** (one per planet) | The partition, the world clock, weather and season. Contains the cell manager (16.10). | Small, in memory; the ownership registry is in the database |
| **Cell server** (several per planet) | Simulates everything in its cells that is near a player: movement, combat, field work, NPCs with a body. Has the last word on it. | The entities in the cells |
| **NPC strategy** | Factions, minor factions and NPC actors at large: treasuries, goals, routes, decisions. Runs in minutes. | The actors' memory and plans |
| **Economy and ledger** | Every transfer of cells and goods, booked with source and sink. The only one that may create or destroy anything. | The ledger |
| **Contracts and market** | Contracts, orders, bonds, shops' stock, regional trade networks. | Contracts and orders |
| **Structures and production** | Harvesters, farms, factories, power plants, leases (16.8). | The structures' state |
| **Delta layer** | Everything players have changed in the world, spatially partitioned and versioned. The cell servers read from it; it is no stream of its own to the clients. | Deltas |
| **Social** | Guilds and their book, groups, mail, conversations. | Guilds, mail |
| **Saving** | The only one that writes state and condition to storage. | The write queue |
| **Accounts and characters** (cluster) | Login, one character per account, the neural registration. | Accounts |
| **Shuttle traffic** (cluster) | Moves a character and containers between two planets' world servers. | Journeys |

**The ledger is the rule of sources and sinks (3.5) in code.** No other service can change a balance or a stock.
They request a transfer, and the ledger approves or refuses. The sum of everything that exists is the sources minus
the sinks, and a fault shows as a difference.

**The technology.**

| Part | Taken ready-made | Built |
|---|---|---|
| Client | Godot 4 with C# | The game |
| The game's rules | — | **The rule library:** C# without the engine's types: movement, combat, field work, signature, ground, and everything that affects the game for an item (size, weight, footprint, plan). Client and servers use the same code. |
| What is seen | — | **The generator library:** a project of its own in C# that turns a recipe into form and surface (17). Only the client uses it. |
| Servers | .NET; each server is a stand-alone program that uses the rule library | — |
| Client to gateway | LiteNetLib (UDP, reliable and unreliable channels), MessagePack-CSharp | Encryption on top, the switching |
| Cell server | Arch (ECS) | The simulation |
| Between programs | NATS with JetStream: calls, events, discovery, load reports | — |
| Storage | PostgreSQL | The ledger (double-entry bookkeeping in one transaction, with a key against double delivery), the saving, the ownership registry |
| Slow services | Orleans, when they are spread over several machines | The services' content |
| Accounts | OpenIddict with ASP.NET Identity | The neural registration |
| Operation and measurement | Docker Compose, later k3s; OpenTelemetry, Prometheus | The cell manager |

**Licenses.** What is brought in is MIT, Apache, Boost, CC0 or the PostgreSQL License, and each dependency is
checked against its own license file first. The PostgreSQL License, which PostgreSQL and Npgsql carry, was added by
the owner on 16 December 2026: it is as free as MIT. Code under GPL and AGPL (SWGEmu Core3, Ryzom Core, ACEmulator, TrinityCore) may be read, never
copied.

### 16.3 The partition

A planet's ground (17.6) is divided into cells, and each cell is owned by a cell server. The partition follows
where the players are.

- **One question, one answer.** All other code asks the partition a single question: *who owns this point?* How the
  answer is worked out can be changed without anything else changing.
- **The cells can be split.** A cell is 2 km at the largest. A cell over its ceiling is split in four, and those in
  four again, down to 250 m, which is longer than the weapons' range. Four cells with low load become one again.
- **Cells are assigned to servers by load** (players, NPCs with a body, fights). A cell server owns a contiguous
  group of cells. A server over its ceiling hands cells at the edge to a neighbor or to a new server. Cells
  without players have no server.
- **Inertia.** The assignment changes slowly, and an entity changes owner only when it is a bit into the neighbor's
  side, so that someone standing on the border does not bounce back and forth.
- **The emergency brake.** If the smallest cell becomes overfull, the rate is lowered in it and in all cells within
  shot, by the same amount, so that everyone who can affect each other lives in the same time. The players see how
  much the time is lowered.

**Across the border.**

- **Shadows.** Each cell server gets a read copy of the neighbor's entities near the border. A player sees, and can
  mark, a target on the neighbor's side. The shadows go directly between the cell servers or through NATS; that is
  decided by measurement 7.
- **Events, not physics.** An ability against a target on the neighbor's side is sent as an event to the cell
  server that owns the target, and it decides the outcome.
- **A party has an anchor.** A crew, a group in a fight or a job with several hands has an anchor. Everyone in the
  party is owned by the cell server that owns the anchor's cell, also those who stand a bit into the neighbor's
  side, and the party changes server as one unit. Whoever goes farther than 150 m from the anchor counts as alone.
- **The anchor is a thing in the world, not a connection.** It is, in turn, the vehicle, the job's site, the
  group's leader and otherwise whoever has been in the party longest. A player who disconnects or is knocked out
  remains the anchor as long as the body is in the world (3.4 and 7.6). A knocked-out vehicle remains the anchor as
  long as the wreck stands.
- **When the anchor disappears it passes on in the same order,** in the same turn and without the party changing
  server. The cell server that owns the party appoints the new anchor and saves it with the party. If the new anchor
  stands in another server's cell, the party is moved there as in an ordinary hand-over, with the same inertia.
  Whoever is then farther than 150 m from the new anchor counts as alone. A party with one member left ceases.
- **Hand-over.** When an entity changes cell server, the old owner sends the whole state to the new one, and the
  gateway switches the client over. The client notices nothing.

**Big fights.** A siege is split into smaller cells in the middle of the fight. The siege's nodes (10.4) and the
rules against the clump (3.7) spread the players out, and otherwise there is the emergency brake.

| Guideline | Number |
|---|---|
| Players per cell server | 150–300 |
| Simulation rate | 10 times a second, 20 for vehicles at speed |
| Concurrent players per planet | 500–5,000 |
| Cell servers per planet | 5–40 |
| NPCs with a body per cell server | At most 300, and at most two per player nearby |

### 16.4 What the client gets to know

The server sends an entity to a client only if the client can perceive it: it is near, or its signature reaches
the client's sensors. The signature rule (3.1) is thus literally what the network does.

- **Cheating.** The client cannot show what it has not been given. A doused crawler behind a ridge does not exist
  in the client's memory.
- **Distant, strong signatures** (a factory, a convoy, a fight) are sent as a coarse marker at a low rate. The
  details arrive as the distance shrinks.
- **Buildings are the exception.** What stands built is sent to everyone within 1 km, regardless of visibility and
  signature, so that the landscape is drawn without gaps. The filter applies to what moves and is going on:
  players, NPCs, vehicles, operation, combat, and what a building contains. A base is hidden behind terrain and
  distance, not behind signature.
- **How it is worked out.** Who perceives whom is worked out once or twice a second. A grid gives the candidates
  nearby, the signature rule gives the range, and line of sight is tested against a coarse height map. What has
  once been perceived stays for a couple of seconds, so that nothing blinks at a ridge crest.

### 16.5 What is sent

| Kind | Examples | How | Rate |
|---|---|---|---|
| **State** | Where something is, in which direction, at what speed | Unreliable: the latest one counts, a lost packet is not resent | 10 times a second near, 5 at middle range, 1 at long range |
| **Effect** | Ability, hit, damage, step in a job, heat | Reliable and in order | When it happens |
| **Rarely** | The gear's recipe, name, a structure, a plan | Reliable: the whole thing once, then only changes | When it changes |

- **In and out.** The filter in 16.4 decides when a thing starts and stops being sent. The client gets the whole
  thing once, and a message when it disappears.
- **The client shows others 150 ms behind,** those far away somewhat more, and smooths the movement between two known
  states. It shows its own character at once.
- **Upward the client sends its state** 10 to 20 times a second, unreliable, and its intentions reliably.
- **Every message carries the server's turn number,** so that client and server mean the same moment.
- **A state is about 14 bytes:** integers in centimeters from the cell's corner.
- **The protocol has a version number.** The gateway does not let in a client of the wrong version.

| Bandwidth per client | Down | Up |
|---|---|---|
| Wilderness | 5 kB/s | 2 kB/s |
| Town or fight | 20 kB/s | 2 kB/s |
| Ceiling | 30 kB/s | 4 kB/s |

When the ceiling is reached, state is thinned out, the distant first. Effect is never thinned.

### 16.6 The server has the last word

- **The client sends intentions:** go here, mark that, use the ability, choose *fast* in this step.
- **The client moves, the server checks.** The client moves its character and its vehicle with Godot's physics.
  The server runs no physics engine. It checks every step against rules: top speed for the vehicle and the cargo,
  the slope of the ground, structures' volumes, range. What breaks the rules is corrected back, and repeated
  breaches are logged.
- **Vehicle against vehicle is decided by a rule:** speed and weight give the damage and who stops.
- **Everything that has an effect is decided on the server:** hit, damage, step in a job, cargo.
- **State is integers:** whole centimeters from the map's corner. The client draws the world with the camera as the
  zero point.
- **The planet's large features are baked once.** The chain in 14.2 is run when the planet is created, into a
  coarse map that the server and all clients have as data. The detail on top is worked out from the seed where it is
  needed.
- **The same ground to within centimeters, and the server decides.** Client and server run the same code. The
  server works out only what it needs: height, passability and footprint. It checks movement with a margin of a
  few centimeters. Where something must stand exactly (a structure, a plan), the server's numbers apply, and they
  are sent to the client.

### 16.7 NPCs on three levels

| Level | Where | Rate | What |
|---|---|---|---|
| **Strategy** | The NPC strategy service | Minutes | The faction's budget, a hauler's next mission, a robber band's choice of road. The actor is a record with a treasury, memory and a place in the network of roads. |
| **Journey** | The NPC strategy service | Seconds | Actors on their way, far from players, are moved along the road without being simulated in detail. |
| **Body** | The cell server | The simulation rate | Near a player the actor gets a body: senses, combat, field work. When the player is gone it becomes a record again. |

- **The same individual on all levels,** with the same treasury and memory (8.5 and 9.3).
- **The ceiling for bodies** is in 16.3. The nearest ones, and those that players have dealings with, get a body
  first.
- **The crowd in a megacity** is decoration on the client, with no state and no effect.
- **Decisions are made with rules and a weighing of benefit.** A language model may write lines and news sheets,
  never decide anything.

### 16.8 What runs unattended is worked out afterward

A structure saves its state and a point in time. When someone visits it, plunders it or asks about it, the service
works out what has happened since last time: how long the cassette lasted, when the silo became full, how many
copies the line managed. Tens of thousands of structures cost nothing while no one is looking. An alarm clock is
set only for what others are to notice, for example that an unpowered structure is packed down.

### 16.9 Persistence and faults

- **The ledger owns the things.** Every item and all cells are in the ledger. A change of owner counts only when it
  is booked. The cell server has a copy of what a player carries.
- **The cell server owns consumption.** Ammunition, the charge of cassettes and wear are counted in the cell server
  and booked in a lump every few seconds. If the server falls in between, a few shots are undone, and nothing can
  exist twice.
- **State and condition are saved every few seconds,** by the saving service alone.
- **A cell server that falls is replaced.** Its cells are given to a new one or to the neighbors, and the entities
  are loaded from the last saved state. The players lose a few seconds, nothing of value.
- **The world server can be restarted** without loss: the ownership registry in the database is the only truth.

### 16.10 How the cluster is run

No cluster framework is written. Ready-made programs do one thing each, and the cell servers are ordinary .NET
programs with a thread of their own for their rate.

| Task | Who |
|---|---|
| Who owns which cell | **The ownership registry:** a table in PostgreSQL with each cell's cell server and each cell server's fencing number |
| Find each other, talk to each other, report load | NATS |
| Start programs, and restart those that have fallen | Docker Compose, later k3s |
| Decide who is to have which cell | **The cell manager** |

- **The cell manager** is the only thing built for the cluster's sake. It sits in the world server, reads the load,
  decides which cell server has which cell, writes it in the ownership registry and has cell servers started and
  stopped. It reaches the starter through a single interface, so the change from Docker Compose to k3s is one class.
- **The fencing number protects against double owners.** A cell server gets a fencing number when it is started and
  a new one every time its cells change. Everything it wants to save or book carries the number, and the saving, the
  ledger and the gateway refuse an old one. A cell server that has hung, been replaced and wakes up again is
  rejected and shuts itself down. The number sits on the cell server and not on the cell, since a party can be owned
  by a different server than the cell's (16.3).
- **Orleans stands beside it, when it is brought in.** Cell servers and gateway are clients of Orleans, not members
  of its cluster, so the services' failure detector can never vote out a heavily loaded cell server.
- **If the gateway falls the world freezes.** A cell server that loses the gateway stops its simulation and
  continues when the gateway is back. No player loses anything to a fault that is the server's (3.4).
- **Update.** The cell servers are replaced in a short, announced stop per planet, and the players are logged out
  according to 3.4. In the minutes before the stop no new fight can begin. The gateway and the services are
  replaced one program at a time without a stop.
- **The reserve,** if the measurements show that the setup does not hold: Orleans also for the placement of cells.

**Three courses of events.**

1. *A player logs in.* The gateway reads in the registry who owns the cell and connects the client there.
2. *A town fills.* The cell server reports high load. The cell manager has one more started and overwrites some
   cells to it, and the old one hands over what is in them.
3. *A cell server falls.* A new one is started, entered as owner with a new fencing number and loads the last saved
   state.

### 16.11 The journey between planets

The shuttle is a cell of its own that travels along. During the five minutes (6.6) the shuttle service moves the
character to the other planet's world server, and the client generates the arrival place in the background.

### 16.12 Login, encryption and protection

- **Login** goes over HTTPS to the account service, which gives a ticket with a short life and a key for the
  session. The gateway answers only someone who shows a valid ticket in their first packet.
- **The traffic is encrypted** packet by packet with the session's key, in a thin layer on top of LiteNetLib with
  .NET's built-in crypto.
- **Rate and size are limited** per client in the gateway. Overload from outside is met by the hosting provider's
  protection.
- **The client is never trusted.** What it is not to know is not sent (16.4), and what it claims is checked (16.6).
- **The server logs what reveals cheating and bots:** corrected movements, impossible rates, days without a break,
  and every booking in the ledger.

### 16.13 Backups

- **Continuous copy.** The database's change log is archived continuously to another place, and a whole copy is
  taken every night. A second database follows the first and can take over.
- **In an accident** at most a minute is lost, and the world is up within an hour.
- **The whole world or nothing.** A restore applies to all planets and the ledger at the same moment, since a part
  would create or destroy value.
- **The restore is practiced** regularly on a copy.

### 16.14 Bots

A bot is a program without a picture that logs in through the gateway and plays like a player, with the same rule
library and network code as the client. It is built before most of the game; the measurements in 18.2 require it.

- **Load:** hundreds against one cell server, thousands against a planet.
- **Hand-over and fall:** bots cross borders while cell servers are moved, frozen and killed.
- **Economy:** bots with trades run weeks of play in hours against the ledger.
- **At every change** a small world with two cell servers is run, and **every week** the full form (16.1). The sum
  in the ledger must match. The runs are made by a machine that is not the development machine, so that the verdict
  is not the builder's own word ([the way of working](ai-handover.md)).

### 16.15 Game-master tools

- **See:** a map with cells, cell servers, load and players, and the ledger's flows.
- **Correct:** move a character that is stuck, return an item through the ledger, shut off an account.
- **Review:** reported stamps, names and conversations.
- **Everything a game master does is booked** with name and reason. Nothing is created beside the ledger.

## 17. The technology: procedural generation

### 17.1 Everything is a recipe

Nothing made in the world is a finished model. Each thing is a **recipe**: a few tens of numbers that a generator
turns into form and surface. The recipe is the blueprint with slots in 7.7, filled in by the crafter.

```
recipe = blueprint + material + the maker's choices + seed
                │
           generator (the same on all clients)
                │
        form, surface, collision, levels of detail
```

- **Everything made is generated in full:** weapons, tools, the suit's hard parts, vehicles, machines, houses,
  furnishings.
- **The living has a hand-made base that is shaped by numbers:** body, face, hands, hair, the animals' rig
  templates, the plants' leaves and bark.
- **The hand-made is taken from free libraries (CC0):** body from MPFB2, movements and animals from Quaternius,
  surfaces from ambientCG and Poly Haven, sound layers from free collections. What is not available free goes on a
  shopping list.
- **Profiles, grammars and building languages are written as numbers and text,** so that they are made without
  modeling software and judged on stills.
- **The network sends the recipe,** not the model. The client builds the form when it is needed and saves it, with
  the recipe as the key.
- **The measures are frozen, the look follows along.** What affects the game (size, weight, footprint, plan,
  attachment points) is worked out once when the item is made, saved as numbers in the item and never changed. The
  look within the measures follows the latest generator. A house can get a finer facade, never a moved wall.
- **The server never builds what is seen.** It reads the frozen numbers.
- **A series is one form.** All copies from the same template (7.7) share recipe and form in memory.

**The picture style is true, spare and used:** real proportions, real materials, simple light, and traces of the
hands and weather a thing has been through.

- No edge is sharp. The rounding is done in the surface, so that it costs no triangles.
- The surfaces rest on measured materials, which the material shaders blend and color by the material's
  properties.
- Each form gets a map of cavities and edges when it is built, so that dirt gathers in crevices and wear sits on
  edges.
- The light is worked out on the spot. Nothing is precomputed, since the world changes.

### 17.2 Four layers

1. **Sub-generators.** A generator makes one kind of part: a barrel, a stock, a wall, an axle, a plate. It takes
   measures and a profile and gives a form by turning, extruding, sweeping or stretching a surface between frames,
   in the levels of detail that are requested. The generators are in the generator library (16.2) and hand the form
   to Godot's ArrayMesh. The item's measures are worked out in the rule library, from the same recipe.
   geometry3Sharp is used for heavier mesh work.
2. **Grammar.** A blueprint says which parts sit where, how they attach to each other and within which measures. A
   carbine is receiver, barrel, stock, grip, magazine and sight.
3. **Material becomes surface.** The material's properties (8.6) give hue, gloss, grain and aging. A few shared
   material shaders draw all surfaces. Steel from a certain vein has its own tone.
4. **The maker's mark** (17.4).

**The form follows the numbers.** A barrel built for range is long, a suit built for protection is thick, a cooler
built for hard operation is big. The look cannot lie about what the thing is.

**The generators are tested one kind of thing at a time:** weapons, then suit, vehicles and houses.

- **The trial.** The first generators for a kind are drawn as stills on the target machine, and the owner approves
  them or not. No kind is built out before its trial.
- **The stop rule.** A kind that fails twice gets free ready-made parts (CC0) in the blueprint's slots instead,
  stretched and scaled by the item's numbers. The recipe, the grammar and the frozen measures are the same.

### 17.3 Area by area

| Area | How it is generated | Done by hand |
|---|---|---|
| **Ground** | The chain in 14.2, baked to a coarse map (16.6), with detail from the seed. Terrain3D draws the ground; FastNoiseLite gives the noise. | The chain's rules, material shaders for ground |
| **Plants** | Each species is a recipe for a plant grammar: branching, leaf shape, height. The species follows from the biome. The forms are built once per species and drawn in bulk. | The grammar, about twenty leaf shapes and bark patterns |
| **Weapons and tools** | Sub-generators and one grammar per weapon type (7.3) | Profiles and attachment points per type, the position of the grips |
| **Suit and clothes** | The seventeen slots are seventeen zones on the body. Each part is a shell or a fabric that is shaped to the zone and follows the skeleton. The weight class gives thickness and coverage. What lies under a garment is hidden, by a table of what each slot hides and in which order the layers lie. Cloaks and straps: SpringBoneSimulator3D. | The zones' borders, the table, the fall of the fabric |
| **Characters** | A base body from MPFB2. The build is changed by scaling the skeleton's bones, so that the garments follow. The face has sliders of its own, which are baked to a fixed form when the character is created. | The sliders, hair, the skin's material |
| **Movements** | One skeleton and a limited number of movements for all humans, with Quaternius as the base. The hands are laid against the grips' attachment points with Godot's IK, so every generated weapon can be held. | The game's own movements |
| **Vehicles** | The chassis is generated from cargo and number of axles, the hull is stretched between frames, the modules sit on attachment points (6.1). | Frame profiles, wheels, tracks, modules |
| **Houses and structures** | **The plan is the truth, the form is dressing.** The grammar gives a plan on a grid: rooms, walls, doors, stairs, floors. The server checks movement, visibility and locks against the plan. The client dresses it with frame, wall, roof, opening and detail. The maker's mark changes the dressing, never the plan. | Five building languages (14.6), four faction styles |
| **Cities** | District, block, plot, house, in that order (14.5), with the same house grammar as the players'. DeBroglie lays parts that fit together. | The rules for districts and streets |
| **Animals** | Four to six rig templates (four-legged, two-legged, six-legged, snake-like, flying) with sub-variants that are scaled per species. The gait is worked out from the legs' length with IK. The species follows from the biome. | The rig templates, the sub-variants, the gait model |
| **Machines, drones, furnishings** | As weapons: parts on attachment points, one grammar per kind | Profiles |
| **Wear** | A layer on top of the surface that follows the item's condition: scratches, soot, rust, mud, weather, repairs | One material shader |
| **Surfaces** | Material shaders made in Material Maker, with ambientCG and Poly Haven as the base | The material shaders |

This comes to a few hundred sub-generators and grammars. The work grows with the number of *kinds* of things, not
with the number of things.

### 17.4 The maker's mark

The tolerance budget (7.7) moves the item's properties. **The form budget** moves its look and never affects the
properties.

- **Proportions** within the blueprint's limits: the angle of the stock, the length of the hand guard, the pitch of
  the roof.
- **Choice among parts:** the blueprint allows several parts in the same slot.
- **Finish:** brushed, blued, painted, oiled, raw, in the pigments the materials give.
- **Patterns:** grooves, rivet rows, seams, weaves, with settings of their own.
- **The stamp:** the maker's badge, put together from a library of basic forms, sits physically on the item.
- **The style template:** all the choices are saved and can be applied to the next item. A known smith is
  recognized in a pistol, a suit and a house.

The blueprint gives the basic style, the planet's building language gives the materials, and the maker puts their
mark on top. **What carries legibility cannot be changed:** the silhouette shows weapon type and weight class, the
size shows the properties.

### 17.5 How it runs in Godot

- Forms are worked out in background threads and put in on the main thread when they are done. Until then a coarse
  form from the same recipe is shown. Finished forms are saved on disk with the recipe as the key.
- The levels of detail come from the generator. At a distance a simpler form is shown, farthest away a flat image.
- Like forms are drawn in bulk in one call: plants, stones, copies from the same series.
- A few material shaders are shared by everything. At most sixteen numbers vary per copy (color, wear, stamp).
- **A character is one form.** When a character changes gear the parts are merged into one form and one surface. At
  middle range a simpler form is shown, far away the silhouette: weight class, weapon type and colors.
- **Crowding has a ceiling.** The client shows a limited number of characters in full detail (17.10), the nearest
  first. Who is visible and can be marked is never changed by it.

### 17.6 The planet's ground

A planet in the game is flat ground with sea or wasteland around it.

- **Size:** the ground is 150 by 150 km and is generated whole from the start. Open from the start is 60 by 60 km
  in the middle, nine hundred cells of 2 km. A loaded crawler at 60 km/h crosses the open ground in an hour.
- **The open ground grows.** When a new hub town is founded (4.5), the ground around it is opened. The open ground
  carries about 1,500 concurrent players, the whole ground about 5,000
  ([Planet size](model/planet-size.md)).
- **Ground that is not opened has no wall.** It can be driven on, but there are no roads there, no signal, no
  patrols, no deposits and no rescue. A vehicle that breaks down there is lost. No cell server holds a cell there
  until someone is in it.
- **The edge:** around all the ground lies sea or wasteland that no vehicle can cross. The shuttle lands inside the
  open ground.
- **Terrain3D draws the ground** on the client, with finer cells near the camera. The server works out height and
  passability from the rule library.
- **The coarse map covers all the ground.** The chain in 14.2 is worked out once. The planet's base data steers the
  climate; the game's ground is the part of the planet where people live.
- **Visibility is free.** A ridge or a mast can be seen for miles. Terrain, distance and signature (3.1) decide
  what is perceived.

### 17.7 Sound

- **Sound is put together from layers.** A small library of recorded layers (bang, mechanics, echo, engine revs,
  steps, call) is blended, tuned and shaped by the recipe: caliber and barrel length for a weapon, weight and drive
  for a vehicle, size and body plan for an animal.
- **Material is heard.** Steps, blows and drags sound by the surface and by what strikes.
- **Sound is signature** (3.1): what is loud is heard far.

### 17.8 Icons and preview

- **The icon is drawn from the recipe** by the client. No icon is made by hand.
- **The workshop shows the item while it is shaped.** Every choice in the two budgets is visible on the item before
  any material has been used.
- **The shop shows the copy,** not a picture of the type.

### 17.9 Tools and tests for generators

- **A test bench** where a generator is tried with sliders and thousands of randomized recipes are shown side by
  side.
- **Tests that find broken forms:** holes in the surface, parts that pass through each other, a weapon that cannot
  be held, a garment that does not cover its zone, a door that cannot be walked through.
- **Stills against approved ones.** Each generator has approved stills. At every change they are redrawn and
  compared, and what has moved is shown to the one who approves. A change that makes a known item unrecognizable is
  not let through.
- **Houses' plans are tested without a picture:** every room can be reached, every stair leads somewhere.

### 17.10 The machines

| | The development machine | The target machine |
|---|---|---|
| Role | The server, builds, tests, stills | The client and the playtest |
| Processor | Intel i5-10500T, 6 cores and 12 threads, low power | AMD Ryzen 5 5600G, 6 cores and 12 threads |
| Memory | 16 GB, of which 9–10 free for the server | 16 GB, shared with the graphics |
| Graphics | Integrated (Intel UHD 630) | Integrated (Radeon), no graphics card |
| System | Linux | Windows |

**The game is built for the target machine,** in a single graphics tier. The client is built for Windows, the
server for Linux.

| Picture | Goal |
|---|---|
| Resolution and rate | 1920×1080, worked out at a lower resolution and enlarged; 30 frames a second |
| Light | Sun, sky and one shadow at close range |
| Forms | Few segments, short view distance for details |
| Godot's renderer | A single one, the full one (18.2, no. 11) |

| Budget | Ceiling |
|---|---|
| Characters in full detail at once | 12 |
| Triangles for a character in full detail | 12,000 |
| Work on the main thread to put in new forms | 3 ms per frame |
| Time to build an item's form in the background | 100 ms |
| Memory for generated forms and surfaces | 1 GB |
| The client's whole memory, the graphics' part included | 10 GB |
| The server, small world in the full form | 4 GB |
| The server under load test | 8 GB |

**A higher picture later is settings, not a new game,** through three rules:

- **The level of detail is a number in the generator.** Nothing is made in two editions.
- **The picture never changes the game.** Who is visible and can be marked does not depend on settings.
- **Stamps, patterns and wear are drawn in the surface,** not as loose decals.

**How it is measured.**

- **Picture and client are measured on the target machine.** The development machine draws stills for review of
  form and surface; frame rate is never judged there.
- **The server is measured on the development machine,** bound to four cores, with the bots on the other two. The
  ceilings are therefore cautious.
- **A ceiling for a cell server is fixed** with the bots run from the target machine over the network, as a
  playtest started by the owner.
- **Delay and lost packets are added on purpose,** since the local network is better than players'.

## 18. The technology: risks and measurements

Most of the measurements in 18.2 have been made once, on a small piece of world. What they did not cover is still
unproven.

### 18.1 Risks

1. **The partition is the hardest part of the network, and it is built first.** Changing assignment, hand-over and
   fighting across a border usually take the longest time together, and they solve a load that comes only when a
   planet has more players than one program can handle. The price is that the hardest part is built before anything
   can be played.
2. **Generated things can look generated.** Pure sub-generators for everything have no precedent in a released
   game. The quality is decided by profiles and material shaders, made by someone with an eye for form. The
   protection is the stop rule in 17.2.
3. **Animals and movement.** Bodies shaped around a skeleton and gaits that are worked out easily look stiff.
4. **Clothes on a moving body.** Seventeen layers must not pass through each other. The protection is zones with
   fixed borders and a set order.
5. **The stamp can be misused.** The protection is reporting and review (16.15).
6. **.NET in the simulation is unproven at this scale,** and so is LiteNetLib. The garbage collector's pauses are
   the known danger. Measurement 1 decides.
7. **Orleans is untried until it is brought in.** Measurement 8 is therefore made early.
8. **Items can change look.** The protection is the stills in 17.9, and it is only as good as the one who approves.
9. **The target machine is weak.** If 30 frames a second is not reached, the ceilings in 17.10 are lowered, never
   the rules for who is visible.
10. **The large ground is tried in Terrain3D only as a small piece.** 150 by 150 km requires 2.3 m between the
    ground's points instead of 1 m (17.6). Up close it looked good. If it does not hold when the ground is large, 100
    by 100 km with 1.5 m is the next choice, and it carries about 3,000 concurrent players.
11. **A building cannot be hidden.** A cheating program can show every base within a kilometer. What happens in it
    is hidden.
12. **The free may not be enough.** The game's own movements and unusual body plans are probably not available
    free, and end up on the shopping list.
13. **The order is a draft.** [The steps](steps.md) put field work and the first whole expedition before combat. That
    expedition has been played in the small, combat comes next, and the order is the owner's to change.

### 18.2 What to measure early

1. **A cell server under load:** 300 bots, ten turns a second. The time per turn, the garbage collector's longest
   pause and the bandwidth per client (16.5).
2. **The same ground:** known answers for height and passability on Windows and Linux, in client and server, with
   the difference under the margin (16.6).
3. **The first sub-generators:** the weapon trial (17.2).
4. **Hand-over:** an entity changes cell server in the middle of a fight, without anything of value existing twice
   or not at all.
5. **The fencing number:** a cell server is frozen, its cells are given to another, and the frozen one is released.
   Nothing it tries to save or book gets through.
6. **From fall to playable:** the time from a cell server being killed until the players in its cells are playing
   again.
7. **Shadows:** a direct connection against NATS, in delay and bandwidth.
8. **Orleans beside load:** a service (structures) in Orleans on the same machine as a fully loaded cell server,
   without either disturbing the other.
9. **The ground:** generated ground in Terrain3D, from a high ridge down to the ground without hitches, on the
   target machine. With 1 m, 1.5 m and 2.3 m between the ground's points: 2.3 m is what 150 by 150 km requires
   (17.6, risk 10).
10. **Crowding:** 300 characters with generated gear in a square, on the target machine, against the ceilings in
    17.10.
11. **The renderer:** the same scene in Godot's light (Mobile) and full (Forward+) renderers on the target machine.
    The full one is chosen, and only it is built for. The choice is made again if it does not hold 30 frames a
    second.
