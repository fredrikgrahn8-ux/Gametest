# The economy and scale model: what it shows

Paper test of five of the assumptions in [the game concept](../game-concept.md), section 15: the economy (2), the
player count (3), the size of the world (8), trade between worlds (11) and the pressure of the minor factions (12).

- The model: [`economy_model.py`](economy_model.py). Run with `python3 docs/model/economy_model.py`.
- Output of the run this text is based on: [`output.txt`](output.txt).

## What the model is and is not

**All numbers in the model are my assumptions, not measurements.** There is no game to measure on. The model
therefore cannot say what a harvester should yield or what a cell should be worth. What it can do is find
structural faults: deadlocks, growth that runs away and quantities that do not follow when the player count
changes. A conclusion counts as structural when it still stands if an assumption is halved or doubled, and for
each finding I say whether it does.

The model is seven separate parts (A-G), not one coherent simulation. *N* means concurrent players at peak. Per
concurrent player I count six active accounts and nine hours played per day.

## Answers in brief

| Item | Question | Answer |
|---|---|---|
| 2 | Is there a state the economy cannot get out of? | **Yes, one.** The megacity gets stuck after a blockade if its own fixed costs depend on trade. Two rules remove it (finding 4). There is also a built-in flood of ore (finding 2). |
| 3 | Does it work at zero players and at thousands? | **From zero to about a thousand: yes.** Above about a thousand the megacity's fixed resources run out one by one, and the world becomes a different kind of economy (findings 1 and 3). |
| 8 | Is the world the right size? | **For 50-1,500 concurrent: yes.** For 5,000 in one world: no, not with a megacity and three hub towns a quarter of an hour apart (finding 3). |
| 11 | Do several worlds hold together without one being drained? | **Yes**, if the cargo hold is big enough and each world has something it is best at (finding 7). |
| 12 | Do the threats grow out of the economy without taking over? | **They do not take over.** The risk is the opposite: they disappear. Outlaws are wiped out if the hunt is too effective, and a threat with a heart does not survive a month above a few hundred players (findings 5 and 6). |

The most important single result: **"should work at every player count" does not hold within one world.** It
holds if the answer to more players is more planets, which the concept already has.

---

## Finding 1: The megacity's energy lasts for about a thousand players

The world's energy need grows with the players. The megacity's own sources (base load and high-purity isotopes
from the mountains) are fixed. Somewhere they run out.

| Concurrent players | 0 | 50 | 500 | 1,500 | 5,000 |
|---|---|---|---|---|---|
| Energy need (cells/day) | 39,000 | 45,000 | 97,000 | 233,000 | 834,000 |
| Of which the megacity's base operation | 76% | 67% | 31% | 13% | 4% |
| Covered by Meridian (sealed) | 100% | 100% | 100% | 73% | 20% |
| Covered by player power plants (unsealed) | 0% | 0% | 0% | 27% | 80% |
| Harvesters on low-grade fuel | 0 | 0 | 0 | 1,050 | 11,100 |

**The breaking point is at 1,130 concurrent players** with my numbers. When one assumption at a time is halved or
doubled it lands between 480 and 2,200. That there is a breaking point is thus structural. Where it lies is a
setting.

What it means:

- **Below the breaking point Meridian's monopoly is real.** All energy is sealed, and player power plants serve no
  economic function other than avoiding a fee.
- **Above the breaking point the unsealed energy carries the world.** At 5,000 players four fifths come from player
  power plants, and the megacity's own operation is four percent of everything. The megacity has become a small
  customer.
- It is a property one may want: *sparse worlds are Meridian's, crowded worlds are the free builders'.* But it
  should be a choice, not something that happens.

**Your decision on the seal turns out to be what lets the economy grow past the breaking point.** Without unsealed
energy the world would have become short of energy at just over a thousand players.

## Finding 2: The harvesters yield much more ore than the world can use

| Concurrent players | 0 | 50 | 500 | 1,500 | 5,000 |
|---|---|---|---|---|---|
| Ore need, all sinks (tons/day) | 3,200 | 3,400 | 4,600 | 7,500 | 18,500 |
| Capacity (harvesters not on energy) | 11,600 | 15,700 | 52,500 | 113,900 | 207,600 |
| Capacity / need | 3.6× | 4.6× | 11× | 15× | 11× |

