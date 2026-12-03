---
layer: release
status: living
---
# MindAttic.Psst — Release charter

> The one finish line this repo is working toward. Every open ticket in this repo sits under one of the epics
> below, and every epic is part of the milestone. Work that does not fit is out of scope until this milestone is
> reached (owner, 2026-11-27, MAT-T319).

## 1. What this is
A Windows notifier (library + `psst` CLI) that plays a sound and sends an Email-to-SMS (or email) message when a
wrapped command finishes, at a time, on a repeat, or when an event happens — for the owner and the agents
working for them.

## 2. The milestone: Psst delivers {#milestone}
- **Milestone:** MS-77, "Every psst notification actually arrives, and the tool is logged and documented"
- **Published means:** internal tool, installed at `<Release folder>\MindAttic.Psst\psst.exe`
  (`R:\Apps\MindAttic.Psst` here) by `run.ps1` Redeploy (`/release`).
- **The natural stopping point:** the feature set (wrap, sms, remind, when-events, schedules through
  MindAttic.Scheduler) is already built. What is missing is that the shared Gmail SMTP login is rejected, so
  nothing arrives. Done means delivery works and is checkable, the CLI logs to the family log, and the README and
  BIBLE describe the tool as it is. Then Psst is finished.

## 3. Done when (acceptance checks)
1. build — `MindAttic.Psst.slnx` builds clean on main.
2. exists — `<Release folder>\MindAttic.Psst\psst.exe`.
3. signoff — `psst ping` reports the mail login OK and `psst sms <owner> "test"` arrives on the owner's phone.

## 4. Epics, in priority order
| Priority | Epic (ticket) | What it delivers | Features |
|---|---|---|---|
| 900 | M.PSST-T51 Every notification arrives | Texts, email and sound arrive, every send traceable, docs current | M.PSST-T52 Texts reach the phone (990), M.PSST-T53 Every send traceable (980), M.PSST-T69 Polish and release Psst (970) |

## 5. Out of scope (not before this milestone)
- New transports (Twilio, push, chat) — BIBLE LAW-4: one transport per send; Email-to-SMS and email suffice.
- New NUnit coverage for ContactStore, CarrierGateways, PsstViaResolver, CLI parsing, task lister/registrar and
  EmailSmsClient failure paths (M.PSST-T3..T9) — audit-generated; 121+ tests already cover the CLI, scheduling,
  watches and parsers.
- Generic cleanup / bughunt / "run the whole suite" sweeps (M.PSST-T14, T15, T44).

## 6. Current verified state
- Run menu; Debug and Release `psst.exe` present on R: (0fa09d1, MAT-T304).
- `psst when` event announcements through repeating Scheduler jobs, email-to-mailbox, `psst ping` (de62c5b,
  M.PSST-T41); bughunt fixes M.PSST-T45..T49.
- Schedules and reminders through MindAttic.Scheduler (4960f2f, M.PSST-T25).

## 7. Decision record
- 2026-11-27 — charter drafted from README/BIBLE/code/tickets; Legion vote: Approve, 6 of 9 voters answered (3 providers had no API key), all 6 Approve, plurality quorum reached; no dissent.
- Triage: 14 open → done 1 (T50), duplicate 0, wont-do 10 (T3–T9, T14, T15, T44), kept 3 (T16, T17, T30), new tasks 1 (M.PSST-T57 BIBLE refresh).
- 2026-11-30 — MAT-T360 consolidation (MAT-T394): 10 open → done 0, superseded 0, wont-do 0, kept 10; M.PSST-T16 and T55 now target docs/overview.md. Spec: built 7, active 4, next milestones 0 — MS-77 is the finished product. Permanent rejections moved to docs/SPEC.md §2.2.
- 2026-11-30 — MAT-T462 source-to-sea pass: bucket epic M.PSST-T54 dissolved; its docs tasks moved under polish-and-release M.PSST-T69 in M.PSST-T51 (MAT-T465).
