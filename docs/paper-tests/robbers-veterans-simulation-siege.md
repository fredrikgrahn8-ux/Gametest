# Paper test: robbers, veterans, simulation, siege

Four of the assumptions in section 15 of [the game concept](../game-concept.md) tested: points 4, 6, 7 and 9. Only
rules that stand in the concept are used. Where a step needed something that does not stand there, it is marked
**[gap]**. The concept gives no prices, so no calculation below has numbers in its cells. That is a result in
itself and is covered under point 9.

## Summary

| Point | Assumption | Verdict | Why |
|---|---|---|---|
| 4 | Builders and robbers can share a world | **Partly** | In town and corridor the robbed player stays, but on free land the answer hangs on three things the text does not settle: whether the vehicle can be taken, who bears the loss of someone else's cargo, and whether a lone hauler gets a knocked-out vehicle home. |
| 6 | Progression without levels holds in the long run | **Partly** | The guild and the crafter have goals after 500 hours, but the lone player's ownership reaches its caps much earlier, and capital then has nothing to be used for. |
| 7 | The simulation is noticed | **Partly** | A whole chain of causes can be built from the text's mechanisms, but the Because line carries only one link, events that are not contracts have no line, and an all-knowing line collides with witnesses and rumors. |
| 9 | A siege is worth the effort | **No** | The defender's reasons are clear, but the attacker's gain cannot be set up: the town's income, the size and recipient of the bond, and the density of the window are missing, and phase 1 contradicts the rule of no duty to be present. |

---

## Point 4: Builders and robbers can share a world

**The question:** does the robbed player stay?

### Starting position

A hauler drives a crawler with four containers of ore from a harvester to the megacity. They carry a backpack, a
harness, a tool, a data core with coordinates and a cassette of cells as cash. They have account credit in
Meridian's bank and a depot.

What holds in every zone:

- **Can be taken:** cargo, backpack, tool, data cores (3.4), charged cells (8.2).
- **Cannot be taken:** account credit (8.2, 11.1), what they wear (7.3), the four chips (7.6), depot, premises
  and the harvesters' reactor cores (3.4, 5).
- **On death:** reconstruction at a registered clinic, 10 % wear on the chips, ten minutes of neural shock, then
  30 minutes with no new death wear (7.6).
- **The fight:** the hauler is heavy, slow and visible on the way home (2.1). The robber picks the place and waits
  for a full lock, and shots at a target that has not locked back do extra damage (3.7). The hauler therefore
  usually loses the encounter. Their real defense is not being found (3.1) or having an escort.

### The robbed, zone by zone

| | Town | Corridor | Charter land | Free land |
|---|---|---|---|---|
| **What can happen** | No violence. Theft, forgery, espionage (3.3): a data core out of a vault (9.7), a false purchase order that lures them out (10.2). | Assault on one's own vehicle is allowed. Maglev and other public transport cannot be hijacked (3.3, 6.4). | "The town's own guards and rules" (3.3). Nothing more is written. | Assault with no one coming (3.3). |
| **Loses** | What was stolen. What can be stolen from a player's storage or shop is not written **[gap]**. | The cargo the robber has time to lift off before the patrol arrives, plus what they carry if they are knocked out. | Unknown **[gap]**. | All the cargo the robber can carry, cash, the contents of backpack and harness, tool, data core. The deadline on the contract. |
| **Gets back** | Nothing written. | "The robbed is compensated" (3.3). Meridian offers insurance on cargo in corridors and compensation for assault (11.1). Amount, terms and source are not written **[gap]**. | Unknown **[gap]**. | Nothing automatic. Possible: a bounty hunter returns stolen goods (12.4), but to whom and against what is not written **[gap]**. |
| **The vehicle** | Untouched. | Knocked out, not destroyed (3.7). The 48-hour rule applies only to free land (8.7), so what happens to a knocked-out vehicle on a main road is not written **[gap]**. | Unknown. | Knocked out, emptied, switched off (3.4). After 48 hours it sends a salvage signal and becomes scrap for whoever drags it in (8.7). |
| **Can do next** | Everything. The account is untouched. | Take the compensation, repair the vehicle, drive again. Or load the containers on the maglev next time, where they cannot be hijacked. | Unknown. | See below. |

**Next, on free land, step by step:**

1. Downed: three minutes to be rescued or to send a distress signal. The signal gives a rescue mission to other
   players, or a rescue drone for a fee (7.6). The fee can be paid from the account, which the robber could not
   reach.
2. Dead instead: they wake at the clinic and can walk, trade and talk for ten minutes. The chips have taken 10 %.
3. The vehicle stays knocked out on free land. They have 48 hours (8.7). To get it going they need *Emergency
   Repair* from the chip *Field Mechanics* (7.1). The field kit's 15-second repair covers a damaged wheel axle
   (7.6), and it does not say that it gets a knocked-out vehicle going **[gap]**. A hauler who did not equip Field
   Mechanics must get to a fixed terminal, swap chips and get back out without a vehicle, or hire a mechanic.
