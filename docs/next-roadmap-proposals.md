# Proposals for the next roadmap

This file collects what should go into the **next** roadmap, so that nothing the owner has said yes to is lost in a
morning report or a commit message. Nothing in it is built, and nothing in it is approved until the owner approves
the roadmap it ends up in.

## Three levels, kept apart

| Level | What it is | Where it is |
|---|---|---|
| **The running chain** | What is built now: batches 7 to 20 of the approved roadmap #55, as pull requests #56 to #79, plus the follow-ups #80 and later | `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md` (from pull request #55), and each pull request |
| **The current order of steps** | The whole game concept broken into steps, stage 0 to Q | `docs/steps.md` |
| **Proposals for the next roadmap** | What the owner has said should come, but which is not in the running chain | this file, `docs/next-roadmap-proposals.md` |

A proposal moves out of this file when a roadmap that holds it is approved. Its line here then names that roadmap.

## Proposals the owner has said yes to

### 1. The fencing number refuses a stale cell server

- **Where it comes from:** batch 19, question 1, in the morning report of 19 December 2026. The owner answered
  "Alternativ A", yes, as a later step, the same day.
- **The concept:** `docs/game-concept.md`, section 16.10, "The fencing number protects against double owners": a
  cell server gets a fencing number when it starts and a new one each time its cells change. Everything it saves or
  books carries the number. The saving, the ledger and the gateway refuse an old one, and a cell server that has hung,
  been replaced and woken up again is rejected and shuts itself down.
- **In the current order:** step **C8** of `docs/steps.md`, "A hand-over with things carried, and the fencing number
  refusing a stale server" (16.3, 16.10; measurements 4 and 5).