The surplus stays between 6× and 23× at 500 players when the assumptions are halved and doubled. The cause cannot
be tuned away: **harvesters work around the clock, wear arises only when someone plays.** With the concept's
ceiling there are 11 harvester hours for every hour played, whatever the player count. Every hour played must
therefore consume what eleven harvester hours yield, or there is a surplus.

What it means:

- **Bulk ore becomes almost worthless.** The price falls toward what it costs to mine and haul it. The concept's
  sentence that bulk is "the backbone of the freight jobs" and gives the beginner an income does not hold as
  written.
- **The NPC prospectors become unemployed.** At zero players 30% of their harvesters are needed. Already at 50
  players none are needed, if players always go first. An NPC without income ends up in the faction's service
  contracts, and the cost ends up with the faction.

What the model does not capture: it counts ore as a single good. The concept's six material properties mean that
only a small part of the deposits is good enough for a given thing, and that part is scarce. That eases the
problem for crafting but not for bulk.

## Finding 3: The geography carries 50 to about 1,500 players

Twelve and a half minutes at 70 km/h is 14.6 km. Three spokes and a ring between the hub towns is 120 km of main
road.

| Concurrent players | 0 | 50 | 500 | 1,500 | 5,000 |
|---|---|---|---|---|---|
| Encounter on the main road every | 61 s | 53 s | 25 s | 11 s | 4 s |
| Vehicles per km of main road | 0.8 | 1.0 | 2.1 | 4.6 | 13.4 |
| Nearest player in the wilderness, radius 25 km | - | 5.0 km | 1.6 km | 0.9 km | 0.5 km |
| Harvesters per km², radius 25 km | 0.3 | 0.4 | 1.4 | 3.5 | 11 |
| Nearest player, radius 80 km | - | 16 km | 5.0 km | 2.9 km | 1.6 km |
| Harvesters per km², radius 80 km | 0.03 | 0.04 | 0.13 | 0.34 | 1.1 |

- **At the empty end it works.** A hundred NPC haulers on the roads give an encounter a minute even with no
  players. The arteries live.
- **At 500 it is dense but reasonable**: a vehicle every twenty-five seconds on the main road, another player
  within a kilometer and a half in the wilderness.
- **At 5,000 the main roads are a queue** (13 vehicles per kilometer) and the wilderness a forest of harvesters
  (11 per km², one every three hundred meters). The quiet wilderness is gone.
- **A deeper wilderness solves half.** With a radius of 80 km, a good hour from the megacity to the edge, the
  wilderness at 5,000 players is as sparse as it is at 500 with 25 km. But the main roads are just as long and just
  as full, and 11,000 sites for low-grade fuel are needed where a small world has 1,000.

**Three things run out at about the same player count**: the megacity's energy (1,130), a fixed patrol budget
(around 1,000, finding 5) and the space of the main roads. That they coincide is partly my numbers. The pattern is
structural: everything the megacity provides in a fixed amount gives a limit when the players grow in number.

## Finding 4: The megacity has a deadlock, and two rules remove it

I let a blockade halve the deliveries for thirty days and empty the megacity's treasury, and saw whether trade came
back.

| Case | Trade after 100 days | Recovered |
|---|---|---|
| a) All income depends on trade | 0% | never |
| b) As a, plus change of power with new capital | 120% | 9 days after the blockade |
| c) Base load covering two thirds of the fixed costs | 0% | never |
| d) As c, plus change of power | 120% | 9 days |
| e) Base load covering the whole fixed costs | 120% | 4 days |

The spiral looks like this: empty treasury, the city cannot offer a price that covers the suppliers' costs, nobody
delivers, no income, the treasury stays empty. The simulation really shows only an inequality:

> **The megacity comes back by its own strength if and only if its income that does not depend on trade covers its
> fixed costs.**

Two thirds is not enough (case c). The change of power in the concept works (cases b and d), but only if someone
has capital to inject and the city runs at a profit in the normal state. At zero players there is no such buyer
except the other factions.

Shuttle day is not part of this simulation. My judgment is that the ship does not save a city in this state on its
own, since a city without trade has nothing to sell to it.

## Finding 5: The outlaws do not take over, but they can disappear

Loss to outlaw crews as a share of all trade, mean over the last two year cycles:

| Case | 0 | 50 | 500 | 1,500 | 5,000 |
|---|---|---|---|---|---|
| Fixed patrol budget, nobody reacts | 0% | 0% | 0% | 6.7% | 14.9% |
| Fixed patrol budget, the world responds, the outlaws can hide | 0% | 0% | 0% | 1.2% | 3.1% |
| Patrols paid with half the toll, nobody reacts | 9.6% | 9.6% | 9.6% | 9.6% | 9.6% |
| Patrols paid with half the toll, response, easy hunt | 0% | 0% | 0% | 0% | 0% |
| Patrols paid with half the toll, response, they can hide | 1.7% | 1.7% | 1.7% | 1.7% | 1.7% |

"Response" is the concept's three mechanisms: the NPC haulers' risk memory, bought escort and bounties.

- **With a fixed patrol budget there are no outlaws at all up to 500 players.** The patrols are too strong for so
  small a trade. At 5,000 without countermeasures they take 15% of trade and are strong enough to hold a node 87%
  of the time. The pressure thus does not follow the player count in a good way.
- **If the patrols are paid with a share of the toll the pressure is the same at every player count.** It also ties
  in with the customs war: more smuggling gives less toll, fewer patrols and more outlaws.
- **If the hunt is equally easy however few they are, they are wiped out.** Each cell in bounty then destroys more
  of the outlaws' capital than a cell in loot builds up. The pressure disappears entirely.
- **If few outlaws are hard to find the loss settles at a couple of percent**, with a peak during the summer haze.
- **In no case where the world responds do they become strong enough to take a node.** The concept's "they take
  space" happens only where nobody pays to stop them.

## Finding 6: A threat with a heart does not survive a month above a few hundred players

Stock after two years (share of full) and the day the stock is under ten percent, so that the heart lies exposed:

| | 50 | 500 | 1,500 | 5,000 | Limit |
|---|---|---|---|---|---|
| The Works, one, 400 drones | 79%, never | 8%, day 28 | 8%, day 6 | 7%, day 0 | N = 220 |
| Nests, six of 300 animals | 95%, never | 50%, never | 8%, day 42 | 8%, day 6 | N = 630 |
| Nests, sixty (world with 80 km radius) | 99%, never | 95%, never | 85%, never | 50%, never | N = 6,300 |

The limit is the player count where the demand for the loot (drone cores, tissue) exceeds what the stock can at
most regrow. Demand grows with the players, regrowth does not.

- **At 50 players the Works is a fixture of the landscape.** Nobody can get at it.
- **At 500 it is hunted down in four weeks**, at 1,500 in a week.
- **A price ceiling does not save the heart.** If shuttle day sells the same good, the import price sets a floor
  for how far the hunt pays off (8% of the stock instead of 1%), but the floor lies below the level where the
  heart is exposed.
- **Numbers save it.** Sixty nests in a big world can take 5,000 players.

With the rule "a heart that has been taken is taken", everything unique in a world of 1,500 players is gone in the
first week.

## Finding 7: Trade between worlds evens out the prices, and no world is drained

Two worlds, two goods, one ship a week that moves goods from the cheaper world to the dearer.

| Case | Price gap ore | Price gap components | Money A / B |
|---|---|---|---|
| A rich in ore, B in components, big cargo hold | 100% → 12% | 100% → 12% | 0.99 / 1.01 |
| Same, small cargo hold | 100% → 163% | 100% → 11% | 0.61 / 1.39 |
| B richer in both goods | 100% → 11% | 100% → 12% | 0.46 / 1.54 |
| B richer, but mostly in components | 41% → 4% | 158% → 12% | 0.45 / 1.55 |

- **With a big cargo hold the price gap falls to the freight cost** (12%), and the money stays evenly spread.
- **With a small cargo hold only the dear good is evened out.** The money gathers in the world that sells it, and
  the other world's prices fall across the board. The size of the cargo hold thus decides whether it pays for
  players to haul themselves: a small ship leaves large margins to them.
- **A world that is poorer in everything is not drained.** It loses about half of its money, then its prices have
  fallen so far that trade stops or goes the other way.

One thing the model does not count, and which is particular to this game: **money is energy.** A world that loses
half of its cells does not just have lower prices, it has less to run on, since a harvester draws the same number
of cells whatever the price level. A world with a deficit in practice pays with energy, and must be able to charge
it itself. Players who move between worlds are not included either.

