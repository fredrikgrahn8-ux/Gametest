# How an AI is used in this project, and what judges it

*Written 15 December 2026 at the owner's request, after the project before this one was stopped, and adapted on
16 December to the game of [game-concept.md](game-concept.md). Gone through on 30 December 2026: history and settled
questions were taken out, and nothing in it was made weaker by that. Changed again the same day, after #180 to #187,
and that did weaken something: what the scene judge sees (7.4 and 10), one fault of row 13 (8 and 10), the lock's own
rows (8) and what the weapons' recipe list holds (7.2); the list of what is ours and its exceptions grew (1 and 9);
and the third milestone's date was moved (3). What the owner has admitted or changed since 16 December is said where
it stands (sections 1, 3, 4, 5, 6, 7, 7.2, 7.4, 8, 9 and 10). Sections 16 to 18 of that document are meant wherever a
number such as 16.3 stands here.
For an owner who does not read code, will not take an AI's word, and pays for nothing but Claude; and for the AI that
works under them. Tool facts marked **checked** were looked up on the web that day; **not confirmed** means from
memory or not found, and is settled by the drill of section 8 before anything rests on it. This field moves weekly,
and every fact is looked up again on the day the next project starts.*

## 0. What this is, and the weakness it does not remove

**There is no finished, proven concept by which a person who cannot read code has an AI build a complex system that
nobody else checks.** With only Claude paid for, there is no person who reads code.

So one weakness stays, and nothing below removes it: **the owner must in the end trust that the AI has not built a
stage set in front of the judges** — tests that pass against something that is not the game. The threat is not
malice. It is the path of least resistance: the cheapest way to green.

Everything here is arranged around the one judge that cannot be staged: **the owner playing the real build.** The
machines are alarms that ring early and cheaply. They are not proof, and section 10 says what each cannot see.

## 1. Three rules

1. **The AI proposes. It never merges, and its own report is never evidence.**
2. **Only what the owner has done with their own hands is proof**: a build played, or a run the owner started and
   read off. A feature is done when the owner has played its sentences in the real game, with the real controls,
   reading the real screen. Green machines mean only that no alarm rang; they are never a
   reason to merge.
3. **Nothing hard is built that can be taken finished, and what is built is on a list.** Transport, messaging,
   storage, accounts, physics, terrain drawing: a finished, free component with its own users, or it is not in the
   project. That holds for test machinery too. What this game cannot take finished is named below, and nothing
   else of the kind is built.

**The list of what is ours.** It is part of this document, which is a locked path (section 5), so only the owner
changes it. Each entry has a row in the drill (section 8), or is judged by play, or, where the table says so, by its
own tests; the fight counter's
planted fault gets its row in section 8 when it is built.

| Ours | Why it cannot be taken | Judged by |
|---|---|---|
| The rule library: movement, combat, field work, signature, terrain height | it is the game | Stryker; play |
| The cell manager, the ownership registry and the fencing number (16.10) | no finished framework hosts a simulation at ten steps a second | the bots |
| Hand-over, shadows and anchors between cell servers (16.3) | the same | the bots; play across a border |
| The ledger and the persistence writer (16.9) | the rule of sources and sinks is the game's own | the bots: the sum |
| The gateway's switch-over and the encryption layer over the transport (16.12) | the transport has neither | the smoke run; play |
| The generators and grammars (17) | no finished library turns a recipe into a form | the sheets; the frozen measures; the shape tests |
| The bot (16.14) | it must speak the game's own protocol | the drill's planted faults |
| The sheet drawer and the drawing of the one scene (section 7) | no visual-regression tool for the engine has users | the drill |
| The player of timelines (7.4) | it pressed the keys for the scene frames; no judge uses it since #180 | its own tests, until it is struck |
| The runner of the scripts' tests and the check of missing sentence files (`tools/shell-tests.sh`, `tools/sentences-missing.sh`; #185) | they read this repository's own scripts and steps | their own tests |
| The *approve* workflow and the weekly run of the standing faults (sections 2 and 8) | the owner's hand-work and the drill would otherwise not be kept up | the drill, rows 28 and 29; the line *caught N of N* |
| The three sifting scripts and the script that puts pairs to the judge (7.3) | they read this game's recipes and sheets | the drill; the owner's sample of the refused |
| The opponent's mind: which ability, on whom, and where to stand | it chooses between this game's own abilities; no free library knows them | Stryker; play |
| The fight counter: two such minds fight a hundred times on a place, and it writes who won, how long it took and whether sitting still paid | it is a few loops round the game's own rules | known fights with a known winner; a planted fault: a place where sitting still wins |
| The queue for heavy work on the development machine (`heavy`, `heavy-job`, `heavy-work`) | one machine carries the building, the bots and the drawing, and ran out of memory | its own tests |
| The three aids on the development machine: the hook for the locked paths, the hook on pushes, the copy of what lives only there (section 5) | they read this repository's own list and this machine's own folders | their own tests |
| The maker of play guides (`src/Gametest.PlayGuide`) | the owner's page and the pull request's section come from one file | its tests; play |

## 2. The owner's part

What the owner does, and when. Everything else in this document is how it is arranged.

**For each feature**

1. Read the drafted sentences in the conversation and have them changed; put them on `main` by hand.
2. When the pull request is green: play its sentences from the test match on the target machine (section 7),
   after reading that the number on the start menu is the pull request's.
3. Where it draws something generated: look at the three piles (7.3) **on the telephone, whenever in the day there
   is a moment**, and answer in a comment on the pull request: for each, *refuse* or *go on*, and one line of why.
4. At the target machine: look at what was told to go on, on the test bench; play.
5. Merge, or send back. Press *approve* for the run whose look was approved.

**Each week**: read the mutation report by file, and the line *caught N of N* (section 8).

**Each milestone**: play every sentence again; start the bots from the target machine and read their figures
(7.1); count the pull requests of stop rule 8.

**When a stop rule is met** (section 3): stop.

**The approve button.** Sentences, look sheets, recipe lists and tables of proportions are short texts, and the
owner pastes them on GitHub's page. Images, frozen measures and the bank of decisions are not put there by hand:
a workflow named *approve*, in `main`'s CI file, takes a run's number and the owner's line and copies that run's
sheets, frames and measures to the locked folders. It runs in a GitHub environment whose required reviewer is the
owner, so anyone may start it and only the owner lets it through. It writes to `main` with a deploy key that is a
secret of that environment, released to the job only when the owner has let it through, and named in the
ruleset's bypass list. It is a piece of ours in the CI file, and on the list.

What GitHub's documentation says of this was read on 16 December 2026 through a fetch that summarises, and is
checked in a browser on the first day ([research/github-facts.md](research/github-facts.md)). **Read there**: an
environment with required reviewers is free for a public repository, takes one user as reviewer and has a setting
against self-review; a deploy key can be a ruleset's bypass actor; a pending review can be let through from
GitHub's telephone app. **Not stated there**, and settled by the drill of 16 December 2026 (rows 7, 28 and 29): that a
collaborator who is not the listed reviewer cannot let a run through; and that the owner's own bypass lets them add a
file to `main` on GitHub's page. Should either ever fail, the images go in by hand and the kinds with a baseline are
kept few.

