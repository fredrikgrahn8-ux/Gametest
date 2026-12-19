# Batch 19: the ledger (C1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The economy service keeps a double-entry ledger in PostgreSQL. Every change is two rows in one transaction,
a key refuses a double delivery, and every source and every sink has a name. Cell servers book trial changes for the
bots in play while a cell server is frozen and replaced. The bot check, on every pull request and in the weekly full
form, prints a line: the sum of all that exists equals the sources minus the sinks.

**Architecture:**
- **Pure rules in `Gametest.Logic`** (`Ledger/`): account names, a transfer's validity, the in-memory book and the
  sum. Stryker covers them.
- **The wire in `Gametest.Rules`:** internal NATS messages `BookRequest`/`BookReply` and `LedgerSumRequest`/`LedgerSumReply`,
  an `ILedgerStore` with a memory store for tests.
- **The economy module** (`Gametest.Services.Economy`) answers `service.economy.book` and `service.economy.sum`, with
  a PostgreSQL store (Npgsql, raw SQL, as the registry) when `REGISTRY` is set, and the memory store otherwise.
- **Pull request 19.2:** the cell server books trial changes for its members when `LEDGER_TRIAL=1` (set only by
  `tools/bot-check.sh`), resending until answered with the same key; the bot check reads the ledger's tables and
  prints the ledger lines, red when the sum is off or a transfer is one-sided.

**Tech Stack:** .NET 10, MessagePack, NATS.Net 3.4.1 (with NATS.Client.Services), Npgsql 11.0.0, PostgreSQL 17, xUnit.

