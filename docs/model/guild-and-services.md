# The Guild and the Town's Services on Paper

A paper test of section 10.6 (the guild) and of sections 10.1 and 10.3 (the town's services) in
[the game concept](../game-concept.md). The model is [guild_model.py](guild_model.py), the output
[output-guild.txt](output-guild.txt). It takes its base numbers from [the economy model](economy-and-scale.md),
[the money supply](money-supply.md) and [the structure model](structures-and-crafting.md).

**Everything here rests on assumed numbers. Nothing is a measurement.** There is no game to measure. The paper test
looks for faults in the form of the rules: states that cannot be left, rules that can be got around, and questions
the text does not answer. Where the count decides nothing, it is reasoning, step by step.

## The answers

| Part | Question | Verdict |
|---|---|---|
| The guild (10.6) | Do the rules hold at 5 members and at 200? | **Partly** |
| The town's services (10.1, 10.3) | Do the services pay their way in a small player town of 5–20 players? | **Partly** |

## The base numbers

The numbers come from the earlier models where nothing else is said.

- An account plays 1.5 hours a day (the economy model: 9 hours and 6 accounts per concurrent player).
- One played hour burns 12 cells, and turnover is 1.3 times what is burned (the economy model, the money supply).
  **A household thus spends about 23 cells a day, on everything.**
- Power on the village's power grid costs a third of cassettes (10.3). A clinic draws 15 cells a day, a terminal,
  a workshop and a landing field 10 each (the structure model).
- An NPC actor consumes 40 cells a day (the economy model). That is the floor for a clerk's wage if the NPC is to
  live on it (3.5, 8.5).
- A year cycle is 56 days (4.4, the money supply).

---

# Part 1. The Guild (section 10.6)

## Verdict: Partly

At five members the rules hold: the fee is low, the book is a real check, and a second authorized member can stop
a large withdrawal. At two hundred the steep fee is got around entirely by splitting the guild into small guilds
with contracts between them, and no rule limits how many towns, nodes or harvester sites a guild or a block of
guilds holds. Three things lack a rule that decides the outcome: what happens when the leader disappears, what a
large withdrawal is, and what it costs to declare a feud on a guild of extra accounts.

## What the text says

- A guild is a registered company with its own treasury, its own contracts and its own reputation. It can hold a
  charter and own the common property in its town (10.6).
- At least three members, no cap. The fee is paid continuously, grows per member and grows more steeply the larger
  the guild is (10.6).
- A character is in one guild at a time but takes contracts for anyone (10.6).
- Powers instead of ranks: the treasury, signing contracts, building, admitting and expelling, declaring siege or
  feud, setting the attack window. The guild chooses for itself whether a leader, a council or a vote rules (10.6).
- The book shows every withdrawal, contract and decision with name and time to all members (10.6).
- Large withdrawals are delayed a day and can be stopped by another authorized member. Whoever has emptied a
  treasury carries it in their reputation forever (10.6).
- Between guilds there is no alliance mechanic, only contracts with a bond: joint defense, free passage, shared
  toll (10.6).
- A feud is declared with the faction against a bond. During the feud no patrols step in between the two in the
  corridor and charter land, and fighting costs no reputation. In town the peace holds (10.6).
- A town is run by the guild that holds the charter (10.3). A siege costs a bond that is a share of the town's
  income over a year cycle. If the defender wins, the town gets the bond, and no new siege may be declared for two
  weeks (10.4).
- Every player has 2–3 harvesters. The concept knows that one person can have several accounts (5).

## The cases

### Case 1. A guild of five

Five friends register a guild. Two of them have the power over the treasury.

1. The fee is small. The model sets it at 1% of what a member spends, and the rest of table D is counted from
   that.
2. One of the two withdraws the whole treasury. The withdrawal is delayed a day.
3. The other logs in during the day in 30–80% of cases, depending on how often they play (table E). Then they stop
   the withdrawal, if they learn that it is there.
4. If it is not stopped, it stands in the book, and the one who took it carries it in their reputation.

The rules do what they should. The weakness is that a single other authorized member is a weak guard: half of the
time they are not online during the day.

### Case 2. A guild of two hundred: the fee

The fee per member, as a share of what the member spends (table D). k says how steeply the fee grows.

| k | 3 members | 5 | 20 | 50 | 200 |
|---|---|---|---|---|---|
| 1.0 (straight) | 1.0% | 1.0% | 1.0% | 1.0% | 1.0% |
| 1.5 | 0.8% | 1.0% | 2.0% | 3.2% | 6.3% |
| 2.0 | 0.6% | 1.0% | 4.0% | 10.0% | 40.0% |

The same two hundred players, organized in four ways. Fee in cells a day:

| k | One guild of 200 | Ten of 20 | Forty of 5 | Fifty of 4 |
|---|---|---|---|---|
| 1.5 | 296 | 94 | 47 | 42 |
| 2.0 | 1,872 | 187 | 47 | 37 |

- **Splitting always pays when the fee is steep.** Forty guilds of five pay a sixth to a fortieth of what one
  guild of two hundred pays.
- The split costs almost nothing. Contracts with a bond give joint defense, free passage and shared toll (10.6).
  That is all a large guild needs.
- **A town need not be held by a large guild.** The town requires 25 households (10.3), but the households need
  not be in the guild. A guild of three can hold the charter and have two hundred defenders under contract.
- The steep fee thus does not slow the size. It only decides which form a large block takes: many small guilds.

### Case 3. A guild of two hundred: the book and the badge

- **The book.** All members read all contracts (10.6). At five members everyone knows each other. At two hundred
  there is a spy almost for certain, and they read every convoy contract, every withdrawal and every decision.
  What is a check at five is a leak at two hundred.
- **The badge.** What a member does under the guild's badge counts toward the guild's reputation (10.6). A rival
  guild can let an extra account join, break contracts under the badge and lower the guild's reputation with the
  factions. Expulsion comes afterward. At five it is hard to get in. At two hundred it is easy.

### Case 4. Monopoly: hub town, toll and raw material

**The hub town.** There is no cap on how many towns a guild holds (10.6 says nothing). A player town that has
grown large enough and has a charter becomes a hub town with its own customs station (4.5). Whoever holds the only
town in a region decides lease and toll there (10.3, Rule). The text sets no limit on how fast or how much the
council may raise the lease. An unpaid lease stops the structure, and after a grace period it is packed down
(10.3). With the text as it stands, a guild that has conquered a town can force the inhabitants out with the lease,
even though "their private premises and stock are their own" (10.4).

**The siege makes small towns cheap.** The bond is a share of the besieged town's income (10.4). Table F shows the
bond as days of what the attacker's members spend, in the worst case for the attacker: the whole year's income, and
all of it income from the inhabitants.

| Town's households | Attackers | If 10% of the inhabitants' money is the town's income | If all of it is |
|---|---|---|---|
| 25 | 20 | 7 days | 70 days |
| 25 | 200 | 0.7 days | 7 days |
| 100 | 20 | 28 days | 280 days |
| 100 | 200 | 2.8 days | 28 days |

- For a guild of two hundred, the bond for a town of 25 costs less than what the members spend in a day, if the
  town's income is a tenth of the inhabitants' money. Even if the bond were the whole year's income, it is at most
  a week. It is forfeited only if the attacker loses, and with two hundred against twenty-five the attacker seldom
  loses.
- The two-week bar applies only if the defender wins (10.4). A large guild can take one small town after another.
- The bond thus scares small attackers away from large towns, but not large attackers away from small ones. That is
  the opposite of what a protective rule should do.

**The toll.** The toll is limited by the existence of other roads: the wilderness goes on for hours and is free to
build on (4.5), and the Strait Guild builds roads around the walls (11.4, 9.2). But NPC haulers deliver to a player
town's gate only if it has a Meridian charter (10.2). A guild that holds all the charter towns in a region holds
all the places where NPC deliveries arrive. No rule prevents it.

**The raw material.** The harvester cap is 2–3 per player (5). It limits a person, not a guild. Table G:

| Sites of a scarce kind | Members enough to cover all |
|---|---|
| The economy model's 150 sites for high-purity isotopes | 50–75 |
| An area with 20 rich pockets | 7–10 |

If players may build on the sites of the high-purity isotopes, a guild of fifty to seventy-five can hold all of
them, and with them the raw material behind Meridian's seal (8.2). The concept does not say who may build there.
The Coal Keepers watch such veins (12.4), but not all of them.

### Case 5. A guild of extra accounts

One person has three accounts. That is enough for a guild (10.6: at least three).

1. The guild has its own treasury, its own reputation, and can sign contracts with a bond and declare feud.
2. The reputation is disposable. If the guild breaks a contract, it loses the bond and its reputation (10.6). The
   person registers a new guild against the fee.
3. **The feud is the dangerous part.** The guild declares feud on a guild of two hundred. During the feud no
   patrols step in between them in the corridor and charter land (10.6). The person can now attack the large
   guild's haulers on the routes without the patrol coming, and without any reputation cost. It costs a bond and a
   fee. The text does not say whether the target must consent to the feud, how long it lasts or how large the bond
   is.
4. The other way round: a large guild can declare feud on a small one, again and again. The text sets no bar
   between feuds.
5. Five households from one person's five accounts are a village. The structure test pointed to this (finding 2).
   The decision was that a household is a dwelling the owner has visited in the last month (10.3). That does not
   stop a person with five accounts.

### Case 6. The leader disappears

A guild of twenty is run by a leader who has all the powers. The leader stops playing.

1. No one else has the treasury. The treasury is locked.
2. No one can sign contracts, admit members or declare anything. The attack window stays where it stands.
3. The text names no power to hand out powers. No rule says that the members can take over.
4. The fee is paid continuously (10.6). If it is drawn from the treasury, the treasury runs empty in the end. The
   text does not say what happens to a guild that does not pay, or to the charter and the town it holds.
5. The members can leave and keep what is theirs. The common property stays with the guild (10.6). The town stays
   with a guild that no one runs.

This goes against the spirit of 3.6 ("You never lose anything because you did not log in"): here the others lose
because one person does not log in. The text offers a way out only if the empty treasury counts as bankruptcy,
with an auction (8.3), or if someone besieges the town.

### Case 7. Theft from the treasury

Three ways around the day's delay, which the text does not close:

1. **Many small withdrawals.** "Large withdrawals are delayed" (10.6). The text does not say whether "large"
   applies to each withdrawal or to the sum over a day. If it applies to each withdrawal, the treasury is emptied
   in small steps with no delay.
2. **Expel first.** Whoever has both the treasury and the power to expel expels the other authorized members and
   then withdraws everything. No one is left who can stop it. The text does not say whether expulsion is delayed.
3. **The build.** Whoever has the power to build may be able to pack down the common property and sell it. The text
   does not say whether the power covers that.

The reputation "forever" (10.6) scares someone who cares about their character. It does not scare an extra account
that built trust in order to steal once.

## What the text leaves unsaid about the guild

1. How the fee grows, in numbers, and what happens when it is not paid (10.6).
2. Who may hand out and take back powers, and what happens when the one who has them does not log in (10.6).
3. What a large withdrawal is, whether expulsion is delayed, and whether the power to build includes packing down
   the common property (10.6).
4. Whether a guild may hold several towns, and whether a block of guilds counts as one (10.6, 10.3).
5. Whether a feud requires the target's consent, how long it is, how large the bond is and whether feuds may
   follow one another (10.6).
6. Who may build on sites of high-purity isotopes (8.2, 12.4).
7. Whether the council may raise lease and toll as much and as fast as it likes (10.3).
8. Whether the book shows everything to all members, including the contracts' routes and times (10.6).

## Proposals about the guild

| # | Question | Alternatives | What it costs |
|---|---|---|---|
| G1 | The steep fee is got around by splitting | **a)** Make the fee straight per member and say openly that the fee does not slow size. Slow what is held instead (G2). | Nothing slows size as such. The rule becomes honest. |
| | | **b)** Count the members of guilds one has defense contracts with when the fee is counted. | Makes contracts dearer, though 10.6 wants everything to go through contracts. Hard to explain. |
| | | **c)** Let the fee grow with what the guild holds (towns, charters, nodes), not with the members. | A small guild with one town pays like a large one with one town. |
| G2 | No cap on towns and toll | **a)** One charter per guild. | A block of guilds can still hold many, but each town has its own treasury and book, which can be seen. |
| | | **b)** The charter's tax (13, item 2) grows with how many towns the guild and its contract partners hold. | Meridian must be able to see the contracts. More to count. |
| | | **c)** Let it be and trust geography (4.5) and smuggling (9.2). | The risk that a block holds all the hub towns in a world remains. |
| G3 | The bond makes small towns cheap | **a)** The bond grows with the attacker's size. | Small guilds besiege cheaply, large ones dearly. Needs a rule for blocks of guilds (G1). |
| | | **b)** The bond is a share of the town's booked value (8.3), with a floor. | A poor guild cannot besiege at all. |
| | | **c)** The two-week bar applies also when the attacker wins, for the attacker: a guild may not declare a new siege for two weeks after a victory. | Slows the pace, not the size. |
| G4 | The leader disappears | **a)** A power not used for a season goes to the guild's vote. | A guild that has chosen leader rule is not entirely led by a leader. |
| | | **b)** Every power must be held by at least two. | A guild of three must trust two. |
| | | **c)** A majority of the members can always redistribute the powers. | A majority can stage a coup against the leader. |
| G5 | Theft in small steps and by expulsion | **a)** "Large" counts as the sum over a rolling day, and expulsion of an authorized member is delayed just as long. | The guild's ordinary expenses go more slowly. |
| | | **b)** Two keys: a withdrawal over a daily limit needs a second authorized member's yes. | With an absent second key the treasury stands still (G4). |
| | | **c)** Let it be. Theft is part of the game, and the book shows who. | Extra accounts steal at no cost. |
| G6 | Feud from a guild of extra accounts | **a)** A feud requires the target's consent. | A feud becomes a duel, and whoever wants to force a fight must besiege. |
| | | **b)** The bond grows with the target's size, and it is forfeited if the declaring guild is dissolved during the feud. | A small guild can seldom declare feud on a large one. |
| | | **c)** Only guilds that have existed a year cycle and have a reputation may declare feud, and a bar applies between feuds on the same target. | New guilds cannot feud. |
| G7 | The book and the badge at two hundred | **a)** The book shows withdrawals to all, but contracts only to those who may sign contracts. | Less insight. Theft is harder for ordinary members to see. |
| | | **b)** What a new member does under the badge counts toward the guild only after a season. | An infiltrator gets less done, but the guild can hide new members' crimes for a while. |
| | | **c)** Let it be: espionage is already a crime in the game (3.3). | Large guilds have no secrets. |

