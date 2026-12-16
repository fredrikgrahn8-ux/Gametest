# Combat on paper

Paper test of item 15 (*The sensor lock carries the fight*) and item 16 (*Gear gives choices, not a ladder*) in
[the game concept](../game-concept.md), section 15. It consists of a calculation model and three battles written
out step by step.

- The model: [`combat_model.py`](combat_model.py), run with `python3 docs/model/combat_model.py`.
- Output that this text quotes: [`output-combat.txt`](output-combat.txt).

## What the model is and is not

The model sets the eight play styles in section 7.1 against each other, one on one, at three distances (20, 100
and 300 m) and in three kinds of weather (clear, fog, storm): 252 fights. It counts lock, signature, cover,
movement, damage to suit and body, and most of the chip abilities. It also counts the helmet, the clump and gear
that is 50% better.

**All numbers are assumptions.** No weapon has a fixed damage in the concept, so the model cannot say which
weapon is too strong. It can say what follows from the form of the rules, and which conclusions hold when the
numbers change. It counts expected values with no chance, with a single distance between two sides and with no
terrain other than "in cover" or "in the open". Both sides know about each other from the start. The suit modules
(smoke, cooling pulse) are not included. Flank, height and ambush are therefore tested in the written battles and
not in the model.

## The answers in brief

| Item | Answer |
|---|---|
| 15. The sensor lock carries the fight | **Partly.** The written battles give many real decisions, and nearly every way of breaking a lock has a counter. But in the model the lock decides too little: it is done in a few seconds, and then whoever does the most damage wins. |
| 16. Gear gives choices, not a ladder | **No, not yet.** One set (the Attacker) wins 53 of 63 encounters and is best in seven of nine settings. The melee weapons are never used. The trade-offs in 7.3 act before and after the fight but not in it. |

## Findings

### Finding 1. The fight becomes too short with reasonable numbers

With the model's numbers a fight lasts a median of 19 seconds, and only 17% land within the decided 30-90
seconds. Halved damage gives a median of 30 seconds and 54% within the target.

**Consequence:** For a fight to be 30-90 seconds, a medium suit must withstand about 25-30 seconds of well-aimed
fire from a weapon at its best distance. That is a number to build weapons and suits by.

### Finding 2. The lock decides too little once the fight has begun

A lock at 100 m is full after about five seconds. The rest of the fight is an exchange of damage. Double or half
lock speed does not change who wins (part E: the Attacker has 53 wins in both cases).

This is a real tension between two decisions: *the fight is decided before the first shot* and *the fight lasts
30-90 seconds with the suit taking the damage first*. The more the suit withstands, the less it matters who locked
first.

**Proposals to take a position on:**

- **The signature sets a ceiling on the lock's quality**, not only its speed. A cool, quiet target at long range
  can never be locked better than, say, 60%, as long as it does not shoot. Then the signature means something
  throughout the fight.
- **The first volley against a target that has not locked back does more damage.** The ambush gets a head start
  that shows in the figures.
- **The lock drops when the one locking is hit.** Whoever takes fire loses their lock, so that whoever shot first
  keeps the upper hand for a while.

### Finding 3. The Attacker wins almost everywhere

| Play style | Wins of 63 | Best in |
|---|---|---|
| Attacker | 53 | All settings at 20 and 100 m, and 300 m in storm |
| Bulwark | 49 | 300 m in clear weather |
| Jammer | 36 | - |
| Field Prospector | 33 | - |
| Sniper | 27 | 300 m in fog |
| Shadow | 19 | - |
| Tank Hunter | 18 | - |
| Medic | 17 | - |

Part F removes one thing at a time to see what carries:

- Without *Rush* the Attacker falls from 53 to 41. It is the single biggest cause.
- Without *Emergency Repair* and *Adrenal Control*: 45. Without *Shaped Charge*: 51.
- Lower damage on the submachine gun and shotgun changes almost nothing (52 and 53).
- The Bulwark in a medium suit still has 46 wins. So it is the machine gun that carries, not the heavy suit.
- If the short weapons are lowered and *Emergency Repair* is removed, the Bulwark passes (52 against 44). Someone
  always wins big.

**What it means:** No single adjustment solves it. In an open fight where both know about each other, whoever does
the most damage per second and can get to their distance wins. What according to 7.3 is meant to cost (weight,
signature, cells, ammunition) costs before and after the fight, not in it.

**Proposals:**

- ***Rush* needs a counter.** It is the only ability that breaks or freezes a lock without anything answering it
  (see the table below). Proposal: *Suppressing Fire* and *Barrage* stop a rush.