## Finding 8: Saving is a cost, not a danger

Money put in a pile must be charged as energy that is never used. If the players save 10% of their turnover, 7-9%
more energy must be charged. At 30% it is 22-27%, and the breaking point in finding 1 moves from 1,130 to 825
players. The piles stand still if running fees (rent, license, lease) take 0.2-0.5% of the wealth per day. There
is no spiral here.

---

## Proposed changes to the concept

The table is the proposals as they looked after the run. What was decided is in the section *Decisions* below.

| # | Proposal | Answers | Cost |
|---|---|---|---|
| 1 | **A cap per world of about 1,000-1,500 concurrent players. More players means more planets.** | Findings 1, 3, 6 | "Every player count" then applies to the cluster, not to the single world. |
| 2 | **The megacity's base load covers its own fixed operation.** Geothermal and the reactor reserve are enough for patrols and base industry without trade. | Finding 4 | The megacity cannot be starved out entirely by a blockade. |
| 3 | **A buyer of last resort at bankruptcy.** Proposed: the shipping line behind the shuttle day ship, which takes over assets nobody else bids on. | Finding 4 | An outside actor with capital. It is already in the story. |
| 4 | **The patrols are paid with a share of the toll.** | Finding 5 | None. It ties the pressure to the customs war. |
| 5 | **Few outlaws are hard to find.** The Strait Guild's harbors hide them, and the hunt requires tracking. | Finding 5 | Bounty hunting becomes more work, which the concept already wants. |
| 6 | **The harvester's yield is set by the sinks, not the other way around**, and bulk gets sinks that run around the clock: lease paid in ore, the harvester's own wear, upkeep of walls and roads. | Finding 2 | Harvesters yield less than one expects from a machine that runs around the clock. |
| 7 | **"Players first" applies to contracts, not to the NPCs' own deposits.** NPC prospectors have leases that players cannot take, and the megacity's base needs are sized after them. | Finding 2 | Part of the market is not open to players. |
| 8 | **A heart is reached only in a window**, in the same way as a siege: the Works' cooling cycle, the spring flood that exposes the nest's entrance. Between windows the stock can be hunted but not finished. | Finding 6 | A threat cannot be ended at any time. |
| 9 | **The number of threats follows activity.** More harvesters give more nests, more traffic more outlaws, more pirate chips more of the Overwritten. The machines are the exception and stay rare. | Finding 6 | None. It is mostly already in section 12.5. |
| 10 | **Each world is generated with at least one thing it is best at in the cluster, and with its own energy sources.** | Finding 7 | One more rule in world generation. |

Proposal 1 is the one that decides most. If you take it, several of the other problems fall away by themselves,
and the rest become settings. If you do not, the megacity's energy, patrols, roads and needs must all grow with the
player count, and the concept's fixed geography (one megacity, three hub towns, a quarter of an hour apart) must
give way.

## Decisions

The owner took a position on the ten proposals. The decisions are entered in `game-concept.md`.

| # | Question | Decision | Where in the concept |
|---|---|---|---|
| 1 | Cap per world | **No cap.** The world grows with the population: the megacity expands and new hub towns appear. | 1, 4.5 |
| 2 | The megacity's base load | Covers the whole base operation. | 8.3 |
| 3 | Bankruptcy without a buyer | The shipping line behind shuttle day is the buyer of last resort. | 8.3 |
| 4 | Patrols | Paid with a share of the toll. | 9.2 |
| 5 | Outlaws | Hard to find when they are few. | 12.4 |
| 6 | The flood of ore | **The cassettes set the limit**: a harvester runs one to two days per charge. | 5, 8.7 |
| 7 | The NPCs' livelihood | Their own leases, and those left over change trade to services. | 8.5 |
| 8 | Hearts | Reached only in a window. | 12.1, 12.5 |
| 9 | Number of threats | Follows activity, except the machines. | 12.5 |
| 10 | The worlds | Each world has an export advantage and its own energy. | 14 |

Two of the decisions go beyond what the model has tested:

- **Decision 1 departs from the proposal.** The model shows that fixed resources give a limit at about a thousand
  players. The decision removes the limit by letting the resources grow. Whether the megacity and the hub towns
  manage to grow in step with the players, and what happens meanwhile, is not counted. It is item 13 in the
  concept's section 15.