---

# Part 2. The Town's Services (sections 10.1 and 10.3)

## Verdict: Partly

Services that a player runs themselves already pay their way in a village of five households, because power on the
power grid costs almost nothing. Services that are to be open around the clock with an NPC clerk need, with the
model's numbers, 10–38 households for a clinic and 37–150 for all four services, so a large town or a town with
money from outside. No state is permanent, but a small town does not get out of a state of wage costs and an empty
treasury by its own strength, and a town near the threshold of five or twenty-five households loses its status
with a single month's absence.

## What the text says a town offers and costs

**Offers.**

- A village (at least five households, a power grid with a power plant, a village assembly) gives a power grid
  instead of cassettes, a neural terminal, a clinic, a square with shops, NPC immigration and a point on the map
  (10.3).
- A town (at least 25 households, a wall, a control core, a charter or letter of freedom) gives a protection zone
  with two-phase protection, customs, a market, a landing field, protected harvester zones and NPC deliveries to
  the gate (10.3, 10.2).
- The services with customers are the Surgeon, the Clinic Doctor, the Cantina Host and the Broker (10.1). "Each is
  a premises that a player runs" (10.1).
- Shop, cantina, clinic, neural terminal and landing pad are open around the clock with an NPC clerk (10.3).
- Whoever dies is reconstructed at their registered clinic (7.6). Chips are changed only at a fixed neural terminal
  in a clinic, a workshop or a player town (7.1).