- **Moving in the open under fire should cost more.** In the model it costs only the cover. Proposal: whoever
  runs toward someone who has a full lock takes extra damage, so that distance is worth something.
- **Long weapons should win at long range with a margin.** The Sniper wins only six of seven at 300 m in clear
  weather, where they should be untouchable.
- The Medic, the Tank Hunter and the Jammer should be weak one on one. Their value lies in the group and against
  vehicles, which the model does not test. The Shadow should lose a fight that starts openly.

### Finding 4. The melee weapons are never used

The blade and the power tool were not fired in any of the 252 fights. Nobody gets there in time, and whoever has a
firearm has no reason to try. The missile weapon was not used either, which is intended: it is for vehicles.

**Proposal:** State that melee belongs where the fight starts at zero distance (tunnels, ruins, the underside of
the town, aboard vehicles) and before the fight, as *Silent Takedown* against a target that has not detected you.
The power tool is first of all a tool.

### Finding 5. The sensor helmet is not a choice, it is a must

A precision rifle in ambush does about 99 damage in three seconds to a target in the open with a simple helmet.
That is the whole of the light suit and the body, 71% of a medium suit and 50% of a heavy one. With a sensor
helmet, which warns while the lock is built, the target gets into cover and takes 11-22%.

The difference between dying and getting grazed is too large for anyone to choose the simple helmet.

**Proposal:** Make the warning graded. Each helmet warns at a certain lock level (a simple one at 80%, a sensor
helmet at 30%), and the sensor helmet's price in signature should be so large that whoever wears it is locked
noticeably faster.

### Finding 6. The rules against the clump work, but the area weapons do too much

Thirty in a clump against fewer in scattered groups of five:

| Rules | Against 24 | Against 20 | Against 15 |
|---|---|---|---|
| None | The clump wins, 9 left | The clump, 13 left | The clump, 18 left |
| Only: the clump shows | The scattered, 11 left | The scattered, 6 left | The clump, 5 left |
| Only: shared lock is worse | The clump, 18 left | The clump, 22 left | The clump, 26 left |
| Only: area weapons | The scattered, 16 left | The scattered, 10 left | The clump, 10 left |
| All three | The scattered, 16 left | The scattered, 9 left | The clump, 15 left |

- Without rules numbers always win, as expected.
- **That the clump shows is the rule that does the most good.** Alone it lets 20 scattered beat 30 in a clump.
- **That shared lock is worse helps the clump**, contrary to the intent. The rule hits both sides equally, and
  then numbers weigh heavier. It must be written so that it hits large groups more than small ones.
- **The area weapons decide the battle in 10-20 seconds.** That is too fast. The direction is right, the strength
  is too high with the model's numbers.
- Two to one in numbers still wins. That is reasonable: the rules should give the smaller side a chance, not make
  numbers worthless.

The fourth rule, several nodes to hold, cannot be counted in this model. It is tested in the written siege below.

### Finding 7. Half better gear is a lot one on one and little against two

| Encounter | Outcome |
|---|---|
| Standard against standard | Even |
| Veteran with 50% better weapon against a beginner | The veteran wins with 33% left |
| Veteran with 50% better weapon and suit against a beginner | The veteran wins with 49% left |
| The same veteran against two beginners | The beginners win with 50% left |
| The same veteran against three beginners | The beginners win with 78% left |

A beginner has no chance alone against a fully equipped veteran, but two beginners win clearly. The flat power
curve holds in the sense that numbers beat gear. The decision on 50% can be lived with, as long as it applies to a
few items and not the whole set at once.

## Locks and counters

| Way to break or hinder a lock | Counter | Holds? |
|---|---|---|
| Cover | Flank, *Shaped Charge*, grenade launcher, power tool at close range | Yes |
| Smoke | *Sensor Pulse*, *Listen to the Ground*, area weapons into the smoke, waiting it out | Yes |
| Fog, storm, night | Get closer, *Sensor Pulse*, *Listen to the Ground* | Yes |
| *Douse* | *Mark*, *Computed Trajectory*, close range | Yes, but only the Sniper has *Mark* among the examples |
| *Jamming* | *Computed Trajectory*, a new lock | Yes |
| *Cooling Pulse* | The four other channels | Yes |
| Shutting everything off and standing still | *Sensor Pulse*, close range, the trail of *Hunter's Sense* | Yes |
| Distance, out of range | Speed, vehicles, longer weapons | Yes |
| *Rush* (lock stands still during movement) | **None** | **No** |
| *Suppressing Fire*, pulse weapons (lowers lock speed) | Cover, moving | Yes |

