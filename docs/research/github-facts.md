# GitHub facts for Gametest: answers from GitHub's documentation

Date: 16 December 2026

Premise: a PUBLIC repo owned by a PERSONAL account (not an organization), Free plan, one collaborator (a machine account with write access) and a repository ruleset on `main` that requires a pull request, mandatory status checks and one approval.

## How to read this document

- The sources were fetched with a tool that reads docs.github.com and returns a summary. The quotes below are the English sentences the tool gave out. I have not been able to compare them character by character against the page's HTML. Read them as "reproduced from the page", and check a decisive quote on the page before you build on it.
- Evidence classes: **read in GitHub's documentation** (the page on docs.github.com or github.blog/changelog was fetched and the sentence was there), **secondary source** (a search hit, a community discussion or a blog post, or a claim that appeared only in a search summary and not in the fetched page), **not stated** (the documentation does not say it).
- Docs pages change. "As of December 2026" means here: the pages looked like this when I fetched them on 16 December 2026.
- Changelogs on github.blog were redirected to blog.github.com. The content is GitHub's own.

## Summary table

| # | Question | Answer | Evidence class |
|---|---|---|---|
| 1a | Environments with required reviewers, Free, public repo, personal account | Yes | read in GitHub's documentation |
| 1b | A single user (the owner) as reviewer | Yes (up to 6 people or teams) | read in GitHub's documentation |
| 1c | A collaborator with write access who is not listed can approve | Not stated. The documents speak only of listed reviewers | not stated |
| 1d | "Prevent self-review" exists, and the one who started the run can be blocked | Yes | read in GitHub's documentation |
| 2a | A workflow (GITHUB_TOKEN) pushes directly to a ruleset-protected branch | Partly: only if the actor is in the bypass list. That `github-actions` itself can be there is not stated | read in the documentation (the bypass rule), secondary source (github-actions) |
| 2b | Bypass list on a personal repo: Actions, App, deploy key, admin | App: yes. Deploy key: yes (REST API). The repository admin role: yes. A single user: yes since 2026-05-07. `OrganizationAdmin` does not apply to personal repos. "GitHub Actions" as an actor of its own: not stated | read in GitHub's documentation (REST, changelog), partly not stated |
| 2c | Documented ways for automation to write to a protected branch | GitHub App (installation token) in the bypass list, deploy key, user in the bypass list, `exempt` mode. A PR flow is what does not require bypass | read (App, token), secondary source (recipe) |
| 3 | `pull_request` from the same repo: `contents: write` + `pull-requests: write` via `permissions` | Yes. A read-only default does not stop the key. Does not apply to forks | read in GitHub's documentation |
| 4a | Images via raw.githubusercontent.com or `?raw=true` render on github.com | Documented for `blob/...?raw=true` in PR comments. raw.githubusercontent.com: not stated | read (blob), not stated (raw) |
| 4b | Renders in GitHub Mobile, zoom | Not stated | not stated |
| 4c | Size limits, camo | 10 MB for uploaded images. Camo proxies images. Limit for external/raw images: not stated | read in GitHub's documentation |
| 5a | Approve pending deployments in GitHub Mobile | Yes (changelog 2021-04-01) | read in GitHub's documentation (changelog) |
| 5b | Comment, review, merge a PR in GitHub Mobile | Review: yes. Merge: yes (changelog 2021). Comment: yes in practice, but the docs page does not mention it verbatim | read (partly) |
| 6a | Ruleset on `drill/**` that restricts updates and deletion, the owner bypasses | Yes | read in GitHub's documentation |
| 6b | "Restrict updates" on Free for public repos | Rulesets exist on Free for public repos according to a search hit on the docs page. The sentence itself was not visible in the fetched page text. Per-rule restriction: not stated | secondary source (search hit on a primary page) |
| 7a | Can the PR author approve their own PR | No | read in GitHub's documentation |
| 7b | Can a collaborator with write access change or delete a ruleset | No, only admin (on a personal repo: the owner) | read in GitHub's documentation |
| 8 | The owner as a bypass actor edits on `main` in the web editor | Yes, if the bypass mode is "Always allow". With "For pull requests only" no | read in GitHub's documentation (partly) |

---