4. Meanwhile: a veteran takes the next vehicle from the depot (7, "breadth"). A beginner with a borrowed crawler
   has no second vehicle. The loan "is paid off with work, in the same way as a knocked-out NPC hauler's leased
   vehicle" (7.5), so the leasing depot's ten subsidized missions (8.5) probably apply to them too, but it is not
   said outright **[gap]**.
5. The contract: the cargo may have been someone else's. The consequence is under the gaps below.

### The robber

| | Town | Corridor | Charter land | Free land |
|---|---|---|---|---|
| **Earns** | Data cores, intelligence (9.7). | What can be lifted off with a crane before the patrol arrives: in practice one container or what the hauler carries (6.2 "unloading of a single container at a boarding"). | Unknown. | As much cargo as crane, carrying capacity and time allow (3.2), cash, tools, data cores. |
| **Costs directly** | Time under exposure. | A fight against the patrol, which "punishes fast" (3.3). What the punishment is is not written **[gap]**. | A fight against the town's guards. | Ammunition and wear, which are cheap in everyday fighting (7.3). Time standing still and visible during loading (3.2). |
| **Costs afterwards** | Reputation if discovered. | A price on their head, denied in lawful harbors, remembered by every witness who survived (9.5). The account can be frozen (8.2, 9.3). | The same. | The same, if there are witnesses or a black box (9.7, 9.9). |
| **The loot is** | Sellable as data. | Hot cargo (6.3): shows in the customs scanner, cannot go by maglev (6.4), must be driven through the wilderness to a buyer who does not ask (12.4). | | The same. The cash cannot be deposited without an exchange that costs and leaves traces (8.2). |

The robber has a life afterwards: the Strait Guild's transshipment points and the outposts of free land have
clinics, workshops and buyers (9.5, 11.4). What stolen goods are paid with there is not written, so the robber's
profit cannot be calculated **[gap]**.

### Answer

**Partly.** Three things in the text keep the robbed player in the game:

- The loss is a choice for customs-cleared goods: maglev cannot be hijacked, and the corridor compensates.
- The most expensive things they own (chip, suit, account, depot, harvester) cannot be taken.
- The robber can only take what they have time and strength to lift. The loss therefore is often a part of the
  cargo, not all of it.

Three things decide whether they stay after a robbery on free land, and none of them is settled: the fate of the
vehicle, liability for someone else's cargo, and whether a lone hauler can get their vehicle home within 48 hours.
The harvester owner cannot opt out of free land, because the richest deposits lie there (3.3) and the silo must be
emptied with freight vehicles (5).

### Gaps and contradictions

1. **Can a player's vehicle be taken?** 3.4 and 3.7 say that vehicles are knocked out but not wiped out, and 3.4
   adds "while the owner is away", which leaves open what holds when the owner is there. 7 names "robbery" as a way
   to lose what one owns, with vehicles first in the list. 8.5 lets an NPC convoy "lose its vehicle" in a
   hijacking, and 12.3 gives a robber band "the cargo, vehicles and weapons of ten convoys". Either different rules
   apply to NPCs and players, which conflicts with "the same rules for everyone" (3.7), or player vehicles can be
   stolen, which conflicts with 3.4.
2. **The compensation in the corridor has no source and no cap** (3.3, 11.1 against 3.5). Two players who cooperate
   can let one rob the other on a main road: the robbed is compensated, the robber keeps the cargo. The value has
   been doubled out of Meridian's treasury. The robber's price on their head does not stop this if the robber is a
   second account.
3. **"The robbed is compensated" and "insurance" are two different things** (3.3 against 11.1). One sounds like a
   right, the other like a service one pays for. It is not written which applies to someone who has signed up for
   nothing, or someone who carried hot cargo.
4. **Liability for someone else's cargo is not written.** A transport contract (9.1) or a profit share (6.2) is a
   binding agreement, and broken agreements give a frozen account or a price on one's head (9.3), heaviest with the
   Iron Union (11.2). If a robbed delivery counts as a broken agreement, the hauler loses cargo, reputation and
   perhaps the account in the same robbery. Then they do not stay.
5. **Charter land is a zone with no rules in the text** (3.3). Two short sentences. It is not written whether
   "charter land" is also the protected zone around a town with a letter of freedom: 3.3 says "player towns", 5 says
   that the land in charter land is leased from Meridian.
6. **A lone hauler and a knocked-out vehicle** (7.6, 7.1, 8.7): see step 3 above. If the field kit is not enough, a
   lone player without Field Mechanics depends on others to keep from losing the vehicle to scrap, and that
   conflicts with the spirit of 3.4.
