# The first expedition: sentences for steps E1, E2, E3, E4, E5 and E7

Drafts for the owner, who puts the real ones in `sentences/`. Each is played by one person at one keyboard, never with
both windows at once. A key is let go when a window is left, except F at the silo, which the window left behind goes on
holding and says so. F1 gives the controls to the other window. **Left** is the first window and **Right** the second.

Common to all: a click in a window lets the mouse turn the camera. **E** is the key for the nearest thing.

## E1: town and free land (`outpost-line`, about 3 minutes)

Left starts 7 m outside the gate and Right 13 m inside it, facing each other. The white line on the ground is the town's.

| # | Do | See |
|---|---|---|
| 1 | nothing | Left says `FREE LAND: no one comes`, Right `TOWN: no shots here`, top right |
| 2 | Left: W past the gate, then S back out, twice | the words change at the white line, each time |
| 3 | Left outside: Tab, wait 3 s, then 1 | `no shots in town`: Right stands in town |
| 4 | Left inside: 1 | `no shots in town` |
| 5 | F1, walk Right out past the gate and 10 m on; F1, walk Left out too, wait 5 s, then 1: the mark from row 3 still holds, so no Tab | the shot is fired: Right loses some of its suit |

```gherkin
Feature: Town and free land

  Scenario: The screen always says where I am
    Given the preset outpost-line, one window on each side of the gate
    When I look at both
    Then one says "FREE LAND: no one comes" and the other "TOWN: no shots here"

  Scenario: The words change at the line
    Given the window outside the gate
    When I walk in over the white line and out again, twice
    Then the words change each time I cross it

  Scenario: No one shoots into town
    Given my lock on the other player, who stands in town while I stand outside
    When I press 1
    Then no shot is fired, and it says "no shots in town"

  Scenario: No one shoots from town
    Given me in town
    When I press 1
    Then it says "no shots in town"

  Scenario: Outside the shot is fired
    Given both of us outside the line and my lock on the other
    When I press 1
    Then the other's suit goes down
```

## E2: the buyer (`outpost-sell`, about 4 minutes)

Both start 8 m from the counter with 450 ore, 18 kg, handed out for the trial.

| # | Do | See |
|---|---|---|
| 1 | Left: W to the box `counter` | `THE BUYER gives 60 Wh for one ore`, because her store is empty, and `her cells: 20.0 cells` |
| 2 | E once | `sold 100 ore for 6.0 cells`; bottom left `ore 350, 14.0 kg, 6.0 cells` |
| 3 | E once more | 5.5 cells this time, and the price has a reason: she has 100 ore lying |
| 4 | F1; Right: W to the counter, read before pressing | Right reads the price that Left's ore has made: 50 Wh, `her cells: 8.5 cells` |
| 5 | Right: E three times, a second apart | 5.0 cells, 3.47 cells for 77 ore, and then `the buyer has no cells left: she does not buy` |
| 6 | add up both windows' cells | 6.0 + 5.5 + 5.0 + 3.47 = 19.97: what she had, but for the few that do not buy one ore |

```gherkin
Feature: A buyer with cells of her own

  Scenario: I read what she gives, and why
    Given the preset outpost-sell and me at the counter
    When I read the card
    Then it says 60 Wh for one ore, because her store is empty, and that she has 20 cells

  Scenario: The ore goes and the cells come
    Given 450 ore with me
    When I press E once
    Then I have 350 ore and 6 cells

  Scenario: The price follows from what she has
    Given that I have sold her 100 ore
    When I press E again
    Then I get 5.5 cells for as much, because she has 100 ore lying already

  Scenario: The other sees the same buyer
    Given 200 ore sold from the first window
    When I come to the counter in the second
    Then she gives 50 Wh and has 8.5 cells left

  Scenario: When her cells are gone she does not buy
    Given her last cells paid out
    When I press E with ore left
    Then it says that the buyer has no cells left, and my ore is still mine
```

## E3: the foundry's order (`outpost-order`, about 4 minutes)

Both start 7 m from the board with 450 ore.

| # | Do | See |
|---|---|---|
| 1 | Left: W to the box `board`, read | 400 ore at 80 Wh, *because* the furnace takes 400 and the store holds 0: the harvester in the valley fell silent, and its silo still holds 100 (the other 900 is what you two were handed), 790 m to the north-east |
| 2 | E | `the order is yours` |
| 3 | F1; Right: W to the board, read, E | `player 1 has taken it`, and E says `another has taken the order` |
| 4 | F1; Left: E once | `delivered 100 ore for 8.0 cells: 300 short`; the card says 100 delivered, and the foundry's store holds 100 |
| 5 | E three times, a second apart | 200 short, 100 short, `the order is filled`; 32.0 cells and 50 ore left |
| 6 | E again | `the order is filled`: nothing more is taken or paid |

```gherkin
Feature: The foundry's order

  Scenario: I read why the foundry wants ore
    Given the preset outpost-order and me at the board
    When I read the card
    Then it says what it wants, what it pays and because of what, and where the ore is

  Scenario: Only one can take it
    Given the order taken in the first window
    When I press E at the board in the second
    Then it says that another has taken the order

  Scenario: A half delivery is told and paid
    Given my order and 450 ore with me
    When I press E once
    Then I am paid 8 cells for 100 ore, and it says that 300 are short

  Scenario: The because is true
    Given 100 ore delivered
    When I read the card again
    Then the foundry's store holds 100

  Scenario: It is filled once
    Given 400 ore delivered and 32 cells paid
    When I press E again
    Then it says that the order is filled, and my last 50 ore stay with me
```