**Spec:** the roadmap, `origin/batch/7-roadmap:docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, section
"Batch 19: the ledger (C1)", approved by the owner on 19 December 2026; `docs/steps.md` C1; concept 3.5 and 16.2.

## Global Constraints

- **Branches.** PR 19.1 = Tasks 1–2 on `batch19/pr1-ledger`, stacked on `batch18/pr1-coarse`. PR 19.2 = Tasks 3–4 on
  `batch19/pr2-trial`, stacked on `batch19/pr1-ledger`.
- **Accounts** are text: `player:<id>` (a holder), `source:<name>`, `sink:<name>`. The named sources are
  `trial-grant`; the named sinks are `trial-upkeep` (`LedgerNames.Sources`, `LedgerNames.Sinks`). Any other source or
  sink name is refused. A source has no balance limit; a holder can never go below 0; a sink only receives.
- **A transfer** is `(Key, From, To, Amount, Reason)`: Key 1–96 characters of `a-z 0-9 - : .`; Amount 1 to
  1 000 000 (a `long`, in whole cells); From ≠ To; From is a holder or a source; To is a holder or a sink; Reason up to
  64 characters.
- **Outcomes** (`BookOutcome`, a byte on the wire): `Booked` 0, `Duplicate` 1 (the key was booked before; nothing
  changes), `Invalid` 2, `UnknownAccount` 3, `Lacking` 4 (a holder would go below 0). Only `Booked` changes anything.
- **The sum:** `LedgerSum(long Exists, long Sourced, long Sunk, long Transfers)`. Exists is the sum of all holder
  balances; Sourced is the sum of all amounts out of sources; Sunk is the sum of all amounts into sinks.
  `Holds` ⇔ `Exists == Sourced − Sunk`.
- **PostgreSQL, one transaction per booking:** tables `ledger_transfers(key text primary key, from_account text,
  to_account text, amount bigint check (amount > 0), reason text, booked_at timestamptz)`, `ledger_entries(id bigserial
  primary key, transfer_key text not null references ledger_transfers(key), account text not null, amount bigint not
  null)`, `ledger_balances(account text primary key, balance bigint not null)`, `ledger_rejected(id bigserial primary
  key, key text not null, outcome smallint not null, at timestamptz not null)`. A booking inserts the transfer
  (`ON CONFLICT DO NOTHING`; no row → `Duplicate`), locks the From balance (`FOR UPDATE`), refuses `Lacking` for a
  holder, writes exactly two entries (−amount From, +amount To) and both balances, and commits. A refusal rolls back
  and then records one `ledger_rejected` row. The schema drops and recreates the four tables at the economy module's
  start, like the registry: every start of the world begins empty.
- **The wire** (internal, MessagePack, `IInternalMessage` with `IsValid()`): `BookRequest([Key(0)] string Key,
  [Key(1)] string From, [Key(2)] string To, [Key(3)] long Amount, [Key(4)] string Reason)`, `BookReply([Key(0)] string
  Key, [Key(1)] byte Outcome)`, `LedgerSumRequest()` (no fields), `LedgerSumReply([Key(0)] long Exists, [Key(1)] long
  Sourced, [Key(2)] long Sunk, [Key(3)] long Transfers)`. Subjects `Subjects.EconomyBook = "service.economy.book"`,
  `Subjects.EconomySum = "service.economy.sum"`. The client protocol is untouched: `Protocol.Version` stays 10.
- **Trial bookings** (Task 3), per cell server, for its members (sorted by player id), keys
  `trial-<server>-<fence>-<turn>-<kind>-<player>`:
  - turn % 100 == 0: each member gets 10 from `source:trial-grant` (kind `g`);
  - turn % 200 == 50, with at least two members: member i gives 1 to member (i + 1) mod n (kind `h`);
  - turn % 300 == 150: each member pays 5 to `sink:trial-upkeep` (kind `u`) — `Lacking` is an expected outcome.
- **Resending:** a booking not yet answered is sent again with the same key every 1000 ms; at most 10 000 waiting
  per cell server (a new one beyond is dropped and counted). Replies settle by key.
- **Bot check lines** (Task 4), printed before `bot check: green|red`:
  `bot check: ledger: transfers N, duplicates refused D, refused R` and
  `bot check: ledger: exists X = sourced Y - sunk Z, holds` (or `, off`). Red reasons: `ledger sum off`,
  `ledger one-sided transfers N` (a transfer whose entries are not exactly two summing to 0), `ledger empty` (no
  transfer booked). Exit status as today.
- **Unchanged:** strict build 0 warnings; coverage ≥ 80 %; Stryker ≥ 80 % on `src/Gametest.Logic/Ledger/`; no locked
  path (`.github/`, `thresholds/`, `sentences/` and the rest of README's list); the owner's play cluster books
  nothing (`LEDGER_TRIAL` unset); the two-close frames stay byte-identical.

## Review Focus

1. **A double delivery** (the same key twice, the second while the first is still in flight or after a freeze) books
   once and answers `Duplicate` the second time.
2. **A holder at 0** asked to pay is refused `Lacking`, and nothing changes: no entries, no balance.
3. **An unnamed source or sink** (`source:free-money`) is refused `UnknownAccount`.
4. **A replaced cell server's late resend** of a key already booked is a `Duplicate`, never a second booking; a new
   instance's keys carry its new fence, so they never collide with the old one's.
5. **The sum holds** after any mix of booked and refused transfers, and a one-sided transfer (planted in a test) is
   reported.

---

### Task 1: the ledger's rules (pure)

**Files:**
- Create: `src/Gametest.Logic/Ledger/LedgerAccount.cs` (`enum AccountKind { Holder, Source, Sink }`,
  `readonly record struct LedgerAccount(AccountKind Kind, string Name)` with `static bool TryParse(string text, out
  LedgerAccount account)` and `ToString()` giving the text form; `static string Player(int id)`),
  `src/Gametest.Logic/Ledger/LedgerNames.cs` (`Sources`, `Sinks`, `IsNamed(LedgerAccount)`),
  `src/Gametest.Logic/Ledger/Transfer.cs` (`sealed record Transfer(string Key, string From, string To, long Amount,
  string Reason)` and `static BookOutcome Check(Transfer t)` → `Booked` when valid, else `Invalid` or
  `UnknownAccount`), `src/Gametest.Logic/Ledger/BookOutcome.cs`, `src/Gametest.Logic/Ledger/LedgerSum.cs`
  (`Holds`), `src/Gametest.Logic/Ledger/LedgerBook.cs` (the in-memory book: `BookOutcome Book(Transfer t)`,
  `LedgerSum Sum()`, `long BalanceOf(string account)`, `IReadOnlyList<(string Key, string Account, long Amount)> Entries`)
- Test: `tests/Gametest.Logic.Tests/Ledger/LedgerAccountTests.cs`, `TransferTests.cs`, `LedgerBookTests.cs`

**Interfaces:**
- Produces: everything above, in namespace `Gametest.Logic.Ledger`. `LedgerBook.Book` checks with `Transfer.Check`
  first, then the key (`Duplicate`), then `Lacking`; only `Booked` adds two entries.

- [ ] **Step 1: Write the failing tests:** parse and print all three kinds; `player:-1`, `player:x`, `source:`,
  `bank:1` do not parse; every rule of a transfer in Global Constraints, one test each, at both edges (Amount 0, 1,
  1 000 000, 1 000 001; Key of 96 and 97 characters; From = To; From a sink; To a source); Review Focus 1, 2, 3 and 5
  on `LedgerBook` (a grant of 10 then upkeep 5: Exists 5, Sourced 10, Sunk 5, Holds; the same key again: Duplicate and
  the sum unchanged; a holder with 3 paying 5: Lacking and no entry).
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects, the strict build, and Stryker** on `src/Gametest.Logic/Ledger/`
  (temporary config with a test filter, not committed); ≥ 80 %.
- [ ] **Step 5: Commit** "The ledger's rules: two rows a change, a key once, sources and sinks by name".

### Task 2: the economy service books (wire and PostgreSQL)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Internal.cs` (the four messages), `src/Gametest.Rules/Protocol/Subjects.cs`
  (`EconomyBook`, `EconomySum`), `src/Gametest.Services.Economy/EconomyModule.cs` (answers both),
  `src/Gametest.Services.Economy/Gametest.Services.Economy.csproj` (Npgsql 11.0.0, a reference to `Gametest.Logic` if
  `Gametest.Rules` does not carry it), `src/Gametest.ServiceHost/ServiceEndpoints.cs` (the two endpoints on the
  economy service, explicit subjects), `src/Gametest.ServiceHost/Program.cs` (the economy module gets the PostgreSQL
  store when `REGISTRY` is set and the economy module is selected; logs `ledger: in PostgreSQL` or
  `ledger: in memory`)