7. **"No one comes" against the rescue drone** (3.3 against 7.6). Either the drone also comes on free land, and then
   someone does come, or it does not, and then the distress signal on free land is only a mission that perhaps no
   one takes.
8. **The witness rule rewards killing** (9.5 against 3.2). The robber is "remembered by every witness who
   survived", while the fight is meant to be about "knocking out and taking, not wiping out". A robber who wants to
   avoid a price on their head has reason to leave no NPC in the crew alive.
9. **What is dropped on death is said in three ways.** 3.4: "cargo, backpack, tool and data cores". 7.3: what you
   wear stays on, "the contents of backpack and harness" are left lying. 7.6: "backpack, tool and data cores". The
   backpack and the tool are two of the seventeen slots (7.3). Is the backpack dropped, or its contents? Is the tool
   in hand dropped but not the weapon beside it?
10. **The punishment of a robbing player is not written** (3.3, 9.5, 2.3 "arrest"). The bounty hunter arrests, and
    there are prison transports (9.7), but what an arrested player loses or does, and how outlawry ends, is not
    written.
11. **The strike removes the safe road** (9.6). When the maglev freight stands still, everything must be driven by
    hand. The trains cannot be hijacked, but they do not run. During a strike the builder has no road that cannot
    be robbed.

### Proposals

- Write the vehicle rule in 3.4 without the condition "while the owner is away": a vehicle can be knocked out,
  emptied and switched off, never taken or destroyed by another player. Change 8.5 and 12.3 so that NPC vehicles
  follow the same rule and hijacked convoys lose cargo, not vehicles.
- Make the corridor's compensation an insurance with a premium, a deductible and a cap, paid out of the premiums,
  and do not let it cover hot cargo. Pay it out only when the robber is arrested or the cargo recovered, or deduct
  it from the value of what was stolen, so that two cooperating accounts do not profit from a fake robbery.
- Write a rule for a robbed delivery: a contract where the cargo was provably taken (black box, witness) counts as
  interrupted, not broken. The hauler loses the payment, not the reputation.
- Let the field kit get a knocked-out vehicle going to "emergency-repaired" at 70 % speed, so that every hauler can
  get home alone. The chip Field Mechanics then gives 95 %, as the text already says.
- Write charter land like the other zones: what the guards do, what the robbed gets, and whether the zone also
  exists around towns with a letter of freedom.
- Settle one sentence for what is dropped on death and use it in 3.4, 7.3 and 7.6.
- Turn the witness rule around: a killed witness should give a higher price on one's head than one left alive, and
  the black box should count as a witness, so that killing the crew never pays.
- Write the player's punishment and the way back: what an arrest costs, and how a price on one's head is paid off
  or expires.

---

## Point 6: Progression without levels holds in the long run

**The question:** what does a player want after 500 hours, and does the document provide it?

### What 500 hours is

A year cycle is eight weeks (4.4). Someone who plays three hours an evening reaches 500 hours in about half a
year, three year cycles. Someone who plays "an hour now and then" (2.4) gets there after more than a year, at
least six cycles. Every veteran has thus seen every season at least three times on their home planet. The seasons
are new for the first two rounds.

### What 50 % means in a fight

