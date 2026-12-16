# Paper test: logging out

The logout rule in section 3.4 of the [game concept](../game-concept.md), tested against six cases. Section 15
counts it as untested. The question is twofold: can a player log out to escape a loss that the rules mean them
to risk, and is an honest player punished for a dropped connection?

**This is reasoning, not a measurement.** Nothing has been played or simulated. Only rules that stand in the
concept are used, and every claim about the text has its section number. Where a step needed something that is
not stated there, it is marked **[gap]**.

## Verdict

**Partly.**

The basic idea holds: a dropped connection counts as a logout, so it does not pay to pull the plug, and a
player who logs out in peace loses nothing. But the text does not say what happens when the five minutes run out
with a vehicle that is already knocked out, and read literally that means a player who logs out in the middle
of a lost fight loses less than one who stays. On top of that, logging out makes a player completely invisible
and lets them come back at the same place, which bypasses the signature rule (3.1) in ambushes and sieges.

## The rule as it stands

- **3.4, Logout:** "Outside a town the character disappears, and the vehicle they sit in, after thirty seconds
  of standing still. If someone has locked them, or they have fought or breached in the last few minutes,
  everything stays for five minutes and can be knocked out and emptied. A dropped connection counts the same.
  The player comes back at the same place. No one escapes a robbery by logging out, and no one loses anything
  by logging out in peace."
- **3.6:** "You never lose anything because you did not log in."
- **3.7:** to mark is to lock. The lock has a quality from 0 to 100%. The helmet warns first at about 50%
  (simple) or 30% (sensor helmet).
- **7.6:** a downed player has three minutes to be saved or to send a distress signal themselves. Death gives
  the clinic, 10% wear on the chips, and the backpack, tools and data cores are left lying.
- **8.7:** an unpowered or knocked-out vehicle on free land sends a salvage signal after 48 hours.
- **16.3:** the anchor is a thing in the world. A player who disconnects stays as the anchor as long as the body
  exists in the world (3.4 and 7.6). A knocked-out vehicle stays as the anchor as long as the wreck stands.
- **16.9:** a cell server that falls is replaced, and the players lose a few seconds. **16.10:** at an announced
  stop the players are logged out under 3.4.

Words used below:

- **Combat logout:** logging out in the middle of a fight one is about to lose, to save what one carries.
- **Logout ambush:** logging out at a place and logging in there later. In between one is not seen at all,
  because the server only sends what a client can perceive (16.4).
- **Five-minute mode / thirty-second mode:** the two outcomes in 3.4.

---

## Case 1: Alone on foot in the wilderness

**What the text says.** They stand still for thirty seconds and disappear (3.4). If someone has locked them, or
they have fought or breached, the body stays for five minutes and can be knocked out and emptied (3.4). They
come back at the same place.

**What the text does not say.**

- Which lock counts **[gap]**. To mark is to lock (3.7), so every marking is a lock from 0%. Does a lock at 5%
  from two kilometers count?
- How many "the last few minutes" are **[gap]**.
- Whether a lock from an NPC counts, for example from a pack (12.4) **[gap]**.
- Whether a lock that is built *during* the thirty seconds switches to five minutes **[gap]**.
- What happens to a body that is knocked out during the five minutes **[gap]**. It cannot send a distress signal
  itself (7.6). Does it die after three minutes? Does the player then come back at the clinic with 10% wear, or
  "at the same place" (3.4)? Does a downed body disappear after five minutes with the backpack still on it?

**The one who wants to cheat.** They see a signature on their sensors (3.1) before anyone has marked them. They
stop and log out. After thirty seconds they are gone with everything they carry. It works against every robber
who has not had time to mark. It is not cheating in the sense of the text, but it means that whoever sees the
enemy first can always leave the game instead of fleeing.

**The honest one with a bad connection.**

- If they lose the connection in peace they lose nothing. That holds.
- If they lose it in the middle of a fight they stand still and defenseless for five minutes. They cannot flee
  and cannot send a distress signal. Only a party member can save them.
- They cannot know which mode they are in. A lock below the helmet's warning level (3.7) gives five minutes
  without them having been told that someone is locking. The promise of "in peace" (3.4) then cannot be relied
  on.