## 1. Environments with required reviewers

**Answer:** a) yes, b) yes, c) not stated, d) yes.

Quotes and sources:

- Availability. "Users with GitHub Free plans can only configure environments for public repositories." And: "required reviewers are only available for public repositories" (for Free, Pro and Team). Sources: <https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments> and <https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments>. Read on the primary source.
- The plans page lists "Deployment protection rules for public repositories" under Free. Source: <https://docs.github.com/en/get-started/learning-about-github/githubs-plans>. Read on the primary source.
- Reviewers. "Enter up to 6 people or teams. Only one of the required reviewers needs to approve the job for it to proceed." (manage-environments). And: "You can list up to six users or teams as reviewers." / "The reviewers must have at least read access to the repository." (deployments-and-environments). A single user is thus enough. Read on the primary source.
- Who can configure: the page says that the owner does it for a personal repo ("the repository owner for personal account repositories"), and that whoever can edit workflows can create an environment through a workflow file, but only admins can configure it. This is the tool's rendering, not an exact sentence.
- A collaborator who is not listed. No page says that a collaborator with write access who is not listed can, or cannot, approve. The review page says only: "You can approve or reject jobs awaiting review." Answer: **not stated**. Note that the rules are worded as "required reviewers must approve", so the natural assumption is that only listed reviewers can approve, but that is a conclusion, not a documented fact. Admin bypass (below) is the only documented way past.
- Admin bypass. "By default, administrators can bypass the protection rules and force deployments to specific environments." (deployments-and-environments). And: "you can bypass these rules and force all pending jobs referencing the environment to proceed." / "You cannot bypass deployment protection rules if the environment has been configured to prevent admins from bypassing configured protection rules." (<https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/review-deployments>). On a personal repo the owner is the sole admin.
- Prevent self-review. "If you enable this setting, users who initiate a deployment cannot approve the deployment job, even if they are a required reviewer." (deployments-and-environments). And: "If the targeted environment is configured to prevent self-approvals for deployments, you will not be able to approve a deployment from a workflow run you initiated." (review-deployments). Read on the primary source. The machine account that starts the run can thus be blocked from approving, and the owner who did not start the run can approve.

## 2. A workflow that writes to a ruleset-protected branch

**Answer:** partly. See below.

Quotes and sources:

- The bypass list's actors (in general). "Repository admins, organization owners, and enterprise owners", "The maintain or write role, or custom repository roles based on the write role", "Teams, excluding secret teams.", "GitHub Apps", "Dependabot." Source: <https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository>. Read on the primary source. The page mentions neither deploy keys nor personal accounts.
- The REST reference (<https://docs.github.com/en/rest/repos/rules>) says that `actor_type` can be `Integration`, `OrganizationAdmin`, `RepositoryRole`, `Team`, `DeployKey` and `User`, that `bypass_mode` is `always`, `pull_request` or `exempt`, and: "`OrganizationAdmin` is not applicable for personal repositories." For `DeployKey` the `actor_id` should be null. Read on the primary source. Conclusion: on a personal repo a GitHub App (`Integration`), a deploy key, a user and a repository role can be in the bypass list. That the repository role "admin" can be chosen is stated on the UI page ("Repository admins ..."); the REST page does not list role ids.
- Individual users. "You can now add individual users as bypass actors on repository-level rulesets through the UI, REST API, and GraphQL." (changelog 2026-05-07, <https://blog.github.com/changelog/2026-05-07-repository-rulesets-user-bypass-and-branch-renaming>). The changelog does not mention personal accounts explicitly.
- `exempt`. "an exemption silently skips enforcement" and a standard bypass is a "break glass" action that generates audit signals (<https://blog.github.com/changelog/2025-09-10-github-ruleset-exemptions-and-repository-insights-updates/>). There "roles, teams, or GitHub Apps" are given as examples of actors. The same `exempt` mode is listed in the REST reference.
- GITHUB_TOKEN as an actor. "The `GITHUB_TOKEN` secret is a GitHub App installation access token." (<https://docs.github.com/en/actions/concepts/security/github_token>). The documentation does not say that the built-in `github-actions` identity can be put in a bypass list. Answer: **not stated**. Secondary sources (community and blogs, not GitHub) claim that the built-in token cannot be in the list and that one therefore uses a GitHub App of one's own or a user's token. Treat that as unconfirmed until tested.
- The page of GitHub's token guide says: "If you need a token that requires permissions that aren't available in the `GITHUB_TOKEN`, create a GitHub App and generate an installation access token within your workflow." (<https://docs.github.com/en/actions/tutorials/authenticate-with-github_token>).
- Note that the sentence "Actors may only be added to bypass lists when the repository belongs to an organization" is on the page about classic branch protection rules (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches>), not on the ruleset pages. It thus does not apply to rulesets. That difference is what makes rulesets the right tool on a personal repo.
- Documented ways to write to a protected branch: (1) a GitHub App of one's own with a bypass role in the ruleset and an installation token in the workflow, (2) a deploy key in the bypass list, (3) a user (the machine account or the owner) in the bypass list with a PAT, (4) `exempt` mode for trusted automation, (5) letting the automation open a PR (requires "Allow GitHub Actions to create and approve pull requests", see question 3) that someone else then approves. Items 1-4 from the REST and changelog pages above; the recipe for item 1 rests partly on secondary sources (blogs and community threads).

## 3. `pull_request` in the same repo: `contents: write` and `pull-requests: write`

**Answer:** yes.

Quotes and sources:

- "Use the `permissions` key in your workflow file to modify permissions for the `GITHUB_TOKEN`" (<https://docs.github.com/en/actions/tutorials/authenticate-with-github_token>).
- "You can use `permissions` to modify the default permissions granted to the `GITHUB_TOKEN`" and: "`contents: write` allows the action to create a release", "`pull-requests: write` permits an action to add a label to a pull request". And: "If you specify the access for any of these permissions, all of those that are not specified are set to `none`." Source: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions>. Reproduced by the tool.
- Forks. "The `permissions` key can add and remove `read` permissions for forked repositories" but write permission is as a rule not available there (the page mentions the setting "Send write tokens to workflows from pull requests"). And: "The `GITHUB_TOKEN` has read-only permissions in pull requests from forked repositories." (<https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows>). The limitation thus applies to forks, not to PRs from a branch in the same repo.
- Read-only default. "Anyone with write access to a repository can modify the permissions granted to the `GITHUB_TOKEN`, adding or removing access as required, by editing the `permissions` key in the workflow file." (<https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository>). The same page says that repos on personal accounts by default give only read access to `contents` and `packages`, and that there is a separate setting, "Allow GitHub Actions to create and approve pull requests", which is off by default. Conclusion: the `permissions` key raises above a read-only default. The setting about creating/approving PRs is needed only if the workflow is to create a PR, not to comment or push to another branch.
- The tool could not confirm that any page says explicitly that the `permissions` key can *raise* above a restrictive default. It follows from the sentence above ("adding or removing access"). Whoever wants to be sure tests it in a repo.
- Note: a push made with `GITHUB_TOKEN` starts no new workflow runs ("other `GITHUB_TOKEN`-triggered events do not create workflow runs at all", events-that-trigger-workflows).
- Secondary source: PRs from Dependabot run as if they were forks with read access (appeared only in a search summary of Enterprise Server pages).

## 4. Images in PR comments

**Answer:** a) partly, b) not stated, c) partly.

Quotes and sources:

- Relative links. "When you want to display an image that is in your repository, use relative links instead of absolute links." The table in <https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax> lists `../blob/main/assets/images/electrocat.png?raw=true` for "issues, pull requests and comments of the repository". The note says that the last two relative links work for images in private repos and that the reader needs at least read access. Read on the primary source. An image on a branch other than `main` should be written with that branch's name in `blob/<branch>/...?raw=true`. That example is not in the table, only the pattern.
- raw.githubusercontent.com in a PR comment is not mentioned on that page. Answer: **not stated**.
- Camo. "To host your images, GitHub uses the open-source project Camo." "Camo generates an anonymous URL proxy for each file." (<https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/about-anonymized-urls>). The page mentions no size limit and does not say how external or raw images are treated. Read on the primary source.
- Size. "The maximum file size is: ... 10MB for images and gifs ... 25MB for all other files." (<https://docs.github.com/en/get-started/writing-on-github/working-with-advanced-formatting/attaching-files>). That applies to uploaded files, not linked ones. Same page: for public repos uploaded files can "be accessed without authentication".
- GitHub Mobile and zoom. No docs page or changelog I found says anything about how images are rendered or zoomed in the app (<https://docs.github.com/en/get-started/using-github/github-mobile> does not mention images). Answer: **not stated**. This must be tried on a phone.

## 5. GitHub Mobile

**Answer:** a) yes, b) partly.

Quotes and sources:

- Deployments. "GitHub Actions deployment reviews are now available on GitHub Mobile." "You can approve or reject jobs awaiting review, view deployment status and deployed environments, and receive push notifications for requests for your review for a given deployment." Date 1 April 2021 (<https://blog.github.com/changelog/2021-04-01-reviewing-deployments-on-github-mobile/>). Read on the primary source (GitHub's own changelog). No later log withdrawing the feature was found, but the docs page "GitHub Mobile" does not mention deployments, so the information is five years old.
- Pull requests. "Read, review, and collaborate on issues and pull requests" and "Edit files in pull requests" (<https://docs.github.com/en/get-started/using-github/github-mobile>, which also says "GitHub Mobile is available as an Android and iOS app"). The words "merge" and "comment" do not appear on the page.
- Merging. "pull requests can be merged directly from the view without having to open new dialogs" (<https://blog.github.com/changelog/2021-05-11-working-with-pull-requests-on-github-mobile-is-now-much-easier/>, 2021). Review/approval: "we made it easier to start, continue, and submit your code reviews on the go" (<https://blog.github.com/changelog/2024-04-09-introducing-enhanced-code-review-on-github-mobile/>). Comments: a changelog from 2026 (line comments on unchanged lines, "You can now comment anywhere within a changed file on GitHub Mobile", <https://github.blog/changelog/2026-02-03-github-mobile-comment-on-unchanged-lines-in-pull-request-files>) shows that comments exist; it was not fetched, only the search hit was read (secondary level).
- Note that the merge button in the app follows the ruleset's conditions: a PR that does not meet the ruleset requirements cannot be merged by a non-bypass user. That is a conclusion, not a quote.

## 6. Ruleset on `drill/**`

**Answer:** a) yes, b) partly (see below).

Quotes and sources:

- Pattern. "You can use `fnmatch` syntax to include or exclude branches or tags based on a pattern." And: "the `*` wildcard does not match directory separators (`/`)." The examples on the page are `qa/*`, `qa/**/*` and `*feature*` (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository>). The pattern `drill/**` is not on the page but follows from the `fnmatch` syntax (`**` matches across `/`). This is a conclusion. Try it with a test of the ruleset's matches ("Rule Insights" or a test branch).
- Rules. "Restrict updates: If selected, only users with bypass permissions can push to branches or tags whose name matches the pattern you specify." "Restrict deletions: If selected, only users with bypass permissions can delete branches or tags whose name matches the pattern you specify." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets>). Read on the primary source. A collaborator with write access who is not in the bypass list thus cannot push to or delete `drill/**` branches, while the owner in the bypass list can.
- Availability on Free. The fetched text of "About rulesets" and "Managing rulesets" contains no sentence about plans. The only sentence found about plans is "for customers on GitHub Team and GitHub Enterprise plans" and it concerns rulesets for organizations' repos and push rulesets. A search hit on the same docs page, however, reproduces the sentence that rulesets exist in public repos with GitHub Free and in public and private repos with Pro, Team and Enterprise Cloud, but it was not visible in the fetched page text (probably a box that the tool does not reproduce). Class: **secondary source** until someone reads the page in a browser. Your actual experience supports that it is right: you already have a ruleset on `main` in a public Free repo. No page I read restricts individual rules (such as "Restrict updates") per plan. It is thus no documented limitation, but no explicit confirmation either.
- Bypass mode. "Always allow" is the default and is required for the owner to be able to push/delete directly. "For pull requests only" would require a PR even for the owner.

## 7. Self-approval and who may change a ruleset

**Answer:** a) no, b) only admin.