The measure in 3.7 is an average suit that withstands 25 to 30 seconds of well-aimed fire in cover and about ten
in the open. Assume that damage and cover are counted straight off **[gap: the text does not say what "50 %
better" is measured in]**.

- Veteran with a suit 50 % better: withstands 37 to 45 seconds in cover.
- Veteran with a weapon 50 % better: brings down a standard suit in cover in 17 to 20 seconds.
- One against one in cover: the beginner goes down after 17 to 20 seconds, and the veteran then has more than half
  of the suit left.
- Two beginners against one veteran: the veteran withstands 19 to 22 seconds against double fire and needs 17 to 20
  for the first. They bring one down and go down themselves shortly after.

A veteran is thus worth just under two beginners if every part is 50 % better. That fits "clear but limited" (7),
but only if 50 % is the cap for the sum. If the helmet's lock is also 50 % faster, and the first salvo does extra
damage (3.7), the advantage is greater than that. The text says "at most about half better than a standard build"
(7) and "an item that is up to about 50 % better" (7.3). One is a sum, the other applies per item, and there are
seventeen slots.

### Three veterans

**Veteran A: lone hauler and harvester owner, an hour now and then.**

| Axis | Has after 500 hours | Wants | Does the document provide it? |
|---|---|---|---|
| Own | Three harvesters (the cap, 5). One vehicle per season (2.4). A depot (10.3). A whole closed suit (7.3). | More of what they already do. | No. The harvester cap is hard. A village requires "a small group" (10.3). What remains is premises in the megacity (10.1) and buying a depot or a district at a bankruptcy auction (8.3), without it saying what a lone owner does with a district. |
| Know | The home planet's routes in all seasons, which inspector looks away. | New places to learn. | Yes. Four more planets with their own weather, where they are a beginner again (14.4). Minor factions whose stance is unknown until someone has met them (12.2). |
| Be known | Reputation with the factions, a few NPCs who know them. | For it to show that they have been around a long time. | Weakly. Reputation has no described cap and no described content beyond "safer zones, licenses and lucrative contracts" (9.3). |

What 2.4 says is meant to keep them (the seasons, the bulletin, a crawler of their own, a depot) is reached long
before 500 hours.

**Veteran B: weaponsmith with a mark of their own, three friends in the evenings.**

| Axis | Has after 500 hours | Wants | Does the document provide it? |
|---|---|---|---|
| Own | Workshop, shop with a clerk (10.1), a couple of original blueprints, a stock of good materials. | Materials with better properties than they have. | Yes, partly. Every vein has unique properties and runs dry (8.6, 8.1), so the hunt starts over. But against the same cap of 50 %. |
| Know | Which properties give which item. Where two ruins lay. | The next original: from a ruin, from research, from the Archivist, from a faction's blueprints (7.3, 7.4, 12.4). | Yes. This is the concept's strongest long goal. The breadth is large: seventeen slots, three weight classes, thirteen weapon types, the materials of five planets. |
| Be known | The mark stands on what they built (7.3). | For the mark to pay off. | Unclear. The best item "cannot be bought in a shop" (7.3), and how it is then sold is not written. |

When they have built the item that is 50 % better, nothing is above it. It wears out and is rebuilt (8.7), which is
a cycle and not a goal.

**Veteran C: guild leader.**

| Axis | Has after 500 hours | Wants | Does the document provide it? |
|---|---|---|---|
| Own | A town with a power plant, walls and protected harvester zones (10.3). | A maglev station and hub town status with its own customs station (4.5). | Yes. |
| Know | The hinterland through their own masts (9.8). The competitors' windows. | The way to a heart: the Works' language, the Quarantine's response code (12.4). | Yes. |
| Be known | A charter or letter of freedom, a name on the map (2.4). | Control nodes and a toll rate (10.5). The charter of the first town on the Ice World or the Ash World (14.7). The name in the Harbor Bulletin for a heart taken (12.5). | Yes, with reservations for point 9. |

### Answer

**Partly.** After 500 hours the player wants something that is their own and that still moves. The guild gets it:
hub town, nodes, a new planet. The crafter gets it up to the cap. The lone player gets it only on the know axis, by
moving to a new planet. On the own axis the goals run out for them, and on the be-known axis the text does not say
what lies furthest out. The long goals the text names (hub town, node, toll rate, charter on a new planet) all
require a guild.

### Gaps and contradictions

1. **The own axis has caps that are reached early and nothing after them.** Harvesters 2-3 (5), vehicles after four
   seasons (2.4, 4.4), a depot (10.3). Capital can then only be spent. The text has no loans, shares or investments
   beyond a profit share on one run (6.2) and the faction's leasing (8.5).
2. **"Only for those who can afford to risk it" is contradicted by the loss rule for gear** (7 against 7.3). What you
   wear stays on when you die. The veteran then risks nothing but wear, and the advantage is not tied to any stake.
3. **50 % is both a sum and a measure per item** (7 against 7.3), and it is not written in which property. See the
   calculation above.
4. **"Material moves the item along its trade-offs" against "50 % better"** (7.3). The first is a swap (lighter but
   more brittle), the second a pure raise. The same paragraph says both.
5. **Original blueprints have no end** (7.4 against 3.5). An original is used without limit, does not wear and can be
   copied. New ones arrive from ruins, research and the Archivist. Over the years every serious crafter gets
   originals, items that are 50 % better become the norm among veterans, and what was to set one known mark apart
   from another disappears.
6. **"Cannot be bought in a shop" against player shops with display cases** (7.3 against 10.1). If it applies to NPC
   shops, it is already true of everything, since players make everything (7.3). If it applies to player shops, it
   is not written how the item changes owner.
7. **Reputation has no shape.** The text says how reputation is lost (7) and that it finally forces a choice of side
   (11), but not what a veteran with high reputation can do that a player with a hundred hours cannot. "No one
   joins a faction" (11) also closes the way to a standing in it, and the inner fractures (11.1-11.4) have no
   mechanic that lets a player weigh in.
8. **NPCs remember 10-15 experiences** (9.3). An inspector who meets hundreds of players has forgotten the veteran
   after fifteen newer events. The text says at the same time that the player has a reputation with individual NPCs
   (11). It is not written whether reputation is stored apart from memory.
9. **Knowledge the player carries has no durability in the game.** Routes, seasons and a faction's stance end up on
   an external wiki within weeks. Generation is deterministic from the planet's seed and runs in the client (14.2),
   so the geology may also be readable. What lasts is only what changes: veins that run dry, new minor factions
   that "are not alike" (12.5).
10. **There is no price ladder**, so it cannot be said when a player has their fourth vehicle or their town. 500
    hours can be long after everything is bought, or long before.

### Proposals

- Give capital a use for the lone player: shares in someone else's expedition, harvester, workshop or town
  building, as binding agreements in the same way as the profit share in 6.2. Ownership can then grow without the
  caps being touched.
- Say in 7 that 50 % is the cap for the whole set in a confrontation, and in 7.3 what a single item may give at
  most. Rewrite "50 % better" to "up to 50 % further along a trade-off without paying the whole price of the
  other", or strike the sentence about trade-offs.
- Give the best gear a stake: an item above a certain quality is left lying on death like the contents of the
  backpack, or takes noticeably more wear. Then "for those who can afford to risk it" holds.
- Give originals an end: a master blueprint wears slowly per manufacture, or requires a component from a ruin or
  the fallout for each recalibration.
- Write what reputation gives in three or four steps per faction, as things to be able to do and not as numbers: a
  license, a blueprint, the right to declare a siege, a vote in one of the inner fractures.
- Separate the NPC's memory (the latest events) from its relation to a player (the sum of kept and broken
  agreements, which is not crowded out).