---

## Case 2: A loaded crawler, and the robbers have sensor locks

**What the text says.** The vehicle they sit in disappears with them (3.4). If they are locked, everything
stays for five minutes and can be knocked out and emptied (3.4). A knocked-out vehicle otherwise stays standing
(3.4), sends a salvage signal after 48 hours (8.7) and is an anchor as long as the wreck stands (16.3).

**What the text does not say.**

- Whether a lock on the **vehicle** counts as "someone has locked them" **[gap]**. The robbers mark the crawler,
  not the driver in the cab.
- What happens when the five minutes are over with a vehicle that is already knocked out and half emptied
  **[gap]**. 3.4 read literally: everything "stays for five minutes", and then it disappears with what is left.
  8.7 and 16.3: a knocked-out vehicle stays. The text says both.
- How long it takes to lift off a container **[gap]**. The earlier test lacked the same number
  ([Robbers](robbers-veterans-simulation-siege.md), point 4).
- Whether refrigerated cargo (6.3) and the contract's deadline tick while the vehicle is out of the world
  **[gap]**.

**The one who wants to cheat, step by step.**

1. The robbers lock the crawler. The fight goes badly.
2. *If they stay and lose:* they are knocked out, die and wake up at the clinic (7.6). The crawler stands
   knocked out (3.4). The robbers take as much as the crane and the load capacity allow, in peace (3.2).
3. *If they log out instead:* the crawler stands still for five minutes. The robbers knock it out and start
   lifting. After five minutes the crawler disappears with the rest of the cargo, if 3.4 is read literally.
4. The result: the loss has a ceiling, namely what can be lifted off in five minutes. **Whoever logs out in the
   middle of a lost fight loses less than one who stays.** That is exactly what 3.4 says must be impossible.
5. If only a lock on the person counts it gets worse. Then the driver has thirty seconds, and a heavy crawler
   is seldom knocked out in thirty seconds by someone who locked it from a distance.
6. On top of that: they come back at the same place and can wait until the robbers have gone. The number of
   accounts per person is not stated (2.5 only says one character per account), so a second account can look
   before they log in **[gap]**.

**The honest one with a bad connection.**

- In peace on a road: the crawler stops, since it is the client that moves it and the server runs no physics
  (16.6). After thirty seconds it is gone and comes back untouched. That holds.
- Locked: the crawler stands still for five minutes and can neither drive away nor shoot. They also lose fights
  that they could have driven away from.
- With crew aboard: it does not stand. See case 3.

---

## Case 3: One in the party is the anchor

**What the text says.** The anchor is, in order, the vehicle, the job's place, the group's leader and otherwise
whoever has been longest in the party (16.3). A player who disconnects stays as the anchor as long as the body
exists in the world, that is, thirty seconds or five minutes (3.4). Then the anchor moves on in the same order,
without the party changing server needlessly (16.3).

**Assessment of the anchor itself.** The anchor only decides which cell server owns the party. The text gives
it no effect in the game: the switch happens "as in an ordinary hand-over", and "the client notices nothing"
(16.3). Logging out the anchor thus gives no advantage that can be found in the text. That part holds.

**What the text does not say.**

- **Whose logout takes the vehicle with it** **[gap]**. 3.4 says "the vehicle they sit in". A crawler with
  three in the crew (6.2): does it disappear when the gunner logs out? When the owner logs out and two stay?
  Is the crew then left standing on the ground in the wilderness?
- The same contradiction as in case 2: 16.3 lets a knocked-out vehicle be the anchor "as long as the wreck
  stands", while 3.4 can make it disappear after five minutes **[gap]**.

**An example: Park & Breach (9.9).** Three go into a ruin. The fourth stays in the crawler as a guard. The
vehicle is the anchor.

- *The one who wants to cheat:* if the guard is not the owner, and the guard's logout takes the vehicle with it,
  a crew member can make another's vehicle and cargo leave the world. Robbers who approach cannot take anything,
  but neither can the group that is left in the ruin.
