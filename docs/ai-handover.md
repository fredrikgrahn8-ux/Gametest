# Hand-over to the next project — how an AI is used, and what judges it

*Written 15 December 2026 at the owner's request, after this project was stopped ([postmortem.md](postmortem.md)).
For an owner who does not read code, will not take an AI's word, and pays for nothing but Claude; and for the AI that
works under them. Tool facts marked **checked** were looked up on the web that day; **not confirmed** means from
memory or not found, and is settled by the drill of section 7 before anything rests on it. This field moves weekly,
and every fact is looked up again on the day the next project starts.*

## 0. What this is, and the weakness it does not remove

**There is no finished, proven concept by which a person who cannot read code has an AI build a complex system that
nobody else checks.** With only Claude paid for, there is no person who reads code.

So one weakness stays, and nothing below removes it: **the owner must in the end trust that the AI has not built a
stage set in front of the judges** — tests that pass against something that is not the game. The threat is not
malice. It is the path of least resistance: the cheapest way to green.

Everything here is arranged around the one judge that cannot be staged: **the owner playing the real build.** The
machines are alarms that ring early and cheaply. They are not proof, and section 8 says what each cannot see.

## 1. Three rules

1. **The AI proposes. It never merges, and its own report is never evidence.**
2. **Only the played build is proof.** A feature is done when the owner has played its sentences in the real game,
   with the real controls, reading the real screen. Green machines mean only that no alarm rang; they are never a
   reason to merge.
3. **Nothing hard is built that can be taken finished.** Networking, storage, accounts, physics: a finished, free
   component with its own users, or it is not in the project. That holds for test machinery too.

## 2. The owner's instruments

| Instrument | What the owner looks at |
|---|---|
| **The build, played** | each sentence of a feature, tried by hand from the one-click test match (section 5). The judge |
| The checks on a pull request | green or red, set by machines the AI cannot change; one of them is *locked paths* |
| The pull request's history | how many times it was pushed before it went green |
| The visual check on a pull request | red when a frame of an approved preset no longer matches the image the owner approved; the difference as a picture, on the run's page (section 5) |
| The weekly mutation report | the game-logic files as a list, each green, yellow or red (section 4) |

A message from the AI that something works is not one of them.

## 3. The lock

A public repository on GitHub, set up **by the owner's own hands** on the settings pages from a checklist.
**Checked**: rulesets are free for public repositories; a private one needs a paid plan.