**Income.** A town has four: rent and market fee, customs, leases in charter land, and payment for clinic, neural
terminal, workshop and landing field (10.3).

**Costs.**

- The common property stands on the place's own plot rights, and they become more numerous with more households
  (10.3).
- The power plant wears in step with the load and uses parts, and a fuel plant uses fuel (10.3).
- NPC inhabitants can be hired for wages, and "a village that cannot feed and pay its inhabitants loses them"
  (10.3).
- A Meridian charter costs a "high tax" (13, item 2). The guild that holds the charter pays its fee (10.6).
- At the same time 10.4 says: "The town consumes nothing of itself."

## The cases

### What the services cost against what the inhabitants can pay

Fixed cost a day (table A1):

| Service | Power on the grid | With an NPC clerk (wage 40) |
|---|---|---|
| Clinic | 5 | 45 |
| Neural terminal, workshop, landing field | 3 each | 43 each |
| All four | 15 | 175 |

Households needed to carry the cost from their own money, if the inhabitants put a given share of everything they
spend on the town's services (table A2). Visitors and customs are not included.

| | 5% | 10% | 20% |
|---|---|---|---|
| Clinic without clerk | 4 | 2 | 1 |
| All four without clerk | 13 | 6 | 3 |
| Clinic with clerk, wage 20 | 21 | 11 | 5 |
| Clinic with clerk, wage 40 | 38 | 19 | 10 |
| All four with clerk, wage 40 | 150 | 75 | 37 |
| All four with clerk, wage 80 | 286 | 143 | 72 |