## Three battles step by step

Each decision is numbered. The times come from the model's numbers.

### Battle 1. Two against three on foot

*Situation:* Two players (a Sniper and an Attacker) carry a data core through old-growth forest in fog. Three
outlaws (carbines, medium suit, simple helmets) lie in ambush on a rise.

1. **The detection.** The Sniper's sensor gives three weak heat readings at 250 m. In fog no lock can be had
   beyond 200 m, in either direction. *Decision 1: go around, wait or take the fight.* They take the fight.
2. **The setup.** *Decision 2: where.* The Sniper picks a root plate at 180 m: within lockable distance, outside
   the carbines' best. *Decision 3: split up.* The Attacker goes toward the flank in a stream gully, which takes a
   minute in silence.
3. **The lock.** The Sniper marks. Against a still target in fog a full lock takes about ten seconds. *Decision 4:
   fire at half lock or wait.* The outlaws have simple helmets and get no warning. They wait.
4. **The first volley.** *Aimed Shot* takes the whole suit on the first. The shot gives the Sniper away. Two
   carbines lock back in about four seconds. *Decision 5: stay in cover and continue, or move.*
5. **The countermove.** The outlaws throw smoke and advance. *Decision 6: Sensor Pulse (lock through the smoke,
   but gives the position away to everyone), move, or wait.* They use the pulse and get five seconds of fire.
6. **The flank.** The Attacker is in position. *Decision 7: Rush straight in, or wait for the outlaws to be tied
   down by the Sniper.* They rush, and from the side the outlaws' cover does not count. Two go down in about ten
   seconds.
7. **The end.** The third shuts everything off and runs. *Decision 8: pursue with Mark, or secure the core.*

*Length:* two minutes of preparation, about 45 seconds of firefight. *Eight decisions*, four of them before the
first shot. Button presses during the firefight: about one every five seconds.

*What the battle shows:* The preparation carries the experience, and the simple helmet is what makes the ambush
possible (finding 5). *Gaps:* It does not say how the player sees that they are in cover and from which direction
the cover applies. It does not say whether one's own area weapons hurt comrades.

### Battle 2. Ambush on a convoy

*Situation:* Four players (Tank Hunter, Jammer, Shadow, Medic) are to take the cargo from a crawler with two
escort vehicles on a main road through a canyon mouth, in a corridor.

1. **The choice of place.** *Decision 1: where.* The canyon mouth forces the convoy to slow down, and the walls
   give cover. The corridor means the patrol will come. *Decision 2: how long they give themselves.* They set
   four minutes.
2. **The preparation.** The Shadow breaches a relay mast so that the alarm is delayed. It takes three minutes and
   raises the signature. *Decision 3: quiet and slow, or fast and heard.*
