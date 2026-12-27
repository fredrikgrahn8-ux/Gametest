# The Evening of 27 December 2026: Sentence Files for the Owner's Hand

**Done, and not to be followed any more.** The evening was played on 26 December 2026, and its last part with the guide
`plays/158.json`; `plays/143.json`, which is named here, is not in the repository. `sentences/` has the owner's own texts,
with three sentences that are not here: no one shoots in town, where the town ends, and the bank. Only the last section
below is still to be used: which files quote the old screen.

These texts belong to the play guide `plays/143.json`. Only the owner puts files in `sentences/`: open the link, look the
text over, change what is not in your own words, and save. The words on the screen are the quiet screen's, as they
stand in the build. They replace the ones in [the drafts of 23 December 2026](2026-12-23-first-expedition-sentences.md),
which were written for the old screen.

| # | File | What | When |
|---|---|---|---|
| 1 | `sentences/first-expedition.feature` | new, sentences 1 to 10 of the guide | before or after the evening |
| 2 | `sentences/distress-signal.feature` | new, sentences 11 and 12 | before or after the evening |
| 3 | `sentences/silo-work.feature`, line 8 | one line changed | when the evening's first small pull request with the solid silo is played |
| 4 | `sentences/cassette-charge.feature`, line 6 | one line changed | the same |
| 5 | `sentences/gear-hands.feature`, line 6 | one line changed | the same |
| 6 | `sentences/creeping.feature`, line 6 | the owner decides, after question d of the guide | after the evening |

Nothing in the evening waits for them. The check "owner plays" of a pull request that is to be merged does.

## The guide is a draft until it is rehearsed

On 25 December 2026 nobody has gone through `plays/143.json` from beginning to end: its steps come from the code and
from the notes of earlier matches, each of them of a part. The file therefore says `"draft": true` and has no `tried`,
the page and the section say that it is not to be played yet, and `check` warns of it. The rehearsal is on the final
build, on 26 December 2026 in the afternoon. After it, the words and the minutes are corrected, `tried` gets the date and
the system for each start that was gone through, and `draft` is taken away; the rules refuse a guide without either.

## 1. `sentences/first-expedition.feature`

```gherkin
Feature: The first expedition

  Scenario: I take the order
    Given the preset evening and me at the board
    When I press E and go a few steps from the board
    Then it says "The order is yours", and what comes next: "Pack at your locker"

  Scenario: Only two things go with me
    Given two things out of the locker with me
    When I press the number of a third
    Then it says "Only two things go with you", and the third stays

  Scenario: The other comes along
    Given me in the first window
    When I press T and walk out of the town
    Then the other walks some metres behind me all the way, and stops when I stop

  Scenario: I work in both windows at once
    Given me holding E at the silo
    When I press F1, let go of E and work in the other window
    Then the window I left works on, and says "goes on for you"

  Scenario: We share the ore
    Given both at the lift
    When the lift is done
    Then it says "You hold 500 ore" in both windows

  Scenario: The buoy by the silo hears us
    Given 500 ore with each of us and the rain over
    When I walk straight past the buoy at the usual pace
    Then it says "The valley buoy hears you", and on which side it is

  Scenario: Who creeps is not heard
    Given the line of small yellow lights ahead of us
    When I creep through the middle between two of them
    Then no buoy in the line hears either of us

  Scenario: The weather and the light go on
    Given that we went out in rain
    When we walk home from the silo
    Then the rain is over and the sun has set, and I still see where I walk

  Scenario: The order is filled
    Given 500 ore delivered in the first window
    When I deliver 100 more in the second
    Then the first window says that the other player filled my order

  Scenario: The buyer buys for what she has
    Given 400 ore left
    When I press E at the counter until she stops
    Then I get less each time, and in the end she has no cells left and I keep 23 ore
```

## 2. `sentences/distress-signal.feature`

```gherkin
Feature: The distress signal

  Scenario: Who falls is helped
    Given the preset outpost-distress and me down
    When I hold E for two seconds
    Then it says "Help is on its way", and after about 20 seconds I wake in the town

  Scenario: The backpack lies where I fell
    Given me awake in the town without ore
    When I walk back and press E at the backpack
    Then it says "You took 500 ore" and "nothing is left"
```

## 3 to 6. Lines that no longer hold on this build

| File and line | It says | On this build | The new line |
|---|---|---|---|
| silo-work, 8 | the box labelled "silo" "and I can walk through it" | the silo is solid | `Then a grey box labelled "silo" stands there, and I cannot walk through it` (the owner's own words). Two things to know before it is saved: the silo is now drawn as a painted silo and not as a grey box, and the word "silo" over it shows only after F3 |
| cassette-charge, 6 | "cassette, 11.3 kg" and "cell pack, 3.8 kg" | the measures were changed when the cells were drawn | `Then two are labelled "cassette, 11.0 kg" and one "cell pack, 1.0 kg"` |
| gear-hands, 6 (and the words "test tool" in the rest of the file) | "test tool, 2.5 kg" | the tool has its real name, and from the backpack of sixteen slots on it weighs 5.0 kg | `Then their labels read "breaching tool, 5.0 kg" and "test suit, 8.3 kg"` |
| creeping, 6 | "I creep, clearly slower than walking" | one jogs at 5.0 m/s from the start, and creeps at 1.5: that holds. But X now gives a walk of 1.7 m/s, and against that it does not | kept with "than jogging", or the creep is made slower. The owner's answer to question d decides |

## Sentences that hold only with the old screen

The quiet screen says the same things in other words, in other places, or only while Alt is held. These files quote the
old lines, and can be played as they are written only after **F3 in each window**: aimed-shot, backpack-load,
cassette-charge, cell-server-replaced, channels, crate-give, gear-hands, helmet-warning, lamp-burns-cell, notice-line,
sensor-lock, signature-on-foot, silo-choices, silo-server, silo-together, silo-work and the-border. The list was made on
24 December 2026 by reading each line against the quiet screen's words; nobody has played them on this build.

They are true of the game and are not to be rewritten now. When the quiet screen is merged for good, each gets its new
words in the pull request that takes the old screen away.