- **It is the clerk that costs, not the power.** Without a clerk, a village of five carries its services. With a
  clerk, a clinic alone needs 10–38 households at wage 40. Five suffice only if the wage is halved and the
  inhabitants put a fifth of everything they spend on the town's services.
- Table A3 shows the same thing from the other side. With 10% going to the services, a town of 25 can pay each
  clerk 11 cells a day. That is a quarter of what an NPC consumes. Only at about 75 households is it enough for 40.
- **NPC inhabitants do not save the calculation.** An NPC consumes more a day (40 cells) than a household spends
  (23), but if the town pays the wage, it is the town's own money coming back. Only NPCs with income from outside,
  such as NPC traders (10.3), add anything.
- **Money from outside decides.** A town on a route with through traffic has customs and visitors. A town far out
  has only its inhabitants.

### Case: a village of eight households

1. Eight households spend about 190 cells a day on everything.
2. The village has a clinic and a neural terminal (10.3). With a clerk they cost about 88 cells a day. That is
   almost half of everything the village spends.
3. Without a clerk they cost about 8. That pays its way.
4. But without a clerk the service is open only when the one who runs it is online. With a doctor who plays 1.5
   hours in an evening window of five hours, the clinic is open when the customer comes three times in ten
   (table B).

| Those who run the service | Plays 1.5 h | Plays 3 h |
|---|---|---|
| 1 | 30% | 60% |
| 3 | 66% | 94% |
| 10 | 97% | 100% |