- Add a long goal for the lone player on the be-known axis, for example a named route, a pass or a deposit that
  carries the discoverer's name on the map for everyone.
- Set a rough price ladder in hours (first own vehicle, the depot, the workshop, the fourth vehicle) before point 6
  is tested again.

---

## Point 7: The simulation is noticed

**The question:** can a player tell why something happened?

### The chain of events

Every link is a mechanism that stands in the text. Names, counts and percentages are examples and invented.

1. It is summer and fog season in the archipelago. Sensor range shrinks (4.4).
2. Smuggling through the archipelago increases, and Meridian's customs revenue falls (9.2).
3. Meridian moves customs boats and sensor buoys to the archipelago and lowers the toll rate at the town gates
   (9.2).
4. The patrols are paid with a share of the customs. Less customs gives fewer patrols, and those that exist are in
   the archipelago. The Highland Route is guarded more thinly (9.2).
5. An outlaw crew grows where much is hauled and little is guarded (12.3). It has a source in the harbor (12.4)
   that sells a convoy's departure time as a data core (7.4, 9.9).
6. The crew hijacks an NPC hauler's convoy with copper ore on the Highland Route. The vehicle is knocked out, and
   the black box remains (9.7).
7. The shipyard in the megacity runs out of copper alloy. A purchase order is created and the price rises (9.1).
8. The NPC haulers avoid the route until a paid escort contract exists (8.5). The contract lies untaken, and
   players go first (8.5).
9. The Iron Union pays for escort, and Meridian announces a bounty (12.3).
10. The robbed hauler signs a lease with their faction (8.5) and posts a revenge mission (9.3). The customs chief
    starts an internal investigation into the leak (9.3).
11. Shuttle day is in three days, and prices are already moving (8.4).

### The Harbor Bulletin

> **HARBOR BULLETIN, the megacity. Summer, second week, day 4.**
>
> **Convoy hijacked on the Highland Route.** The hauler Ilse Varg lost four containers of copper ore the day before
> yesterday at Red Cliff Ford. The vehicle still stands knocked out. Witnesses point to the Crater Crew. It is the
> third hijacking on the route since the fog came.
>
> **Copper alloy up 40 % on the commodity exchange.** The shipyard in the industrial harbor has placed a purchase
> order. Yesterday's price: mining town 100, port town 125, refinery 130, here 140.
>
> **Customs moves out to the archipelago.** Meridian has moored two customs boats at the outer fairway and lowered
> the toll rate at the town gates by a tenth. Customs revenue has fallen three weeks in a row.
>
> **Fewer patrols on the highlands.** Two of five patrol crews on the route have been pulled in.
>
> **Bounty.** Meridian pays for the Crater Crew's leader, alive. The Iron Union seeks escort for ore convoys from
> the highlands.
>
> **Expected on shuttle day in three days:** copper alloy from the Canyon World, at a high price.
>
> **Name of the week:** the player Tova Lind yesterday brought in the first ore convoy across the highlands since
> the hijacking.

### Three Because lines from the chain

1. **Purchase order, the shipyard (link 7):** "The shipyard lacks copper alloy since Ilse Varg's convoy from the
   highlands was hijacked the day before yesterday."
2. **Escort contract, the Iron Union (links 8-9):** "The haulers refuse to drive the Highland Route since the
   hijacking at Red Cliff, and the patrol there has been pulled in to the archipelago."
3. **Revenge mission, Ilse Varg (link 10):** "Ilse Varg drives a lease for the Iron Union since the Crater Crew took
   her cargo, and pays for the black box from her vehicle at Red Cliff."

A fourth line exists in the chain but cannot be written without revealing something: the customs chief's internal
investigation (link 10) would read "Someone in the harbor sold the convoy's departure time". See gap 2.

