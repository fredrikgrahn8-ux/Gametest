# Gametest

The game is described in [docs/game-concept.md](docs/game-concept.md); how it is built and judged, in
[docs/ai-handover.md](docs/ai-handover.md).

## Layout

| Path | What it holds |
|---|---|
| `src/Gametest.Logic/` | The logic project: the game's rules in plain C# (signature, lock, damage), with no reference to the engine, the network or `Gametest.Rules`. Stryker runs here and nowhere else (hand-over, section 6; stop rule 4). Every new rule of the game goes here. |
| `tests/Gametest.Logic.Tests/` | Its tests, which Stryker judges weekly (`tools/mutation.sh`). |
| `src/Gametest.Rules/` | The cluster's shared infrastructure: cells, the ownership registry, the protocol, presets, the command line. Judged by the bots and the smoke run, not by Stryker. |
| `tests/Gametest.Rules.Tests/` | Its tests. |
| `plays/` | The play tests, one file for each pull request that is played (`<number>.json`), the steps they share (`shared.json`), and the pull request's section made from each (`<number>.md`). |
| `src/Gametest.PlayGuide/` | Makes the owner's page and the pull request's section of a play test, and holds it to its rules; the tests run the rules over every file. A new one is a copy of the nearest: `dotnet run --project src/Gametest.PlayGuide` lists the commands. |
| `.github/workflows/ci.yml` | The checks `build` and `sonarqube`, on every pull request and every push to `main`. |
| `.github/workflows/locked-paths.yml` | The check `locked paths`, on every pull request into `main`. |
| `.github/workflows/approve.yml` | The *approve* button (hand-over, section 2). |
| `.claude/settings.json` | Claude Code's deny list over the locked paths, and the Superpowers plugin. |

## The locked paths

A pull request that touches any of these turns `locked paths` red (hand-over, section 5). The owner's own
folders are put on `main` by the owner's hand on GitHub's page; the folders marked *approve* are written by the
*approve* workflow.

| Path | What it holds | Written by |
|---|---|---|
| `.github/` | CI | a pull request the owner merges over the lock |
| `.claude/`, every `CLAUDE.md` | Claude Code's settings and instructions | the owner |
| `docs/ai-handover.md` | the hand-over, with the list of what is ours | the owner |
| `docs/first-day.md` | the owner's checklist for the lock | the owner |
| `sentences/` | the owner's sentences, one file a feature | the owner |
| `recipes/` | the sheets' recipe lists | the owner |
| `look/` | the look sheets | the owner |
| `proportions/` | the tables of proportions | the owner |
| `thresholds/` | the judges' thresholds | the owner, or a pull request merged over the lock |
| `baselines/` | approved sheets and frames, and the owner's lines of why (`approvals.tsv`) | *approve* |
| `measures/` | the frozen measures | *approve* |
| `bank/` | the bank of the owner's decisions | *approve* |
| `Directory.Build.*`, `.editorconfig`, `*.globalconfig` | the compiler's and the analyzers' settings | a pull request merged over the lock |
| `docs/game-concept.md` | the game concept; decisions that wait for it are in `docs/next-roadmap-proposals.md` | a pull request merged over the lock |
| `tools/frames-judge.sh`, `tools/mutation.sh`, `tools/mutation-summary.sh`, `tools/standing-fault.sh`, `tools/standing-faults.txt`, `tests/Gametest.Logic.Tests/stryker-config.json`, `tests/ground/known-heights.tsv`, `tools/shell-tests.sh`, `tools/shell-tests-left-out.txt`, `tools/sentences-missing.sh` | the judges' own files | a pull request merged over the lock |