- *The honest one:* the guard's connection fails. After thirty seconds the crawler is gone, with the crane and
  what was already loaded. The group comes out of the ruin and has no vehicle. Three players lose their way home
  because of a fourth's connection.

---

## Case 4: A player town under siege

**What the text says.** A player town is charter land, not a town (3.3), so thirty seconds and five minutes
apply (3.4). The siege has a phase 1 at any time and a window of three hours that the town's owner has chosen
(10.4). It is declared at least three days ahead (10.4). The attacker wins by holding a majority of the nodes
for ten minutes in a row (10.4). During the siege the shock is three minutes, and whoever dies can wake up in
any safe allied town (7.6).

**What the text does not say.**

- Whether one may log in inside an enemy town's charter land, or next to a node, during the window **[gap]**.
- Whether a logged-out body that stays for five minutes counts as "holding" a node **[gap]**.
- Whether the town's "own rules" (3.3) may change the logout **[gap]**.

**The one who wants to cheat: the logout ambush.**

1. The day before the window the attackers drive up to a node in a quiet moment. No one has locked them. They
   log out, and after thirty seconds they do not exist.
2. A logged-out player is not sent to any client (16.4). The defenders' sensors and guards see nothing. Phase 1,
   where the defender is to see the attacker coming, is skipped.
3. The window opens. The attackers log in at the node, with vehicles and ammunition.
4. The same trick works for a robber: log out at a ford and log in when a friend says the convoy is coming. The
   signature rule (3.1), which is the foundation of the game, does not apply to one who does not exist.

The defender can do the same inside the town, but gains less from it: they are already there.

**The honest one with a bad connection.** A defender who loses the connection in the window stays for five
minutes and can be knocked out (3.4). If they die they wake up in an allied town with three minutes of shock
(7.6, 10.4). That is hard but reasonable, and the same for both sides.

---

## Case 5: In the megacity

**What the text says.** Streets, squares and the starting district are town, without open violence (3.3). The
interior of a facility (a vault, a warehouse, the tunnels in the underside) follows the owner's guards and
rules, and there a fight can happen (3.3). The shuttle and the waiting hall are town, and customs waits at
arrival (6.6). 3.4 only says what applies *outside* a town.

**What the text does not say.**

- What happens at logout in a town **[gap]**. Probably one disappears at once, but it is not stated.
- Whether the interior of a facility counts as town in the sense of logout **[gap]**.
- Whether five-minute mode ("breached") applies inside a town **[gap]**. Breaching belongs mostly right there
  (9.7).
- Where one comes back who logged out inside someone else's vault, or aboard the shuttle between two planets
  (16.11) **[gap]**.

**The one who wants to cheat.**


- *The thief in the vault (9.7):* they are discovered and log out. If the vault counts as town they are gone at
  once, with the data core.
- *The thief who comes back:* if the vault does not count as town they stay five minutes. If the guards do not
  find them, they log in the next evening inside the vault ("at the same place", 3.4). They keep the steps that
  are done (3.8). A break-in can then be done one evening at a time, without anyone being able to see them in
  between.
- *The smuggler on the shuttle:* they carry hot cargo (6.3) and log out during the trip. If they come back on
  the arrival side past customs, they have gone around customs (6.6).

**The honest one with a bad connection.** In a town they lose nothing. That holds.

---

## Case 6: The server falls, not the client

**What the text says.** A cell server that falls is replaced, and the entities are loaded from the last saved
state. The players lose a few seconds, nothing of value (16.9). A change of owner only applies once it is
booked, so nothing can exist twice (16.9). The gateway holds the client's connection (16.2), and there is one
gateway (16.1, the table). At an announced stop the players are logged out under 3.4 (16.10).

**What the text does not say.**

- **What happens when the gateway falls** **[gap]**. 16.9 only mentions the cell server and the world server.
  If the single gateway falls, all players lose the connection at the same time, and under 3.4 that counts as
  each of them having logged out. The NPCs live in the cell servers (16.7) and carry on.
- Whether the clocks for thirty seconds and five minutes are saved with the state **[gap]**. If they are not,
  a body in five-minute mode can disappear right after a restart, or stay too long.