Quotes and sources:

- "Pull request authors cannot approve their own pull requests." (<https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/reviewing-changes-in-pull-requests/approving-a-pull-request-with-required-reviews>). Read on the primary source.
- "Require approval of the most recent reviewable push": "the most recent reviewable push must be approved by someone other than the person who pushed it." And: "Users who have already reviewed a pull request can reapprove after the most recent push to meet this requirement." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches>, on classic branch protection. The same option exists in rulesets, but the ruleset page describes it only briefly in a note.) So: an author cannot approve their own PR. And with this option the one who pushed last cannot approve either, which means that if the machine account pushes to the PR, it is the owner who must approve.
- With a requirement for approval from someone with write access: "You can require approving reviews from people with write permissions in the repository or from a designated code owner." The collaborator has write access, so their approval counts. The owner (admin) can also get past via bypass.
- Who changes a ruleset. The role table (<https://docs.github.com/en/organizations/managing-user-access-to-your-organizations-repositories/managing-repository-roles/repository-roles-for-an-organization>): "Manage branch protection rules and repository rulesets" is Admin only. Same table: "View rulesets for a repository" for Read to Admin. For personal repos: "Repositories owned by personal accounts have a single owner who has full control of the repository." and collaborators on a personal repo can read, create/merge/close PRs, but no settings are listed for them (<https://docs.github.com/en/account-and-profile/reference/permission-levels-for-a-personal-account-repository>). That page does not mention rulesets. Conclusion (derived): a collaborator with write access cannot change or delete a ruleset. Only the owner can. Note: the role table applies to organizations' roles, and a personal repo has only an owner and collaborators, so the application to personal repos is a conclusion.
- The "Managing rulesets" page itself names no permission level ("The page doesn't name a required role such as 'admin'"). A search summary claims "admin access or a custom role with the 'edit repository rules' permission". That is secondary level.

## 8. The owner edits `main` directly in the web editor

**Answer:** yes if the bypass mode is "Always allow". Partly documented.

Quotes and sources:

- "When you create a ruleset, you can allow certain users to bypass the rules in the ruleset." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets>).
- Configuration. The page "Creating rulesets" mentions "Always allow" and "For pull requests only": "To grant bypass to an actor without allowing them to push directly to a repository, to the right of 'Always allow,' click [menu], then click **For pull requests only**." "The selected actor is now required to open a pull request to make changes to a repository" and "The actor can then choose to bypass any branch protections and merge that pull request." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository>). REST: `bypass_mode` is `always` (default), `pull_request` or `exempt`; "`pull_request` is only applicable to branch rulesets." Read on the primary source.
- The web editor. GitHub's own changelog from April 2023 says that whoever can skip branch protection gets "default to creating a new branch instead for directly committing", and: "You can still commit directly to a protected branch", with built-in warnings about "some rules will be bypassed" (<https://blog.github.com/changelog/2023-04-20-enhancements-for-admins-bypassing-branch-protections-on-github-com/>). It described classic branch protection, and a bypass actor in a ruleset is expected to behave the same, but the page does not say "ruleset" explicitly. The help page on editing files says only that one cannot edit a protected branch on GitHub: "If a repository has any protected branches, you can't edit or upload files in the protected branch using GitHub" (<https://docs.github.com/en/repositories/working-with-files/managing-files/editing-files>). That page mentions neither rulesets nor bypass and is probably out of date on exactly that point. Conclusion: the bypass actor with "Always allow" can commit directly, but the default choice in the web editor becomes "new branch", so choosing "commit directly" must be done explicitly, and that is a choice that should be tested once.
- Note that bypass applies to the whole ruleset, that is, also to the requirement for status checks. No docs page says that any requirement remains for a bypass actor.

---

## Open points to try in practice

1. Can `github-actions` / the built-in GITHUB_TOKEN be in the bypass list (not stated)? Test in the UI or choose a GitHub App.
2. Rendering and zoom of images in GitHub Mobile (iOS/Android), and whether `raw.githubusercontent.com` URLs render in PR comments.
3. The sentence that rulesets exist on Free for public repos: read it on "About rulesets" in a browser.
4. The web editor's behavior for a ruleset bypass actor (direct commit against new branch as the default).
5. Whether a collaborator without a reviewer listing can approve an environment deployment (not stated).
