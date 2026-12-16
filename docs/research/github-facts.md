# GitHub-fakta för Gametest: svar ur GitHubs dokumentation

Datum: 16 december 2026

Förutsättning: ett OFFENTLIGT repo ägt av ett PERSONLIGT konto (inte en organisation), Free-plan, en medarbetare (maskinkonto med skrivrättighet) och ett repository ruleset på `main` som kräver pull request, obligatoriska statuskontroller och ett godkännande.

## Hur du läser det här dokumentet

- Källorna hämtades med ett verktyg som läser docs.github.com och ger tillbaka en sammanfattning. Citaten nedan är de engelska meningar verktyget lämnade ut. Jag har inte kunnat jämföra dem tecken för tecken mot sidans HTML. Läs dem som "återgivna ur sidan", och kontrollera ett avgörande citat på sidan innan du bygger på det.
- Evidensklasser: **läst i GitHubs dokumentation** (sidan på docs.github.com eller github.blog/changelog hämtades och meningen fanns där), **andrahandskälla** (sökträff, community-diskussion eller bloggpost, eller en uppgift som bara kom fram i en sökningssammanfattning och inte i den hämtade sidan), **står inte** (dokumentationen säger det inte).
- Docs-sidor ändras. "Per december 2026" betyder här: sidorna såg ut så när jag hämtade dem 16 december 2026.
- Ändringsloggar på github.blog omdirigerades till blog.github.com. Innehållet är GitHubs eget.

## Sammanfattande tabell

| # | Fråga | Svar | Evidensklass |
|---|---|---|---|
| 1a | Environments med required reviewers, Free, publikt repo, personligt konto | Ja | läst i GitHubs dokumentation |
| 1b | Enskild användare (ägaren) som reviewer | Ja (upp till 6 personer eller team) | läst i GitHubs dokumentation |
| 1c | Medarbetare med skrivrätt som inte är listad kan godkänna | Står inte. Dokumenten talar bara om listade reviewers | står inte |
| 1d | "Prevent self-review" finns, och den som startade körningen kan blockeras | Ja | läst i GitHubs dokumentation |
| 2a | Workflow (GITHUB_TOKEN) pushar direkt till ruleset-skyddad gren | Delvis: bara om aktören står i bypass-listan. Att `github-actions` själv kan stå där står inte | läst i dokumentationen (bypass-regeln), andrahandskälla (github-actions) |
| 2b | Bypass-lista på personligt repo: Actions, App, deploy key, admin | App: ja. Deploy key: ja (REST-API). Repository admin-rollen: ja. Enskild användare: ja sedan 2026-05-07. `OrganizationAdmin` gäller inte personliga repon. "GitHub Actions" som egen aktör: står inte | läst i GitHubs dokumentation (REST, changelog), delvis står inte |
| 2c | Dokumenterade sätt för automatik att skriva till skyddad gren | GitHub App (installationstoken) i bypass-listan, deploy key, användare i bypass-listan, `exempt`-läge. Ett PR-flöde är det som inte kräver bypass | läst (App, token), andrahandskälla (recept) |
| 3 | `pull_request` från samma repo: `contents: write` + `pull-requests: write` via `permissions` | Ja. Read-only-standard hindrar inte nyckeln. Gäller inte forkar | läst i GitHubs dokumentation |
| 4a | Bilder via raw.githubusercontent.com eller `?raw=true` renderas på github.com | Dokumenterat för `blob/...?raw=true` i PR-kommentarer. raw.githubusercontent.com: står inte | läst (blob), står inte (raw) |
| 4b | Renderas i GitHub Mobile, zoom | Står inte | står inte |
| 4c | Storleksgränser, camo | 10 MB för uppladdade bilder. Camo proxar bilder. Gräns för externa/raw-bilder: står inte | läst i GitHubs dokumentation |
| 5a | Godkänna väntande deployments i GitHub Mobile | Ja (changelog 2021-04-01) | läst i GitHubs dokumentation (changelog) |
| 5b | Kommentera, granska, slå ihop PR i GitHub Mobile | Granska: ja. Slå ihop: ja (changelog 2021). Kommentera: ja i praktiken, men docs-sidan nämner det inte ordagrant | läst (delvis) |
| 6a | Ruleset på `drill/**` som begränsar uppdateringar och borttagning, ägaren bypassar | Ja | läst i GitHubs dokumentation |
| 6b | "Restrict updates" på Free för publika repon | Rulesets finns på Free för publika repon enligt en sökträff på docs-sidan. Själva meningen syntes inte i den hämtade sidtexten. Per-regel-begränsning: står inte | andrahandskälla (sökträff på primärsida) |
| 7a | Kan PR-författaren godkänna sin egen PR | Nej | läst i GitHubs dokumentation |
| 7b | Kan medarbetare med skrivrätt ändra eller ta bort ett ruleset | Nej, bara admin (på personligt repo: ägaren) | läst i GitHubs dokumentation |
| 8 | Ägaren som bypass-aktör redigerar på `main` i webbeditorn | Ja, om bypass-läget är "Always allow". Med "For pull requests only" nej | läst i GitHubs dokumentation (delvis) |

