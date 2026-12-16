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

This file is locked and is changed only by the owner. Nothing more is put in it.
