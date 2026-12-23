# The Play Guide, Locked: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Status:** approved by the owner on 23 December 2026, with yes to the three questions at the end. The owner on 23 December 2026, on the page for groups 6 and 7: "Very fine way to present play tests. How do we lock this?"

**Goal:** Every play test reaches the owner in the same form: one page with every key press in order, the question asked where it is answered, and the reply ready to paste. It is held by a file, a check and a rule, and not by an AI's memory.

**Architecture:** One file for each play test is the only source. A small program makes two things of it: the page, and the section "What the owner plays, and answers" of the pull request. The ordinary test run, which is already a required check, reads every file and is red when a play test cannot be followed or answered. No new check in GitHub is needed for that.

**Tech Stack:** .NET 10, System.Text.Json, plain HTML and script. Nothing is downloaded.

**Spec:** `docs/ai-handover.md` section 2 (the owner's part), 6 and 7 (evidence is what the owner has played; one person must be able to do it; no sentence is automated); `.github/workflows/owner-plays.yml` (what the section must hold); the page of 23 December 2026, whose form the owner approved.

## Why a file, and what went wrong without one

| What happened | What catches it from now on |
|---|---|
| #78 and #120 were handed over though one person could not play them | every step names one window, and a step that needs a key held in a window without the controls is refused |
| #120 failed at its first sentence on Windows, after a rehearsal on Linux | the file says where it was rehearsed. "Linux only" is written on the page in plain words, and what has not been tried on Windows is played **first**, in the first minute |
| key lists in the pull request and on the page were written twice | both are made from one file |
| the key orders and the sentences in English and Swedish can drift apart | keys, seconds and words on the screen are marked in the file, and must be the same in both |

## Global Constraints

- The owner's sentences in `sentences/` stay the owner's and are never written by the AI. The file points at them.
- No sentence is automated (hand-over, section 7): the file is for a person. Nothing presses keys from it.
- Documents and code are in English. **The page is a part of the conversation with the owner, and is in Swedish**; the file therefore holds the steps in Swedish and the sentences in both. This is the one exception, and needs the owner's yes (question 1).
- The words on the game's screen are quoted as they stand there.
- No locked path in the AI's pull request. What belongs in `docs/ai-handover.md` and `.github/` is written as text for the owner's hand.
- The page is private to the owner, keeps ticks in the browser, works on a telephone, and never asks to be shared.
- A small pull request of its own into `main`, opened after groups 6 and 7 are merged.

## Review Focus

1. A script error that leaves the owner with an empty page.
2. A step that cannot be done with one keyboard and one focused window.
3. A sentence that is asked before what it asks about has been seen.
4. A pause between two starts: ticks, and the reply, survive it.
5. A failure in the middle: what the owner does then stands on the page.

---

### Task 1: The file and its rules (lock 1)

**Files:** `src/Gametest.PlayGuide/` (a console program), `plays/<number>.json`, `tests/Gametest.Rules.Tests/PlayGuide/`

- [x] A play test holds: pull request, group, what it unlocks, minutes; the starts (command, preset, minutes, steps); each step with its window (first, second, server, PowerShell), its keys, what to wait for, and the sentences answered there; the sentences in Swedish and English with *Given, When, Then*; the reply form; what to do when all hold and when one does not; and the rehearsal (date, system, by whom, what was not tried).
- [x] Shared steps ("the way in", "hand over", "close both windows") are written once and used by name, but always shown in full on the page.
- [x] Rules, each with a test that is red first:
  - every sentence is asked exactly once, after its last step, and stands in the reply form
  - every start has a preset that exists in `cluster/presets`
  - every key is in the client's input map
  - no step holds a key in a window it does not name as having the controls, unless the file names the rule in the game that allows it
  - what is not rehearsed on Windows is said, and its first use comes in the first start
  - keys, seconds and quoted words are the same in both languages
- [x] Groups 6 and 7 are moved into the file form, as the first two examples.

### Task 2: The page and the pull request's text (lock 1)

- [x] `play-guide page <number>` writes the page, in the form the owner approved. `play-guide section <number>` writes the section that the check "owner plays" reads, sentences and reply form as today, with the link to the page.
- [x] The page's script is run in the tests with a small stand-in for a browser, over every file: no error, every step and sentence there, the reply right for hold, does not hold and not answered. (Jint, a JavaScript interpreter for .NET, BSD licence, as a package for the tests only.)
- [x] `play-guide check-section <number> <text>` says whether a pull request's text is what the file gives.

### Task 3: What the owner puts in place (locks 2 and 3)

`docs/superpowers/plans/2026-12-23-play-guide-locks.md`, with the texts and the clicks in order:

- [x] **For `.github/workflows/owner-plays.yml`:** a playable pull request must also have its file in `plays/`, and its text must be what the file gives. Until it is in place, only the file's own rules hold.
- [x] **For `docs/ai-handover.md`, section 7**, one paragraph:

> **A play test is handed over as a guide.** One page: every key press in order, one window at a time, the question where it is answered, and the reply ready to paste. It is made from the feature's file in `plays/`, as the pull request's text is. The file says on which system it was rehearsed. What has not been tried on the target machine is said on the page and played first. A pull request without its guide is not ready to be played.

- [x] **For `.github/pull_request_template.md`:** one line with the link to the guide.

### Task 4: Hand-over

- [ ] Review; the page of the next play test (the first of stage E) made with it; pull request with its own short play test: the owner makes one tick, answers one sentence and pastes the reply.

## As built

- The pull request's section is also kept as a file, `plays/<number>.md`. The tests hold it to be what the `.json` gives. So the stricter check compares text, and still never fetches or runs the pull request's code.
- The pull request's number is the file's name and stands nowhere in the file (`$PR` in a text is that number), so a file can be renamed when the number is known.
- "Not played" is an answer beside holds and does not hold. There is one reply on a page.
- A step that has a countdown says so before it says what to do, and what happens when it was missed. A machine holds the table and the steps to the same number of countdowns.
- A new sentence file saved from a page is always followed by "write klart in the chat, and wait": the save puts the pull request behind `main`.
- A step says in the file, and not only in words, whether a key that can be held ends down (`holds`) or up (`up`).
- A play test that has been played has `played`, with the date. It is then a record, and is not held to later keys and presets.
- Answers are kept by the sentence's words. A changed page says so, and "Börja om" clears it.
- The list of what is ours in the hand-over (section 1) gets a row for the play guide, by the owner's hand: stop rule 6 asks for it.

## Left out

- The page as a part of the game, or on a server of our own.
- Running the clients on a Windows machine at GitHub. It could have caught #120's fault, but the hand-over says that no sentence is automated, and it would need a longer CI. If a second fault of this kind comes, it is asked again.

## The three answers needed

1. **May the guide be in Swedish,** though documents in the project are in English? Recommended: yes, for the page's steps and questions; the pull request's text stays in English.
2. **May the check "owner plays" be made stricter,** by your hand, when the file form has worked for two play tests? Recommended: yes.
3. **May the paragraph go into the hand-over,** by your hand, as it stands above? Recommended: yes.
