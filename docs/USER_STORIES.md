---
codex: 1
project: MindAttic.Psst
code: M.PSST
layer: stories
status: living
updated: 2026-10-03
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# MindAttic.Psst — User Stories

> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites its verifying test.
> Test tokens are NUnit method names in `MindAttic.Psst.Tests`. See
> [BIBLE §6](BIBLE.md#M.PSST-§6) for the aggregate build/test evidence.

## Epic A — Wrap & notify

- **M.PSST-US-A1 ✅** As a developer, I can run `psst -- <command>` and be notified when it exits,
  so I can walk away from a long build. *Given a wrapped command, When it exits, Then Psst fires
  sound + SMS with the command, OK/FAIL status, and elapsed time, and returns the child's exit
  code.* *(Notification orchestration verified by `NotifyAsync_NotSilent_InvokesSoundPlayerAndReportsResult`,
  `NotifyAsync_PassesMessageToTransport`; bare-name resolution by
  `ResolveExecutable_BareName_ResolvesToCmdShimViaPathExt`,
  `ResolveExecutable_PrefersExeOverCmdWhenBothPresent`; elapsed formatting by
  `FormatElapsed_SubMinute_UsesInvariantDecimalSeparator`,
  `FormatElapsed_OverAMinute_RendersMinutesAndSeconds`.)*
- **M.PSST-US-A2 ✅** As a developer, I can pass `--silent` to skip the audio cue, so I don't make
  noise in a quiet room. *Given `--silent`, When notifying, Then the sound player is never invoked
  but the SMS still sends.* *(verified by `NotifyAsync_Silent_DoesNotInvokeSoundPlayer`.)*
- **M.PSST-US-A3 🟡** As a developer, I get a readable failure label instead of a raw NTSTATUS code,
  so a Ctrl-C reads as "Ctrl-C" not "exit -1073741510". *(Behavior lives in `WrapAsync`/
  `DescribeExitCode`; no dedicated test for the mapping yet — see backlog M.PSST-US-A4.)*

## Epic B — Send & transports

- **M.PSST-US-B1 🟡** As a user, I can send a one-off SMS with `psst sms <to> <message>`, resolving
  the recipient from the contact book or a bare US number. *(Contact resolution verified by
  `ContactBook.Find` behavior; phone normalization by `CarrierGateways` usage — exercised through
  config/notifier tests. The `SmsAsync` argv→send happy path has no direct end-to-end test;
  flag parsing and transports are tested in isolation.)*
- **M.PSST-US-B2 🟡** As a user, my message reaches an unknown-carrier phone via email-to-SMS
  fanout across every known US gateway, so I don't have to know the carrier. *Given a 10-digit
  number, When sending via email, Then one message goes to each carrier gateway.* *(Fanout/normalize
  logic verified through `PsstConfigurationTests` recipient handling and `PsstNotifierTests`
  transport dispatch; `CarrierGateways` is pure and deterministic, but has no dedicated test file — see backlog
  M.PSST-US-B6.)*
- **M.PSST-US-B5 ✅** As a user, exactly one transport is attempted per send (no surprise fallback),
  matching the resolved `via`. *(verified by `NotifyAsync_FirstTransportSucceeds_DoesNotCallSecond`,
  `NotifyAsync_NoTransports_ReturnsEmptyAttempts`, and `NotifyResult` accounting in
  `AnySmsSent_FalseWhenEmpty`, `AnySmsSent_FalseWhenAllFailed`,
  `FirstSuccess_ReturnsFirstSuccessfulAttempt`.)*
  > Note: the notifier *internally* supports a client list and falls back across it
  > (`NotifyAsync_FirstTransportFails_FallsBackToSecond`,
  > `NotifyAsync_AllTransportsFail_ReportsAllAttempts`), but `BuildClients` supplies exactly one
  > client per resolved `via` ([M.PSST-LAW-4](BIBLE.md#M.PSST-LAW-4)).

## Epic C — Repeat & schedule

- **M.PSST-US-C1 ✅** As a user, I can repeat a message `N` times at an interval (`--repeat`,
  `--interval/--every`), with durations like `30s/5m/2h/1d`. *Given a duration string, Then it
  parses to the right span; bad forms are rejected.* *(verified by `TryParse_AcceptsSecondForms`,
  `TryParse_AcceptsMinuteForms`, `TryParse_AcceptsHourForms`, `TryParse_AcceptsDayForms`,
  `TryParse_RejectsMalformed`, `Parse_ThrowsOnGarbage`, `Format_RoundTripsAndPicksLargestExactUnit`,
  `Format_RoundTripsThroughParse`.)*
- **M.PSST-US-C2 ✅** As a user, I can defer the first send to a wall-clock time
  (`--schedule/--start`), always resolving to the next future occurrence. *Given 12h/24h/whole-hour
  forms, Then they parse; a past time rolls to tomorrow.* *(verified by `TryParse_TwelveHour`,
  `TryParse_TwentyFourHour`, `TryParse_WholeHourShortcut`, `TryParse_NextOccurrence_TodayWhenFuture`,
  `TryParse_NextOccurrence_TomorrowWhenPast`, `TryParse_NextOccurrence_TomorrowWhenSameMinute`,
  `TimeOfDayParser` `TryParse_RejectsMalformed`/`Parse_ThrowsOnGarbage`.)*
- **M.PSST-US-C3 ✅** As a user, a deferred/repeat send detaches to Windows Task Scheduler with a
  correctly-quoted launcher, so cmd metacharacters and `%` in my message don't break the task.
  *(verified by `BuildInvocationLine_DoublesLiteralPercent`,
  `BuildInvocationLine_DoublesEnvVarPercentsSoNothingLeaks`,
  `QuoteForWindowsCommandLine_QuotesCmdMetacharacters`,
  `QuoteForWindowsCommandLine_PassesPlainTokensVerbatim`,
  `BuildInvocationLine_QuotesExePathAndCombinesWithMetacharArgs`.)*
- **M.PSST-US-C4 🟡** As a user, I can `psst scheduled list/cancel/clear` to inspect and cancel
  pending sends. *Listing/cancel logic shells out to `schtasks` (`ScheduledTaskLister`); the
  quoting/registrar half is tested but the list/cancel OS round-trip is verified manually only.*
- **M.PSST-US-C5 🟡** As a user, a successful scheduled send self-cleans (launcher deletes its task +
  sidecar) so nothing lingers in Task Scheduler ([M.PSST-LAW-6](BIBLE.md#M.PSST-LAW-6)). *Verified
  manually; no automated test exercises the real `schtasks /Delete` round-trip.*

## Epic D — Configuration & contacts

- **M.PSST-US-D1 ✅** As a user, my notifier reads credentials from the `MindAttic.Vault` chain
  (vault files → appsettings → `%APPDATA%/MindAttic/Psst/settings.json` → env vars), never the
  repo. *(verified by `PsstConfigurationTests` — `Load_FullEmail_PopulatesEmailRecord`,
  `Load_EmptyConfiguration_ReturnsAllNullsAndNoErrors`, `HasAnySmsTransport_TrueWhenEmailConfigured`;
  path resolution by `GetSettingsPath_IsSettingsJsonUnderAppData`,
  `GetAppDataDirectory_LandsUnderRoamingMindAtticPsst`,
  `GetAppDataDirectory_RespectsVaultRoamingRootOverride`.)*
- **M.PSST-US-D2 ✅** As a user, partial/misconfigured credentials produce a clear diagnostic instead
  of a silent failure. *(verified by `Load_EmailMissingRequiredField_ReturnsNullEmail_AndAddsError`.)*
- **M.PSST-US-D3 🟡** As a user, I can manage a contact book (`psst contacts list/add/rm`) with
  case-insensitive name collision suffixing. *`ContactBook`
  add/remove/find semantics are exercised through the notifier/config tests, but there is no
  dedicated `ContactBookTests`/`ContactStoreTests` and the `Contacts` CLI handler is untested.*
- **M.PSST-US-D4 🟡** As a user, `psst ping` shows which transports are configured and what would
  fire, without sending. *Print-only diagnostics (`Ping`); relies on `PsstConfiguration` +
  `CarrierGateways`; the `Ping` output itself is not asserted by a test.*

## Epic E — Sound

- **M.PSST-US-E1 🟡** As a user, `psst sound` plays the embedded clip, preferring MP3 (NAudio) and
  falling back to WAV (SoundPlayer), degrading silently off-Windows. *Pipeline integration
  verified by `NotifyAsync_SoundPlayerFails_PropagatesFalseAndKeepsError`,
  `SoundPlayed_FalseWhenSoundFailed`. Actual audio output and the NAudio-vs-WAV fallback on
  hardware are verified manually; only the result-propagation seam is unit-tested.*

## Priority backlog

Dependency-ordered toward "every documented behavior has a direct test" (the headline quality goal):

1. ⬜ **M.PSST-US-B6** Add `CarrierGatewaysTests` — direct coverage of `NormalizeTo10Digits`,
   `BuildFanout`, `Combine` (promotes B2 to a clean ✅).
2. ⬜ **M.PSST-US-B7** Add `PsstViaResolverTests` — precedence chain `PSST_VIA` env > contact >
   default, with unrecognised values falling through.
3. ⬜ **M.PSST-US-D5** Add `ContactBookTests` + `ContactStoreTests` — add/remove/find, collision
   suffixing, round-trip persistence (promotes D3).
4. ⬜ **M.PSST-US-A4** Add a `DescribeExitCode` mapping test (promotes A3).
5. ⬜ **M.PSST-US-C6** Integration-test the `schtasks` list/cancel round-trip behind a Windows-only
   trait (promotes C4/C5).
6. ⬜ **M.PSST-US-D6** Assert `psst ping` output shape (promotes D4).

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| M.PSST-T1 | 2026-10-12 | docs | closed | Start the permanent ticket log in USER_STORIES.md | — |
| M.PSST-T2 | 2026-10-14 | chore | closed | NUnit tests for ContactBook (Contacts/Contact.cs): Find matches name case-insensitively before phone, falls back to 10-digit phone match across formats (+1, dashes, parens), returns null for blank or unmatched input; WithAdded rejects blank name/phone and case-insensitive duplicate names and leaves the original book unchanged; WithoutContact removes only the first case-insensitive match and returns null when absent - this is how psst sms resolves recipients, so a wrong match texts the wrong person | 865fde2 |
| M.PSST-T3 | 2026-10-14 | chore | wont-do | NUnit tests for ContactStore (Contacts/ContactStore.cs): TryLoad returns Empty with no Error for a missing file, Empty plus an Error naming the path for malformed JSON, and reads camelCase/case-insensitive fields with defaultVia as lowercase email; Save creates the folder, round-trips contacts, omits null defaultVia, and replaces an existing file via the .tmp swap without leaving the .tmp behind - use the VaultRoamingRoot override (as PsstConfigurationSourcesTests does) to point at a temp dir so the user's real contacts.json is never touched | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T4 | 2026-10-14 | chore | wont-do | NUnit tests for CarrierGateways (Sms/CarrierGateways.cs): NormalizeTo10Digits accepts E.164, 1-prefixed 11-digit, 10-digit and punctuated/spaced forms, rejects null/blank, any letters (ext, x4), 9/12-digit and 11-digit not starting with 1; BuildFanout yields digits@domain for every UnitedStatesDomains entry in order or null for a bad number; Combine dedupes case-insensitively, trims, skips blanks, keeps explicit-first order and returns null when both sides are empty - this decides who actually receives every SMS | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T5 | 2026-10-14 | chore | wont-do | NUnit tests for PsstViaResolver (PsstVia.cs): Resolve precedence PSST_VIA env value over contact default over the Email project default, unparseable or whitespace values fall through rather than erroring, explicit envVarValue parameter used instead of the real environment; TryParse is case-insensitive and trims; Format returns lowercase email - guards the transport-selection chain the CLI and contacts.json defaultVia depend on | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T6 | 2026-10-14 | chore | wont-do | NUnit tests for PsstCli sms argument parsing (PsstCli.ParseSmsFlags, NextMinuteBoundary, NextAvailableContactName; make them internal for the test project): --repeat rejects missing/zero/negative/non-numeric, --interval/--every reject missing/zero/garbage durations, --repeat over 1 without an interval fails, flags work in any position, --schedule/--start is stripped from ArgsWithoutSchedule while everything else is kept in order, an interval without a schedule implies next-minute scheduling except when PSST_FROM_SCHEDULE=1, NextMinuteBoundary adds a minute cushion within 5s of the boundary, and contact-name collisions auto-suffix ryan2, ryan3 case-insensitively - a parsing slip here can flood a phone with messages or recurse scheduling forever | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T7 | 2026-10-14 | chore | wont-do | NUnit tests for ScheduledTaskLister parsing and safety (Scheduling/ScheduledTaskLister.cs; expose ParseCsvLine and TryReadSidecar as internal): ParseCsvLine handles quoted fields, doubled quotes, embedded commas and empty fields; TryReadSidecar returns null for missing or malformed JSON, defaults repeat to 1 and interval to 0 when absent, and parses fireTime ISO round-trip back to local time; Cancel refuses blank names and any task outside the MindAttic\Psst\MindAttic.Psst. prefix (with or without leading backslash) without invoking schtasks - Cancel must never delete tasks psst did not create | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T8 | 2026-10-14 | chore | wont-do | NUnit tests for ScheduledTaskRegistrar launcher and sidecar output (Scheduling/ScheduledTaskRegistrar.cs): RegisterAsync rejects empty exe path, missing exe and non-future fire time before writing anything; the generated .cmd contains chcp 65001, set PSST_FROM_SCHEDULE=1 before the psst invocation, preserves the exit code, and self-deletes the task and sidecar; the sidecar JSON carries id, taskName, ISO fireTime, recipient, message, repeat, intervalSeconds and is readable by ScheduledTaskLister - needs a seam to redirect ScheduledDirectory (currently hard-wired to LOCALAPPDATA) and to skip the real schtasks call; the PSST_FROM_SCHEDULE line is what stops scheduled drips from re-scheduling forever | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T9 | 2026-10-14 | chore | wont-do | NUnit tests for EmailSmsClient failure paths (Sms/EmailSmsClient.cs): a recipient string that is blank or only commas returns a failed SmsResult without connecting; an unreachable SMTP host (closed localhost port) returns a failed SmsResult with the error message rather than throwing, and the next SendAsync retries the connection; a pre-cancelled token throws OperationCanceledException instead of being reported as a failure; DisposeAsync is safe to call twice - optionally use a local fake SMTP server to cover partial success (sent to N/M with failed list) and the single-parse malformed From error - the notifier fallback logic relies on this client reporting failures instead of crashing | portfolio reset: audit-generated test coverage, out of scope (docs/RELEASE.md) |
| M.PSST-T10 | 2026-10-15 | chore | closed | Remove duplicate command copies (/deploy, /quickload, /quicksave) now centralized at the user level (~/.claude/commands) | M.FLOW-T14 |
| M.PSST-T11 | 2026-10-16 | chore | closed | install.ps1 adds this repo's 8 .prose/commands stubs for the shared global commands, so any LLM client finds them | mindattic-agent-standard/install.ps1 run 2026-10-16 |
| M.PSST-T12 | 2026-10-16 | chore | closed | Tests run on NUnit (the MindAttic-wide rule) instead of xUnit: same tests, same count, each test class getting a fresh instance per test as before | 46f291f (121 tests, NUnit) |
| M.PSST-T13 | 2026-10-16 | chore | closed | Bug hunt: run an exhaustive /bughunt over the whole repo and fix every real bug found (each fix under its own fix ticket), then hunt again; close this only when a full pass finds nothing | 9843c80b6b1012496a04b50f5202e58788f33ebc |
| M.PSST-T14 | 2026-10-16 | chore | wont-do | Run the full unit test suite and fix every failure (each under its own fix ticket) until it passes; put the passing run in --ref. No test project: close this wont-do saying so | portfolio reset: tests run only on owner request; generic loop |
| M.PSST-T15 | 2026-10-16 | chore | wont-do | Clean up code and docs: remove dead code, stale comments and outdated or duplicated docs, and simplify where behaviour doesn't change (/simplify); tests stay green | portfolio reset: generic cleanup sweep |
| M.PSST-T16 | 2026-10-16 | docs | open | Bring docs/overview.md up to date with the code as it is now (what it is, setup, usage, commands, current state) | user request 2026-10-16: approved repo sweep |
| M.PSST-T17 | 2026-10-16 | feature | closed | Log to MindAttic.Log (3.0.0): every app/CLI entry point writes to the standalone MindAttic.Log.db Vault assigns this app (VaultPaths.LoggingDbPath, MindAttic.Vault 6.0.0) through Serilog's WriteToMindAtticLog, tagged with its Component; log startup, user actions that change data, failures and unhandled exceptions (UI thread, AppDomain, unobserved tasks); tests point the log at a temp file. Pattern: MindAttic.Workflow WorkflowLog (M.FLOW-T92), MindAttic.Orchestrator OrchestratorLog | 456afbb2ed5c49e21b77cb14f2465408c1c390e0 |
| M.PSST-T18 | 2026-10-16 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T19 | 2026-10-18 | chore | wont-do | Move per-reminder task registration (Cli/Scheduling ScheduledTaskRegistrar/Lister) onto WatchDog's API, or record Psst's exemption, per the WatchDog decision (job now in MindAttic.WatchDog M.WD-T10) | replaced by M.PSST-T20 |
| M.PSST-T20 | 2026-10-18 | feature | closed | Schedule and cancel reminders through WatchDog's job API (M.WD-T12) instead of calling schtasks directly: ScheduledTaskRegistrar/ScheduledTaskLister call watchdog job add/cancel/list --owner Psst; on first run, re-create existing reminder tasks through WatchDog and remove the old ones. Supersedes M.PSST-T19 | MindAttic.Psst.Tests/Cli/WatchDogSchedulingTests.cs (0a97300) |
| M.PSST-T21 | 2026-10-19 | chore | wont-do | Convert tracked source files to LF line endings via .gitattributes, per HOUSE-LAW-13 (low priority) | — |
| M.PSST-T22 | 2026-10-20 | docs | closed | Publish MindAttic.Psst docs to GitHub Pages via the shared Agency DocFX pipeline: run adopt-docs-site.ps1 (README.md as home page, docs/*.md as articles, API reference only where the code builds in CI), enable Pages with build_type=workflow, set the repo homepage URL, retire tools/build-readme.ps1 and README.htm, confirm the docs Actions run is green and https://mindattic.github.io/MindAttic.Psst/ returns 200. Depends on MAT-T8. | — |
| M.PSST-T23 | 2026-10-22 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T24 | 2026-10-24 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T25 | 2026-10-26 | feature | closed | Psst schedules for any future date and time (days to years ahead) through MindAttic.Scheduler: 'psst sms --schedule' accepts a full date/time (yyyy-MM-dd, yyyy-MM-ddTHH:mm, or a relative like +30d) not just the next time of day, and a new 'psst remind --at <when> [--name <id>] <message...>' notifies the default recipient then; a named reminder is replaced when scheduled again and can be cancelled ('psst scheduled cancel <id>') | 4960f2f |
| M.PSST-T26 | 2026-10-27 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T27 | 2026-10-31 | feature | closed | LAMP: move MindAttic.Psst's app-level settings and keys to MindAttic.Vault.Desktop (manifest, LoadOrSeed, shared named keys, cog opens Vault) | 034b068 full suite 171/171; editing via M.VALT-T62 |
| M.PSST-T28 | 2026-10-31 | fix | closed | psst ping's Sources list names the Vault file as <LLM\|Brokers>\providers.json, not the Notifications\providers.json Psst actually reads, and never says whether it was found (found in the LAMP bug hunt) | e535996 PsstCliTests.PingSourceLines_NameVaultNotificationsProvidersJson_AndMarkItFound |
| M.PSST-T29 | 2026-10-31 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T30 | 2026-11-01 | fix | wont-do | Email-to-SMS Gmail SMTP auth rejected: 'Username and Password not accepted' (BadCredentials) sending via ryandebraal@gmail.com | credential-rotated-2026-11-18 |
| M.PSST-T31 | 2026-11-02 | docs | closed | Adopt MindAttic.Agency docs-site pipeline, publish README to GitHub Pages (HOUSE-LAW-14) | — |
| M.PSST-T32 | 2026-11-02 | fix | closed | Bughunt sweep, two passes: find and fix real bugs across tracked source (user request 2026-11-02) | — |
| M.PSST-T33 | 2026-11-02 | fix | closed | Command pointer in .agent/commands said a literal $source instead of its legacy path (install.ps1 escaping bug fixed in MAT-T84); point it at the real source, or the global command when the project copy is gone | — |
| M.PSST-T34 | 2026-11-02 | fix | closed | README.htm was stale against README.md and had a mangled docs/USER_STORIES.md link (engine bug fixed in MAT-T84); regenerate it | — |
| M.PSST-T35 | 2026-11-02 | fix | closed | Fix the open items the 2026-11-02 bughunt left for decision (ResolveExecutable checks current folder first) | — |
| M.PSST-T36 | 2026-11-03 | chore | closed | Redeploy so the 2026-11-03 bughunt fixes (M.PSST-T32, M.PSST-T34, M.PSST-T35) go live | 0218a79 |
| M.PSST-T37 | 2026-11-03 | fix | closed | Pin System.Security.Cryptography.Pkcs to patched 10.0.14 (MailKit pulls vulnerable 10.0.0: NU1902/NU1903) | — |
| M.PSST-T38 | 2026-11-10 | chore | closed | Crash recovery: commit the command-catalog sync (.agent/commands/*.md) and regenerated docs/USER_STORIES.md left uncommitted by the session crash | — |
| M.PSST-T39 | 2026-11-10 | chore | closed | Adopt the shared docs-site pipeline: turn on GitHub Pages | — |
| M.PSST-T40 | 2026-11-17 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T41 | 2026-11-18 | feature | closed | Psst overhaul: announce to the owner (SMS and email) through a Scheduler job that runs when the time comes, including a condition such as every open CLI being done; fix what is broken on the way | de62c5b |
| M.PSST-T42 | 2026-11-18 | chore | closed | Vault: store the owner's new Gmail app password for Psst's mail login (the old one was refused with 5.7.8) | — |
| M.PSST-T43 | 2026-11-18 | docs | closed | Update USER_STORIES.md | — |
| M.PSST-T44 | 2026-11-24 | fix | wont-do | Hunt the whole repo for real bugs with no time limit and fix every confirmed one | portfolio reset: generic bughunt sweep |
| M.PSST-T45 | 2026-11-26 | fix | closed | watch-tick cancels a watch for good when its file is only briefly unreadable (sharing violation) | 8da1100 |
| M.PSST-T46 | 2026-11-26 | fix | closed | A contacts.json entry missing name or phone crashes contacts/sms with a NullReferenceException | 2cbeed4 |
| M.PSST-T47 | 2026-11-26 | fix | closed | psst when: a null SmsResult.Detail (declared nullable) crashes the watch loop before it saves state | b3ef4f6 |
| M.PSST-T48 | 2026-11-26 | fix | closed | EmailSmsClient.SubjectFor can cut a surrogate pair in half when shortening the subject | b3ef4f6 |
| M.PSST-T49 | 2026-11-26 | fix | closed | Scheduled launcher .cmd: a message with an embedded quote then & \| < > ran the rest as a separate command | 9843c80b6b1012496a04b50f5202e58788f33ebc |
| M.PSST-T50 | 2026-11-26 | feature | closed | MindAttic.Psst: adopt (or confirm) the shared run menu over deploy-lib.ps1, run Redeploy, and confirm its exe lands and starts at R:\MindAttic\Apps\MindAttic.Psst\Debug and \Release; repoint anything in the repo still naming an old deploy path. Outcome: both builds exist under R: and launch | already done: 0fa09d1; R:\MindAttic\Apps\MindAttic.Psst\{Debug,Release}\psst.exe present |
| M.PSST-T51 | 2026-11-27 | feature | open | Every notification reaches the owner (text, email and sound), every send is traceable, and the docs describe Psst as it is | — |
| M.PSST-T52 | 2026-11-27 | feature | wont-do | Texts reach the owner's phone through email-to-SMS, with the login resolved from the Vault | children done |
| M.PSST-T53 | 2026-11-27 | feature | closed | Every send is traceable in the family log (MindAttic.Log owns logging) | children done |
| M.PSST-T54 | 2026-11-27 | feature | wont-do | README and BIBLE describe Psst as it is today. | MAT-T462: bucket epic dissolved; children moved to M.PSST-T69 under M.PSST-T51 |
| M.PSST-T55 | 2026-11-27 | feature | wont-do | docs/overview.md matches the commands and setup. | MAT-T462: docs bucket; M.PSST-T16 moved to M.PSST-T69 |
| M.PSST-T56 | 2026-11-27 | feature | wont-do | docs/BIBLE.md matches the architecture. | MAT-T462: docs bucket; M.PSST-T57 moved to M.PSST-T69 |
| M.PSST-T57 | 2026-11-27 | docs | open | docs/BIBLE.md states current truth: the scheduling box says MindAttic.Scheduler (not watchdog job), psst when/remind/ping and email-to-mailbox are in the promise and architecture, R: install via run.ps1; keep it 60-150 lines and invent nothing. | — |
| M.PSST-T58 | 2026-11-29 | feature | closed | Replace the README-rendered GitHub Page with a marketing brochure (.github/brochure.json, shared Agency generator, MAT-T356) | 74a2c01,5235732 |
| M.PSST-T59 | 2026-11-29 | chore | closed | README.md becomes the standard short pointer to the repo's MindAttic docs wiki page; its full content moves to docs/overview.md, the wiki front page (MAT-T355) | — |
| M.PSST-T60 | 2026-11-30 | feature | closed | psst wraps a command or sends on demand: a sound at the desk and an SMS or email | built |
| M.PSST-T61 | 2026-11-30 | feature | closed | psst -- <command> announces status and duration when the command ends | built |
| M.PSST-T62 | 2026-11-30 | feature | closed | psst -- <command> runs it, then plays a sound and sends what ran, OK/FAIL (with NTSTATUS labels) and how long it took | built: PsstCli WrapAsync, BIBLE M.PSST-2 |
| M.PSST-T63 | 2026-11-30 | feature | closed | psst sms <contact> text sends one Email-to-SMS (carrier fan-out) or email, with exactly one transport per send | built: EmailSmsClient, CarrierGateways, BIBLE M.PSST-LAW-4 |
| M.PSST-T64 | 2026-11-30 | feature | closed | Contacts in contacts.json resolve by name or phone; a malformed entry is skipped, not a crash | built: ContactBook; M.PSST-T46 |
| M.PSST-T65 | 2026-11-30 | feature | closed | Deferred, repeated and event-driven sends run as MindAttic.Scheduler jobs | built |
| M.PSST-T66 | 2026-11-30 | feature | closed | Scheduler-backed reminders, repeats and when-event watches | built |
| M.PSST-T67 | 2026-11-30 | feature | closed | Settings and keys in the Vault; installed on R: by the shared run menu | built |
| M.PSST-T68 | 2026-11-30 | feature | closed | LAMP settings and the shared run menu | built |
| M.PSST-T69 | 2026-11-30 | feature | open | MS-77 closes: the overview and BIBLE describe Psst as it is, and the owner receives a text and an email from it | — |
| M.PSST-T70 | 2026-12-01 | feature | closed | Psst plays its embedded uh-oh clip (MP3 through NAudio, falling back to WAV through SoundPlayer) with each notification; psst sound plays it alone | 51636b7 889f8fe |
| M.PSST-T71 | 2026-12-01 | feature | closed | psst sms --repeat N --every D detaches into a scheduled job and --schedule <time of day> sends later; psst scheduled lists, cancels and clears deferred sends | e8f3859 141f5d7 17d1903 |
| M.PSST-T72 | 2026-12-01 | feature | closed | The SMTP login and recipients come from Vault's Notifications credentials, read in order (Vault files, ./appsettings.json, Psst settings.json, environment), and psst ping shows each source and tests the login | 9fad539 d215866 034b068 e535996 |
| M.PSST-T73 | 2026-12-01 | feature | closed | Built membrane (core epic E1, naming E1, E2 and E3): one solution of library, CLI and tests; Program.cs hands every command to PsstCli.RunAsync; CI builds and tests on windows-latest | 51636b7 d215866 46f291f |
| M.PSST-T74 | 2026-12-01 | chore | closed | Codex doctor and digest (tools/codex.ps1), the SessionStart hook injecting BIBLE.digest (.claude/hooks/inject-digest.ps1, .claude/settings.json) and the ASCII check of the hook scripts (RepoScriptsTests) | d1b4d89 0fcbc3e |
| M.PSST-T75 | 2026-12-01 | chore | closed | Remove PsstVia, PsstViaResolver and PSST_VIA, Contact.DefaultVia, the ContactStore enum converter, the client loop and FirstSuccess fallback in PsstNotifier, and their tests: one transport remains since Twilio was dropped (f5bf41d) | 58422aa595affbd0ad1c33cfbf1985b85bf8837c |
| M.PSST-T76 | 2026-12-01 | chore | closed | Abstract and rebuild PsstCli: the 1,161-line class holds dispatch and config (:85-138), wrap (:141-217), remind (:233-276), ping (:284-375), contacts (:391-522), sms (:571-869) and scheduled (:880-1003); each command gets its own handler seated under its feature, RunAsync and BuildConfiguration stay with the membrane M.PSST-T73, and PsstCliTests splits the same way | 312579cd5197551ad81e58e56954da29e6695c20 |
| M.PSST-T77 | 2026-12-01 | chore | closed | Remove the Parse wrappers used only by tests (DurationParser.cs:96, TimeOfDayParser.cs:119, ScheduleTimeParser.cs:57); tests call TryParse | 6f8a5bc02570e4171d984e3606adc670fb341a7c |
| M.PSST-T78 | 2026-12-01 | chore | closed | Remove LegacyTaskMigration, its call on every command (PsstCli.cs:79-81) and its tests: a one-time move of 2026-10-18 that still runs on every psst | 4ee6217a80008f6f11eae00c06b8c08664792ff3 |
| M.PSST-T79 | 2026-12-01 | chore | closed | Remove privacy.htm and terms.htm (A2P 10DLC pages for the Twilio campaign, 22f6a9e) and their mention in docs/overview.md; terms.htm promises STOP and HELP handling email-to-SMS does not do | 459b9570f03eb7e5b7ef1154a8ae8ad651f02ee7 |
| M.PSST-T80 | 2026-12-01 | fix | closed | SchedulerClient finds scheduler.ps1 only through MINDATTIC_SCHEDULER, a MindAttic.Scheduler folder above psst, or PATH (SchedulerClient.cs:141-166); from R:\MindAttic\Apps\MindAttic.Psst\Release none exists, so remind, when, sms --schedule and scheduled fail from the M.PSST-T50 install; Tools.WorkspaceRoot (TriggerCatalog.cs:498-503) has the same anchor | 65f87f576b82061f9946c1d3aa1b9a814610fb49 |
| M.PSST-T81 | 2026-12-01 | fix | closed | TriggerCatalog defaults AppsRoot to C:\Apps (TriggerCatalog.cs:334) and falls back to C:\Apps\MindAttic.Orchestrator\Cli\orchestrator.exe (:284, also :137); repoint at R:\MindAttic\Apps | 452e493b8af40f32515e1886e73f54ab4534d989 |
| M.PSST-T82 | 2026-12-01 | fix | closed | M.PSST-T64 says a malformed contact is skipped, but ContactStore throws out the whole book (ContactStore.cs:80-82) and sms then fails every name (PsstCli.cs:593-596) | 6580e4efb555a62bb08f477aac596d3ee450e9b9 |
| M.PSST-T83 | 2026-12-01 | fix | closed | BuildConfiguration reads ./appsettings.json from the current folder (PsstCli.cs:129), so psst -- <cmd> run inside another project pulls that project's settings into Psst | 14af312a558b7fcf1109018c51f23f202afa448d |
| M.PSST-T84 | 2026-12-01 | fix | open | M.PSST-T27 claims Psst's settings and keys moved to Vault.Desktop (a settings manifest, LoadOrSeed, shared named keys, a cog opening Vault); none of it exists in the code | — |
| M.PSST-T85 | 2026-12-01 | feature | open | Membrane of E4: a text reaching the phone (F4.1, the Vault login accepted) and the send traced in MindAttic.Log (F4.2) meet in one send: psst sms owner x arrives and its send, transport and result appear as one entry in the family log | — |
| M.PSST-T86 | 2026-12-01 | feature | open | Membrane of F4.3: the overview (M.PSST-T16) and the BIBLE (M.PSST-T57) meet on the same facts as the running tool: every command, the Scheduler, the Vault sources and the R: install named in both agree with psst usage and psst ping output | — |
| M.PSST-T87 | 2026-12-01 | fix | closed | Psst's own settings (emailTo) are a [SettingsApp] edited in Vault.Desktop, with a manifest written on deploy, and a change there reaches psst ping | 303c5cb9bedd4888ba4388760b330df09feb2fbe |
| M.PSST-T88 | 2026-12-01 | fix | open | Psst's settings manifest declares the Notifications credentials it reads, once MindAttic.Vault can declare a credential group (M.VALT-T242) | — |
| M.PSST-T89 | 2026-12-03 | chore | closed | Commit the regenerated docs/USER_STORIES.md before the workspace reset (MAT-T541) | e20a1db |
| M.PSST-T90 | 2026-12-03 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| M.PSST-T91 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.PSST-T92 | 2026-12-03 | fix | closed | Use the Release folder: one flat Release deploy, no C:\Apps or Debug/Release paths (MAT-T550) | 91e0a18 |
| M.PSST-T93 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.PSST-T94 | 2026-12-04 | feature | open | MS-77 check #2 (exists) fails: R:\MindAttic\Apps\MindAttic.Psst\Release\psst.exe exists | — |
| M.PSST-T95 | 2026-12-09 | feature | open | Psst's CLI builds a non-Windows binary named psst under bin\<config>\net10.0, so the Orchestrator's GatewayTokenReminders finds it on Linux and macOS (asked by M.ORCH-T3970) | — |
| M.PSST-T96 | 2026-12-09 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| M.PSST-T97 | 2026-12-13 | chore | open | MindAttic.Orchestrator is now MindAttic.Helm (M.ORCH-T4930/T4935): TriggerCatalog's Orchestrator app, exe and CLI names become MindAttic.Helm / helm, keeping the old names as aliases while nodes switch over | — |
| M.PSST-T98 | 2026-12-17 | feature | closed | App icon in assets (icon.ico, icon.png, icon-1024.png), drawn by MindAttic.Agency shared/make-app-icon.ps1; part of MAT-T703 | db5535b |
| M.PSST-T99 | 2026-12-17 | feature | closed | The app's exe carries its own icon (ApplicationIcon on its assets icon), so the taskbar, window and MindAttic Apps shortcut stop showing the stock icon; part of MAT-T703 | 109ba9e |