- How the announced stop fits with five minutes **[gap]**. If the server is stopped, no one can knock anyone
  out.

**The one who wants to cheat.**

- They place a lost fight near the announced stop. If five-minute mode ends when the server closes, they are
  saved.
- If a client can make a cell server fall (overload, a fault), everything is rolled back a few seconds (16.9).
  The gain is small: a lock that was just built, a few shots. Rate and size are limited per client in the
  gateway (16.12).

**The honest one.**

- A cell server that falls costs both sides a few seconds. That is fair.
- If the gateway falls in the middle of a fight against an NPC robber band, all players stand still for five
  minutes while the band shoots and loads. The players are punished for the operator's fault. That goes against
  the spirit of 3.4 and 3.6.

---

## Other: protection "while the owner is offline"

Section 5 says that the harvester's reactor core "is protected while the owner is offline". 10.3 says that
stores, tools and core in a freestanding structure "are protected while the owner is away". It does not say what
applies when the owner is logged in somewhere else **[gap]**. Read literally, a logged-in owner is worse
protected than a logged-out one. Then logging out becomes a shield: the owner sees the harvester being attacked
and logs out. And whoever plays loses more than whoever does not, which is 3.6 turned upside down.

---

## What the text leaves unsaid

| # | Unsaid | Section | What hangs on it |
|---|---|---|---|
| 1 | What happens after five minutes with a vehicle or a body that is already knocked out | 3.4 against 8.7 and 16.3 | Whether combat logout pays (case 2) |
| 2 | Which lock counts: level, distance, NPC or player | 3.4, 3.7 | Whether one can slip away before the lock, or be locked down by anyone |
| 3 | Whether a lock on the vehicle counts as a lock on the one sitting in it | 3.4, 3.7 | Thirty seconds or five minutes for each rider |
| 4 | How many "the last few minutes" are | 3.4 | How long after a fight one is bound |
| 5 | Whether the player sees which mode they are in before they log out | 3.4, 3.7 | Whether the promise of "in peace" can be relied on |
| 6 | Whose logout takes the vehicle with it when several sit in it | 3.4, 6.2, 16.3 | Crews, Park & Breach |
| 7 | Whether a logged-out body can die, and where the player then comes back | 3.4 against 7.6 | Wear on the chips, the fate of the backpack |
| 8 | Whether a body that regains the connection within the five minutes gets control back | 3.4 | A short disturbance in the network |
| 9 | How long it takes to lift off a container | 3.2, 6.2 | Whether five minutes is enough for a robbery |
| 10 | What applies at login: whether one is seen at once, whether one may act at once, in another's town or vault | 3.4, 3.3, 10.4 | The logout ambush (cases 4, 5) |
| 11 | Where one comes back if the place has changed: ice that has melted (4.4), a structure that was built (10.3), the shuttle (16.11) | 3.4 | Both cheating and honest loss |
| 12 | Logout in a town and in a facility's interior | 3.3, 3.4 | The thief in the vault |
| 13 | Whether time runs for refrigerated cargo and contracts while the vehicle is away | 3.4, 6.3 | Whether logout stops a clock |
| 14 | What applies when the gateway falls, and at an announced stop | 16.9, 16.10 | Punishment for the operator's fault, or an escape route |
| 15 | What is protected when the owner is logged in | 5, 10.3 | Whether logout is a shield for structures |
| 16 | Number of accounts per person | 2.5 | A lookout no one can see |

---

## Proposals

Each proposal has alternatives that the owner can choose between. The cost is what the player loses, what must
be built or which other rule becomes weaker.

### 1. The end of the five minutes (gap 1, 7)

- **A. What was knocked out stays.** A vehicle that is knocked out during the five minutes becomes a wreck like
  any other (8.7), and a body that dies wakes up at the clinic with wear (7.6). Only what is untouched after
  five minutes disappears. *Cost:* the honest player who loses the connection loses as much as the one who loses
  the fight. Simple, and combat logout never pays.
- **B. The window is extended while someone is working.** If lifting or a fight against the body is going on,
  the time keeps running, up to a ceiling, for example fifteen minutes. *Cost:* one more ceiling to choose, and
  robbers can hold a body in place by pretending to work.