### Can the player tell why?

The player who reads the purchase order can say: the shipyard lacks copper because a convoy was hijacked. That is
one link, and the text gives it.

To get further (hijacked because the patrol was pulled in, pulled in because customs fell, fell because it is fog
season) the player must put four notices in the Harbor Bulletin together themselves. The notices stand next to
each other, but none of them says "because". Whoever knows the year (4.4) and the customs war (9.2) makes the
connection. A new player does not.

### Answer

**Partly.** The mechanisms are enough: a chain of eleven links could be built without inventing a single rule, and
that is the concept's strength. But the text gives the player one link of the chain explicitly and does not say how
the rest is shown.

### Gaps and contradictions

1. **Only contracts have a Because line** (9.4). A hijacking, a pulled-in patrol and a lowered toll rate are
   events, not contracts. "The player can follow the thread backwards" (9.4) therefore stops after one link, where
   the line points to an event that has no line of its own.
2. **An all-knowing Because line collides with witnesses and rumors** (9.4 against 9.5, 9.3, 12.3). The simulation
   knows who hijacked the convoy, who sold the departure time and which division within Meridian feeds a threat
   (12.3). If the line says it, witnesses, black boxes and tracing (9.7) are meaningless. If it does not say it, the
   line is not the whole cause. The text does not choose.
3. **The same collision applies to players.** "The player sometimes finds themselves in it" (9.4) and "players'
   feats stand there with names" (9.4). Does a player who robbed stand with a name in the Harbor Bulletin even when
   no witness survived (9.5)?
4. **The Harbor Bulletin has no source, but rumors do** (9.4). Rumors show "saw it myself" or "heard in the tavern"
   and an age. The Harbor Bulletin is "written by the simulation". If the bulletin is always right, it is the only
   source anyone needs, and rumors with a source lose their value.
5. **It is not written which cause the line picks when there are several.** The copper price in the example rose
   from the hijacking, from the haulers avoiding the route and from shuttle day drawing near. The line names one.
6. **Aggregate causes have no form.** Links 2-4 are not single events but sums: customs revenue fell. The
   document's only example of a Because line points to a single event.
7. **The factions' decisions must carry their cause.** For links 3 and 4 to be shown, Meridian's decision to move
   boats must be stored together with the reason. The text says that the decision follows a rule (9.2), not that the
   reason is stored.
8. **Selection with many players.** With several thousand players (1), hundreds of hijackings, orders and changes
   of owner happen per day. It is not written what makes it into the bulletin or whose name.
9. **The Because line and the NPCs' memory are two registers.** The NPC remembers 10-15 experiences (9.3). The chain
   above stretches over three weeks. It is not written whether the line reads the simulation's log or what an NPC
   remembers.

### Proposals

- Give every event a Because line, not only every contract, and let every line point to the next link so that the
  thread can be followed three or four steps back from any notice in the Harbor Bulletin.
- Decide that the Because line and the Harbor Bulletin contain only what is publicly known: what a witness, a black
  box or a booked entry has left behind. "Hijacked by unknown parties" is then a valid line, and it becomes
  "hijacked by the Crater Crew" only when someone has handed in the box.
- Let what is not public be a commodity: the next link in the thread is sold as a data core or comes as a rumor
  with a source. Then point 2 feeds the missions in 9.7 instead of short-circuiting them.
- Give aggregate causes a form in the bulletin: "Customs revenue has fallen three weeks in a row, so patrols are
  pulled in", with the number visible.
- Let the line name the largest cause and show the others one keypress away, in the same way as the signature's
  five channels in 3.1.
- Write a selection rule for the bulletin: what touches the reader's town, the reader's contracts and the reader's
  own traces first.

---

## Point 9: A siege is worth the effort

**The question:** why does anyone attack, and why does anyone defend?

### Starting position

Guild F (the defender) owns a town on the highlands with a Meridian charter, power plant, wall, market, clinic with
a neural terminal and a protected harvester zone over a rich vein (10.3). The town has three nodes: power station,
lock and relay mast (10.4). It receives NPC deliveries at its gate (10.2). Guild A (the attacker) wants it.

### The course

**1. The declaration.**

- A declares a siege with Meridian, which issued the charter, and lays down a bond in cells (10.4).
- The bond is forfeited if A fails to show or loses. Its size, its recipient and whether it is returned on victory
  are not written **[gap]**.
- How long the notice is between declaration and window is not written **[gap]**.
- F has chosen a three-hour window in advance (10.4). How often it recurs and whether it can be moved after a
  declaration is not written **[gap]**.

**2. Phase 1: the blockade (at any time until the window).**