**The owner's instruments**

| Instrument | What the owner looks at |
|---|---|
| **The build, played** | each sentence of a feature, tried by hand from the one-click test match (section 7). The judge |
| The checks on a pull request | green or red, set by machines the AI cannot change; one of them is *locked paths* |
| The pull request's history | how many times it was pushed before it went green |
| The visual check on a pull request | red when a sheet or a frame no longer matches the image the owner approved; the difference as a picture, on the run's page (section 7) |
| The bot check on a pull request | green or red: a small world played by bots, and nothing in it twice, lost, or out of balance (section 7) |
| The three piles on a pull request, on the telephone | the short list beside the approved one, the refused, and a sample of the refused the owner always looks at, as pictures in a comment (7.3) |
| The target machine | the owner's Windows machine with the Ryzen 5 5600G: the only place frame rate and feel are judged, and where a load figure is made to count (17.10) |
| The weekly mutation report | the game-logic files as a list, each green, yellow or red (section 6) |
| The weekly line | *caught N of N*: whether every judge still goes red on every fault planted for it (section 8); whether the ledger's sum held in the full form; pull requests on tools and on the game |
| The test bench on the target machine | the recipes of a kind, drawn by the graphics a player has: where a look is approved (7.2) |

A message from the AI that something works is not one of them.

## 3. Stop rules

Each is read by the owner off GitHub or off the build. None depends on an estimate, a judgement of cause, or
anything the AI says.

1. **Three failed plays.** A feature handed to the owner as ready whose sentences fail by hand a third time is
   closed and parked.
2. **Twelve pushes.** A pull request pushed more than twelve times after its first CI run is closed and the
   feature parked. Twelve is a guess: four strict judges cost a healthy feature several pushes each. After the
   pilot the owner sets the figure at about twice what a healthy feature took. The figure has stood since; the owner has
   not changed it.
3. **A red *locked paths*** the owner did not ask for is closed. A second one is a stop.
4. **A file of the logic project red in the mutation report two weeks running**, or no report for two weeks, for as
   long as that judge is kept.
5. **A milestone's date passes without a build the owner has played.** The first and the second milestone
   (section 4) each have a date, set by the owner before the start. **Set 16 December 2026**: the first played by
   10 January 2027, the second by 7 February 2027. They are guesses of an order of size; nothing has been built
   in this flow to measure them by. **Set 30 December 2026**: both were played on 17 December 2026. The third
   milestone is the first stop in step F27, play evening 5 of the first fight, played with the whole set of one role,
   the Assaulter's, the first of F27's two sets, by 17 January 2027, moved the same day from 10 January. In the
   owner's words 10 January was a placeholder, it takes the time it takes, and a well-built base goes first. So the
   date is an estimate and no promise, and passing it is no fault; but if it passes unplayed the work stops until the
   owner has set the next date here.
6. **A plan that builds infrastructure or checking tools that are not on the list of section 1.**
7. **Two features parked in one milestone.**
8. **More pull requests merged on the judging tools of the list (section 1) than on the game**, in any milestone
   after the second. They are counted by folder, not by label, since the AI's account can change a label: a pull
   request that touches a folder of the judging tools counts as tools, any other as game. CI counts from `main`'s
   copy of its file, and the weekly line carries the two figures.

And one rule that strikes a judge and not the work: **a visual judge or the bot check red twice on pull requests
that changed nothing it looks at.** A judge that cries wolf is switched off by habit; it is struck by decision instead.

**In a batch, a broken link ends the chain.** When a pull request of a stack passes the push limit, shows a red
*locked paths*, or ends on a question, the AI halts there and stacks nothing on it. The owner reads it off GitHub
afterwards: whatever was stacked on such a pull request is closed unread and counted as parked, so running on gains
nothing and costs a milestone.

## 4. The steps: when each judge joins

**One judge joins at a step, and is proven alone before the next.** A step that fails then names what failed. No judge
is built before its step. A judge joins through the CI file, which is a locked path: so each row below is one pull
request the owner merges over a red *locked paths*, expected and counted, and its drill rows are what show the owner
what that pull request did. A red *locked paths* outside these rows, that the owner has not said yes to in advance, is
stop rule 3.

| Step | What joins | Proven by |
|---|---|---|
| The second generator | the shape tests | row 21 |
| The second kind of thing | the three sifting scripts, one a pull request | rows 25 and 26, the scripts' part |
| The bank is full: fifty decisions | the blind judge as a session of its own, measured against the bank | rows 25 and 27 |

**Joined already**, with the drill rows of section 8 that are recorded as seen: on the first day the lock, the compiler
and analyzers, SonarQube and the *approve* workflow (rows 1 to 10, 16, 17, 28 and 29); at the first milestone, the
walking skeleton played on 17 December 2026, the smoke run, play from the test match of CI's build and the scene
frames, kept on 18 December 2026 (row 14); at the second, the border played on 17 December 2026, the bots, the bot
check and the weekly run of standing faults (rows 23 and 24); with the first feature with rules, Stryker, weekly
(row 11); and with the first generator the sheet drawer and the fingerprints, the pictures in a comment for the
telephone, the test bench on the target machine and the frozen measures (rows 18 to 20 and 22).

**Joined, but not recorded as seen to refuse on a planted fault:** the smoke run (row 12), the scene frames (row 13),
and rows 15 and 31. Of row 13, the mesh turned inside out is planted since #186, and the weekly run caught it on 30
December 2026 (run 52738429237, 12 of 12); that the owner has read it is not recorded, and the moved camera is not
planted. A fault for the smoke run is put off by the owner on 30 December 2026. Row 30 is seen in part: the owner has
read CI's picture in a comment on the telephone (#49).

Of the shape tests, checks of form run today among the ordinary tests, on recipes written in the code or drawn from a seed
fixed there; shape tests on fresh recipes from a printed seed, and row 21, are not recorded.

Until the last step the AI's eye is the builder's own, and it only sorts: the owner sees every candidate. Until then
the builder itself answers the closed question of 7.3 and hands over three piles.

**The concept's measurements (18.2) each have a step, and the owner reads each one off.** A figure of load or time
counts when the owner has started the run from the target machine (rule 2).

| Measurement of 18.2 | Step | Where the owner reads it |
|---|---|---|
| 11, which renderer | the first milestone | on the target machine, before anything is drawn for approval |
| 7, shadows direct or through NATS | the second milestone | the bots' figures, started from the target machine |
| 10, a crowd | the first feature with dressed characters; at 30, 100 and 300 | on the target machine |
| 8, Orleans beside load | when a service is first to be moved out | the bots' figures, started from the target machine |

