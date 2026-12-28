# The distress signal: design

**Status:** decided. The owner said yes to it on 24 December 2026, with both choices at the end answered. The owner chose: you
send a signal and wake in the outpost, and the backpack lies where you fell. It is a first piece of steps F12 and F13. Figures
and details marked * are the AI's own.

**The signal.** From the moment you are down you may hold **E** for 2 s*. A rescue drone then fetches you: 20 s* later you
wake. Who sends nothing wakes when the three minutes of 7.6 are over. Until the medic comes, waiting gives nothing.

**Waking.** In the outpost, by the lockers*, whole and with a full suit*: today nothing mends a suit or a body, so one who
woke hurt would stay hurt. (Since step E6 a town mends whoever stands in it, in worlds with `"logOut": true`.) No fee yet: one with no cells could not pay, and would lie there. Wear on the chips and the
30 minutes of immunity wait for the chips. The drone is words only.

**What lies left** (7.6, 3.4). The backpack, as one thing: all your ore, and every tool, cell pack and cassette you carry,
those in your hands too, each pack with its charge. With you come the suit, the carbine (it is no thing in the ledger yet),
your bank account, your locker and an order you have taken.

- **Whoever stands at it may empty it with E,** friend or not: as much as they can carry goes over, the rest stays. The limit of
  two of one's own things along holds here too: who took two tools for the way back gets the ore but not the tools, and reads why.
- **It lies until it is empty.** Only you are shown the way back: how far, and in which direction.
- **Nothing is made or lost.** Each player has one backpack in the ledger from the starting kit. Falling is one booking, all
  or nothing, and you wake only when it is booked; if the ledger is silent you lie there and it is asked again.
- **Falling again before the first is emptied*:** each fall leaves one backpack, and each lies until it is empty. You are shown the
  way to the one you left last, and when that is empty to the one before. The next one comes from the starting kit too, in the same
  booking as the fall: the empty backpack alone, never tools, cells, cassettes or ore. An emptied one is its owner's again and is
  the one used next, so falling again and again makes nothing.
- **A backpack is neither sold, given nor carried*:** the ledger refuses it anywhere but on its owner or on the ground.
- **Nothing on you, no backpack*:** you only wake. So nobody can litter the world with empty ones, and there are never more
  lying than there are things and ore to lie in them. No other limit is needed; a player has numbers for 9 999.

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

**On the screen**, one line at a time: `You are down. Hold E: call for help. Awake in 170 s` · while it is held `Keep holding E:
calling for help, 1 s` · `Help is on its way: 14 s` · `You woke in the outpost. Your backpack lies where you fell` · `Your backpack:
790 m to the north-east` · at it, `E: take what you can carry` · `Only two things go with you: 1 thing stays here`.

**To play** (about 6 minutes, both windows at the silo with ore)

```gherkin
Feature: The distress signal

  Scenario: I call for help
    Given me downed at the silo with 500 ore
    When I hold E
    Then I wake in the outpost soon after, with no ore

  Scenario: My backpack is where I fell
    Given that, and that I took nothing out of my locker
    When I follow the line back and press E at the backpack
    Then I have my 500 ore and my tools again

  Scenario: I took two tools with me for the way back
    Given my backpack where I fell, with 500 ore and two of my tools
    And that I took two others out of my locker
    When I press E at the backpack
    Then I have my 500 ore, and read that only two things go with me
    And my two tools lie there until I come again without any, or my comrade takes them

  Scenario: My comrade takes what it can carry
    Given my backpack beside my comrade, who carries 500 ore
    When my comrade presses E at it
    Then it takes a part, and reads how much is left

  Scenario: Closing the window saves nothing
    Given me downed with ore
    When I close the window and start it again
    Then I stand in the outpost, and my backpack lies where I fell
```

**Two choices, answered by the owner on 24 December 2026**

1. **Neural shock waits.** The ten minutes without fighting, breaching or operating come when there is somebody to fight; the way
   back is price enough for two.
2. **Anybody may empty the backpack,** as in 3.4, so that guarding it means something.

**The smallest version** is all of the above, in worlds with an outpost only: elsewhere the downed stay down, so
`sentences/aimed-shot.feature` stays true. Seven commits: the backpack in the ledger; the falling; the signal, the clock and the save;
waking; emptying; the screen; a bot that falls. The risk is in waking: the silo and the outpost are on different servers.

**Found while building***

- The backpack is seen when its owner wakes, not when it falls: until then it still wears it.
- One who has closed the window is in no cell server, so nothing is booked meanwhile. The call counts from the closing, and one who
  comes back after the 20 s lies there a moment and wakes: the booking is made then.
- Of several backpacks the ledger knows which was left last, also after a server's fall; a clock would not.
- Whoever sees one lying reads `is down, and has called for help` over it, and nothing before the call that was not there before.
- One who walks a comrade along (T) and falls no longer asks it along once it has woken, or the comrade would walk after it.

- Whoever is down cannot be harmed, so it is out of the aim: Tab passes over it, and a lock on it is let go in the turn of the fall,
  or, from another cell server, in the turn that server's next copies come. Without `"distress"` a lock stays on the fallen.
- Whoever had the fallen in sight in the turn before the fall sees them lie there for 5 s more, at any distance and without a lock, and
  over a border between two servers: beyond 80 m the lock alone had kept them in sight, and they vanished in the moment of the hit.
  It is sight only, nobody new gets it, what stands or rises between hides them, and it is over when they wake or are moved.
- Who wakes is somebody new in the outpost: in the turn of the waking everybody's sight of them goes, on every cell server, and theirs of
  everybody. The ordinary rules decide from the new place. A client that is told of both places shows them there at once, with no way between; so does their own.
- A call may be lost with the cell server it was sent to. A new hold of E sends it again; the server counts the first it gets.

**Known limits, not mended**

- A window whose goodbye does not reach the gateway (the client was killed, or the message was lost) stands in the world for 5 s
  more, as before the signal. Whoever comes back at once is let in after about 3 s, where it was.
- With 10 000 bookings waiting for a ledger that has been silent very long, the next are dropped, as deals are. One whose fall was
  among them lies there until its cell server is replaced.
- The ledger says `Duplicate` both of a booking it has and of a backpack that another booking made first. Said of a fall that was
  sent twice it is taken for the former. If it was the latter, one wakes in the outpost with its goods still on it: nothing is made
  or lost. It needs an answer slower than a second and a first fall before the ledger has booked the player's first backpack.

- Between the press at a backpack and the ledger's answer nothing is said, and a silent ledger is not named: the answer comes when
  the ledger does. What is on its way counts as in one's own backpack meanwhile.
- "My 500 ore" in the second and the third scenario is as much of it as there is room for. With an unworn suit along beside a
  breaching tool it is 400, beside a cutting torch 250; the rest lies there, and one reads why.
- One shot down less than 5 s before its cell server falls may have no save of it, and is up again on the next, as before the signal.

**By the evening of 26 December 2026?** Not into the build that works. A line in the world's file (`"distress": true`) turns it on,
and without it all is as today. If it is not reviewed and played through with two clients by noon on the 26th*, the evening runs
without it.