| | Attacker A | Defender F |
|---|---|---|
| **Does** | Hijacks incoming convoys. Sabotages harvesters outside the protected zone, power lines and relay masts (10.4). | Escorts, repairs, drives around. |
| **Spends** | Ammunition, cassettes and wear (8.7). Time: the blockade bites only as long as someone stands there. | Escort wages, spare parts, lost cargo. |
| **Wins** | The hijacked cargo, as real goods. | Nothing, except what gets through. |
| **Result** | | The NPC haulers avoid the route after the first hijacking until F posts a paid escort contract (8.5). A single hijacking thus closes the NPC deliveries. The masts that are knocked out mean F no longer sees its hinterland (9.8). |

What the blockade actually drains:

- **Cells:** the town has its own power plant (10.3), and low-grade fuel isotopes exist in all biomes precisely so
  that no one can strangle basic energy (8.2). If F has an isotope harvester in the protected zone, the blockade
  cannot reach the power.
- **Ammunition and coolant:** must be hauled in. Here the blockade bites.
- The blockade therefore decides in practice how much ammunition and sensor support F has in the window, not how
  much power.

**3. Phase 2: the window (three hours).**

- A wins by holding two of three nodes for ten minutes in a row (10.4).
- The bunch is held back by large signature, a worse shared lock across five gunners and area weapons that hurt
  one's own (3.7). Two nodes must be held at once, so A splits into at least two groups.
- Area weapons have expensive ammunition, a missile costs as much as a week's lease, and heavy suits draw cells
  (7.3). It is A's and F's largest running expense during the window.

What a death costs during the siege:

| | Attacker A | Defender F |
|---|---|---|
| **Wakes** | In "any safe allied town" (7.6). The nearest neighbor in the grid is 10-15 minutes away (4). | At their registered clinic, which can lie in their own town (7.6, 10.3). |
| **Away from the fight** | Three minutes of shock plus the trip: 13-18 minutes. | Three minutes of shock plus the way to the node: three to five minutes. |
| **Loses** | The contents of backpack and harness, that is the ammunition, which is left lying with the enemy (7.3). 10 % on the chips, then 30 minutes with no new wear (7.6). | The same, but they refill from the town's stores if the blockade left any. |

The consequence for the ten minutes: every defender who dies is back within the same holding period, up to two or
three times. Every attacker who dies is gone the whole period. A must therefore knock out each defender several
times without losses of their own, or have emptied the town's ammunition in phase 1 so that the defenders come back
with an empty harness. Phase 1 and phase 2 connect here in the way the text intends.

**4. Outcome.**

| | If A wins | If F holds |
|---|---|---|
| **A** | Gets the control core, charter and protected zone (10.4). The bond: not written. | Loses the bond, the ammunition and what the dead left. Keeps the cargo from phase 1. |
| **F** | Loses core, charter and zone: everything the guild built together. The members' private premises and storage remain (10.4). | Keeps the town. Gets what A's dead left. The bond: not written who gets it. Has lost convoy cargo and infrastructure. |
| **Residents outside the guild** | Keep premises and storage. Get a new landlord. | Unchanged. |

**5. Aftermath.**

- A has "a town with tenants to win over" (10.4). If the tenants and the NPC traders (10.3) leave, trade dries up,
  and a hub town whose trade dries up loses its station (4.5). A therefore has reason not to plunder.
- F's members have premises, storage and perhaps harvesters in a zone where A's guards and rules apply (3.3).
- F can declare a siege back, against a bond, in the window A chooses. Nothing in the text prevents it from
  happening at once **[gap]**.

### Why does anyone attack?

The reasons that stand in the text:

- **The position.** A protected harvester zone over a rich vein (10.3, 5).
- **The toll.** A hub town has its own customs station (4.5), and "power over a toll rate" is what is meant to keep
  a guild (2.4).
- **The name.** A point on the map, and the charter of the first town on a new planet (14.7).
- **The loot in phase 1.**

Each tested:

- The position: the harvester cap is 2-3 per player (5), so the zone does not give the guild more harvesters, only
  better land. The vein runs dry (8.1), and the town cannot be moved.
- The toll: applies only to hub towns. Who gets the toll in a player-owned hub town is not written **[gap]**.
- The loot: the cargo in phase 1 can be taken without a declaration, as "ordinary robbery" (10.4). That is no
  reason to lay down a bond.
- The alternative: the wilderness "goes on for hours" (4.5) and is free to build on. A can build a town of their own
  without a bond and without an opponent.

What remains is the name and, for a hub town, the toll. What a town without hub town status gives its owner in
cells is written nowhere: no rent, tax, market fee or charging fee is mentioned for player towns. The calculation
"bond plus ammunition against the town's yield" therefore cannot be set up.

### Why does anyone defend?

- **Guild F:** everything it built together is at stake. That reason is strong and clear.
- **Residents outside the guild:** nothing. Their premises and storage are their own whoever wins (10.4). They
  rather have reason to stay out of it and stay on good terms with both.
- **Meridian:** has promised "security guarantees" for the charter (13) but does nothing during the siege according
  to the text, and has moreover received the declaration.