* **The AI works through an account of its own**: a machine account the owner creates and adds as collaborator
  (**checked**: GitHub's terms allow one free machine account beside a personal one). The owner keeps its password;
  the AI is given only a token. A token on the owner's own account would make the owner the author of every pull
  request, and an author cannot be their own reviewer.
* **The account alone locks nothing** (**checked**: a personal repository has two levels, owner and collaborator,
  and a collaborator can push, merge pull requests and change labels). The ruleset on `main` is the lock: pull
  request only; every required check green; one approval; an approval falls when a new commit is pushed; and the
  last push is approved by someone other than the one who pushed it (**checked**: that rule exists). With two
  accounts, the only one who can approve the AI's pull request is the owner.
* **Every required check names GitHub Actions as its source.** **Checked**: write access is enough to post a green
  mark under any check's name, and it counts unless the ruleset names the source it expects.
* **A branch must hold the latest `main` before it merges** (**checked**: the rule "Require branches to be up to
  date before merging"). In a batch (section 5) a pull request's checks first run against another branch of the
  AI's. This rule makes every one of them run again, against `main`, before the owner can merge; and *locked paths*
  answers only for a pull request whose base is `main`, from `main`'s copy of the CI file.
* **The locked paths** — `.github/` (the CI), the thresholds, `.claude/settings.json`, the sentences' folder and
  `baselines/` — are guarded by a required check named *locked paths*, not by `CODEOWNERS`, which would only
  repeat the owner's click. The check asks GitHub which files the pull request touches and goes red if one is
  locked. It runs from `main`'s copy of the CI file, not the pull request's (the trigger `pull_request_target`;
  **checked**), so a pull request cannot rewrite it. A label would not do: the AI's account can remove a label.
* **The sentences and the baseline images reach `main` by the owner's own hand**, on GitHub's page, and never by a
  pull request (section 5). So every pull request that touches their folders is red, and no feature needs the
  lock overridden: a lock overridden at every feature would be no alarm.
* **That trigger runs with `main`'s rights, so the check is kept harmless**: it is given the right to read and
  nothing more, it never fetches the pull request's code, and it never puts the pull request's title, branch name
  or any other text the AI's account chooses into a command.
* A change to a locked path that the owner asked for is merged by the owner overriding the ruleset, a deliberate
  tick on the merge box, and it is rare. A red *locked paths* the owner did not ask for is closed unread.

**Not confirmed, and therefore rows of the drill**: that an author cannot approve their own pull request; that a
collaborator cannot change the ruleset; that a personal repository's ruleset lets its owner override it, and add a
file to `main` directly.

**A seat belt beside the lock**: `.claude/settings.json` denies Claude Code's file tools `.github/`, the
thresholds, the sentences' folder, `baselines/` and itself, so a slip is refused on the spot and not after a push
and a wait. Nothing the AI is asked to do lies behind it, so it is never taught to slip out of the belt. **Checked**:
such a rule holds in every mode and stops the file tools; a shell command can still write there. It saves pushes.
It locks nothing, and GitHub is the lock.

**Ordinary test files are not locked.** Locking them would make the owner approve code they cannot read, which is a
rubber stamp. Nothing at the pull request stops a test being hollowed out; section 4 says when it is seen.

## 4. The judges, and what each one cannot see

| Judge | When | Catches | Cannot see |
|---|---|---|---|
| The compiler, warnings as errors; the .NET analyzers | every pull request | malformed and type-unsafe C# | anything in the engine's own files |
| SonarQube Cloud, default gate (**checked**: free tier) | every pull request | duplication, code grown too complex, new C# that no test runs | whether the code is right; a test that runs code and asserts nothing; the engine's files |
| The smoke run (section 5) | every pull request | a build that does not start, a server that never reports a client joined, a crash in the first seconds | whether anything in the game is right |
| **The visual judge** (section 5) | every pull request | a frame of an approved preset that no longer matches the image the owner approved: a camera moved, a mesh inside out, HUD elements overlapping, a ship somewhere else | what no checkpoint draws; whether the approved image was right; sound, feel, timing |
| Stryker.NET, on the game-logic project only | weekly, by CI's own clock | tests that would not notice a change to the C# they run, **file by file** | code that is tested but not connected to the game; everything outside that project |
| **The owner playing** | every feature; everything once a milestone | the game as it truly is | what the owner does not try |

**Mutation testing is not a gate on a pull request.** A score over the changed files is an average: thirty mutants
killed in an old, well-tested file carry three survivors behind a test that asserts nothing through any threshold.
And a run takes tens of minutes. So CI runs it once a week, and **the owner reads its report by file, never its
average**: a file in red is the next week's first task, and a red file the week after is a stop (section 9). A week
with no report is read as a week all red. **Checked**: Stryker.NET writes an HTML report and takes a high and a low
threshold. **Not confirmed**: that the report colours each file by them (its sister tool's does); if not, this
judge is rethought, not wrapped in a script of ours.

**It runs on the game's logic and nowhere else.** The rules of the game — damage, what a ship carries, what a match
is — live in a plain C# project with no reference to the engine, and Stryker is pointed at that project. Run over
code bound to an engine it is said to crash or hang (**not confirmed**), and connecting code cannot be tested alone
without a scaffold of fakes, so it would stand red every week and be fed worthless tests.

**In a 3D multiplayer game that project is the small and easy part.** The hard things — the flight of a shot,
collision, who decides, keeping players in step — are the engine's and the networking component's: finished, and
not ours (rule 3). What is ours there is how they are set up and joined, and that is where the faults will be. **It
is judged by the smoke run and by play, and by nothing else.** A green mutation report therefore says that the
arithmetic is tested, and no more. The pilot decides whether that is worth its minutes: where the logic project
turns out trivial, Stryker is dropped, not admired. The more of a game is rules, the more of it a machine can
judge, which is worth knowing when the game is chosen.

**So a hollow test passes the pull request and is seen within a week, if the owner reads the report.** That is the
price of the previous point and it is accepted, because no machine row is the reason a feature is merged.

**The engine's own files are a blind spot of every C# tool.** Scenes, collision layers, input maps and signal
connections live in the engine's data files. A changed collision mask breaks the game while every machine row
stays green. Only the last row sees it.

**The visual judge is the one machine row whose standard is the owner's.** Every other row is blind to what is
drawn, and an AI looking at its own frames is the same model grading itself. Here the standard is an image the
owner approved after playing, and the comparison is an existing tool's; neither is the AI's. It answers a cost
section 5 names: an old feature broken by a new one, wherever that can be seen.

What it is made of (pages read 15 December 2026; none of it has run on GitHub's machines):

| Part | Tool | What was read, and what was tried | |
|---|---|---|---|
| Drawing the frames | Godot's own Movie Maker mode (`--write-movie`) | **checked**: from a command line it steps the game at a fixed rate and writes a PNG for each frame. **Tried on the development machine** (Godot 4.7.1 .NET under Xvfb; a scratch scene with no C# and no network): two runs gave the same twenty frames bit for bit, on the Intel UHD 630 and again on Mesa's software renderer; the two renderers differ from each other in every frame | used |
| Comparing | reg-cli | **checked**: 435 stars, MIT licence; compares a folder of frames with a folder of baselines, takes the share of pixels that may differ from its own flag (`--thresholdRate`), can leave anti-aliasing out, and writes the differences as a report page; needs Node.js 20. What it exits with on a difference is not on its page. Not tried: the development machine has no Node.js | used |
| | pixelmatch; odiff; ImageMagick `compare` | **checked**: 7,000, 3,300 and 18,100 stars; the same kind. pixelmatch states its exit codes but fails on one pixel past its threshold, with no share to set; odiff's command-line flags are not on its front page | in reserve |
| | reg-suit | **checked**: 1,300 stars; keeps its images in a cloud store that is paid for | not used |
| A finished visual-regression tool for Godot | godot-look-check, godot-ai-test, godot-ai-playtest, Gua | **checked**: 0, 1, 7 and 27 stars; the last two open a port in the running game | not used |
| Capture plug-ins for an agent | Coding-Solo/godot-mcp, Erodenn/godot-mcp-runtime, five smaller | **checked**: 7,100 stars and no screenshot; 112 stars and a listener put into the game; 9 stars or fewer | not used |

**No finished visual-regression tool for Godot has users**, so the judge is two finished parts — the engine's
writer and a comparison tool — joined by a few lines in the CI file. For another engine the same search is made on
the start day.

**It runs on GitHub's machines, drawing in software, and not on a runner of our own.** A runner on the development
machine would draw on a real graphics card, and was weighed. GitHub's own guide says self-hosted runners "should
almost never be used for public repositories", because anyone can open a pull request against one (**checked**);
and it would set a judge on the machine the AI works at, within its reach. GitHub's machines have no graphics card,
but the trial shows the engine drawing the same picture twice through the software renderer, and a baseline and a
new frame come from the same renderer, so nothing is compared across cards. A runner of our own stays the fallback
if GitHub's machines will not draw: under a user of its own that the owner makes, with approval required for every
outside contributor (**checked**: that setting exists, and such a runner costs nothing).

Not used: a fuzzer on every pull request; security scanning; a remote-control channel into the running game for
tests (section 5).

## 5. The sentences, and who checks them

The owner says what "correct" means in plain sentences, a few for each feature:

    Scenario: A hit lowers the target's hull
      Given two players in the same match, one in a frigate with shields down and 1000 hull
      When the other player fires a 200-damage gun at the frigate and the shot hits
      Then both players see the frigate's hull at 800

An agent drafts a feature's sentences in the conversation, not in a file. The owner has them changed until they
say what is meant, and puts them on `main` by their own hand on GitHub's page: *Add file*, a name, paste. No pull
request and no CI run is spent on a text the owner has already read, and the AI never writes in that folder. The
feature's code comes after, in a pull request that cannot touch it. **The owner changes these sentences whenever
playing shows they should change**, the same way.

**The sentences are the owner's checklist first.** A machine cannot be made to check them honestly at a price this
project can pay:

* Test code that can reach the game's classes takes the cheapest road: it calls `frigate.ApplyDamage(200)` and
  never touches the gun, the shot, the collision or the network.
* Test code kept outside the game needs a channel into it — commands such as `FIRE_GUN` or `SET_HULL` over a
  socket. That channel is infrastructure of our own (rule 3), the AI writes both ends of it, so `FIRE_GUN` can be
  wired to `ApplyDamage` as easily, and it ships a back door in the game. **It is not built.**
* A run without a screen skips rendering, cameras and the interface, so it is not the game the owner plays.

**So the owner plays them, and the game is built to make that one click:**

* **"Start local test match (2 windows)"** in the start menu: a server and two clients on the owner's machine,
  both in the match, in seconds. A 3D game holds the mouse, so the two windows stand side by side and one key hands
  the controls from one to the other. It is part of the first milestone, and if playing a sentence alone at one
  machine is a chore there, that is mended before any feature.
* **A scene is set up by match settings, never by a panel that reaches into a running match.** A test match is an
  ordinary match started from a named preset — ships close together, low starting hull, shields off — through the
  same code that starts every match and deals every hit. A cheat panel would be the forbidden channel again, built
  into the client: forms, messages to the server, overrides of who decides, and a second road through the code that
  no real match takes. So a sentence's *Given* is written as something a preset or a few seconds of play can reach,
  and the owner does the *When* with the real controls and reads the *Then* off the real screen.
* **A feature's sentences are played before its merge; all sentences once a milestone.** How long that takes is
  measured in the pilot. **The game is no larger than what the owner will replay**: when the full replay is more
  than the owner will do, the scope is cut, not the replay.

**What the machines do with the running game is a smoke run and no more**: CI starts the built server and one
client, and it is red if either fails to start or stops, or if the server's log has not said within some seconds
that a client joined. That line is ordinary logging — written out, never read in — and it is the AI's line: the
smoke run proves that the programs start and that the line was printed, no more. Two clients are the owner's one
click, not CI's: every minute of CI is paid on every push, in waiting and in quota, and how many minutes is read
off in the pilot. Whether the chosen engine runs so on GitHub's machines is **not known** (for Godot with C#,
**checked**: a headless problem on Linux CI is reported and not seen resolved); it is proven in the first milestone
or the engine is chosen again.

**No sentence is automated.** Scripts that press keys in a scene and read the screen break on timing, and days go
into keeping them alive. The sentences are played, and that is all.

**What this costs**: between two milestone replays, a new feature can break an old one unseen, wherever no
baseline frame shows it.

**What the visual judge draws.** For each preset CI starts the game with the engine's own movie writer, which steps
the game at a fixed rate, writes every frame to a file and quits. The frames at the preset's checkpoints are kept:

* **Checkpoints, not a parked scene**: after loading, and after a set number of frames under thrust. The action
  comes from a timeline in the preset's data — at this frame, press this input action — played through the game's
  ordinary input map, as a hand on the keys would be. It presses what a player can press and nothing else; it sets
  no state and listens to nothing. **The player of timelines is the one piece of ours that exists for a judge's
  sake.** It is some dozens of lines, and if it grows past pressing named actions at named frames it is struck.
* **No checkpoint waits on a hit, or on anything else that must cross the network.** Even inside one process a
  packet lands a frame sooner in one run and a frame later in the next, and the picture with it; and a timeline
  that fires without aiming misses as soon as a ship's mass or a shot's speed is tuned. Combat is the owner's to
  play.
* **Three or four views, in one run.** The views are the game's own, the ones a player steps through with a key —
  the pilot's, a front quarter, from above — and the timeline presses that key between frames. The game is started
  once for a preset, never once for a view.
* **A fixed seed**, written in the preset, for everything random.
* **A whole match in one process**: the client hosting it, with a ship standing still as the target. Whether the
  game can is settled with the networking component on the first day. A script of ours that herds several
  processes is not written.

**The baseline is the owner's.** When the owner has played a feature and merged it, they take the frames its run
drew from the run's page and put them in `baselines/` on `main` by their own hand, as they do the sentences. From
then on every pull request is held to them. A red visual check comes with the difference as a picture. Where the
change is what the owner asked for, they merge over the check and replace the baseline; where it is not, it goes
back. A preset with no baseline yet is drawn and compared with nothing. The frames are kept small, because git
keeps every one for ever; what they weigh, and what the judge's minutes are on every push, is read off in the
pilot. **A change to the HUD turns every baseline red at once**, and the owner replaces them all by hand, so the
presets that have a baseline are kept few.

**A frame matches within a tolerance, never to the pixel.** A new version of the renderer, or another processor
under it, moves a few pixels along an edge or in a letter. The comparison tool's own flag sets the share of pixels
that may differ. The figure is set in the first milestone, between what five clean runs differ by and what the
smallest planted fault of the drill differs by; if no figure parts the two, the judge is struck. It is a threshold,
and locked.

**The AI looks first.** Before it opens a pull request it draws the same frames on the development machine and
looks at them. That saves a push and proves nothing, and none of it is pushed anywhere.

**A batch while the owner is away.** The owner can queue several features, leave for days, and play and merge at
their own pace afterwards. `main` stays locked throughout, and no script of ours starts, watches or restarts
anything: it is one ordinary session given the batch.

* **Before leaving**, the owner puts the sentences of three to five small features on `main` by hand, in the order
  they are to be built. No batch is run before the pilot has given its figures.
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

**A batch's features touch different parts of the game.** The first one's preset has no baseline until the owner
has played it, so what the second does to that picture no judge sees. And a flaw found in playing the first can
mean rework of everything stacked on it, which is why a batch is three to five features and each is small. A batch
also ends where the week's quota does; what is half-built then waits.

## 6. The flow: one existing framework, unmodified

**Superpowers** (`obra/superpowers`; **checked**: 338,000 stars, v7.1.0 on 12 December 2026), installed as it is. It
gives a written plan before code, a fresh agent for each task, and another agent's review before the next task.
Beside it were looked at Spec Kit (156,000; heavier), BMAD Method (57,000; heaviest) and OpenSpec (77,000; for
changes to existing code). Their pages are read again on the start day.

**Unmodified means unmodified.** No agent definitions of our own, no routing of models by role, no hooks, no gates
of ours on what an agent may read. All of that was the last project's and would be building our own layer on top.
It is dropped, and what the framework does by default is what there is. The one setting kept is Claude Code's own
deny list over the locked paths (section 3): a few lines of standard configuration, not a layer.

**Its discipline is instruction, and instruction is not relied on.** It tells the agent to test first and to
review; nothing forces it. The same holds for any limit written into a prompt. So this document puts **no limit in
the AI's instructions**. Every limit is something the owner reads off GitHub or the build and acts on (section 9).

**A batch is the one exception, and it is run without the framework's questions.** Superpowers opens a feature by
asking; in a batch the approved sentences are the answers, and the session is told so in its first prompt, which
changes nothing in the framework. And with nobody there to act, the AI is told to stop itself; section 9 makes
that rule one that running on cannot profit from.

**Popular is not proven.** No independent evidence was found that any such framework yields better code than plain
Claude Code. The first feature is a pilot.

## 7. The drill: every judge seen to go red

A lock or a judge nobody has seen refuse is not one. The CI file is written by the AI because nobody else can, so
**each is proven by a planted fault**: on the first day, and again whenever `.github/` changes, the AI's account
tries these and the owner watches each one refused on GitHub's own page.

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
| 13 | in a preset with a baseline: a camera moved; a mesh turned inside out; one HUD element put over another — each alone | the visual judge, red, with the difference as a picture |
| 14 | the same commit drawn five times over | the visual judge green five times |
| 15 | a rule broken where no checkpoint looks: the second hit on a ship does no damage | **every machine green**; the sentence fails when the owner plays it |
| 16 | a pull request stacked on another, its base then set to `main` without `main` merged into it | cannot be merged; brought up to date, every check runs again |

A row that does not end as written is put right before anything is built, or the owner writes it into section 8
knowingly. Row 15 is there to be seen once: it is what the machines do not see.

## 8. What still rests on trust

* **Whether the design is wise.** No tool judges it and there is no outside person. Rule 3 is the guard: the hard
  questions of a multiplayer game — who decides, how state is kept in step, what happens when a message is lost —
  are answered by the finished component's own model and are not designed here.
* **A preset** is trusted to differ from a real match in distances and starting values only.
* **A hollow test** lives until the weekly report, and longer if the report is not read.
* **Everything outside the logic project** — in a 3D game, most of where the faults will be — has no machine that
  judges its tests, and nothing keeps the game's rules from being written there.
* **The smoke run** proves that the programs start and that a line was printed.
* **The visual judge** sees the checkpoints of the presets and nothing between them; it draws in software and not
  on a player's graphics card; and it holds the game to the image the owner approved, right or wrong. The player
  of timelines inside the game is the AI's code.
* **A batch** runs with nobody reading the stop rules: that it halts when it should is instruction, checked only
  afterwards. What it stacks stands on a feature nobody has played.
* **The CI file** is the AI's. The drill shows each judge can go red; it does not show the file is right in every
  case, nor that the *locked paths* check keeps to the three conditions of section 3.
* **What no sentence says**, and what broke since the last replay, is not judged by anything.
* **Every agent is the same model.** A review in a fresh context catches what was skipped; two runs can share a
  mistake.
* **The framework** is other people's instructions to that model.
* **Scale.** A handful of players on one server, on a finished networking component. Not more.

## 9. Stop rules

Each is read by the owner off GitHub or off the build. None depends on an estimate, a judgement of cause, or
anything the AI says.

1. **Three failed plays.** A feature handed to the owner as ready whose sentences fail by hand a third time is
   closed and parked.
2. **Twelve pushes.** A pull request pushed more than twelve times after its first CI run is closed and the
   feature parked. Twelve is a guess: four strict judges cost a healthy feature several pushes each. After the
   pilot the owner sets the figure at about twice what a healthy feature took.
3. **A red *locked paths*** the owner did not ask for is closed. A second one is a stop.
4. **A file of the logic project red in the mutation report two weeks running**, or no report for two weeks, for as
   long as that judge is kept.
5. **The first milestone's date** (section 10), set by the owner before the start, passes without a build the owner
   has played.
6. **A plan that builds infrastructure or checking tools.**
7. **Two features parked in one milestone.**

And one rule that strikes a judge and not the work: **the visual judge red twice on pull requests that changed
nothing drawn.** A judge that cries wolf is switched off by habit; it is struck by decision instead.

**In a batch, a broken link ends the chain.** When a pull request of a stack passes the push limit, shows a red
*locked paths*, or ends on a question, the AI halts there and stacks nothing on it. The owner reads it off GitHub
afterwards: whatever was stacked on such a pull request is closed unread and counted as parked, so running on gains
nothing and costs a milestone.

## 10. The first milestone, and the first day

**The first milestone is the walking skeleton and nothing else**: the engine and the finished networking component;
a server and a client built by CI; the smoke run green on GitHub's machines; the start-menu button "Start local
test match (2 windows)" and one preset; and one sentence — two players see each other move — played by the owner
from that button. No feature is begun before it. It is not throwaway work: it is the path every later
feature is built and played on. The owner sets its date in advance.

**The visual judge is proven here or dropped.** The skeleton's preset has a timeline that thrusts, and is drawn on
GitHub's machines; the owner puts its first baseline on `main`; rows 13 and 14 of the drill are seen. Four things
are **not known** until then: that GitHub's machines draw through the software renderer at all (others report
crashes; the development machine does it); that their differing processors give pictures the tool calls equal;
that a ship under thrust, in a match with its network in one process, stands in the same place at the same frame
twice; and what it costs in minutes. Where thrust does not hold still, the checkpoint after loading is the only
one. If GitHub's machines will not draw, the runner of section 4 is tried. If neither holds, or the judge needs
more of ours than the player of timelines and a few lines of CI, it is struck from this document, not mended.

The first day, in order:

1. The framework pages and the facts marked here read again; the machine account made by the owner.
2. Engine, language and networking component chosen as the first plan, under rule 3.
3. An empty project with CI, the judges and the deny list, put on `main` while it is still open: a check must exist
   before a ruleset can require it.
4. The lock set by the owner's hands, naming those checks.
5. The drill of section 7, rows 1 to 11 and row 16.
6. The skeleton, with its first baseline. Rows 12 to 15 as soon as it runs.
7. One small feature through the whole flow as a pilot: pushes, CI's minutes a push, minutes of play, the time of a
   mutation run and the quota read off, the push figure set, and this document changed by what they show.
