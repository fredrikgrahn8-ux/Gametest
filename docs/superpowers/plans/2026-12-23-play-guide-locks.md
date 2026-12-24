# The Play Guide: What the Owner Puts in Place

Three texts for the owner's own hand, in this order. Each is a copy, a paste and a save on GitHub. No code has to be
read. They belong to [the plan of 23 December 2026](2026-12-23-play-guide.md), which the owner approved the same day.

| | When | What it does | Time |
|---|---|---|---|
| **1** | when the play guide's pull request is merged | writes the rule into the hand-over | 4 minutes |
| **2** | straight after 1 | puts the guide in the form of every new pull request | 2 minutes |
| **3** | **not yet**: when two play tests have been played from a guide, and the AI has said that it is time | makes the check "owner plays" red when the guide is missing or says something else | 3 minutes |

**Nothing breaks if you stop after any of them**, and nothing waits for them. Done in this order, `main` is never red.

**Do it when you are not about to merge something.** Every save on `main` puts the open pull requests behind it, and the
AI must bring them up to date before they can be merged. That is all it does to them.

**On a telephone:** open this page and the links in the browser, not in GitHub's app. Every text below has a copy button
at its top right corner: two small squares. If the editor is awkward with your thumbs, do it at the computer another day.

**Saving is two presses, every time:** the green **Commit changes…** at the top right, and then **Commit changes** in the
box that comes up. In that box, leave "Commit directly to the main branch" chosen. The second button may speak of
bypassing the rules: that is right, since only you can. Until you have pressed both, nothing is changed. To leave without
changing anything, press **Cancel changes**.

---

## 1. The hand-over (when the play guide is merged)