### Answer

**No, not as the text stands.** The defender has reasons. The attacker's reasons exist in words but not in goods:
the only thing that can safely be counted as earned is the cargo from phase 1, and that needs no siege. The course
itself holds together: a blockade that becomes an ammunition shortage, and an ammunition shortage that decides ten
minutes. What is missing is what a town is worth, what the bond is and how often the whole thing can be repeated.

### Gaps and contradictions

1. **The town owner's income is not written** (10.3, 10.4, 4.5). The megacity's premises pay tax to the district
   (10.1). For player towns no rent, tax or fee is mentioned, and it is not written who gets the toll in a hub
   town. Without that, "conquer" has no yield.
2. **Phase 1 contradicts no duty to be present** (10.4 against 3.6). The blockade is to "drain the town's
   reserves". Either the town consumes reserves while the owners are away, and then they lose something by being
   absent, or it consumes nothing, and then a blockade drains nothing and only stops refilling.
3. **The blockade cannot reach the power** (10.4 against 8.2, 10.3). 10.4 names cells first among what is drained.
   8.2 spreads energy over all biomes so that no one can strangle it, and the town has its own power plant.
4. **The bond is undetermined** (10.4): its size, who gets it, whether it is returned on victory, and whether
   several guilds can declare at once.
5. **The window is undetermined** (10.4). "Regular cycle" can be every day or every month. The owner chooses the
   time, and nothing prevents a time in the middle of the night for the attacker, despite the words "prime time". It
   is not written how long a notice applies or whether the window can be moved after a declaration.
6. **Meridian guarantees the town and sells the right to besiege it** (13 against 10.4). What "security guarantees"
   then mean is not written.
7. **The declaration makes robbery lawful, also against third parties** (10.4). Without a declaration the blockade
   is "ordinary robbery". With one it is something else. An independent hauler delivering to the town is then robbed
   without the robber getting a price on their head, and it is not written whether they are compensated (see point
   4).
8. **Assault on charter convoys and siege do not fit together** (10.2 against 10.4). 10.2 says that an assault on an
   NPC convoy to a charter town freezes the "town council's" assets and makes "the guild" an outlaw, which only makes
   sense if it is the town itself that assaults. What holds for an attacker who hijacks the same convoy during a
   declared siege is not written.
9. **Rebirth strongly favors the defender** (7.6, 4). Three to five minutes against 13-18 per death, see the table.
   It may be intended, but together with ten minutes in a row it means the outcome is almost entirely decided by the
   ammunition situation after phase 1. Whether the clinic in the besieged town can be knocked out or counts as
   "safe" is not written.
10. **No protection after a conquest** (10.4). The loser can declare again at once, and a large guild can take town
    after town. The only brake is the bond, whose size is not written.
11. **The guild's common property is not delimited** (10.4). "Private premises and storage" remain. Whether the
    guild's storage, treasury and the power plant's charged cells go with the control core is not written. The
    members' harvesters in the zone remain under the new owner's "rules" (3.3), and 3.4 lets them be emptied and
    switched off.
12. **Letters of freedom and factions as attackers** (13, 10.4). A town with a letter of freedom can be subjected to
    Meridian's "military security expeditions". It is not written whether they are declared with the Outland League
    against a bond and run in the town's window, or are something else.
13. **The loss rule is kept to the letter but hardly to the spirit** (3.4). The town is not lost "overnight", but
    months of building can go in ten minutes in a window, and the loser takes nothing of the common property with
    them.

### Proposals

- Write the town owner's income: a fee on the market, rent for plots, a charging fee at the power plant, and for hub
  towns a share of the toll. Then both attack and defense have a yield to count on.
- Set the bond as a share of the town's booked value (8.3), and let it go to the defender if they hold. Then the
  defender has something to win, and the attacker pays in proportion to what they want to take.
- Set the window: one per week, at a time within fixed evening hours for the world, with at least a few days'
  notice and no right to move it after a declaration.
- Rewrite phase 1 so that it agrees with 3.6: the blockade stops refilling, and what is consumed is what the
  defenders themselves use and what goes to running costs such as the guards' wages. Strike cells from the list of
  what is drained, or say that it applies to towns without their own isotope source.
- Give the losing owner something to take with them: the guild's storage and treasury count as private, and the
  control core changes owner against a redemption price in the style of the bankruptcy auction in 8.3.
- Add a grace period after a settled siege, for example one season, before the same town can be declared again.
- Say what Meridian's security guarantee is: for example that Meridian only accepts a declaration against a charter
  town from a guild that itself has a charter, and that the bond is then higher.
- Give residents outside the guild a reason to choose a side: fees and rules that the new owner may change only
  after a time, or a vote that weighs in on who gets the charter.
- Say that a declared siege makes lawful only attacks on the town's and the guild's own transports. Assault on
  independent haulers is robbery as usual.
