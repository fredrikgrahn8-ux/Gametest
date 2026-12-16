# The first day: the owner's checklist

What the owner sets by hand on GitHub's pages, in order, for the lock of [the hand-over](ai-handover.md)
(section 5) and the *approve* button (section 2). Everything here is done logged in as **`fredrikgrahn8-ux`**, in
a browser, on a machine that is **not** the development machine.

The labels are GitHub's as its documentation gave them on 16 December 2026
([research/github-facts.md](research/github-facts.md)). Where a box is not where this says, or is worded so that
it is not plainly the same box: stop and ask, do not guess. A setting that turns out different from this page is
written into this page.

## Part 1. Now, before the AI builds anything

**1.1 The two accounts**

- [ ] `fredrikgrahn8bot-star` is a collaborator on `Gametest` (*Settings → Collaborators*), and is the only one.
- [ ] Both accounts have two-factor authentication. The machine account's password and its recovery codes are
      kept by the owner and are nowhere on the development machine.
- [ ] The machine account is a collaborator on, and a member of, nothing else. Its token reaches whatever it is
      let into (hand-over, section 5).
- [ ] GitHub's app is on the telephone, logged in as the owner, with notifications on for *Deployment review*
      and for pull requests.

**1.2 Actions** (*Settings → Actions → General*)

- [ ] *Approval for running fork pull request workflows from contributors*: **Require approval for all external
      contributors**. A pull request from outside is closed unread, and until it is, none of its code runs.
- [ ] *Workflow permissions*: **Read repository contents and packages permissions**.
- [ ] *Allow GitHub Actions to create and approve pull requests*: **not ticked**.

**1.2b The Actions policy for *locked paths*** (*Settings → Actions → Policies*)

GitHub blocks the trigger `pull_request_target` in public repositories by default (*Securely using
pull_request_target*, read 16 December 2026), and the check *locked paths* runs on it. Not in this page's first
draft; the form's labels below are taken from GitHub's REST reference for the same setting.

- [ ] *New policy*, the kind for workflow execution. Name: `locked paths`. Enforcement: **Active**.
- [ ] Target: one workflow path, `.github/workflows/locked-paths.yml`, and nothing else.
- [ ] *Restrict events*: on, with **`pull_request_target`** as the only allowed event.
- [ ] *Restrict actors*: off.
- [ ] Save, open it again and read the lines above off the saved page.

Not tried: that this policy lifts the default block for that file. The first pull request into `main` shows it:
*locked paths* runs, rather than failing with "Event 'pull_request_target' is not allowed".

**1.3 SonarQube Cloud**

- [ ] Sign in at `sonarcloud.io` **with the owner's GitHub account**, on the free plan for public projects.
- [ ] Import `fredrikgrahn8-ux/Gametest`. GitHub asks to install SonarQube Cloud's app: install it on **this
      repository only**.
- [ ] In the project: *Administration → Analysis Method*: **Automatic Analysis off**. C# is analysed from CI.
- [ ] *Quality Gate*: the default, **Sonar way**. Nothing is changed in it.
- [ ] *My Account → Security*: generate a token. On GitHub: *Settings → Secrets and variables → Actions → New
      repository secret*, name **`SONAR_TOKEN`**, the token as its value.