5. Two of the town's four paid services compete with what the inhabitants can own themselves. Every workshop has a
   fixed neural terminal (7.1), and a workshop takes two plot rights (10.3). Whoever has their own workshop changes
   chips for free. The customers left are those who do not.
6. The megacity's clinics are open around the clock with an NPC clerk (10.1). Whoever lives in a small village goes
   there.

### Case: a town of 25 households

1. 25 households spend about 585 cells a day. With 10% to services, that is 58.
2. All four services with a clerk cost 175. That does not cover a third.
3. The other three incomes (10.3) must carry the rest: rent and market fee, customs and lease. Customs and lease
   come from traffic and hinterland, that is, from the location.
4. The town also pays the charter's tax (13) and the guild's fee (10.6).
5. A town of 25 with a clerk in every service is thus a town on a route with through traffic. A town far out
   cannot carry it.

### The thresholds of five and twenty-five

A dwelling counts as a household if its owner has been there in the last month (10.3). Table C shows the
probability that a place stays at the threshold in a given month, if each household has a given probability of not
coming there in a month. A break of a month is common in a game that promises that no one loses by being away
(3.6).

| Households | Threshold | 5% away | 10% away | 20% away |
|---|---|---|---|---|
| 5 | 5 | 77% | 59% | 33% |
| 7 | 5 | 100% | 97% | 85% |
| 25 | 25 | 28% | 7% | 0% |
| 27 | 25 | 85% | 48% | 7% |
| 30 | 25 | 100% | 93% | 43% |