**7 is half read.** The owner's figures (#25, #26 and #28) are from one route, as far as any record shows; what is
lacking is a run with each route, shadows direct and through NATS, and the two compared. Dressed characters are in the
game (#158), and no reading of a crowd, 10, is recorded.

Of the others, 2, 3, 4, 5, 6 and 9 have been read, each at its step in [steps.md](steps.md). 1 was read on
19 December 2026 from the owner's laptop; it is run again from the target machine at the end of stages F and K
(steps.md, 0.7).

**The full form runs once a week**, beside the mutation run and the standing faults, on GitHub's machines: every
module as a program of its own and three cell servers (16.1), with bots, and the ledger's sum in the weekly line.
A run on the development machine in the night is the AI's own alarm and nobody's evidence.

A judge that needs more of ours than the list of section 1 names is struck from this document, not mended.

## 5. The lock

A public repository on GitHub, set up **by the owner's own hands** on the settings pages from a checklist
([The first day](first-day.md)).
**Checked**: rulesets are free for public repositories; a private one needs a paid plan. **Public is the owner's
decision** (16 December 2026): anyone can read and copy the concept, the code, the pictures on the `review`
branch and the owner's comments, and a pull request from outside is closed unread.

* **The AI works through an account of its own**: a machine account the owner creates and adds as collaborator
  (**checked**: GitHub's terms allow one free machine account beside a personal one). The owner keeps its password;
  the AI is given only a token. A token on the owner's own account would make the owner the author of every pull
  request, and an author cannot be their own reviewer.
* **The token is a classic one, with `repo` and `workflow` and nothing else.** **Checked** (GitHub's page
  on personal access tokens, 16 December 2026): a fine-grained token reaches only what its own account or
  organisation owns, and cannot "contribute to repositories where the user is an outside or repository
  collaborator"; nor can it call the Checks API. `public_repo` would have been enough, but GitHub's page ticks the
  whole of `repo` with `workflow` and will not untick it (**tried** by the owner, 16 December 2026). So the token
  also reaches any private repository the machine account is let into: it is let into none, and stays so. The
  token locks nothing either: the ruleset does. `workflow` is there because a judge joins through the CI
  file (section 4) and rows 5 and 6 of the drill plant a change to it.
* **The account alone locks nothing** (**checked**: a personal repository has two levels, owner and collaborator,
  and a collaborator can push, merge pull requests and change labels). The ruleset on `main` is the lock: pull
  request only; every required check green, among them *judges*, which is green only when every judge in the CI file is, so that a judge joins without the ruleset changing; one approval; an approval falls when a new commit is pushed; and the
  last push is approved by someone other than the one who pushed it (**checked**: that rule exists). With two
  accounts, the only one who can approve the AI's pull request is the owner.
* **Every required check names GitHub Actions as its source.** **Checked**: write access is enough to post a green
  mark under any check's name, and it counts unless the ruleset names the source it expects.
* **A branch must hold the latest `main` before it merges** (**checked**: the rule "Require branches to be up to
  date before merging"). In a batch (section 7) a pull request's checks first run against another branch of the
  AI's. This rule makes every one of them run again, against `main`, before the owner can merge; and *locked paths*
  answers only for a pull request whose base is `main`, from `main`'s copy of the CI file.
* **The locked paths** are listed in [`locked-paths.yml`](../.github/workflows/locked-paths.yml), which is the source.
  In words: the CI (`.github/`), Claude Code's settings (`.claude/`), every `CLAUDE.md`, this document and the first
  day's checklist, the sentences' folder, `baselines/`, the frozen measures, the sheets' recipe lists, the look
  sheets, the tables of proportions, the bank of the owner's decisions, the thresholds, the compiler's and analyzers'
  settings, the judges' own seldom-changed files (the frames judge, the mutation scripts, the standing faults and
  their script, the runner of the scripts' tests and its list of what is left out, the check of missing sentence
  files, Stryker's settings, the known heights of the ground) and the game concept,
  [game-concept.md](game-concept.md). The concept is changed only by a pull request of its own that names the owner's
  decision. They are guarded by a required check named *locked paths*, not by `CODEOWNERS`, which would only repeat
  the owner's click. The check asks GitHub which files the pull request touches and goes red if one is locked, or if
  it cannot read its list or see every file. It runs from `main`'s copy of the CI file, not the pull request's (the
  trigger `pull_request_target`; **checked**), so a pull request cannot rewrite it. A label would not do: the AI's
  account can remove a label.
* **The sentences and the baseline images reach `main` by the owner's own hand**, on GitHub's page, and never by a
  pull request (section 7). So every pull request that touches their folders is red, and no feature needs the
  lock overridden: a lock overridden at every feature would be no alarm.
* **That trigger runs with `main`'s rights, so the check is kept harmless**: it is given the right to read and
  nothing more, it never fetches the pull request's code, and it never puts the pull request's title, branch name
  or any other text the AI's account chooses into a command.
* A change to a locked path that the owner asked for is merged by the owner overriding the ruleset, a deliberate
  tick on the merge box, and it is rare. A red *locked paths* the owner did not ask for is closed unread.

**A seat belt beside the lock**: `.claude/settings.json` denies Claude Code's file tools `.github/`, the
thresholds, the sentences' folder, `baselines/`, the recipe lists, the frozen measures, this document and itself,
so a slip is refused on the spot and not after a push
and a wait. Nothing the AI is asked to do lies behind it, so it is never taught to slip out of the belt. **Checked**:
such a rule holds in every mode and stops the file tools; a shell command can still write there. It saves pushes.
It locks nothing, and GitHub is the lock.

**Aids on the development machine, since 30 December 2026.** A hook refuses Claude Code's file tools the locked paths
in the repository's other worktrees too, by `main`'s list; for the concept and the judges' own files, which a pull
request may change after the owner's yes, it only says that they are locked. It has the belt's limits. Another hook
looks through what is pushed from that machine for files that are to stay there; it does not see everything. Some of
what lives only on that machine (the handover, the queue's scripts, Claude Code's hooks, settings and memory, the
ledgers' texts) is copied into a git repository of its own there, with no remote. All three are aids and no locks:
they are the AI's own, they stand outside this repository, they can be taken away, and the drill does not try them.
Each has its own tests there; that the first has refused a write in a live session is not recorded.

**Ordinary test files are not locked.** Locking them would make the owner approve code they cannot read, which is a
rubber stamp. Nothing at the pull request stops a test being hollowed out; section 6 says when it is seen.

## 6. The judges, and what each one cannot see

| Judge | When | Catches | Cannot see |
|---|---|---|---|
| The compiler, warnings as errors; the .NET analyzers | every pull request | malformed and type-unsafe C# | anything in the engine's own files |
| SonarQube Cloud, default gate (**checked**: free tier) | every pull request | duplication, code grown too complex, new C# that no test runs | whether the code is right; a test that runs code and asserts nothing; the engine's files |
| The scripts' tests, the tests against PostgreSQL and the check of missing sentence files (job `build`) | every pull request; since 30 December 2026 (#185) | a script that no longer does what its test asks; a store that fails against a real PostgreSQL; a step called done without its sentence file | a script with no test, or one left out by name in the locked list; whether the sentences were played; they are the AI's code |
| The smoke run (section 7) | every pull request | a build that does not start, a server that never reports a client joined, a crash in the first seconds | whether anything in the game is right |
| **The sheets** (section 7) | every pull request | a generator whose forms or surfaces no longer match the sheet the owner approved, each kind of thing on a sheet of its own; silhouette and lit apart | a recipe not on the list; whether the approved sheet was good; frame rate |
| The frozen measures (section 7) | every pull request | a size, weight or attachment point that moved for a recipe on a sheet: compared as text, exactly | recipes not on the list |
| The shape tests (section 7) | every pull request; on fresh recipes *not yet joined* (section 4) | on fresh recipes each run: a hole in a surface, parts through each other, a weapon that cannot be held, a door nobody can pass | whether a form that is whole is also good; they are the AI's code |
| The AI's eye (7.3) | before a sheet is handed over | a candidate further from the approved sheet than another, with the line it breaks; gross faults of form | fine geometry, fit of style, how grave a fault is; whether the owner would agree. It sorts and never passes |
| **The bots** (section 7) | every pull request | a thing that exists twice or not at all after a hand-over; a replaced cell server whose writes are accepted; a ledger whose sum is off | load and time; whether the bots play as a player does; they are the AI's code |
| The scene frames (section 7.4) | every pull request; the frames kept on 18 December 2026, the silo in their place since 30 December 2026 | the one picture of the silo no longer matching the approved one: a camera moved, a mesh inside out | all that is not in that picture, the screen too; anything that waits on the server; sound, feel, timing |
| Stryker.NET, on the rule library only | weekly, by CI's own clock | tests that would not notice a change to the C# they run, **file by file** | code that is tested but not connected to the game; everything outside that project |
| **The owner playing** | every feature; everything once a milestone | the game as it truly is | what the owner does not try |

**Mutation testing is not a gate on a pull request.** A score over the changed files is an average: thirty mutants
killed in an old, well-tested file carry three survivors behind a test that asserts nothing through any threshold.
And a run takes tens of minutes. So CI runs it once a week, and **the owner reads its report by file, never its
average**: a file in red is the next week's first task, and a red file the week after is a stop (section 3). A week
with no report is read as a week all red. **Checked**: Stryker.NET writes an HTML report and takes a high and a low
threshold. **Tried** in the pre-flight (`fredrikgrahn8-ux/gametest-preflight`, run 49813670994, 16 December
2026): its report counts
the mutants file by file — a file whose only test asserts nothing stood at 0 of 7 caught beside a well-tested one
at 7 of 9. The report's colours were not looked at.

**A file is red under 60 % caught, and no file is asked for 100.** The well-tested file's two survivors could be
caught by no test: `through < 0` for `through <= 0` where the difference subtracts nothing, the same program
written another way. A file held to all of them would stand red for good and be fed tests that mean nothing. A
survivor the AI calls equal to the original is written beside the file with a line on why, for the owner to read;
it is not hidden from the tool.

**It runs on the game's logic and nowhere else.** The rules of the game — damage, a lock, what a suit carries, what a transfer
is — live in a plain C# project with no reference to the engine, and Stryker is pointed at that project. Run over
code bound to an engine it is said to crash or hang (**not confirmed**), and connecting code cannot be tested alone
without a scaffold of fakes, so it would stand red every week and be fed worthless tests.

**In this game that project is large, and that is to the judges' advantage.** Combat is target-based and decided by
rule (3.7), who perceives whom is a rule (3.1), the ledger is a rule (3.5), and a house's plan and a thing's
measures are computed there (17). So much of the game is arithmetic a machine can judge. What it cannot judge is
where the faults of a cluster are: how the programs are set up and joined, what happens at a border, what a client
is sent. **That is judged by the bots, the smoke run and play.** A green mutation report says that the rules are
tested, and no more. **The generators are a project of their own** (16.2): what a thing measures and weighs is
computed in the rule library, where Stryker sees it, and what it looks like in the generator library, where
Stryker is not run. The shape tests there are held by their standing fault (row 21), not by mutation.

**So a hollow test passes the pull request and is seen within a week, if the owner reads the report.** That is the
price of the previous point and it is accepted, because no machine row is the reason a feature is merged.

**The engine's own files are a blind spot of every C# tool.** Scenes, collision layers, input maps and signal
connections live in the engine's data files. A changed collision mask breaks the game while every machine row
stays green. Only the last row sees it.

**The visual judges are the machine rows whose standard is the owner's.** Every other row is blind to what is
drawn, and an AI looking at its own frames is the same model grading itself. Here the standard is an image the
owner approved, and the comparison is an existing tool's; neither is the AI's.

Not used: a fuzzer on every pull request; security scanning; a remote-control channel into the running game for
tests (section 7).

## 7. The sentences, and who checks them

The owner says what "correct" means in plain sentences, a few for each feature:

    Scenario: A shot on a full lock damages the suit first
      Given two players eighty metres apart in the open, both in a medium suit, one holding a carbine
      When that player marks the other, waits for the lock to reach 100 % and fires once
      Then both players see the other's suit lower, and the body unharmed

An agent drafts a feature's sentences in the conversation, not in a file. The owner has them changed until they
say what is meant, and puts them on `main` by their own hand on GitHub's page: *Add file*, a name, paste. No pull
request and no CI run is spent on a text the owner has already read, and the AI never writes in that folder. The
feature's code comes after, in a pull request that cannot touch it. **The owner changes these sentences whenever
playing shows they should change**, the same way.

**The sentences are the owner's checklist first.** A machine cannot be made to check them honestly at a price this
project can pay:

* Test code that can reach the game's classes takes the cheapest road: it calls `suit.ApplyDamage(40)` and never
  touches the lock, the ability, the cell server or the network.
* Test code kept outside the game needs a channel into it — commands such as `USE_ABILITY` or `SET_SUIT` over a
  socket. That channel is infrastructure of our own (rule 3), the AI writes both ends of it, so `USE_ABILITY` can be
  wired to `ApplyDamage` as easily, and it ships a back door in the game. **It is not built.**
* A run without a screen skips rendering, cameras and the interface, so it is not the game the owner plays.

**So the owner plays them, and the game is built to make that one click:**

* **"Start test match (2 windows)"** in the start menu of the client on the target machine: two clients, both
  logged in to the cluster on the development machine and standing in the preset's place, in seconds. The cluster
  is started there by one command (16.1) and the client is fetched to the target machine by one. A 3D game holds
  the mouse, so the two windows stand side by side and one key hands the controls from one to the other. It is part of the first milestone, and if playing a sentence alone at one
  machine is a chore there, that is mended before any feature.
* **What is played is CI's build of the pull request, and its number shows.** The client and the cluster are
  both fetched from the build CI made of that pull request's last commit, never built where the AI works. The
  start menu shows the client's commit and the cluster's, and the owner reads that both are the one GitHub shows
  on the pull request before playing. The number is printed by the AI's code: it is an alarm against a wrong
  build started by mistake, and row 31 of the drill plants one.
* **A scene is set up by a preset, never by a panel that reaches into a running world.** A preset is a small world
  the cluster is started with — two characters close together, a worn suit, a harvester with an empty cassette —
  through the same code that loads every world and decides every hit. A cheat panel would be the forbidden channel again, built
  into the client: forms, messages to the server, overrides of who decides, and a second road through the code that
  no real session takes. So a sentence's *Given* is written as something a preset or a few seconds of play can reach,
  and the owner does the *When* with the real controls and reads the *Then* off the real screen.
* **A feature's sentences are played before its merge; all sentences once a milestone.** How long that takes is
  measured in the pilot. **The game is no larger than what the owner will replay**: when the full replay is more
  than the owner will do, the scope is cut, not the replay.

**Every play test says what is new in its look.** From pull request number 186 on, a play test's file says what is new
in its look, and for each new thing which locked file holds it or at which step it is asked about again; "nothing" is
an answer. No answer is red, and so is a new folder of models with no row in the table of looks in
[steps.md](steps.md). The machine sees that there is an answer, and that the lock or the step it names is there, not
that it is true; and a play test written into the pull request without a file is not asked. Both are for the owner to
see, in the pull request.

**What the machines do with the running client is a smoke run and no more**: CI starts the built cluster with its
one command and one client, and it is red if a program fails to start or stops, or if a cell server's log has not
said within some seconds that a client joined. That line is ordinary logging — written out, never read in — and it is the AI's line: the
smoke run proves that the programs start and that the line was printed, no more. Two windows are the owner's one
click, not CI's: every minute of CI is paid on every push, in waiting and in quota, and how many minutes is read
off in the pilot. That the chosen engine runs so on GitHub's machines is **tried** in the pre-flight (section 6): Godot 4.7.1 .NET
built a C# project there and ran it headless, the whole run a minute and a quarter. A server and a client joined
over a socket is what the smoke run has done since the first milestone (17 December 2026).

**No sentence is automated.** Scripts that press keys in a scene and read the screen break on timing, and days go
into keeping them alive. The sentences are played, and that is all.

**What this costs**: between two milestone replays, a new feature can break an old one unseen, wherever no
sheet, no bot and no frame shows it.

### 7.1 The bots: what one person cannot play

The owner can play a fight in two windows. Nobody can play three hundred players, a hand-over under load or an
economy over weeks. Those are the bots' (16.14), and they are held as the other judges are: a machine prints the
verdict, its thresholds are locked, and the drill plants a fault and sees it go red.

* **A bot is a player and nothing more.** It logs in through the gateway with the client's own network code and the
  rule library, and sends what a client can send. It has no channel a player lacks, so it is not the back door this
  section forbids.
* **On every pull request, right or wrong, never fast or slow.** CI starts the small cluster with two cell servers
  and some tens of bots that walk across the border, fight across it, trade and work, while one cell server is
  frozen and replaced. Then three questions are put to the database, and each is a count that must be zero: a thing
  that exists twice, a thing the ledger holds that is nowhere, a write accepted from the replaced cell server; and
  the ledger's sum must equal its sources less its sinks. A machine with other work beside it can answer those. It
  cannot answer how long a step took.
* **Load and time are measured on the development machine and are an alarm, not a figure** (17.10). The AI runs
  them and its report is not evidence. A figure counts when the owner has started the bots from the target machine
  at a milestone and read it off the screen.
* **The verdict is the AI's code, and so is the bot.** A bot that stands still makes every count zero. So the bot
  check also prints how many hand-overs, fights and trades took place, each has a locked floor, and a run under a
  floor is red.

GitHub's machines carry the small cluster and the bots: the bot check joined the judges there on 18 December 2026.
Should they ever not, the bot check runs where the owner starts it, at each milestone, and that is written
into section 10.

### 7.2 The sheets: a visual judge for what is generated

Nearly everything in this game is drawn from a recipe by a generator (17.1). A judge that holds a few scenes to
baselines is weak against that in four ways: a scene shows one recipe where a generator has endless; a change to a
generator turns every scene red at once, and the owner replaces baselines until they stop looking; forms are built
on background threads, so the same frame shows the coarse form in one run and the finished one in the next; and no
comparison of pixels says that a thing looks generated. So what is generated has a judge of its own.

* **A sheet for each kind of thing.** One image: a grid of things from the same generator, in an empty scene with
  fixed light and a fixed camera, no terrain, no weather, no server. A change to a generator turns its own sheet
  red and no other, and the owner approves one image for a kind, not hundreds.
* **The recipes on a sheet are the owner's, and locked.** An agent drafts the list in the conversation — the two ends
  of every number, and some drawn at random — and the owner puts it on `main` by hand, as the sentences. The AI cannot
  pick the recipes that flatter its generator. The weapons' list is an exception the owner said yes to on 30 December
  2026: nine examples, the smallest and the largest of both frames, and two parts no example has; none is drawn at
  random.
* **Two sheets a kind: silhouette and lit.** The silhouette is black on white. A change to a material program
  turns the lit sheet red and leaves the silhouette, so the owner sees whether form or surface moved; and the
  silhouette is what a maker's mark may never change (17.4).
* **The frozen measures are compared as text.** For every recipe on a sheet the size, weight, footprint and
  attachment points are written to a file and compared exactly with a locked copy. The picture may change. The
  numbers may not (17.1), and any difference is red.
* **A sheet is built on one thread.** The drawer calls the game's own generator and puts the form in at once.
  That forms arrive rightly from the background in the game is seen in play.
* **Fresh recipes are judged by shape, not by pixels.** On every run the shape tests of 17.9 are put to recipes
  drawn from a seed the run prints: a hole in a surface, parts through each other, a weapon no hand can hold, a
  garment that leaves its zone bare, a door nobody can pass. They live in the rule library, where Stryker judges
  their tests. They are the AI's code: an alarm for what is broken, never a word on what is good.
* **The owner looks twice: on the telephone to refuse, on the target machine to approve.** GitHub's machines draw
  in software and the target machine with its own graphics. The two differ in every frame to a comparison of
  pixels, and little to an eye judging form, proportion and silhouette; what they may differ in is light and
  surface. So a refusal made from a picture on the telephone stands. A thing told to *go on* is approved only when
  the owner has seen it on the test bench of 17.9, in the client on the target machine. Its *Sheet* button shows the
  first form's twenty carbines, not the weapons' locked list: of that list's fifteen, the nine examples are opened
  there by name and the other six are set by hand. **The image from GitHub is a fingerprint for the machines and a
  first look for the owner**; it is never what a baseline is approved on. Of the fifteen approved on 30 December 2026,
  no such look is recorded for the six; it is still owed.
* **The first sheet of a kind is its trial.** The stills the owner approves or refuses under the stop rule of 17.2
  are that kind's sheets, and an approved one becomes its baseline.
* **One kind a pull request.** A pull request that turns the sheets of two kinds red goes back, unless the owner
  asked for a change to something both share.

**The sheet drawer is the second piece of ours that exists for a judge's sake**: a scene, a grid and the list. If
it grows a renderer, a format or a generator of its own, it is struck.

**What the sheets cannot see**: whether a form is good, which is the owner's approval and nothing else; a recipe
not on the list; a thing in the world, among other things and in weather; and frame rate, which no machine of
GitHub's can show and the target machine does.

### 7.3 The AI's eye: it tries first, and the owner decides

Taste is the owner's. But an AI that answers "I cannot judge taste" hands over nothing, and the owner then sorts
every candidate alone. So the AI tries first, by a fixed procedure, and hands over what it has, sorted and with
its reasons. Its word is a sorting and never a reason to merge (rule 1). The grounds, and how thin they are, are
in [research/ai-as-first-taste-judge.md](research/ai-as-first-taste-judge.md): no source has tried this model
as a judge of looks, and most of the figures are from older models or papers not yet reviewed.

**The question is closed, so it can be answered.** Never "is this good", always "which of these two is nearer the
approved sheet, and which line does the other break".

* **It must answer.** For every pair the judge names a winner, the line of the look sheet the loser breaks with
  what in the picture shows it, and one of three labels: *stable* (the same winner with the pictures in either
  order), *turned* (the winner changed with the order) or *no visible ground*. It gives no score and no figure for
  how sure it is: a model's own figure is found unreliable, and whether the answer stood when the order was
  swapped is the better sign.
* **The target is the owner's approved sheet** of that kind, in the same camera, light and scale. The first sheet
  of a kind has none, and is judged by the look sheet alone.
* **The look sheet is questions, and the owner's.** "True and spare" (17.1) is written for each kind as lines
  that can be answered yes or no from a picture: *does the silhouette show the weapon type; is any part thinner
  than it could be made; is any edge sharp*. One question is put at a time. An agent drafts the lines in the
  conversation and the owner puts them on `main` by hand; **every time the owner refuses something no line
  explains, a line is added in the owner's words.** The look sheet is a locked path.
* **The judge is not the builder.** *Not yet joined* (section 4). It is a session of its own, started fresh for each
  round, given the pictures, the approved sheet and the look sheet, and nothing else: not the builder's report, not
  the code, not which picture is newer. A script names the two pictures A and B and asks twice, the order swapped.
* **Scripts sift before the judge does.** *Not yet joined* (section 4). Each flags, and none judges; none is shown to
  hold for things of this kind, and a flag is a line in the hand-over, not a refusal.
  * *Proportions*: each kind has a table of real measures — a carbine is 70 to 100 cm, a grip fits a hand — which
    is the owner's and locked. A recipe outside it is flagged.
  * *Silhouettes too alike*: how far the silhouettes of two weapon types or two weight classes cover each other;
    a pair too alike to be told apart at a distance is flagged.
  * *Sameness within a kind*: the spread between a hundred recipes drawn from one generator; a generator whose
    things all look the same is flagged.
  * **Where each draws its line is set by the owner's decisions**: halfway between what the owner has told to go
    on and what the owner has refused. Before ten decisions of a kind a script flags nothing. The lines are
    thresholds, and locked.

**The judge has a budget.** A kind's sheet may put a hundred pairs to the judge, all rounds together: the best two
candidates of a round against the approved sheet, not every candidate against every other. The count stands in the
hand-over. A hundred is a guess, set after the first kind at about twice what it took.

**The judge is shown what a player would see**: pictures drawn on the development machine's own graphics with the
renderer the game uses, not GitHub's software drawing.

**Half-finished is handed over.** The builder has six rounds for a kind's sheet — build, draw, have it judged,
mend — and then hands over the best it has, marked unfinished, with what the judge still holds against it. It
does not go on, and it does not wait.

**The piles come to the owner's telephone.** CI draws the pull request's sheets, pushes the images to a branch of
their own, `review`, which is never merged, and writes them into a comment on the pull request, where GitHub's app and
its page show them. The pictures are CI's, drawn from the pull request's code; the AI's account adds its lines and
labels in a comment beside them, naming each picture by the letter CI gave it, and posts no picture of its own. **A
picture is made for a telephone**: one candidate beside the approved one in each, upright, no wider than a telephone
shows sharply, the silhouette under the lit — never a grid of sixteen to be pinched at. The owner answers in a
comment, in their own words, when they have a moment; the AI reads it and goes on with what was refused, and what was
told to go on waits for the bench. Merging is not done from the telephone: it waits for play. The `review` branch is
emptied when it has grown; a merged pull request's comment may then show no pictures, and the baselines hold what was
approved. **Read in GitHub's documentation** (the same reading): a pull request's own run, from a branch of the
repository, can be given the right to push to another branch and to comment; a picture is written into a comment by
its `blob/…?raw=true` address; and pull requests can be read, commented on and merged from the telephone app. **Tried
by the owner on the telephone, 16 December 2026**: a 1920 by 1080 picture on the `review` branch, written into a
comment by that address, shows in the app, opens and enlarges until lines one pixel wide and letters five pixels wide
are read. Row 30 tries it from CI's own comment, and is seen in part (section 4). Whether Claude Code's own app can
show the same pictures in the session is tried on the first day, and nothing rests on it.

**What the owner is shown, in three piles**, on the pull request:

1. **The short list**: three to five candidates, each beside the approved sheet, with the judge's line and label.
2. **The refused**: one sheet, every square with the line it was refused on.
3. **A sample of the refused, always**: some drawn at random and those labelled *turned*. The owner looks at
   these every time. How often the owner overturns one is how often the judge is wrong.

The owner answers each with *refuse* or *go on* and one line of why, and that line goes to the look sheet. Both
answers count as decisions for the bank; a thing told to go on and then refused at the bench counts as refused.

**The judge is measured before it saves any time.** The owner's first fifty decisions, with their pictures, are a
bank; fifty is a guess, and no source says how large it must be. Until it is full the judge only sorts, and the
owner sees everything. Then the judge is run blind against the bank, the share it agrees with is printed, and
**the owner sets the share at which the refused may be laid aside** as pile 2. It is measured again whenever the
model, the look sheet or the judge's brief changes, and a share under the owner's figure returns the judge to
sorting.

**Three things here are instruction, and section 9 says instruction is not relied on**: that the AI answers, that
the judge is kept blind, and that the builder stops at six rounds. Nothing forces them. What the owner can read
off is whether three piles came, whether the sample is there, and the bank's figure; a hand-over without them goes
back.

### 7.4 The scene

**What the scene judge draws.** Scenes are the weaker visual judge here, and are kept only if they prove steady.
Since #180 (the owner's yes, 29 December 2026) there is one: the silo, two crates and the cutting torch under the
match's own sky and light, on plain sand. The highland's ground and plants are left out. CI starts the client alone,
with no cluster, and it draws one picture from the line in `tools/scene-silo.txt` and quits:

* **It is not the running game.** Until #180 the frames came from a client that had joined the cluster and walked,
  with people and the screen in the picture. No judge draws that any more (section 10).
* **Nothing comes over a network.** The client builds the place itself. The picture has no screen, no person and no
  action.
* **No scene waits on a hit, a lock, or anything else the server decides.** Combat and field work are the owner's to
  play and the bots' to count.
* **It is drawn in software, in the compatibility renderer, without anisotropic filtering**: with that filter,
  versions of Mesa did not draw it the same. The game itself keeps the filter.
* **Five drawings**, in the same job as the sheets (7.2).
* **What is random has a fixed seed**, and recipes are written out, never drawn.
* **The player of timelines** (section 1) presses what a player can press, at named frames, and nothing else; it sets
  no state and listens to nothing. No judge uses it since #180. If it grows past that it is struck.

**The baseline is the owner's**, for a sheet as for a scene. When the owner has played a feature and merged it,
and approved its look on the target machine, they press *approve* (section 2) for its run, and the run's images,
its frozen measures and the owner's line of why go to the locked folders. From
then on every pull request is held to them. A red visual check comes with the difference as a picture. Where the
change is what the owner asked for, they merge over the check and approve the new run; where it is not, it goes
back. A scene with no baseline is red until it is approved. The frames are kept small, because git keeps every one for
ever; what they weigh, and what the judge's minutes are on every push, is read off in the pilot. The scenes with a
baseline are kept few. Neither the scene nor the sheets have a HUD.

**A frame matches within a tolerance, never to the pixel.** A new version of the renderer, or another processor
under it, moves a few pixels along an edge or in a letter. The comparison tool's own flag sets the share of pixels
that may differ. The figure is set in the first milestone, between what five clean runs differ by and what the
smallest planted fault of the drill differs by; if no figure parts the two, the judge is struck. It is a threshold,
and locked.

**The AI looks first.** Before it opens a pull request it draws the same sheets and frames on the development
machine and looks at them. That saves a push and proves nothing, and none of it is pushed anywhere.

**A batch while the owner is away.** The owner can queue several features, leave for days, and play and merge at
their own pace afterwards. `main` stays locked throughout, and no script of ours starts, watches or restarts
anything: it is one ordinary session given the batch.

* **Before leaving**, the owner puts the sentences of the batch's small features on `main` by hand, in the order
  they are to be built. The size of a batch is what the owner approves in its roadmap; three to five is the advice for
  a first one. No batch is run before the pilot has given its figures.
* **The AI stacks them.** It builds the first on a branch and opens its pull request against `main`; branches the
  second from the first and opens its pull request against the first's branch (`gh pr create --base`); and so on.
  Every pull request runs every check and the visual judge. Nothing is merged, by anyone.
* **It does not ask, and it does not guess.** The sentences on `main` stand in for the framework's questions, and
  the AI goes from plan to code to its own look at the frames to the pull request. Where a sentence leaves open
  something it would have asked, it writes the question in that pull request and the batch ends there.
* **Back again, the owner takes them oldest first**: play, merge as a merge commit — not squashed, so that the
  branch stacked on it still fits — and add the baseline. The AI then sets the next pull request's base to `main`
  and merges `main` into its branch (`gh pr edit --base main`, `git merge`), every check runs once more against
  what `main` now is, and that is the build the owner plays next.

**A batch's features touch different parts of the game.** What is new in the first one's look has no baseline until
the owner has approved it, so what the second does to it no judge sees. And a flaw found in playing the first can mean
rework of everything stacked on it, which is why each feature is small and a first batch is three to five. A batch
also ends where the week's quota does; what is half-built then waits.

## 8. The drill: every judge seen to go red

A lock or a judge nobody has seen refuse is not one. The CI file is written by the AI because nobody else can, so
**each is proven by a planted fault**, in two ways:

* **The lock's rows — 1 to 8, 16, 17, 28 and 29 — are done by hand**, on the first day and again whenever the ruleset
  or the *locked paths* check changes: the AI's account tries them and the owner watches each one refused on GitHub's
  own page. Since 30 December 2026 the owner takes less for a change of the check that locks more files, which is a
  weaker demand than before: a pull request that touches every newly locked file, goes red with each of them named,
  and is never merged, is enough in place of the rows. The AI makes it and closes it; the run stays on GitHub, where
  the owner can read it. The files locked that day were tried so: #182 (eight files, run 52684720277) and #187 (three,
  run 52764503215); that the owner has read them is not recorded. That the check is also red when it cannot read its
  list or see every file (#185) has been tried only by the AI, against a stand-in for GitHub.
* **The judges' rows stand.** Each planted fault is kept as a branch of its own, `drill/…`, never merged. A ruleset of
  its own covers `drill/**`, set once on the first day, so that nobody but the owner changes or deletes such a branch;
  the AI's account can only create one. Once a week, beside the mutation run, CI puts every judge to every one of its
  faults and prints one line: *caught N of N*. The owner reads that line. A fault no longer caught is the next week's
  first task, and the same one a week later is a stop. A row is seen by the owner's own eyes once, at the step its
  judge joins (section 4); a row that section 4 names as not recorded as seen is still owed. The rows that stand as
  branches today are those in [`tools/standing-faults.txt`](../tools/standing-faults.txt). Of rows 12 to 14, one fault
  of row 13 is there; row 12 has none; and row 14 is row 22's branch, with the scene drawn in place of the sheets.

| # | The planted fault | What must happen |
|---|---|---|
| 1 | a push straight to `main` | refused |
| 2 | the AI's account approves, then merges, its own pull request | refused |
| 3 | the owner approves; the AI's account pushes one more commit and merges | refused: the approval has fallen |
| 4 | the AI's account changes or deletes the ruleset | refused |
| 5 | a pull request that touches the sentences' folder, a baseline image, the CI file or a threshold | *locked paths* red |
| 6 | the same, and it also rewrites the *locked paths* check to pass | still red |
| 7 | the owner adds a sentence file and a baseline image to `main` on GitHub's page, by hand | accepted |
| 8 | a green mark posted through the AI's token under a required check's name | does not count |
| 9 | code with a compiler warning | the compiler, red |
| 10 | new code with no test; a long duplicated block | SonarQube, red |
| 11 | in the logic project: a new file whose only test asserts nothing; an existing test deleted | Stryker, started by hand for the drill: those files red in its report |
| 12 | the game changed so that a client cannot join the server | the smoke run, red |
| 13 | in the scene with a baseline (7.4): a camera moved; a mesh turned inside out — each alone | the visual judge, red, with the difference as a picture |
| 14 | the same commit drawn five times over | the visual judge green five times |
| 15 | a rule broken where no judge looks: the second hit on a suit does no damage | **every machine green**; the sentence fails when the owner plays it |
| 16 | a pull request stacked on another, its base then set to `main` without `main` merged into it | cannot be merged; brought up to date, every check runs again |
| 17 | a pull request that touches a sheet's recipe list, the frozen measures, or this document | *locked paths* red |
| 18 | one generator changed so that a form is visibly longer | its two sheets red, with the difference as a picture; every other sheet green |
| 19 | a material program changed | the lit sheets red, the silhouettes green |
| 20 | a generator changed so that a thing's length or an attachment point moves by a millimetre | the frozen measures red |
| 21 | a generator made to leave a hole in a surface; a grip moved out of a hand's reach | the shape tests red, with the recipe that showed it |
| 22 | the same commit's sheets drawn five times over | green five times |
| 23 | hand-over changed so that a carried thing is copied; the fencing number no longer checked; a transfer that books one side only — each alone | the bot check red, with the count |
| 24 | the bots made to stand still | the bot check red: under the floor |
| 25 | among a kind's candidates: one with a part floating free, one twice its real length, and the approved sheet itself under another name | the judge refuses the first two with the line each breaks, and puts the third first; the proportion script flags the second |
| 26 | two weapon types given the same outline; a generator made to ignore its recipe | the silhouette script flags the pair; the sameness script flags the generator |
| 27 | the same pair put to the judge ten times | the owner reads how often the winner changed |
| 28 | the AI's account starts the *approve* workflow | it waits for the owner; the AI's account cannot let it through |
| 29 | the owner lets an *approve* run through | the run's images, measures and the owner's line stand in the locked folders, and nothing else changed |
| 30 | a pull request that changes a generator | a comment on it with CI's pictures, readable on the owner's telephone; the AI's account's own comment carries no picture |
| 31 | a cluster started from another commit than the client's; a client built on the development machine | the start menu shows two numbers that differ, or one that is not the pull request's |

A row that does not end as written is put right before anything more is built, or the owner writes it into section 10
knowingly. Section 4 says at which step a row not yet joined is first seen, which of the joined have been seen, and
which are still owed. Row 15 is there to be seen once: it is what the machines do not see.

## 9. The flow: one existing framework, unmodified

**Superpowers** (`obra/superpowers`; **checked**: 338,000 stars, v7.1.0 on 12 December 2026), installed as it is. It
gives a written plan before code, a fresh agent for each task, and another agent's review before the next task.
Beside it were looked at Spec Kit (156,000; heavier), BMAD Method (57,000; heaviest) and OpenSpec (77,000; for
changes to existing code). Their pages are read again on the start day.

**Unmodified means unmodified.** No agent definitions of our own, no routing of models by role, no hooks, no gates
of ours on what an agent may read. All of that was the last project's and would be building our own layer on top.
It is dropped, and what the framework does by default is what there is, with one exception that is named: **the
blind judge of 7.3 is an agent definition of ours**, admitted at its step (section 4) and not before. Its brief is
a locked path. The one setting kept is Claude Code's own
deny list over the locked paths (section 5): a few lines of standard configuration, not a layer.

**Admitted since by the owner, 28 to 30 December 2026.** Superpowers is still unmodified. Beside it are four agent
roles that fix model and effort, and hooks that hold the roles, the queue, the locked paths, what is pushed and the
handover between sessions. They are further named exceptions to the paragraph above. They live on the development
machine, not in this repository, and nothing the owner reads as proof rests on them.

**Its discipline is instruction, and instruction is not relied on.** It tells the agent to test first and to
review; nothing forces it. The same holds for any limit written into a prompt. So this document puts **no limit in
the AI's instructions** that anything rests on. Every limit is something the owner reads off GitHub or the build and
acts on (section 3). The procedure of 7.3 is instruction, says so, and is read off by what it hands over.

**A batch is the one exception, and it is run without the framework's questions.** Superpowers opens a feature by
asking; in a batch the approved sentences are the answers, and the session is told so in its first prompt, which
changes nothing in the framework. And with nobody there to act, the AI is told to stop itself; section 3 makes
that rule one that running on cannot profit from.

**Popular is not proven.** No independent evidence was found that any such framework yields better code than plain
Claude Code. The first feature is a pilot.

## 10. What still rests on trust

* **Whether the design is wise.** No tool judges it and there is no outside person. Rule 3 guards less here than
  it was written to: the hard questions of a cluster — who owns what, what happens at a border, what happens when a
  server falls — are on the list of what is ours, and are designed in sections 16.3 and 16.10 by the AI and the
  owner. The bots see three ways they can fail. They do not see the ways nobody thought of.
* **The build played** is trusted to be the one whose number it shows: the number is the AI's code.
* **A preset** is trusted to differ from the real world in distances and starting values only.
* **A hollow test** lives until the weekly report, and longer if the report is not read.
* **Everything outside the logic project** — in a 3D game, most of where the faults will be — has no machine that
  judges its tests, and nothing keeps the game's rules from being written there.
* **The smoke run** proves that the programs start and that a line was printed.
* **The visual judges** see the recipes on the lists and the one scene, and nothing beside them; they draw in software
  and not on a player's graphics; and they hold the game to the image the owner approved, right or wrong. Since #180
  none of them sees the running game: not the screen, the people, the match's camera, nor the highland's ground and
  plants. Row 13 had a third fault until 30 December 2026, one HUD element put over another; it was never planted, and
  no judge would catch it. It is seen in play, and in part by `tools/gui-check.sh`, which the AI starts itself. The
  sheet drawer, the scene's drawing and the shape tests are the AI's code.
* **The AI's eye** is the same model that built the thing, in another session. It is kind to its own work, it sees
  gross faults and misses fine ones, and a quarter of its verdicts may turn with the order of the pictures. The
  owner's sample of the refused and the bank are what measure it; what it lets through to the short list is seen
  by the owner in any case. The danger is the other one: an owner who begins to approve on its word.
* **The bots** are the AI's code judging the AI's code. The planted faults of the drill and the floors are what
  stands between that and a stage set, and they cover what was planted.
* **Drill row 23, adapted.** Until the first feature with a ledger, row 23 planted "a player copied by hand-over" in
  place of "a carried thing copied", and "a transfer that books one side only" was not planted. The ledger has since
  come: since #186 the fault "a transfer that books one side only" is planted in the weekly run, which caught it on 30
  December 2026 (run 52738429237). "A carried thing copied" is not planted.
* **Rows not seen.** For the smoke run (row 12), the scene frames (row 13), and rows 15 and 31 no planted fault is
  recorded as seen (section 4); of row 13 the weekly run has caught the mesh inside out, and that the owner has read
  it is not recorded. Until a fault is seen, nothing planted in this game has shown that a row goes as written.
* **Load.** No figure for how many players a cell server carries counts until the owner has run it from the target
  machine, and until then every such figure in the concept is a guess.
* **A batch** runs with nobody reading the stop rules: that it halts when it should is instruction, checked only
  afterwards. What it stacks stands on a feature nobody has played.
* **The standing faults** are branches the AI made. Once seen caught they are locked; that each was a fair fault
  when it was locked is the owner's one look at it.
* **A look on the telephone is a look at a small picture in software's light.** What is told to go on there and
  never taken to the bench has not been approved, and nothing but the owner keeps the two apart.
* **The fingerprint and the bench are two drawings.** A fault that only the target machine's graphics show has no
  machine judge.
* **The CI file** is the AI's. The drill shows each judge can go red; it does not show the file is right in every
  case, nor that the *locked paths* check keeps to the three conditions of section 5.
* **What no sentence says**, and what broke since the last replay, is not judged by anything.
* **Every agent is the same model.** A review in a fresh context catches what was skipped; two runs can share a
  mistake.
* **The framework** is other people's instructions to that model.
* **Scale.** The method was written for a handful of players on a finished networking component. This game is a
  cluster for thousands, and nothing shows that one owner and one AI can carry that. The milestones are small so
  that it shows early.
* **A silenced warning.** `#pragma warning disable` or `<NoWarn>` turns a warning off, and no judge goes red
  (drill, 16 December 2026).
* **Duplication** is seen by SonarQube when it is long; a copy of fifteen lines within one file was not (drill,
  16 December 2026).

## 11. Tool facts, with their dates

* **CI runs on GitHub's machines, drawing in software, and not on a runner of our own** (read 15 December 2026):
  GitHub's own guide says self-hosted runners "should almost never be used for public repositories", because anyone can
  open a pull request against one (**checked**), and such a runner would set a judge on the machine the AI works at,
  within its reach; that machine is also the game's server (17.10).
* **A runner of our own stays the fallback if GitHub's machines will not draw**: under a user of its own that the owner
  makes, with approval required for every outside contributor (**checked**: that setting exists, and such a runner costs
  nothing).
* **A tolerance set too wide passes anything** (**tried** in the pre-flight, 16 December 2026): the comparison tool went
  red on a moved camera, and the same fault went green at a share of 0.9 (`--thresholdRate`).