## E4: the bank (`outpost-bank`, about 3 minutes)

Both start 3 m before the bank, facing it. At Left's feet lies a full cassette, at Right's a pack that has lit a lamp.

| # | Do | See |
|---|---|---|
| 1 | Left: E | the cassette is in the backpack: 11.0 of 30 kg |
| 2 | W to the box `bank`, E, 1 | the backpack is empty, and `on your account 10.0 cells` |
| 3 | 2 | a full cassette again, 11.0 kg, and nothing on the account |
| 4 | 1, then 3 | one pack of 1 kg, and 9.0 cells left on the account |
| 5 | F1; Right: E, W to the desk, E, 1 | `you carry no sealed cell: only a full one is taken` |

```gherkin
Feature: The bank

  Scenario: I hand in a cell and carry nothing
    Given the preset outpost-bank and a full cassette with me
    When I hand it in at the desk
    Then I have 10 cells on my account and an empty backpack

  Scenario: The same comes out
    Given 10 cells on my account
    When I take out a cassette
    Then it is full, and my account is empty

  Scenario: A part of it comes out too
    Given 10 cells on my account
    When I take out a pack
    Then I carry one kilogram, and 9 cells are left

  Scenario: A broken seal is not taken
    Given a pack that has lit a lamp
    When I try to hand it in
    Then it says that only a full one is taken
```

## E5: the locker (`outpost-locker`, about 4 minutes)

Both start 6 m from the locker with empty hands.

| # | Do | See |
|---|---|---|
| 1 | Left: W to the box `locker`, E | four rows with a number each, all `in the locker`, and what each is good for |
| 2 | 2, then 3 | the torch and the cell pack are `with you`; the backpack line shows both |
| 3 | 1 | `two things go with you: put one back first` |
| 4 | 3, then 1 | the pack is back in the locker, and the breaching tool goes along in its place |
| 5 | E (closes), H, wait 4 s | the first of the two is in hand, with its two abilities |
| 6 | walk out of the town and back to the locker, E | what was left lies there still |
| 7 | F1; Right: the locker, E | Right has a locker of its own, with all four |

```gherkin
Feature: What goes with me and what stays

  Scenario: I see what lies in my locker
    Given the preset outpost-locker and me at the locker
    When I press E
    Then I read four things, each with its number and what it is good for

  Scenario: Two go with me
    Given two things taken
    When I press the number of a third
    Then it says that two things go with me, and to put one back first

  Scenario: I change my mind
    Given two things with me
    When I put one back and take another
    Then the other goes with me, and the first lies in the locker

  Scenario: What I leave stays mine
    Given two things left in the locker
    When I have been outside the town and come back
    Then they lie there still

  Scenario: The other has a locker of its own
    Given my locker half empty
    When I open the locker in the second window
    Then all four things lie in it
```

## E7: the expedition (`expedition`, about 20 minutes)

The time stands at 17:10, in rain, until the first of you leaves town: read and choose for as long as you like. From then the
rain gives over in two and a half minutes and the sun sets, at 18:00, in eight. Both start at the board. **T** asks the other window's player to come along, and T again to stay: one person walks each way once. It stops when
you go to its window, so press T again after F1.

| Leg | Do |
|---|---|
| 1. Read | Left: T, then to the board, read, E |
| 2. Gear up | Left: the locker, E, 1, 2, E, H. F1. Right: the locker, E, 2, 3, E, H. F1 |
| 3. Out | Left: T, out by the gate and straight for the word `silo`. Right comes along |
| 4. The work | F1 and a few steps, so that both stand at the silo. Then as in the plays of the silo: the casing in one window, the lock and the vessel in one each, then both hold F for the lift |
| 5. Home | T in the window you are in. Half way a line of low lights lies across the valley: through a gap or round the end, at a walk (W) or a creep (Ctrl and W) |
| 6. Value | Left: the board, E four times. Right: the counter, E until she stops |

```gherkin
Feature: The first expedition

  Scenario: My comrade comes along
    Given the preset expedition and me in the left window
    When I press T and walk to the silo
    Then the right window's player walks some metres behind me the whole way, and stops when I stop

  Scenario: Out unheard
    Given both of us with two things each, however long we stayed in town
    When we walk out through a gap in the line of lights
    Then it rains as we leave and has stopped when the work begins, and no light turns orange

  Scenario: The same way home is heard
    Given the sun gone down and 500 ore with each of us
    When I walk straight on past the valley buoy
    Then it turns orange, it says when and where it heard me, and the other window says whom it calls out

  Scenario: Creeping through is not
    Given the line of lights ahead and my comrade behind me
    When I creep through the middle of a gap, from well before the lights to well after
    Then no light turns orange, for either of us

  Scenario: I am paid
    Given my ore at the board
    When I press E until the order is filled
    Then I have 32 cells

  Scenario: Not all of it can be sold
    Given the other window with its 500 ore at the counter
    When I press E until she stops
    Then she has taken 377 ore for all her cells, and what is left stays with me

  Scenario: What the evening gave
    Given the last deal done
    When I step back from the counter
    Then I read what I delivered, what I sold, what is on my account, and how many times the buoys noticed me

  Scenario: The way home was the tense part
    Given both windows home
    When I think back on the evening
    Then the line of lights was where I held my breath
```

**To feel for:** whether the line is tense when nothing follows from being heard; whether half a minute's creep is a price or
a formality; whether one ever goes round; whether the comrade is ever in the way.