- A town of 25–27 households is below the threshold more than every other month, if one in ten is away for a
  month.
- To stay eleven months of twelve, a village needs 6–8 households and a town 28–35.
- **The text does not say what happens below the threshold.** No one appoints a village, and a place is what
  stands on it (10.3). If the town is a village again when it has 24 households, do the protection zone, the
  customs, the charter and the NPC deliveries disappear? And the plot rights for the common property become fewer
  when the households become fewer (10.3). What happens to a wall or a clinic that no longer fits?

### Is there a state a small town does not get out of?

**No state is permanent.** Nothing is destroyed by absence (3.4, 3.6, 10.3). A structure that stops is packed down
and can be set up again (10.3). The members can always chip in their own money.

**But one state cannot be left on its own income.** It is the same inequality the megacity had (economy and scale,
finding 4): a town recovers by its own strength only if income that does not depend on customers covers the fixed
costs. Step by step, for a village of eight with a clerk in clinic and terminal:

1. A blockade (10.4) or a quiet summer month stops the income.
2. The wages keep running. The treasury runs out.
3. The clerks and the NPC inhabitants leave (10.3).
4. The clinic and the terminal are closed. The inhabitants go to the megacity (10.1).
5. Someone stops visiting their dwelling. The village falls below five households (table C).
6. The power grid and the common property stand on the place's plot rights, which are now fewer (10.3). The text
   does not say what happens.

The village gets out only with money from outside: the members' saved cells, a contract partner or a large guild.
That makes small towns dependent on a protector, and it ties in with part 1: a large guild that pays a small
town's wages owns it in practice without a siege.

The concept itself says the same of the beginning: "A town without hinterland has nothing to live on, and a farm
without a town has no one who comes" (10.3). It also holds for a town that shrinks.

## What the text leaves unsaid about the services

1. **Who performs the service when the player is not online.** 10.1 says a player runs each service. 10.3 says
   clinic and terminal are open around the clock with an NPC clerk. Can an NPC operate in a chip?
2. **Who gets the payment.** The clinic is common and stands on the place's plot rights (10.3), and the payment is
   the town's income (10.3). But a player runs it (10.1). What does the player get?
3. **What a clerk costs** (10.3, 8.5). 8.5 says only that NPC labor is cheap in a sparse world and scarce in a
   crowded one.
4. **Whether the town consumes anything of itself.** 10.4 says no. Wages to NPC inhabitants (10.3) and the
   charter's tax (13) are running costs.
5. **What happens below the threshold of five or twenty-five**, and to the common property when the place's plot
   rights become fewer (10.3).
6. **Which zone a village lies in.** The zones are town, corridor, charter land and free land (3.3). Charter land
   is the protection zone around player towns. A village is no town, so it lies on free land, where according to
   10.3 there is no lease. But the village assembly decides lease and toll (10.3, Rule), and toll is something only
   the town gives (10.3, the table).
7. **Who takes lease in charter land.** The table on plots says Meridian (10.3, also 5). The list of the town's
   income says the town (10.3).
8. **Whether the reconstruction at the clinic costs anything** (7.6). It is the one service every inhabitant surely
   needs.
9. **Who calibrates chips.** 7.6 says a workshop. 10.1 says the Surgeon and the Clinic Doctor.