- **C. Keep five minutes as the ceiling.** *Cost:* combat logout gives a ceiling on the loss. Then a
  container's lift time must be set so that a crawler can be emptied in five minutes, and that fixes a number
  that other rules need.

### 2. Which lock counts, and that the player sees it (gap 2-5)

- **A. Every lock, by anyone, on the person or the vehicle they sit in.** *Cost:* a passer-by or a pack can bind
  anyone for five minutes. The player must see the mode before they log out, and then they get to know that
  someone is locking also below the helmet's level. The helmet's value (3.7) becomes smaller.
- **B. One fixed level for all, for example 30%, and only locks within weapon range.** The logout button shows
  "30 s" or "5 min". *Cost:* whoever sees the enemy first can still slip away before the lock reaches the level.
- **C. Locks from a player or a hostile NPC, but not from animals, and the mode is not shown.** *Cost:* the
  promise of "in peace" cannot be relied on, and an honest player can lose without having known the risk.

### 3. Whose logout takes the vehicle with it (gap 6)

- **A. Only the owner's, and only when no other player sits in it.** *Cost:* an owner who loses the connection
  leaves the vehicle to the crew, who must protect it. It stays as long as someone is left.
- **B. The last one to leave takes it with them.** *Cost:* a crew member can make the owner's vehicle and cargo
  leave the world. Requires a rule about the owner's consent.
- **C. Vehicles never disappear, only bodies.** *Cost:* whoever logs out in the wilderness with cargo leaves it
  exposed. That breaks the promise in 3.4 that no one loses anything in peace.

### 4. Login (gap 10-12)

- **A. Whoever logs in is seen at once with full signature and cannot fight or breach for the first thirty
  seconds.** *Cost:* the honest one who comes back is also exposed for a while, and a place where robbers wait
  becomes more dangerous. The logout ambush gets worse but not impossible.
- **B. Login is moved to the nearest permitted place:** outside an enemy town's charter land during the window,
  out of another's facility, to the Arrivals Hall before customs, up onto solid ground. *Cost:* one rule per
  kind of place, and the server must be able to work out "nearest permitted".
- **C. Keep "the same place" without conditions.** *Cost:* the logout ambush remains, and phase 1 of the siege
  and the signature rule (3.1) can be bypassed by anyone who plans.

A and B can be combined.

### 5. The server's own faults (gap 14)

- **A. If the gateway falls, fights are frozen.** The cell server sees that all clients fell at the same time
  and stops the clock for the five-minute modes and for NPCs near players, up to a ceiling. *Cost:* one more
  thing to build and test, and a question of what "at the same time" is.
- **B. A mass drop counts as in peace: everyone disappears at once.** *Cost:* becomes an escape route for
  anyone who can make the gateway fall, for example by overload.
- **C. As an ordinary dropped connection.** *Cost:* the players are punished for the operator's fault.

For the announced stop in all three: no new fights in the last minutes before, and the five-minute modes have
time to end before the server closes.

### 6. Protection while the owner is away (gap 15)

- **A. The core, the store and the tools are always protected, logged in or not.** *Cost:* none. The text only
  becomes clearer.
- **B. The protection applies only when logged out, and takes effect only after a while, for example an hour.**
  *Cost:* whoever plays loses more than whoever does not, which goes against 3.6.

### 7. Time while one is away (gap 13)

- **A. The world's time runs.** Refrigerated cargo gets worse and the contract's deadline runs. *Cost:* whoever
  loses the connection with refrigerated cargo can lose it. No clock can be stopped by a logout.
- **B. The cargo's clock stands still, the contract's deadline runs.** *Cost:* logout becomes a way to freeze
  refrigerated cargo and drive it far. One more rule to explain.

---

## What the test has not done

- No numbers are tested: how fast a lock is built, how long a lift is and how long a crawler withstands fire is
  not in the text. Five minutes may or may not be enough, depending on them.
- No fight is played. The verdict rests on how the text is read, and where it can be read two ways, both are
  stated.
