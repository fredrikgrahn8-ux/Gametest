# Gametest

The game is described in [docs/game-concept.md](docs/game-concept.md). How the work is done, and what judges it, is
in [docs/ai-handover.md](docs/ai-handover.md). Read it before anything is built.

Three rules, from it:

1. The AI proposes. It never merges, and its own report is never evidence.
2. Evidence is only what the owner has played, or has started and read off themselves.
3. Nothing hard is built that can be taken ready-made, and what is built is on the list in section 1 of the
   hand-over.

How the work is done here:

- The conversation with the owner is in Swedish; documents, code and commit messages are in English.
- A feature ends as a pull request into `main`, never as a merge. When Superpowers offers to merge locally,
  the answer is the pull request.
- A locked path (listed in README.md) is touched only after the owner has said yes to that change, in the
  conversation.
- Dates are written out in full, such as 16 December 2026, never as "today" or "next week".
- Before anything is planned, `docs/steps.md` (the order, and where each step stands) and
  `docs/next-roadmap-proposals.md` (what the owner has said should come next) are read. A step is done only when
  its status in `docs/steps.md` says the owner has played it.
- After the owner has played, the AI proposes a pull request that updates the status column of `docs/steps.md`
  from the owner's replies; the owner merges it.
- The AI may press "Update branch" on the next pull request of a stacked chain, once the owner has merged the
  one before it; it stops at a conflict and never updates further ahead. It never merges.

This file is locked and is changed only by the owner. Only what every session needs is put in it.