- **Decision 6 changes the premise for finding 2.** With cassettes that last one to two days, extraction follows
  the visits instead of the number of owners, and the 11 harvester hours per hour played no longer apply. How big
  the surplus then becomes depends on how often owners recharge, and that is not counted.

A consequence I had to decide myself: a harvester with empty cassettes is without power, and the concept let
anything that had stood without power for 48 hours on free land become salvage. I have given harvesters waiting
for cassettes a grace period of two weeks, and no grace period at all as long as the lease is paid. Change it if
you meant otherwise.

## Recalculation after the decisions

Three things were not counted after the decisions: a world that grows (decision 1, item 13), the cassettes
(decision 6) and three developed worlds instead of two. They are counted in
[`economy_model2.py`](economy_model2.py), which reads the assumptions from the first model. Output:
[`output2.txt`](output2.txt). All new numbers are assumptions.

| Item | Answer after the recalculation |
|---|---|
| 13. The world grows with the population | **Partly.** The megacity keeps up with a growth of about a hundred concurrent players a week. If the world grows faster an energy shortage arises that lasts months. One build at a time is a cap in disguise. |
| 2 and 3. The economy and the player counts, with cassettes | **Holds.** The ore surplus shrinks but does not disappear. |
| 11. Several worlds hold together, with three worlds | **Holds.** No world is drained, and the sparsely populated world becomes the richest per player. |

### Finding 9. The megacity keeps up with a hundred new players a week, not more

A world goes from 500 to 5,000 concurrent players. The megacity decides on a new reactor step when its own energy
is 85% used. A step gives 50,000 cells per day, requires 20,000 tons and takes at least three weeks.

| Growth to 5,000 in | Days with energy shortage | Largest shortage |
|---|---|---|
| 4 weeks | 261 | 68% |
| 13 weeks | 254 | 52% |
| 26 weeks | 232 | 30% |
| 52 weeks | 0 | 0% |

- The need grows by about 165 cells per day for each new concurrent player. A step every third week is enough for
  about a hundred new players a week.
- What limits is the build time and that the megacity builds one step at a time. The material is enough: the ore
  surplus fills a step in a few days. With a build time of 60 days the shortage is 58% and lasts more than a year.
- That the megacity decides earlier or looks ahead helps little (232 days becomes 196-211). It does not change
  the pace.
- The players' power plants cannot fill the gap. The geography gives about a thousand sites for low-grade fuel,
  and they cover at most 20% of the need. New hub towns that widen the cultivated area help, but not enough.

**What it means:** The decision "no cap" holds under calm growth. In a rush, for example a launch, the world gets
an energy shortage of up to two thirds of the need. Then the price of cells rises, and whoever has a power plant
profits from it. It can be a good story if it lasts weeks, and a bad one if it lasts a year.

**Proposal:** Let the megacity run several builds at once when the shortage is large, so that the pace follows the
need. Also give players and factions a way to speed up a build with material and work, so that the shortage
becomes something to act on and not something to wait out.

### Finding 10. A built-out world that shrinks stands with six times too much energy

After the expansion the megacity has about a million cells per day. If the world falls back to 1,000 concurrent,
15% is used. Section 4.5 says the world can shrink, but not what a reactor nobody needs costs, or who shuts it
down.

**Proposal:** State that a reactor step costs upkeep in parts and that the megacity mothballs steps when they do
not pay. Otherwise the price of cells sinks toward zero in a world that loses players.

### Finding 11. The cassettes reduce the flood of ore but do not stop it

A harvester runs 1.5 days per charge. How much is mined depends on how often the owner comes by:

| The owner visits every | Uptime | Ore, capacity against need (500 concurrent) | (5,000 concurrent) | Share of the owner's play time |
|---|---|---|---|---|
| 1.5 days | 100% | 11.4 times | 23 times | 33% |
| 3 days | 50% | 6.8 times | 12 times | 17% |
| 7 days | 21% | 4.2 times | 5.3 times | 7% |
| 14 days | 11% | 3.2 times | 2.9 times | 4% |

- Even if the owners come only every other week there is three times more ore capacity than need. At 500 players
  the NPC prospectors' harvesters account for most of it.