- Create: `src/Gametest.Rules/Ledger/ILedgerStore.cs` (`Task<BookOutcome> BookAsync(Transfer t, CancellationToken)`,
  `Task<LedgerSum> SumAsync(CancellationToken)`), `src/Gametest.Rules/Ledger/MemoryLedgerStore.cs` (over
  `LedgerBook`, thread-safe), `src/Gametest.Services.Economy/PostgresLedgerStore.cs` (the transaction in Global
  Constraints; `ConnectAsync` creates the schema, with the registry's wait-at-start pattern)
- Test: `CodecTests` (round trip of the four messages; `IsValid` false for an empty key), `EconomyModuleTests`
  (with `MemoryLedgerStore`: a `BookRequest` answers `BookReply` with the outcome; a garbage payload answers nothing;
  a `LedgerSumRequest` answers the sum), `ServiceModulesTests` unchanged and green

**Interfaces:**
- Consumes: Task 1.
- Produces: `EconomyModule(ILedgerStore ledger)`, `Task<byte[]?> AnswerLedgerAsync(string subject, byte[] payload,
  CancellationToken)`; the subjects; the messages.

- [ ] **Step 1: Write the failing tests.**
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** The PostgreSQL store has no unit test (as the registry's); its SQL is exercised live by
  Task 4's bot check. Keep the SQL in one place, with the statements as constants.
- [ ] **Step 4: Run all three test projects and the strict build.**
- [ ] **Step 5: Commit** "The economy service keeps the ledger: one transaction, a key against double delivery".

The controller then starts the small form on its own bridge network, checks that the service host logs
`ledger: in PostgreSQL` and `every service answered`, and that the four tables exist (`psql` in the postgres
container), and opens PR 19.1.

### Task 3: cell servers book trial changes (PR 19.2)

**Files:**
- Create: `src/Gametest.Rules/Ledger/TrialBookings.cs` (`static IReadOnlyList<BookRequest> At(uint turn, int server,
  long fence, IReadOnlyList<int> members)`), `src/Gametest.Rules/Ledger/BookingOutbox.cs` (`Add(BookRequest r, long
  nowMs)`, `IReadOnlyList<BookRequest> Due(long nowMs)`, `void Settle(string key, BookOutcome outcome)`, counters
  `Booked`, `Duplicates`, `Refused`, `Waiting`, `Dropped`; `RetryMs = 1000`, `MaxWaiting = 10_000`)
- Modify: `src/Gametest.CellServer/CellHost.cs` and `Program.cs` (when `LEDGER_TRIAL` is `1`: each turn add
  `TrialBookings.At(...)` for the members, publish what is due to `Subjects.EconomyBook` with `replyTo` a cell inbox
  subject, settle replies; log `ledger trial: booked B, duplicates D, refused R, waiting W, dropped X` every 10 s),
  `cluster/compose.yml` and `cluster/compose.full.yml` (cell servers get `LEDGER_TRIAL: ${LEDGER_TRIAL:-}`;
  in the full form `module-economy` gets the same `REGISTRY` as `module-world` and `depends_on: postgres` healthy)
- Test: `TrialBookingsTests` (the three kinds on their turns, keys exactly as in Global Constraints, nothing on other
  turns, no hand-over with one member), `BookingOutboxTests` (Review Focus 4: due again after 1000 ms, not before;
  settled keys never due again; a reply for an unknown key is ignored; the cap drops and counts)

**Interfaces:**
- Consumes: Tasks 1–2 (`BookRequest`, `BookReply`, `Subjects.EconomyBook`).

- [ ] **Step 1: Write the failing tests.**
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** Without `LEDGER_TRIAL=1` the cell server does exactly what it did.
- [ ] **Step 4: Run all three test projects and the strict build.**
- [ ] **Step 5: Commit** "Cell servers book trial changes for the bots, and send again until answered".

### Task 4: the bot check reads the ledger (PR 19.2)

**Files:**
- Create: `src/Gametest.Rules/BotCheck/LedgerCounts.cs` (pure: from rows `(Key, Account, Amount)` of
  `ledger_entries`, the transfers count, the one-sided count, and the `LedgerSum` by account kind; plus duplicates
  and refused counts), `src/Gametest.BotCheck/LedgerReader.cs` (reads `ledger_entries` and counts `ledger_rejected` by
  outcome; one `REPEATABLE READ` transaction)
- Modify: `src/Gametest.Rules/BotCheck/Verdict.cs` (the two lines and three red reasons of Global Constraints),
  `src/Gametest.BotCheck/Program.cs` (reads the ledger with the registry connection), `tools/bot-check.sh`
  (`export LEDGER_TRIAL=1` before `docker compose up`)
- Test: `LedgerCountsTests` (Review Focus 5: a planted one-sided transfer is counted; sums by kind), `VerdictTests`
  (the lines' exact text; each red reason; green with a holding sum)

**Interfaces:**
- Consumes: Tasks 1–3.

- [ ] **Step 1: Write the failing tests.**
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects and the strict build.**
- [ ] **Step 5: Commit** "The bot check reads the ledger: the sum of all that exists is sources minus sinks".

The controller then runs the bot check (small form, its own bridge network, with `LEDGER_TRIAL=1` passed to the cell
servers): expected green with transfers > 0, the sum holding across the freeze and replacement of cellserver-1; then
draws the two-close frames (byte-identical) and opens PR 19.2. The full form runs in the weekly.