## Proposals about the services

| # | Question | Alternatives | What it costs |
|---|---|---|---|
| T1 | Who performs the service when the player is away | **a)** The NPC clerk performs it around the clock, for wages. | Only large towns and towns with through traffic can afford it (table A2). Small villages have services in name only. |
| | | **b)** The service is open only when the player is online. The clerk only sells goods. | A village with one doctor is open three times in ten. Customers go to the megacity. |
| | | **c)** The customer places an order, and the player carries it out the next time they are online, as a contract. | The customer waits. Fits 3.6 and the contract system, but not someone who needs a chip now. |
| T2 | The clerk's wage | **a)** The wage follows the density (8.5): a few cells a day in a sparse world, so that a village can have one. | The NPC must live on less than it consumes. That needs an explanation under sources and sinks (3.5). |
| | | **b)** One clerk runs all the services in one house or on one square. | Fewer NPC jobs. The services must stand together. |
| | | **c)** The wage stays. Services around the clock are something large towns have. | The small village is a place for housing and a power grid, not for services. That should be said in 10.3. |
| T3 | The thresholds | **a)** The status falls only after a whole season below the threshold and comes back at once. | A dying town hangs on for a season. |
| | | **b)** A household counts if its owner has been there in the last three months. | Abandoned dwellings count longer, also for someone with several accounts. |
| | | **c)** The status never falls by itself. What requires the threshold (new common structures) simply cannot be built below it. | A dead town keeps land and charter. That needs another way out, for example bankruptcy (8.3). |
| T4 | The common property when the plot rights become fewer | **a)** It stays but stops, as with an unpaid lease (10.3). | The town can start again when the households come back. |
| | | **b)** It is packed down after a grace period and can be redeemed (10.3). | Coming back costs the fee and a new build. |
| | | **c)** The common property is not counted against plot rights at all, only against the power plant's power. | Plot rights stop limiting how much a village builds in common. |
| T5 | The town's fixed costs | **a)** Write in 10.4 that wages are the only fixed cost, and that a town with no employees consumes nothing. | Honest. The blockade then drains towns with employees. |
| | | **b)** Wages are paid only when the service is used, as a fee per customer. | The clerk becomes cheap in a small village and dear in a large one. The NPC has an uneven income. |
| | | **c)** The megacity's solution: a basic income that covers the fixed costs, for example the power plant's charging of unsealed cells (8.2). | Every village with a power plant has its own source of money. The money supply must be recalculated. |

---

## Assumptions

The numbers are set for the paper test. Where possible, the tables show an assumption at half and double the value.
The conclusions hold for the middle values, and where an extreme changes them, it is stated at the table.

| Assumption | Value | Where from |
|---|---|---|
| Hours played per household per day | 1.5 | The economy model |
| Spending per hour played | 15.6 cells | 12 cells burned, turnover 1.3 (the economy model, the money supply) |
| Power per service | 10–15 cells a day | The structure model |
| Grid power | A third of cassettes | The concept 10.3 |
| The clerk's wage | 20, 40, 80 cells a day | 40 is what an NPC actor consumes (the economy model) |
| Share of spending that goes to the town's services | 5, 10, 20% | Mine |
| Evening window for most players | 5 hours | Mine |
| Probability that a household is away a whole month | 5, 10, 20% | Mine |
| Probability that an authorized member logs in on a given day | 30, 50, 80% | Mine |
| The guild's fee | a · n^k, k = 1, 1.5, 2; a member of a guild of five pays 1% | Mine |
| Sites for high-purity isotopes | 150 | The economy model |

## Limitations

- The model does not count prices per service. It counts what the services cost against what the inhabitants can
  put toward them.
- Customs, visitors and lease are not counted, because they depend on the location. A town on a route can have a
  lot.
- The outcome of a fight between two hundred and twenty-five is not counted. It is assumed that the many win.
- How often players die and need the clinic is not counted. No earlier model has a number for it.
- Farms, NPC traders, the cantina and the Broker are not tested.