- Keeping 2.5 harvesters running without a break takes a third of an average owner's play time. It is not a duty
  to be present in the rule's sense, since nothing is lost, but it is a chore.
- The megacity's builds (finding 9) are a new big sink for ore. A step requires 20,000 tons, and a world heading
  for 5,000 players needs about fifteen.

**What it means:** The decision does what was intended. The surplus that remains is no deadlock: it presses the
price of bulk ore, and it is the megacity's builds and the players' own builds that are to take it up.

### Finding 12. Three worlds: none is drained, and the sparse world becomes the richest per player

Three worlds with an export advantage each, one ship a week. Money per player after thirty years, where 1.00 is
the starting point:

| Distribution of the players | The largest world | The middle | The smallest |
|---|---|---|---|
| Equal | 1.00 | 1.00 | 1.00 |
| 60 / 30 / 10% | 0.91-0.94 | 0.92-0.97 | 1.44-1.76 |
| 90 / 8 / 2% | 0.95-0.97 | 0.98-1.39 | 1.51-2.61 |

- No world loses more than a tenth of its money. In the model with two worlds the poorer one lost half. With an
  export advantage each, trade is mutual.
- The smallest world's specialty is a scarce good in the whole cluster, so the few who live there are paid well.
  The economy itself thus draws players toward the sparse planet. That supports the decision not to steer the
  players.
- With a small cargo hold the price differences between the worlds grow instead of shrinking. The cargo hold of
  the shuttle day ship decides how much it pays to haul oneself.

### Finding 13. Three megacities carry more players, but only if they spread out

A megacity's own energy lasts for about 1,130 concurrent. With three megacities and an even distribution, nobody
needs to expand until the cluster has 3,400. With 90% on one planet it reaches its limit already at 1,260. A
megacity with not a single player breaks even: its energy need is 39,000 cells per day, and the base load covers
it.

### What remains after the recalculation

| # | Question | From |
|---|---|---|
| 1 | Should the megacity be able to build several steps at once, and should players be able to speed things up? | Finding 9 |
| 2 | What does unused energy cost, and who shuts down a reactor in a world that shrinks? | Finding 10 |
| 3 | Is it intended that full operation of the harvesters takes a third of the owner's play time? | Finding 11 |
| 4 | How big should the shuttle day ship's cargo hold be against what players haul themselves? | Finding 12 |

## Assumptions

The most important ones. All are stated with a comment at the top of `economy_model.py`.

| Assumption | Value | Conclusions that hang on it |
|---|---|---|
| Accounts per concurrent player, hours played per day | 6 and 9 | All. The ratio of 11 harvester hours per hour played follows from these two and the concept's ceiling. |
| Share of accounts with harvesters, harvesters per owner, share in operation | 40%, 2.5, 70% | Findings 2 and 3. |
| Energy per hour played | 12 cells | Finding 1: the breaking point goes from 2,170 to 580 when the number goes from 6 to 24. |
| The megacity's base load and high-purity isotope sites | 20,000 cells/day, 150 sites | Finding 1. |
| Ore per harvester per day | 20 tons | Finding 2: the surplus goes from 6× to 23×. |
| NPC actors | 300 prospectors, 200 haulers, 100 others | Findings 2 and 3. |
| Speed and travel time | 70 km/h, 12.5 min | Finding 3. |
| Growth of outlaws and threats, effectiveness of the hunt | see the code | Findings 5 and 6. The levels are arbitrary, the thresholds and directions are not. |

## Limitations

- **The parts are not coupled.** The outlaws' loot does not affect the megacity's treasury, the energy shortage
  does not affect the ore price. A coherent simulation could show interactions that this one does not see.
- **The megacity is a single treasury.** The conflict between Meridian and the Iron Union, and the possibility that
  one falls while the other is rich, is not included.
- **The behavior rules are mine.** How suppliers respond to price, how hunters respond to bounties and how
  haulers respond to risk are reasonable guesses. The simulation in finding 4 is built to show an inequality and
  shows nothing beyond it.
- **Ore is one good.** The material properties are not included.
- **Players' choices are not included**: what is fun, who quits when they are robbed, who moves to another world.
  That is item 4 in section 15 and cannot be counted.
- **The model has been run, not reviewed.** I found and corrected a rounding error in the search for the breaking
  point during the work. Nobody else has read the code.