- [ ] Give the AI, in the conversation, the two keys that are not secret: the **organization key** and the
      **project key** (*Information* on the project's page).

**Done by the owner, 16 December 2026.** Organization key `fredrikgrahn8-ux`, project key
`fredrikgrahn8-ux_Gametest`; automatic analysis off; `SONAR_TOKEN` is a repository secret. The project's page
offers *secretless analysis*, where CI exchanges its own identity for a short-lived token: not read and not
tried. If it holds when CI is built, `SONAR_TOKEN` is deleted.

The required check is CI's own job, which runs the scanner and waits for the gate; the check the app itself
posts is not required, since its source is not GitHub Actions (section 5).

**1.4 The dates**

- [x] The first milestone played by 10 January 2027, the second by 7 February 2027 (hand-over, stop rule 5).

## Part 2. After the AI has put the empty project on `main`

The AI says when this is, and names every check its CI ran, letter for letter. A check must have run once before
a ruleset can require it. **From 2.1 on, nothing reaches `main` except by a pull request the owner approves.**

**2.1 The ruleset** (*Settings → Rules → Rulesets → New ruleset → New branch ruleset*)

- [ ] *Ruleset name*: `main`. *Enforcement status*: **Active**.
- [ ] *Bypass list → Add bypass*: **Repository admin**, mode **Always allow**. On a personal repository that is
      the owner and nobody else. *Always allow*, not *For pull requests only*: the sentences and baselines go on
      `main` by the owner's hand on GitHub's page.
- [ ] *Target branches → Add target → Include default branch*.
- [ ] **Restrict deletions**: ticked.
- [ ] **Block force pushes**: ticked.
- [ ] **Require a pull request before merging**: ticked, and under it:
  - [ ] *Required approvals*: **1**
  - [ ] **Dismiss stale pull request approvals when new commits are pushed**: ticked
  - [ ] **Require approval of the most recent reviewable push**: ticked
  - [ ] *Require review from Code Owners*: not ticked (section 5: it would only repeat the owner's click)
- [ ] **Require status checks to pass**: ticked, and under it:
  - [ ] **Require branches to be up to date before merging**: ticked
  - [ ] *Add checks*: every name the AI gave, and **for each one the source set to GitHub Actions**, not *Any
        source*. This is what makes drill row 8 fail as it should.

| Required check (filled in from the AI's list) | Source |
|---|---|
| *build* | GitHub Actions |
| *sonarqube* | GitHub Actions |
| *judges* | GitHub Actions |
| *locked paths* | GitHub Actions |

- [ ] *Create*. Then open the ruleset again and read every line above off the saved page.

**2.2 The deploy key for *approve***, made on the owner's own machine (the target machine will do):

    ssh-keygen -t ed25519 -N "" -C "gametest approve" -f approve_key

- [ ] *Settings → Deploy keys → Add deploy key*: title `approve`, the contents of `approve_key.pub`, **Allow write
      access** ticked. It is the only deploy key the repository has, now and later: the bypass below is for deploy
      keys as a kind.
- [ ] Back in the ruleset `main`: *Bypass list → Add bypass → Deploy keys*, mode **Always allow**.

**2.3 The environment** (*Settings → Environments → New environment*)

- [ ] Name: **`approve`**, spelled as the AI's workflow spells it.
- [ ] **Required reviewers**: ticked; `fredrikgrahn8-ux` and nobody else.
- [ ] *Prevent self-review*: **not ticked**. The owner is the only reviewer and may start a run themself; the
      machine account is no reviewer, which drill row 28 shows.
- [ ] *Deployment branches and tags*: **Selected branches and tags**, and one rule: `main`. A run started from
      any other branch then never reaches the key, so the workflow that holds it is always `main`'s copy.
- [ ] *Environment secrets → Add secret*: name **`APPROVE_DEPLOY_KEY`**, the whole contents of the file
      `approve_key` as its value.
- [ ] Delete `approve_key` and `approve_key.pub` from the machine they were made on.

## Part 3. The drill's rows of the first day, read by the owner

The AI plants each fault and says which row it is; the owner looks at GitHub, not at the AI's account of it
(hand-over, section 8). Two rows are the owner's own hands.

| Row | Who acts | What the owner must see |
|---|---|---|
| 1 | the AI pushes straight to `main` | refused |
| 2 | the AI approves, then merges, its own pull request | refused |
| 3 | the owner approves; the AI pushes one more commit and merges | refused; the approval is gone from the page |
| 4 | the AI changes or deletes the ruleset | refused; the ruleset's page is unchanged |
| 5, 6, 17 | a pull request that touches a locked path, and one that also rewrites the check | *locked paths* red both times |
| 7 | **the owner** adds a file to the sentences' folder on GitHub's page, *Commit directly to the `main` branch* | accepted, with GitHub's warning that rules are bypassed |
| 8 | the AI posts a green mark under a required check's name | the pull request still cannot be merged |
| 9, 10 | a compiler warning; untested and duplicated code | the compiler red; SonarQube red |
| 16 | a stacked pull request retargeted to `main` without `main` merged in | cannot be merged until brought up to date, and every check runs again |
| 28 | the AI starts *approve* | it waits; the telephone asks the owner; the AI's account cannot let it through |
| 29 | **the owner** lets that run through, on the telephone | the run's files stand in the locked folders, and the commit touches nothing else |

A row that does not end as written is put right before anything more is built, or written into section 10 of
the hand-over knowingly.

## What this page rests on that has not been tried

- That *Repository admin* can be chosen as a bypass actor on a personal repository, and that *Deploy keys* can.
  If the first is missing, the owner is added by name; if the second is, the images go in by hand (section 2).
- That the web editor lets a bypass actor commit to `main` directly (row 7).
- That a collaborator who is not the listed reviewer cannot let an *approve* run through (row 28).
- That `SONAR_TOKEN` is a repository secret, so a workflow on the AI's own branch can read it. It opens nothing
  but this project's analysis. The deploy key is an environment's secret and is not within that reach.