- **What exists after the running chain:** the ledger (batch 19, #75 and #76) takes the fencing number only as part
  of a booking's key, so a replaced server's keys never collide with its successor's. It does **not** refuse a
  booking from an old number. A frozen cell server that wakes up can still book something new until it stops.
- **The proposal:**
  - the ledger keeps the newest fencing number of each cell server, and refuses a booking with an older one;
  - the cell server that is refused stops itself;
  - the bot check freezes cell server 1, lets it wake up after it has been replaced, and is red if anything it sends
    is booked.
- **A draft of the sentence the owner reads:** "I read in the bot check that a cell server woken up after it was
  replaced books nothing, and stops."

### 2. The table of the tools' abilities, a first draft

- **Where it comes from:** the roadmap of batches 21 to 37 (`docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md`),
  approved by the owner on 20 December 2026 with this table as a first draft. Concept 3.8 says the table "is not
  written"; the owner chose to keep the draft here, not in the concept, until stage D has been played.
- **The draft:**

  | Tool | Ability 1 | Ability 2 | Answers |
  |---|---|---|---|
  | Breaching tool | *Freeze the Counter* (3.8's example) | *Read the Lock* | the lock's countdown to an alarm |
  | Cutting torch | *Cool the Cut* | *Brace* | pressure rising; a casing that binds |

- **In the running chain:** batches 30 and 32 build it, with its figures labelled in code.
- **Next:** when the owner has played stage D, the owner moves the table into the concept, changed as play showed.

## Found while building, not yet put to the owner

These came up in the running chain and are written in the pull requests named. They are listed here so they are
not lost. Each is a question for the owner when the next roadmap is drafted, not a decision.

| What | Where it was found |
|---|---|
| A player outside the world's edge makes their cell server throw | #71 (batch 15) |
| Fog should break a lock, and the helmet's "notices you" line ignores night and weather | #72 (batch 16) |
| Traces live per cell server, so a border or a failover breaks a trail | #73 (batch 17) |
| If the economy service restarts, its tables are made again and the crates are not placed again | #78, #79 (batch 20) |
| The crate label shows through the ground within 30 m | #77 (batch 20) |
| Closing the game window hangs about one time in three | #58 (batch 8) |

## Noted by the owner while playing, not blocking

The owner's notes from the reply comments: things that hold, but should be put right later. When one is put right,
its line names the pull request that did it.

| What the owner saw | Where | What it probably is (the AI's reading, not checked) |
|---|---|---|
| At dusk there is a visible gap between the horizon of the ground and the sun's disk: the sun does not meet the horizon cleanly | #65, [the owner's reply of 19 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/65#issuecomment-7876190571) | The sky sets the sun at the true horizon, at the eye's height. The drawn ground is lower, and it ends at the edge of the small world, so sky shows between them. Two ways out: ground or haze out to the horizon, or the sun set against the ground's horizon. No step in `docs/steps.md` covers the far horizon yet. |
| The camera's zoom and its correction against the ground feel jerky and would benefit from smoothing | #60, [the owner's reply of 19 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/60#issuecomment-7874528932) (written in the reply, without "Note:") | The camera jumps to its new distance in one frame; a short easing (a tenth of a second or two) would smooth both. |
| For future balancing, locking should be much faster; now it feels a bit arcade-like, and faster locking would give combat more sense of action | #35 (the helmet's warning), [the owner's reply](https://github.com/fredrikgrahn8-ux/Gametest/pull/35#issuecomment-7849157041) | A figure, not a fault: the time to lock is one of the AI's first figures. It belongs with stage F (combat), where the lock's figures are set. |
| Tracks should be drawn as real footprints that follow the ground beneath (asphalt and buildings keep no lasting tracks, so towns are not trampled to pieces); jogging and creeping should leave tracks too, much shorter-lived than a sprint's, so fast movement is not over-punished | #73, [the owner's reply of 20 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/73#issuecomment-7892602694) | Today a track is one mark per sprint, the same on every ground. Footprints need the ground's kind under each step, and the gait chooses how long a mark lives. Belongs with B8's next round. |
| The coarse marker should be more discreet, perhaps a simple symbol instead of text | #74, [the owner's reply of 20 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/74#issuecomment-7893187349) | The marker is drawn as a text line ("something working, about 1250 m"). A small symbol in the direction, with the distance left out or shown faintly, would do it. |
| An inventory and a real interface are needed: more and more functions each get a key of their own, and mapping everything to separate keys will be overwhelming. Fine while basic features are tested | #78, [the first reply of 21 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/78#issuecomment-7923926941) and [the second](https://github.com/fredrikgrahn8-ux/Gametest/pull/78#issuecomment-7924030171); #92, [the owner's reply of 22 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/92#issuecomment-7942857260) | Not a fault but a missing part. The owner chose on 22 December 2026 to have it settled before stage E; it stands under *Asked first* there in `docs/steps.md` |
| The silo's work gets more and more confusing without a proper GUI: it must be as easy to comprehend as possible; a second person would not understand why and what to do | #107, [the owner's reply of 22 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/107#issuecomment-7947450776) | The same missing part as the line above, now with its measure. The silo's panel is a wall of text by design of the batches, to test the rules; it is the first thing an interface should replace |
| Wear on things: the owner wants repairs, rust, mud and weather kept for later, beside the wear now tried on the carbine | said in the conversation on 22 December 2026, after [the reply on #131](https://github.com/fredrikgrahn8-ux/Gametest/pull/131#issuecomment-7944970948) ("no signs of wear or use") | Wear is drawn as a list of causes, so each can join as one more. What decides a thing's condition is its history in the ledger (concept 8.7, 17.3) |
| The weapons' parts are an open library: the four factions are inspiration for parts, not a limit of four makers in the long run, and a faction need not keep strictly to its own set of modules | said in the conversation on 22 December 2026, with the yes to the carbine family | The library names each part for what it is, not for who makes it. Which parts a faction favours, and why, is not decided |
| The figures for two at the silo are hard to judge without a full game loop; right now it is very confusing without a proper GUI and models | #120, [the owner's reply of 23 December 2026](https://github.com/fredrikgrahn8-ux/Gametest/pull/120#issuecomment-7987940752) | The figures stay as the AI's first ones until the first expedition (stage E) is played whole. The quiet screen (#139) is to replace the silo's panel, and the visual drafts (#129 to #140) hold the models |
| That two people do different steps, and do not help each other with the same one, is not told by the game | said in the conversation on 23 December 2026, while playing #120: the owner expected the second person to help with step 2 | The rule is the concept's (3.8, several hands) and stays. The interface should say it when the second person comes: "the ore tank can be freed while the lock is opened" |

The question of the coarse marker in #74 was answered by the owner when playing #74 on 20 December 2026: the marker
is to stay until the box is in sight, not go quiet within 1 km. That is a change for a later batch, and it is not
built yet.