3. **The stop.** The Tank Hunter locks the crawler. A hot vehicle gives a full lock in two seconds. *Decision 4:
   missile against the drive (costs as much as a week's lease, stops it for certain) or Shaped Charge on the road
   (cheap, requires someone standing close).* They fire the missile.
4. **The escort.** The weapon turrets lock the Tank Hunter at once, since a missile shows for several
   kilometers. The Jammer breaks a lock and knocks out one turret with the pulse weapon. *Decision 5: which
   turret.*
5. **The crew.** The gunner and two guards climb out. *Decision 6: knock them out or keep them down.* The goal is
   the cargo, so the Medic's carbine keeps them in cover while the Shadow goes toward the cargo hatch.
6. **The cargo.** The hatch is breached and two crates are loaded over. It takes a minute and a half, and during
   that time everyone stands still and shows. *Decision 7: take one more crate, or go.* The patrol is thirty
   seconds away.
7. **The retreat.** *Decision 8: which way.* Those carrying crates are heavy and slow.

*Length:* ten minutes of preparation, four minutes of ambush, of which about a minute of firefight. *Eight
decisions.*

*What the battle shows:* All three core mechanics are used in the same event, and the clock (the patrol) gives
the tension more than the firefight does. The Medic, the Jammer and the Tank Hunter, who are weak one on one, are
the ones who make the ambush possible. *Gaps:* Fighting against and from vehicles is not described in 3.7 beyond
"the same rules". It lacks what a vehicle withstands, what the crew can do from inside and whether passengers can
shoot while moving. The calculation must also add up: two crates must be worth more than a missile.

### Battle 3. Siege of a player town

*Situation:* Forty attackers against twenty-five defenders during the town's three-hour window. Three nodes must
be held at the same time for ten minutes: the power station, the lock and the relay mast.

1. **The division.** *Decision 1 (the leaders): how to divide forty over three nodes.* A clump of forty takes a
   node easily but cannot hold three. They choose 15, 15 and 10.
2. **The defenders' answer.** *Decision 2: defend all three thinly, or two properly.* They choose two, with twelve
   on each, and a mobile group.
3. **The advance.** Fifteen attackers across open ground is a large signature, and the defenders lock them at
   long range. *Decision 3 (each group): smoke and fast, or spread out and slow.*
4. **The node.** At the power station fifteen stand against twelve in cover. The defenders' two grenade launchers
   punish whoever stands close together. *Decision 4 (each player): where I stand, whom I mark.* The group
   leader's *Fire Direction* is enough for five.
5. **The empty node.** The relay mast is taken without a fight. *Decision 5 (the defenders): send the mobile
   group or let it go.* If two nodes go at once, the clock is running.
6. **The downed.** Whoever goes down has three minutes to be raised. Whoever dies is reconstructed in an allied
   town and has ten minutes of neural shock. *Decision 6: raise comrades or hold the line.*
7. **The outcome** is decided by whether the defenders can break one of two nodes within ten minutes.

*Length:* an evening, with many firefights of under a minute each. *Six kinds of decision*, most with group
leaders.

*What the battle shows:* The rule about several nodes is the one that actually divides the clump. The individual
player's decisions are few and simple, which suits an objective-based fight with many participants. *Gaps:* Ten
minutes of neural shock means a player who dies early is out of a large part of the battle. It needs to be
decided whether that is intended. It also does not say how many nodes a siege has or how long they are to be held.

## Summary of what needs to change

| # | Change | From |
|---|---|---|
| 1 | A medium suit should withstand 25-30 seconds of well-aimed fire | Finding 1 |
| 2 | The signature should mean something throughout the fight, not only for the lock's speed | Finding 2 |
| 3 | *Rush* needs a counter, and movement in the open under fire should cost | Finding 3 |
| 4 | The place of melee should be written out | Finding 4 |
| 5 | The helmet's warning should be graded | Finding 5 |
| 6 | The rule on shared lock should hit large groups more than small ones, and the area weapons should be weaker than in the model | Finding 6 |
| 7 | Fighting against and from vehicles should be described | Battle 2 |
| 8 | The siege's nodes and neural shock during a siege should be decided | Battle 3 |
| 9 | The interface should show cover and its direction, and it should state whether area weapons hurt one's own | Battle 1 |

## Decisions

The owner has taken a position on all nine. The decisions are entered in the concept, and the model has been
rerun with them (see *Rerun with the decisions* below).

| # | Decision | Where in the concept |
|---|---|---|
| 1 | A medium suit withstands 25-30 seconds of well-aimed fire in cover and about ten in the open | 3.7 |
| 2 | The signature sets the lock's ceiling, the first volley against a target that has not locked back does more, and whoever is hit loses lock | 3.7 |
| 3 | Suppressing Fire stops *Rush*, open ground under fire costs, and each weapon owns its distance | 3.7, 7.1, 7.3 |
| 4 | Melee is cramped and quiet: for zero distance and for targets that have not detected you | 3.7, 7.3 |
| 5 | The helmet's warning is graded: simple at about 80% lock, sensor helmet at about 30% | 3.7, 7.3 |
| 6 | A shared lock gets worse the more share it. Area weapons have a long reload and costly ammunition | 3.7 |
| 7 | A vehicle is a target with a shield, which is knocked out when the armor is gone | 3.7 |
| 8 | A town has three to five nodes, the majority must be held for ten minutes, and neural shock is three minutes during a siege | 10.4, 7.6 |
| 9 | Cover is taken without a button press and shown by direction. Area weapons hurt everyone, including one's own | 3.7 |

Decision 7 departs from the recommendation (parts knocked out one at a time). It means an ambush cannot choose to
stop the drive or open the cargo hatch. Battle 2 above is written with that assumption and is no longer right in
steps 3 and 4.

## Rerun with the decisions

The model has been rerun with the decisions that can be counted: a more durable suit in cover, the lock's
ceiling, the first volley, lost lock on a hit, a stop for *Rush*, a cost for open ground and each weapon owning
its distance. Each decision can be switched on and off by itself. The numbers behind the decisions are still my
assumptions. Output is under the heading "OMKÖRNING" in [`output-combat.txt`](output-combat.txt).

### The answers after the rerun

| Item | Before | After |
|---|---|---|
| 15. The sensor lock carries the fight | Partly | **Partly.** The ambush and the helmet now work, but too hard. Four of seven decisions are barely noticed in an open fight. |
| 16. Gear gives choices, not a ladder | No | **Mostly yes.** No set wins everywhere. Each distance has its winner, and who is best overall depends on the numbers. The length of the fight still does not reach the target. |

### Finding 8. Each distance now has its winner

| Play style | Wins before | Wins after | Best at |
|---|---|---|---|
| Bulwark | 49 | 46 | 100 m |
| Attacker | 53 | 41 | 20 m |
| Sniper | 27 | 37 | 300 m, in all weather |
| Jammer | 36 | 34 | - |
| Field Prospector | 33 | 31 | - |
| Tank Hunter | 18 | 24 | - |
| Medic | 17 | 20 | - |
| Shadow | 19 | 19 | - |

The spread has gone from 53-17 to 46-19, and the top three have a distance each. In the sensitivity test first
place changes hands between the Bulwark and the Sniper when the numbers change. That means the balance is now a
matter of numbers and not of the form of the rules, which is what item 16 requires.

The fear that the Sniper would take over did not come true. They win everything at 300 m and almost nothing at
20 m.

### Finding 9. Two decisions do the work, four are barely noticed

Part G2 switches on one decision at a time and removes one at a time:

- **Each weapon owns its distance** is what breaks the Attacker's advantage. Without that decision the Attacker
  has 51 wins, with it 41.
- **A more durable suit in cover** lengthens the fight and decides who is first. Without it the Sniper goes up
  to 46.
- **Lost lock on a hit** has a small effect (the Bulwark 49 without, 46 with).
- **The lock's ceiling, the first volley, open ground and the stop for Rush** change at most one or two wins.

The last four are about ambush, sneaking and movement under fire. The model starts every fight with both knowing
about each other and locking at the same time, so it cannot show their value. The stop for *Rush* does not act at
all, since the rush happens in the fight's first second, before anyone has a lock to hold down.

**Proposal:** *Rush* should not be usable until the fight has gone on for a few seconds, or suppressing fire
should be possible to lay without a lock.

### Finding 10. The fight is still too short

The median has gone from 19 to 23 seconds, and 27% of the fights land within 30-90 seconds. Two equal players in
medium suits who both stand in cover at 100 m go down after 28 seconds.

The decision that a medium suit withstands 25-30 seconds in cover thus gives fights of 25-30 seconds at the
longest. To reach 30-90 seconds the suit needs to withstand about double, 50-60 seconds in cover. With halved
damage the median becomes 38 seconds and 64% land within the target.

**Proposal:** Change the measure to 50-60 seconds in cover and about 20 in the open, or lower the target to
20-60 seconds.

### Finding 11. The ambush now kills in one volley

With graded warning and 50% extra on the first volley, a sniper at 300 m against a target in the open:

| Target | Simple helmet | Sensor helmet |
|---|---|---|
| Light suit | Warning 0.8 s before the shot. 134% of everything in three seconds. | Warning 6 s before. 55%. |
| Medium suit | Warning 0.5 s before. 98%. | Warning 4 s before. 39%. |
| Heavy suit | Warning 0.3 s before. 68%. | Warning 3 s before. 26%. |

- A warning at 80% lock comes less than a second before the shot. In practice it is no warning.
- The first volley's bonus is added on top of the precision rifle's first shot. Whoever wears a simple helmet and
  a medium suit goes down in three seconds without having been able to do anything.
- The sensor helmet is no longer free: the wearer is locked two to five seconds faster and still takes 26-55%.

**Proposal:** Let the simple helmet warn at about 50%, and let the first volley's bonus not apply to abilities
that already have a strong first shot.

### Finding 12. The Bulwark is strongest, but not for a single reason

Three Bulwarks beat a mixed group (Sniper, Bulwark, Medic) at 100 m. Part G9 changes one thing at a time: with a
carbine, in a medium suit, without a chip or with a weaker machine gun the Bulwark still has 43-44 wins. The only
thing that brings it down is the machine gun becoming good only from 100 m.

The heavy build's drawbacks (slow, heard, draws cells, dear) cost nothing in a fight that has already begun. In
the model nobody can flank either. This is thus partly a limit of the model.

**Proposal:** Give the machine gun a setup time, so that it must stand braced for a few seconds before it gives
full effect and loses it when the wearer moves.

### Finding 13. Melee works in cramped settings, but the shotgun is better

When the fight starts at 3 m both the blade and the power tool are used. The Attacker still wins 21 of 21 with
the shotgun, and the Shadow with a blade wins 9. The decision on melee's place thus gives the weapons a use, but
not an advantage.

**Proposal:** *Silent Takedown* against a target that has not detected you should knock it out at once. It is
melee's only value of its own, and it lies before the fight, where the model does not count.

### Finding 14. The rules against the clump now hold

| Rules | Against 24 | Against 20 | Against 15 |
|---|---|---|---|
| None | The clump, 9 left | The clump, 13 left | The clump, 18 left |
| The clump shows | The scattered, 11 left | The scattered, 6 left | The clump, 5 left |
| Shows and weaker area weapons | The scattered, 15 left | The scattered, 10 left | The clump, 4 left |
| Also: the clump shares one lock across all | The scattered, 19 left | The scattered, 14 left | The scattered, 5 left |

With area weapons at a third of the earlier strength the battle lasts 33-51 seconds instead of 10-20. The rule on
shared lock now hits only whoever shares one lock among thirty. A wise leader splits into groups of five, and that
is exactly what the rule is meant to bring about.

### Finding 15. Half better gear gives the same picture

A veteran with 50% better weapon and suit beats a beginner with half left and loses against two. The decisions
did not change the relationship, only the length of the fight.

### What remains after the rerun

| # | Question | From |
|---|---|---|
| 1 | The suit's measure: 50-60 seconds in cover, or a lower target for the length of the fight | Finding 10 |
| 2 | The simple helmet's warning is too late, and the first volley is stacked on the first shot | Finding 11 |
| 3 | *Rush* in the fight's first second cannot be stopped | Finding 9 |
| 4 | The machine gun needs a drawback that is felt in the fight | Finding 12 |
| 5 | *Silent Takedown* needs to knock out at once for melee to have a value of its own | Finding 13 |
| 6 | Ambush, flank and sneaking are not tested in the count, only in the written battles | Finding 9 |

## Second rerun: double the suit and the helmet's warning at 50%

Two decisions tested: the suit's measure is doubled (in the model the suit withstands three times the base value
instead of 1.22), and the simple helmet warns when the lock on the wearer has reached 50% instead of 80%.
Everything else is as in the first rerun.