1. Open [the hand-over for editing](https://github.com/fredrikgrahn8-ux/Gametest/edit/main/docs/ai-handover.md). There are
   line numbers at the left.
2. Scroll to line **393**, about halfway. It begins `**No sentence is automated.**`. Line 395 is empty.
3. Tap at the end of line **394**, which ends `and that is all.` Make a new line twice, and paste this:

```
**A play test is handed over as a guide.** One page: every key press in order, one window at a time, the question where it is answered, and the reply ready to paste. It is made from the feature's file in `plays/`, as the pull request's text is. The file says on which system it was rehearsed. What has not been tried on the target machine is said on the page and played first. A pull request without its guide is not ready to be played.
```

4. Scroll up to line **49**, the last row of the table "The list of what is ours". It begins `| The three sifting scripts`.
   Tap at its end, make one new line, and paste this. It is there because the hand-over says that no tool of ours is
   built that is not on that list (section 3, rule 6):

```
| The play guide: the owner's page and the pull request's section, made from one file for each play test (section 7) | no finished tool knows this game's windows, keys and presets | play: the owner uses it every time |
```

5. Press **Commit changes…**, and then **Commit changes**.

**Right when:** [the hand-over](https://github.com/fredrikgrahn8-ux/Gametest/blob/main/docs/ai-handover.md) shows the new
row last in the table, and the new paragraph just above "**What this costs**".

## 2. The form of a new pull request

The form itself is **not filled in by hand**, neither by you nor by the AI: a program makes that part of the pull
request from the play test's file. The text below says so to whoever opens a pull request, and shows what it looks like.

1. Open [the form for editing](https://github.com/fredrikgrahn8-ux/Gametest/edit/main/.github/pull_request_template.md).
2. Tap in the text, choose everything ("Select all"), and delete it.
3. Copy all of this and paste it there:

````
## What the owner plays, and answers

<!-- This whole section is made by a program from the play test's file, plays/<number>.json. Nothing in it is written
     or filled in by hand: a word that differs turns the check "owner plays" red. Put here everything that
     dotnet run --project src/Gametest.PlayGuide -- section <number>
     gives. It looks as below. With nothing to play, delete the section and write one line at the top instead:
     "Nothing to play: <why>". -->

<What is played, in a few lines.>

Sentences: sentences/<name>.feature

**Played from the guide**, in Swedish, with every key press in order: <the link to the page>.

### Start 1: `play <number> -Preset <preset>`, <what it is about>

1. <What happens, in one line.>
   - Given <where the owner starts: the match, the players, the windows>
   - When <exactly what the owner does, or which command runs>
   - Then <what the owner sees when it holds>

**Reply form** (one comment, here; the guide fills it in):

```
Played <date> on <machine>, <what>.
1. holds / does not hold / not played: …
```

## What it does

## How it was checked
````

4. Press **Commit changes…**, and then **Commit changes**.

**Right when:** the file holds the words "Played from the guide". Pull requests that are already open are not changed.

## 3. The check "owner plays" (not yet)

**Wait until** two play tests have been played from a guide, and the AI has written in the conversation that it is time.
Before it writes that, it sees to it that every open pull request with something to play has its guide: otherwise they
would turn red. Drafts are not judged.

1. Open [the check for editing](https://github.com/fredrikgrahn8-ux/Gametest/edit/main/.github/workflows/owner-plays.yml).
2. Tap in the text, choose everything, and delete it.
3. Copy all of this and paste it there. The spaces at the beginning of the lines matter: do not tidy it.
   **Count before you save:** it is 134 lines. Line 1 begins `# The check "owner plays"`, and the last, line 134, is
   `exit "$status"`. If the last number is another, the old text was not all gone or the new did not all come: press
   **Cancel changes** and begin again.

````yaml
# The check "owner plays". It reads the pull request's description, and is green only when the description
# says what the owner is to play and how to answer (hand-over, section 6: evidence is only what the owner has
# played), or says plainly that there is nothing to play, and why.
#
# Green when the description has either
#   - a section headed "## What the owner plays, and answers" holding at least one numbered sentence with a
#     Given, a When and a Then, and a fenced block (```) holding the reply form with "holds / does not hold"; or
#   - a line that starts "Nothing to play:" followed by the reason.
# What is played has a guide: the pull request holds plays/<its number>.json, and the section is word for word
# plays/<its number>.md, which the tests hold to be what that file gives.
# A draft is not judged; the check runs again when the pull request is marked ready, and on every edit.
#
# This file is a locked path: a pull request that changes it turns "locked paths" red. It may read and nothing
# more, it never fetches the pull request's code, and the description reaches the command only as data in an
# environment variable, printed with workflow commands switched off.
name: owner plays

on:
  pull_request:
    types: [opened, reopened, synchronize, edited, ready_for_review]

permissions:
  contents: read

concurrency:
  group: owner-plays-${{ github.event.pull_request.number }}
  cancel-in-progress: true

jobs:
  owner-plays:
    name: owner plays
    if: ${{ !github.event.pull_request.draft }}
    runs-on: ubuntu-latest
    timeout-minutes: 5
    steps:
      - name: Read what the owner is to play and answer
        env:
          BODY: ${{ github.event.pull_request.body }}
          GH_TOKEN: ${{ github.token }}
          REPO: ${{ github.repository }}
          NUMBER: ${{ github.event.pull_request.number }}
          HEAD: ${{ github.event.pull_request.head.sha }}
        run: |
          set -euo pipefail
          printf '%s\n' "${BODY:-}" | tr -d '\r' > body.md

          token=$(uuidgen)
          echo "::stop-commands::$token"

          # Nothing to play, with a reason of at least a few words.
          if grep -Eq '^Nothing to play: *[^ ].{9,}' body.md; then
            echo "The description says there is nothing to play:"
            grep -E '^Nothing to play:' body.md | head -n 1 | sed 's/^/  /'
            echo "::$token::"
            exit 0
          fi

          # The section, from its heading to the next heading of the same level.
          awk '
            /^## What the owner plays, and answers[[:space:]]*$/ { inside = 1; next }
            inside && /^## / { inside = 0 }
            inside { print }
          ' body.md > section.md
          # The sentences are read outside the fenced blocks, so the reply form's numbered lines do not count.
          awk '/^```/ { fence = !fence; next } !fence { print }' section.md > prose.md

          status=0
          if [ ! -s section.md ]; then
            echo "Missing: a section headed \"## What the owner plays, and answers\", or a line \"Nothing to play: <why>\"."
            status=1
          else
            sentences=$(grep -Ec '^[0-9]+\. ' prose.md || true)
            given=$(grep -Ec '^[[:space:]]*(- )?Given ' prose.md || true)
            when=$(grep -Ec '^[[:space:]]*(- )?When ' prose.md || true)
            then_=$(grep -Ec '^[[:space:]]*(- )?Then ' prose.md || true)
            form=$(awk '/^```/ { fence = !fence; next } fence && /holds \/ does not hold/ { n++ } END { print n + 0 }' section.md)
            echo "Numbered sentences: $sentences; Given: $given, When: $when, Then: $then_; reply-form lines: $form."
            if [ "$sentences" -lt 1 ]; then echo "Missing: a numbered sentence (\"1. ...\")."; status=1; fi
            if [ "$given" -lt "$sentences" ] || [ "$when" -lt "$sentences" ] || [ "$then_" -lt "$sentences" ]; then
              echo "Missing: a Given, a When and a Then for every numbered sentence."
              status=1
            fi
            if grep -Eq '^[[:space:]]*([0-9]+\. |(- )?(Given|When|Then) ).*<[^>]+>' prose.md; then
              echo "Not filled in: a sentence still holds a <placeholder> from the template."
              status=1
            fi
            if [ "$form" -lt "$sentences" ]; then
              echo "Missing: a reply form in a fenced block (\`\`\`), one \"holds / does not hold\" line per sentence."
              status=1
            fi
          fi
            # The sentence file: a playable pull request names its file in sentences/, and the file is on main.
            files=$(grep -E '^Sentences:' prose.md | grep -Eo 'sentences/[a-z0-9-]+\.feature' | sort -u || true)
            if [ -z "$files" ]; then
              echo "Missing: a line \"Sentences: sentences/<name>.feature\" naming the feature's sentence file."
              status=1
            fi
            for f in $files; do
              if gh api "repos/$REPO/contents/$f?ref=main" --silent 2>/dev/null; then
                echo "On main: $f"
              else
                echo "Not on main: $f. The owner puts it there by hand before playing."
                status=1
              fi
            done
            # The guide: the play test's file, and the section as it is made from it. Both are read as text.
            section_of() {
              tr -d '\r' | awk '
                /^## What the owner plays, and answers[[:space:]]*$/ { inside = 1; next }
                inside && /^## / { inside = 0 }
                inside { print }
              ' | sed 's/[[:space:]]*$//'
            }
            contents="repos/$REPO/contents/plays/$NUMBER"
            if ! gh api "$contents.json?ref=$HEAD" --silent 2>/dev/null; then
              echo "Missing: the play test's file, plays/$NUMBER.json. The guide is made from it."
              status=1
            elif ! gh api -H "Accept: application/vnd.github.raw+json" "$contents.md?ref=$HEAD" > given.md 2>/dev/null; then
              echo "Missing: plays/$NUMBER.md, the section made from plays/$NUMBER.json."
              status=1
            else
              wanted=$(section_of < given.md)
              found=$(section_of < body.md)
              if [ "$wanted" = "$found" ]; then
                echo "The section is what plays/$NUMBER.json gives."
              else
                echo "The section is not what plays/$NUMBER.json gives (< the file, > the description):"
                diff <(printf '%s\n' "$wanted") <(printf '%s\n' "$found") | head -n 20 | sed 's/^/  /' || true
                status=1
              fi
            fi
          if [ "$status" -eq 0 ]; then echo "The owner can see what to play and how to answer."; fi
          echo "::$token::"
          exit "$status"
````

4. Press **Commit changes…**, and then **Commit changes**.
5. Write "klart" to the AI. It opens the page of runs and looks that GitHub could read the file.

**Right when:** the next pull request with something to play has a green "owner plays" whose text says "The section is
what plays/<number>.json gives". A pull request with nothing to play is as before.

**If something looks wrong:** say so in the conversation. The old text is kept by GitHub under *History* on the file's
page, and the AI gives you it to paste back. Only this one check is touched; the game and `main` are not.

---

## For the AI, before step 3

- Every open, ready, playable pull request has `plays/<number>.json` and `plays/<number>.md`, and its description passes
  `dotnet run --project src/Gametest.PlayGuide -- check-section <number> <file with the description>`.
- `owner-plays.yml` and the template on `main` are still those this text was made from (23 December 2026). If not, the
  text is made anew first.
- The new check never fetches the pull request's code: it asks GitHub for the two files and compares text, as it
  already asks for the sentence file.
