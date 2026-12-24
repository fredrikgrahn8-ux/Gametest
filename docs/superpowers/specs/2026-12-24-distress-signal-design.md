# The distress signal: design

**Status:** a proposal of 24 December 2026. Nothing is built before the owner's yes. The owner chose: you send a signal and
wake in the outpost, and the backpack lies where you fell. It is a first piece of steps F12 and F13. Figures marked * are the AI's own.

**The signal.** From the moment you are down you may hold **E** for 2 s*. A rescue drone then fetches you: 20 s* later you
wake. Who sends nothing wakes when the three minutes of 7.6 are over. Until the medic comes, waiting gives nothing.

**Waking.** In the outpost, by the lockers*, whole and with a full suit*: today nothing mends a suit or a body, so one who
woke hurt would stay hurt. No fee yet: one with no cells could not pay, and would lie there. Wear on the chips and the
30 minutes of immunity wait for the chips. The drone is words only.

**What lies left** (7.6, 3.4). The backpack, as one thing: all your ore, and every tool, cell pack and cassette you carry,
those in your hands too, each pack with its charge. With you come the suit, the carbine (it is no thing in the ledger yet),
your bank account, your locker and an order you have taken.

- **Whoever stands at it may empty it with E,** friend or not: as much as they can carry goes over, the rest stays.
- **It lies until it is empty.** Only you are shown the way back: how far, and in which direction.
- **Nothing is made or lost.** Each player has one backpack in the ledger from the starting kit. Falling is one booking, all
  or nothing, and you wake only when it is booked; if the ledger is silent you lie there and it is asked again.

**When something else happens**

| | |
|---|---|
| You close the window while down | it counts as the signal: you wake in the outpost when you come back |
| Both are down | each sends its own signal, and two backpacks lie there |
| A server falls | how long you have been down is in the save; the backpack is in the ledger, with its place |
| A step at the silo | it stands half done; the comrade takes it over by a new press |
| The lift | it stands still until two hold again: first you walk the 820 m back |

**What others learn.** Whoever sees you lying sees that you have called, and then the backpack. The comrade who walks with you
(T) reads that you are down, that you have called and that you have woken, never where. All others: nothing.

**On the screen**, one line at a time: `You are down. Hold E: call for help` · `Help is on its way: 14 s` · `You woke in the
outpost. Your backpack lies where you fell` · `Your backpack: 790 m to the north-east` · at it, `E: take what you can carry`.

**To play** (about 6 minutes, both windows at the silo with ore)

```gherkin
Feature: The distress signal

  Scenario: I call for help
    Given me downed at the silo with 500 ore
    When I hold E
    Then I wake in the outpost soon after, with no ore

  Scenario: My backpack is where I fell
    Given that
    When I follow the line back and press E at the backpack
    Then I have my 500 ore and my tools again

  Scenario: My comrade takes what it can carry
    Given my backpack beside my comrade, who carries 500 ore
    When my comrade presses E at it
    Then it takes a part, and reads how much is left

  Scenario: Closing the window saves nothing
    Given me downed with ore
    When I close the window and start it again
    Then I stand in the outpost, and my backpack lies where I fell
```

**Two choices for the owner**

1. **Neural shock.** For ten minutes you may walk, trade and talk, but not fight, breach or operate. The walk back takes three:
   you would both stand seven at the silo. *Recommended: it waits* until there is somebody to fight; the way back is price
   enough for two. Else: ten minutes, as written.
2. **Who may empty the backpack.** *Recommended: anybody*, as in 3.4, so that guarding it means something. Else: only you
   and whoever you walked with; then nobody need stay.

**The smallest version** is all of the above, in worlds with an outpost only: elsewhere the downed stay down, so
`sentences/aimed-shot.feature` stays true. Seven commits: the backpack in the ledger; the falling; the signal, the clock and the save;
waking; emptying; the screen; a bot that falls. The risk is in waking: the silo and the outpost are on different servers.

**By the evening of 26 December 2026?** Yes, if the yes comes by the evening of the 24th*, but not into the build that works.
A line in the world's file (`"distress": true`) turns it on, and without it all is as today. If it is not reviewed
and played through with two clients by noon on the 26th*, the evening runs without it.