### Finding 16. The length of the fight reaches the target

| | First rerun | Second rerun |
|---|---|---|
| Median | 23 s | 39 s |
| Share of fights between 30 and 90 s | 27% | 66% |
| Shortest and longest | - | 9 s and 139 s |

The short fights that remain are cramped settings and uneven encounters. The target of 30-90 seconds holds.

### Finding 17. The ambush no longer kills, but the sensor helmet makes almost no difference

Sniper in ambush against a target in the open, clear weather, 300 m:

| Target | Helmet | Warning before the shot | Damage in the first three seconds, share of all the target withstands |
|---|---|---|---|
| Light | simple | 5.8 s | 31% |
| Light | sensor | 6.1 s | 31% |
| Medium | simple | 3.5 s | 19% |
| Medium | sensor | 4.2 s | 19% |
| Heavy | simple | 2.3 s | 24% |
| Heavy | sensor | 3.1 s | 12% |

The ambush gives a head start of a fifth to a third, not a kill. That is the right level. But the helmets now
differ only for the heavy suit, where the simple helmet's warning (2.3 s) is shorter than the reaction time
(3 s). The sensor helmet needs a value of its own beyond earlier warning - in the concept it already has
direction and the lock's speed; the model does not count them.

### Finding 18. The Bulwark is still strongest