---

## 1. Environments med required reviewers

**Svar:** a) ja, b) ja, c) står inte, d) ja.

Citat och källor:

- Tillgänglighet. "Users with GitHub Free plans can only configure environments for public repositories." Och: "required reviewers are only available for public repositories" (för Free, Pro och Team). Källor: <https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments> och <https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments>. Läst på primärkälla.
- Plansidan listar "Deployment protection rules for public repositories" under Free. Källa: <https://docs.github.com/en/get-started/learning-about-github/githubs-plans>. Läst på primärkälla.
- Reviewers. "Enter up to 6 people or teams. Only one of the required reviewers needs to approve the job for it to proceed." (manage-environments). Och: "You can list up to six users or teams as reviewers." / "The reviewers must have at least read access to the repository." (deployments-and-environments). En enskild användare räcker alltså. Läst på primärkälla.
- Vem kan konfigurera: sidan säger att ägaren gör det för ett personligt repo ("the repository owner for personal account repositories"), och att den som kan redigera workflows kan skapa en environment via en workflow-fil, men bara admins kan konfigurera den. Detta är verktygets återgivning, ingen exakt mening.
- Ej listad medarbetare. Ingen sida säger att en medarbetare med skrivrätt som inte är listad kan, eller inte kan, godkänna. Review-sidan säger bara: "You can approve or reject jobs awaiting review." Svar: **står inte**. Observera att reglerna är formulerade som "required reviewers must approve", så det naturliga antagandet är att bara listade reviewers kan godkänna, men det är en slutsats, inte ett dokumenterat faktum. Admin-bypass (nedan) är den enda dokumenterade vägen förbi.
- Admin-bypass. "By default, administrators can bypass the protection rules and force deployments to specific environments." (deployments-and-environments). Och: "you can bypass these rules and force all pending jobs referencing the environment to proceed." / "You cannot bypass deployment protection rules if the environment has been configured to prevent admins from bypassing configured protection rules." (<https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/review-deployments>). På ett personligt repo är ägaren ensam admin.
- Prevent self-review. "If you enable this setting, users who initiate a deployment cannot approve the deployment job, even if they are a required reviewer." (deployments-and-environments). Och: "If the targeted environment is configured to prevent self-approvals for deployments, you will not be able to approve a deployment from a workflow run you initiated." (review-deployments). Läst på primärkälla. Maskinkontot som startar körningen kan alltså blockeras från att godkänna, och ägaren som inte startade körningen kan godkänna.

## 2. Workflow som skriver till en ruleset-skyddad gren

**Svar:** delvis. Se nedan.

Citat och källor:

- Bypass-listans aktörer (allmänt). "Repository admins, organization owners, and enterprise owners", "The maintain or write role, or custom repository roles based on the write role", "Teams, excluding secret teams.", "GitHub Apps", "Dependabot." Källa: <https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository>. Läst på primärkälla. Sidan nämner varken deploy keys eller personliga konton.
- REST-referensen (<https://docs.github.com/en/rest/repos/rules>) säger att `actor_type` kan vara `Integration`, `OrganizationAdmin`, `RepositoryRole`, `Team`, `DeployKey` och `User`, att `bypass_mode` är `always`, `pull_request` eller `exempt`, och: "`OrganizationAdmin` is not applicable for personal repositories." För `DeployKey` ska `actor_id` vara null. Läst på primärkälla. Slutsats: på ett personligt repo kan en GitHub App (`Integration`), en deploy key, en användare och en repository-roll stå i bypass-listan. Att repository-rollen "admin" kan väljas står i UI-sidan ("Repository admins ..."); REST-sidan listar inte roll-id:n.
- Enskilda användare. "You can now add individual users as bypass actors on repository-level rulesets through the UI, REST API, and GraphQL." (changelog 2026-05-07, <https://blog.github.com/changelog/2026-05-07-repository-rulesets-user-bypass-and-branch-renaming>). Ändringsloggen nämner inte personliga konton uttryckligen.
- `exempt`. "an exemption silently skips enforcement" och en standard-bypass är en "break glass"-handling som genererar revisionssignaler (<https://blog.github.com/changelog/2025-09-10-github-ruleset-exemptions-and-repository-insights-updates/>). Där anges "roles, teams, or GitHub Apps" som exempel på aktörer. Samma `exempt`-läge listas i REST-referensen.
- GITHUB_TOKEN som aktör. "The `GITHUB_TOKEN` secret is a GitHub App installation access token." (<https://docs.github.com/en/actions/concepts/security/github_token>). Dokumentationen säger inte att den inbyggda `github-actions`-identiteten kan läggas i en bypass-lista. Svar: **står inte**. Andrahandskällor (community och bloggar, inte GitHub) hävdar att den inbyggda token inte kan stå i listan och att man därför använder en egen GitHub App eller en användares token. Behandla det som obekräftat tills det är testat.
- Sidan för GitHubs token-guide säger: "If you need a token that requires permissions that aren't available in the `GITHUB_TOKEN`, create a GitHub App and generate an installation access token within your workflow." (<https://docs.github.com/en/actions/tutorials/authenticate-with-github_token>).
- Observera att meningen "Actors may only be added to bypass lists when the repository belongs to an organization" står på sidan om klassiska branch protection rules (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches>), inte på ruleset-sidorna. Den gäller alltså inte rulesets. Det är den skillnaden som gör att ruleset är det rätta verktyget på ett personligt repo.
- Dokumenterade sätt att skriva till en skyddad gren: (1) en egen GitHub App med bypass-roll i rulesetet och en installationstoken i workflowet, (2) en deploy key i bypass-listan, (3) en användare (maskinkontot eller ägaren) i bypass-listan med PAT, (4) `exempt`-läge för pålitlig automation, (5) låta automatiken öppna en PR (kräver "Allow GitHub Actions to create and approve pull requests", se fråga 3) som någon annan sedan godkänner. Punkterna 1-4 ur REST- och ändringsloggs-sidorna ovan, receptet för punkt 1 bygger delvis på andrahandskällor (bloggar och community-trådar).

## 3. `pull_request` i samma repo: `contents: write` och `pull-requests: write`

**Svar:** ja.

Citat och källor:

- "Use the `permissions` key in your workflow file to modify permissions for the `GITHUB_TOKEN`" (<https://docs.github.com/en/actions/tutorials/authenticate-with-github_token>).
- "You can use `permissions` to modify the default permissions granted to the `GITHUB_TOKEN`" och: "`contents: write` allows the action to create a release", "`pull-requests: write` permits an action to add a label to a pull request". Och: "If you specify the access for any of these permissions, all of those that are not specified are set to `none`." Källa: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions>. Återgivet av verktyget.
- Forkar. "The `permissions` key can add and remove `read` permissions for forked repositories" men skrivrättighet är i regel inte tillgänglig där (sidan nämner inställningen "Send write tokens to workflows from pull requests"). Och: "The `GITHUB_TOKEN` has read-only permissions in pull requests from forked repositories." (<https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows>). Begränsningen gäller alltså forkar, inte PR:er från en gren i samma repo.
- Read-only-standard. "Anyone with write access to a repository can modify the permissions granted to the `GITHUB_TOKEN`, adding or removing access as required, by editing the `permissions` key in the workflow file." (<https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository>). Samma sida säger att repon på personliga konton som standard bara ger läsrätt till `contents` och `packages`, och att det finns en separat inställning, "Allow GitHub Actions to create and approve pull requests", som är avstängd som standard. Slutsats: `permissions`-nyckeln höjer över en skrivskyddad standard. Inställningen om att skapa/godkänna PR:er behövs bara om workflowet ska skapa en PR, inte för att kommentera eller pusha till en annan gren.
- Verktyget kunde inte bekräfta att någon sida uttryckligen säger att `permissions`-nyckeln kan *höja* över en restriktiv standard. Det följer av meningen ovan ("adding or removing access"). Den som vill vara säker testar det i ett repo.
- Observera: en push gjord med `GITHUB_TOKEN` startar inga nya workflow-körningar ("other `GITHUB_TOKEN`-triggered events do not create workflow runs at all", events-that-trigger-workflows).
- Andrahandskälla: PR:er från Dependabot körs som om de vore forkar med läsrätt (framkom bara i en sökningssammanfattning av Enterprise Server-sidor).

## 4. Bilder i PR-kommentarer

**Svar:** a) delvis, b) står inte, c) delvis.

Citat och källor:

- Relativa länkar. "When you want to display an image that is in your repository, use relative links instead of absolute links." Tabellen i <https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax> listar `../blob/main/assets/images/electrocat.png?raw=true` för "issues, pull requests and comments of the repository". Noten säger att de två sista relativa länkarna fungerar för bilder i privata repon och att läsaren behöver minst läsrätt. Läst på primärkälla. En bild på en annan gren än `main` bör skrivas med den grenens namn i `blob/<gren>/...?raw=true`. Det exemplet står inte i tabellen, bara mönstret.
- raw.githubusercontent.com i en PR-kommentar nämns inte i den sidan. Svar: **står inte**.
- Camo. "To host your images, GitHub uses the open-source project Camo." "Camo generates an anonymous URL proxy for each file." (<https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/about-anonymized-urls>). Sidan nämner ingen storleksgräns och säger inte hur externa eller raw-bilder behandlas. Läst på primärkälla.
- Storlek. "The maximum file size is: ... 10MB for images and gifs ... 25MB for all other files." (<https://docs.github.com/en/get-started/writing-on-github/working-with-advanced-formatting/attaching-files>). Det gäller uppladdade filer, inte länkade. Samma sida: för publika repon kan uppladdade filer "be accessed without authentication".
- GitHub Mobile och zoom. Ingen docs-sida eller ändringslogg jag hittade säger något om hur bilder renderas eller zoomas i appen (<https://docs.github.com/en/get-started/using-github/github-mobile> nämner inte bilder). Svar: **står inte**. Detta måste provas på en telefon.

## 5. GitHub Mobile

**Svar:** a) ja, b) delvis.

Citat och källor:

- Deployments. "GitHub Actions deployment reviews are now available on GitHub Mobile." "You can approve or reject jobs awaiting review, view deployment status and deployed environments, and receive push notifications for requests for your review for a given deployment." Datum 1 april 2021 (<https://blog.github.com/changelog/2021-04-01-reviewing-deployments-on-github-mobile/>). Läst på primärkälla (GitHubs egen ändringslogg). Ingen senare logg som drar tillbaka funktionen hittades, men docs-sidan "GitHub Mobile" nämner inte deployments, så uppgiften är fem år gammal.
- Pull requests. "Read, review, and collaborate on issues and pull requests" och "Edit files in pull requests" (<https://docs.github.com/en/get-started/using-github/github-mobile>, som också säger "GitHub Mobile is available as an Android and iOS app"). Ordet "merge" och "comment" förekommer inte på sidan.
- Sammanslagning. "pull requests can be merged directly from the view without having to open new dialogs" (<https://blog.github.com/changelog/2021-05-11-working-with-pull-requests-on-github-mobile-is-now-much-easier/>, 2021). Granskning/godkännande: "we made it easier to start, continue, and submit your code reviews on the go" (<https://blog.github.com/changelog/2024-04-09-introducing-enhanced-code-review-on-github-mobile/>). Kommentarer: en ändringslogg från 2026 (rad-kommentarer på oförändrade rader, "You can now comment anywhere within a changed file on GitHub Mobile", <https://github.blog/changelog/2026-02-03-github-mobile-comment-on-unchanged-lines-in-pull-request-files>) visar att kommentarer finns; den hämtades inte, bara sökträffen lästes (andrahandsnivå).
- Observera att merge-knappen i appen följer rulesetets villkor: en PR som inte uppfyller ruleset-kraven kan inte slås ihop av en icke-bypass-användare. Det är en slutsats, inte ett citat.

## 6. Ruleset på `drill/**`

**Svar:** a) ja, b) delvis (se nedan).

Citat och källor:

- Mönster. "You can use `fnmatch` syntax to include or exclude branches or tags based on a pattern." Och: "the `*` wildcard does not match directory separators (`/`)." Exemplen på sidan är `qa/*`, `qa/**/*` och `*feature*` (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository>). Mönstret `drill/**` står inte på sidan men följer av `fnmatch`-syntaxen (`**` matchar över `/`). Detta är en slutsats. Prova det med ett test av ruleset-träffarna (insikten "Rule Insights" eller en testgren).
- Regler. "Restrict updates: If selected, only users with bypass permissions can push to branches or tags whose name matches the pattern you specify." "Restrict deletions: If selected, only users with bypass permissions can delete branches or tags whose name matches the pattern you specify." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets>). Läst på primärkälla. En medarbetare med skrivrätt som inte är i bypass-listan kan alltså inte pusha till eller radera `drill/**`-grenar, medan ägaren i bypass-listan kan.
- Tillgänglighet på Free. Den hämtade texten på "About rulesets" och "Managing rulesets" innehåller inte någon mening om planer. Den enda mening som hittades om planer är "for customers on GitHub Team and GitHub Enterprise plans" och den gäller rulesets för organisationens repon och push rulesets. En sökträff på samma docs-sida återger däremot meningen att rulesets finns i publika repon med GitHub Free och i publika och privata repon med Pro, Team och Enterprise Cloud, men det syntes inte i den hämtade sidtexten (troligen en ruta som verktyget inte återger). Klass: **andrahandskälla** tills någon läser sidan i en webbläsare. Era faktiska erfarenheter talar för att det stämmer: ni har redan ett ruleset på `main` i ett publikt Free-repo. Ingen sida jag läste begränsar enskilda regler (som "Restrict updates") per plan. Det är alltså ingen dokumenterad begränsning, men inte heller en uttrycklig bekräftelse.
- Bypass-läge. "Always allow" är standard och krävs för att ägaren ska kunna pusha/radera direkt. "For pull requests only" skulle kräva en PR även för ägaren.

## 7. Egen-godkännande och vem som får ändra ett ruleset

**Svar:** a) nej, b) bara admin.

Citat och källor:

- "Pull request authors cannot approve their own pull requests." (<https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/reviewing-changes-in-pull-requests/approving-a-pull-request-with-required-reviews>). Läst på primärkälla.
- "Require approval of the most recent reviewable push": "the most recent reviewable push must be approved by someone other than the person who pushed it." Och: "Users who have already reviewed a pull request can reapprove after the most recent push to meet this requirement." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches>, om klassiska grenskydd. Samma alternativ finns i rulesets, men ruleset-sidan beskriver det bara kort i en notering.) Alltså: en författare kan inte godkänna sin egen PR. Och vid detta alternativ kan inte heller den som pushade senast godkänna, vilket betyder att om maskinkontot pushar till PR:en är det ägaren som måste godkänna.
- Med ett krav på godkännande från någon med skrivrätt: "You can require approving reviews from people with write permissions in the repository or from a designated code owner." Medarbetaren har skrivrätt, så dennes godkännande räknas. Ägaren (admin) kan dessutom ta sig förbi via bypass.
- Vem ändrar ruleset. Rolltabellen (<https://docs.github.com/en/organizations/managing-user-access-to-your-organizations-repositories/managing-repository-roles/repository-roles-for-an-organization>): "Manage branch protection rules and repository rulesets" är endast Admin. Samma tabell: "View rulesets for a repository" för Read till Admin. För personliga repon: "Repositories owned by personal accounts have a single owner who has full control of the repository." och medarbetare på ett personligt repo kan läsa, skapa/slå ihop/stänga PR:er, men inga inställningar listas för dem (<https://docs.github.com/en/account-and-profile/reference/permission-levels-for-a-personal-account-repository>). Den sidan nämner inte rulesets. Slutsats (härledd): en medarbetare med skrivrätt kan inte ändra eller ta bort ett ruleset. Bara ägaren kan. Obs: rolltabellen gäller organisationers roller, och ett personligt repo har bara ägare och medarbetare, så tillämpningen på personliga repon är en slutsats.
- Själva "Managing rulesets"-sidan nämner ingen behörighetsnivå ("The page doesn't name a required role such as 'admin'"). En sökningssammanfattning påstår "admin access or a custom role with the 'edit repository rules' permission". Det är andrahandsnivå.

## 8. Ägaren redigerar `main` direkt i webbeditorn

**Svar:** ja om bypass-läget är "Always allow". Delvis dokumenterat.

Citat och källor:

- "When you create a ruleset, you can allow certain users to bypass the rules in the ruleset." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets>).
- Konfiguration. Sidan "Creating rulesets" nämner "Always allow" och "For pull requests only": "To grant bypass to an actor without allowing them to push directly to a repository, to the right of 'Always allow,' click [menu], then click **For pull requests only**." "The selected actor is now required to open a pull request to make changes to a repository" och "The actor can then choose to bypass any branch protections and merge that pull request." (<https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/creating-rulesets-for-a-repository>). REST: `bypass_mode` är `always` (standard), `pull_request` eller `exempt`; "`pull_request` is only applicable to branch rulesets." Läst på primärkälla.
- Webbeditorn. GitHubs egen ändringslogg från april 2023 säger att den som kan hoppa över grenskydd får "default to creating a new branch instead for directly committing", och: "You can still commit directly to a protected branch", med inbyggda varningar om "some rules will be bypassed" (<https://blog.github.com/changelog/2023-04-20-enhancements-for-admins-bypassing-branch-protections-on-github-com/>). Det beskrev klassiska grenskydd, och en bypass-aktör i ett ruleset förväntas uppföra sig lika, men sidan säger inte uttryckligen "ruleset". Hjälpsidan om att redigera filer säger bara att man inte kan redigera en skyddad gren på GitHub: "If a repository has any protected branches, you can't edit or upload files in the protected branch using GitHub" (<https://docs.github.com/en/repositories/working-with-files/managing-files/editing-files>). Den sidan nämner varken ruleset eller bypass och är troligen föråldrad på just den punkten. Slutsats: bypass-aktören med "Always allow" kan committa direkt, men standardvalet i webbeditorn blir "ny gren", så att välja "commit directly" måste göras uttryckligen, och det är ett sådant val som bör testas en gång.
- Observera att bypass gäller hela rulesetet, alltså även kravet på statuskontroller. Ingen docs-sida säger att något krav ligger kvar för en bypass-aktör.

---

## Öppna punkter att prova i praktiken

1. Kan `github-actions` / inbyggd GITHUB_TOKEN stå i bypass-listan (står inte)? Testa i UI:t eller välj en GitHub App.
2. Rendering och zoom av bilder i GitHub Mobile (iOS/Android), och om `raw.githubusercontent.com`-URL:er renderas i PR-kommentarer.
3. Meningen om att rulesets finns på Free för publika repon: läs den på "About rulesets" i en webbläsare.
4. Webbeditorns beteende för en ruleset-bypass-aktör (direkt-commit mot ny gren som standard).
5. Om en medarbetare utan reviewer-listning kan godkänna en environment-deployment (står inte).