Wins of 63 encounters: Bulwark 46, Attacker 38, Jammer 34, Sniper 33, Prospector 31, Shadow 27, Tank Hunter 24,
Medic 19. The Bulwark is now best also at 300 m in clear weather (7 of 7; the Sniper 6), since the more durable
suit gives the machine gun time to lock. In fog and storm at 300 m the Sniper wins. At 20 m the Attacker wins, and
in cramped settings (3 m) the Attacker wins 20 of 21 and the Shadow 10. Three Bulwarks still beat a mixed group.
A veteran with half better weapon and suit beats a beginner with 53% left and loses against two.

### Finding 19. Four counterweights that apply to everyone, tested one by one

Counterweights as rules for everyone, not exceptions on single abilities (the model's part K):

- **Heat.** Every shot and every rush heats the suit. Heat is signature, and an overheated suit must cool before
  the weapons work again. Heavy suits cool slowest.
- **Handling time.** Every weapon takes time from the wearer stopping to full effect: pistol 0.3 s, carbine
  1.2 s, precision rifle 3 s, machine gun and missile 4 s.
- **Movement shows.** Whoever moves in the open is locked 2.5 times faster and with a higher ceiling.
- **Close zone.** Within 3 m trackers follow poorly: all firearms except the pistol get at most 30% lock.

| Rules beyond the decisions | Sniper | Attacker | Bulwark | Shadow | Jammer | Medic | Tank Hunter | Prospector | Median | 30-90 s |
|---|---|---|---|---|---|---|---|---|---|---|
| None | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66% |
| Heat | 36 | 39 | 15 | 32 | 35 | 26 | 29 | 40 | 45 s | 63% |
| Handling time | 12 | 52 | 41 | 17 | 44 | 15 | 12 | 30 | 46 s | 74% |
| Movement shows | 29 | 36 | 48 | 25 | 34 | 18 | 29 | 33 | 35 s | 53% |
| Close zone | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66% |
| All four | 12 | 51 | 14 | 22 | 46 | 24 | 17 | 39 | 47 s | 63% |

- **Heat is the only one that hits the right thing.** It takes the Bulwark down and lifts all the others, and the
  spread becomes the most even (26-40 for seven styles). With these numbers the Bulwark falls too far, to 15; that
  is a question of numbers, not of the rule.
- **Handling time goes wrong.** It punishes the Sniper and the Tank Hunter harder than the Bulwark and makes the
  Attacker the new number one (52).
- **Movement shows changes almost nothing**, and shortens the fight. *Rush* in the first second happens before
  anyone has a lock, so the rule does not reach it.
- **Close zone changes nothing in the model.** In cramped settings the Attacker still wins 20 of 21; the shotgun
  needs no lock to beat the blade.
- Three Bulwarks beat the mixed group even with all four rules (132 s, 46% left).

Open after this rerun: *Rush* in the first second, melee against a shotgun at 3 m, and three of a kind against a
mixed group. None of the four rules solves them.

## Third rerun: heat, readiness and cutting damage

The decisions after the second rerun, tested one by one and together (the model's part L). Heat is tested with
the numbers from finding 19 at full strength and eased. Readiness: whoever has stood still for two seconds has 60%
lock at once against whoever moves into the weapon's range, and *Rush* does not break that lock. Cutting damage:
40% of the damage from blade and power tool goes past the suit.

| Rules beyond the decisions | Sniper | Attacker | Bulwark | Shadow | Jammer | Medic | Tank Hunter | Prospector | Median | 30-90 s |
|---|---|---|---|---|---|---|---|---|---|---|
| None | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66% |
| Heat 100% | 36 | 39 | 15 | 32 | 35 | 26 | 29 | 40 | 45 s | 63% |
| Heat 60% | 34 | 40 | 39 | 29 | 35 | 18 | 24 | 33 | 40 s | 65% |
| Heat 40% | 33 | 38 | 45 | 28 | 34 | 18 | 24 | 32 | 39 s | 66% |
| Readiness | 29 | 36 | 48 | 26 | 36 | 20 | 25 | 32 | 34 s | 54% |
| Cutting | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66% |
| All three, heat 70% | 30 | 37 | 37 | 28 | 36 | 19 | 25 | 40 | 37 s | 54% |
| All three, heat 60% | 30 | 37 | 42 | 27 | 37 | 19 | 25 | 35 | 36 s | 55% |

### Finding 20. Heat works, but as a steep edge

At 60% of the numbers heat is barely noticed (Bulwark 39), at 80% the Bulwark falls to 29 and at 100% to 15.
Around 70% the Bulwark and the Attacker stand equal (37). The edge comes from an overheated suit not being able to
shoot at all: either the machine gun manages to decide before the overheating or it does not. Heat that lowers the
effect gradually would be easier to set. With all three and heat 60% each distance has its winner: the Attacker at
20 m, the Bulwark at 100 m in clear weather, the Sniper at 300 m in all weather.

### Finding 21. Readiness helps whoever stands still, and that is the Bulwark

Readiness does not change the Attacker's position at 20 m (21 of 21): there the Attacker already stands within
their distance and does not need to rush. The earlier finding about *Rush* in the first second thus applies to
the fight that starts close, not to the rush. At 100 m readiness gives the defender lock at once, which favors
whoever stands still with a long weapon: the Bulwark goes from 46 to 48, and the fights become shorter (54%
within 30-90 seconds against 66%).

### Finding 22. The blade already beats the shotgun; it was the suit that lost

Finding 13 was misread. With the same suit and the same chip the blade beats the shotgun at 3 m even without
cutting damage (18 s, 21% left). The Shadow loses in cramped settings because it wears a light suit, not because
the blade is weak.

Cutting damage with 40% past the suit changes no wins in the grid, but makes the fight at 3 m very short: a
Bulwark or a Prospector with a power tool knocks out a Shadow in 4 seconds, and a blade knocks out a Bulwark in 4
seconds. The body withstands 50, and 40% of 30 damage a second empties it in four seconds whatever the suit. That
breaks the target of 30-90 seconds. The share needs to be small (about 10-15%) if the rule is to stay.

### Finding 23. A mixed group wins when the model counts teamwork

So far the model has not counted anything that a mixed group has and three of a kind lack. With two things from
the concept added (the Medic repairs the suit of the most damaged, and whoever has *Mark* shares 70% of their
lock with the group), the mixed group (Bulwark, Sniper, Medic) beats three of the same in all eight cases, three
Bulwarks in 112 s. Without teamwork it loses against three Bulwarks, three Tank Hunters and three Prospectors.
That three of a kind won was thus a shortcoming in the model, not in the rules. The numbers for repair and shared
lock are assumed.

### What remains after the third rerun

- The form of heat: a sudden stop at overheating or gradually worse effect.
- Cutting damage: the share past the suit, or whether the rule is needed at all.
- Readiness: the rule does not do what it was meant for.
- The missile weapon is not tested in the grid (no vehicles), and the beam carbine is not carried by any of the
  eight sets.

## Fourth rerun: gradual heat, a small cutting share, no readiness

The decisions after the third rerun (the model's part M): heat does not stop the weapon but lowers its effect
gradually, down to 40% at full heat; 12% of cutting damage goes past the suit; readiness is struck.

| Heat strength | Sniper | Attacker | Bulwark | Shadow | Jammer | Medic | Tank Hunter | Prospector | Median | 30-90 s |
|---|---|---|---|---|---|---|---|---|---|---|
| 60% | 36 | 39 | 31 | 29 | 35 | 18 | 24 | 40 | 40 s | 63% |
| 100% | 37 | 34 | 26 | 32 | 36 | 16 | 30 | 41 | 48 s | 69% |
| 150% | 43 | 35 | 39 | 39 | 43 | 12 | 15 | 26 | 58 s | 62% |
| 200% | 45 | 37 | 39 | 41 | 44 | 11 | 10 | 25 | 65 s | 62% |

### Finding 24. Gradual heat removes the edge, and nobody wins everywhere

Between 60 and 100% six of eight sets lie within 26-41 wins, and the Bulwark is no longer number one. No strength
of heat gives a sudden drop as in finding 20. At 150% and more, those who fire long with a carbine (Tank Hunter,
Prospector, Medic) are punished instead, and the cool ones (Sniper, Shadow, Jammer) take over; heat should thus lie
in the lower part. The Medic is weakest in every row, which is expected for a set built for a group.

### Finding 25. Twelve percent cutting damage does not change the length of the fight

At 3 m the shortest fight is 4.5 s and the median 20 s, equal with and without the rule; 7 of 84 fights are under
ten seconds in both cases (with 40% it was 10, and the shortest 3 s). The short fights at 3 m are a light suit
against melee weapons, and they existed before the rule.

### What remains after the fourth rerun

- The numbers for heat are assumed; the form holds in the model.
- Fighting at 3 m lasts a median of 20 s, under the target of 30-90 seconds. Whether that is wrong is not tested.
- The missile weapon and the beam carbine are not tested.

## Assumptions

All numbers are at the top of `combat_model.py`. The most important:

- Lock: 0.20 per second against signature 1 within 150 m in clear weather, decreasing with distance.
- Weather: fog halves lock speed and allows lock to 200 m. Storm gives 30% and 100 m.
- Suit: light 50, medium 90, heavy 150. Body 50. Signature 0.6, 1.0 and 1.5.
- Damage per second at best distance: carbine 16, submachine gun 20, machine gun 24, shotgun 26,
  precision rifle 18 plus 45 in the first shot.
- Cover halves the damage. Whoever moves has no cover.

## Limitations

- No terrain, height or flank, and a single distance between the sides.
- Both sides know about each other from the start, so ambush and sneaking exist only in part B and in the written
  battles.
- The suit modules, the cost of ammunition, the three damage kinds and vehicles are not included.
- The players in the model follow simple rules and make no mistakes.
- The written battles are reasoning, not a measurement.
