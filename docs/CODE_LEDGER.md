# Code ledger: MindAttic.Psst

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger MindAttic.Psst`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 42 of 42 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `.claude/hooks/inject-digest.ps1` | M.PSST-T74 | assigned | repo tooling; a drifted copy with no owner script (R35, reported) |
| `.claude/settings.json` | M.PSST-T74 | assigned |  |
| `.editorconfig` | M.PSST-T73 | assigned | build |
| `.github/brochure.json` | M.PSST-T68 | assigned | vendor |
| `.github/workflows/ci.yml` | M.PSST-T73 | assigned | build |
| `.github/workflows/docs.yml` | M.PSST-T68 | assigned | vendor: Agency brochure workflow (M.PSST-T58 parented only in MAT-T356, R73) |
| `MindAttic.Psst.Cli/MindAttic.Psst.Cli.csproj` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst.Cli/Program.cs` | M.PSST-T73 | assigned | built membrane: the CLI entry joining all three epics |
| `MindAttic.Psst.Cli/PsstCli.cs` | M.PSST-T76 | assigned | debt: every command in one class |
| `MindAttic.Psst.Cli/PsstCli.When.cs` | M.PSST-T41 | assigned | credit stood |
| `MindAttic.Psst.Cli/Scheduling/LegacyTaskMigration.cs` | M.PSST-T78 | assigned | removal |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskLister.cs` | M.PSST-T66 | assigned | serves stories all under F2.1 |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskRegistrar.cs` | M.PSST-T66 | assigned | serves stories all under F2.1 |
| `MindAttic.Psst.Cli/Scheduling/SchedulerClient.cs` | M.PSST-T66 | assigned | R: lookup fixed by M.PSST-T80 |
| `MindAttic.Psst.Cli/Triggers/` | M.PSST-T41 | assigned | credit stood; C:\Apps defaults fixed by M.PSST-T81 |
| `MindAttic.Psst.slnx` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst.Tests/Cli/PsstCliTests.cs` | M.PSST-T76 | assigned | split with its subject |
| `MindAttic.Psst.Tests/Cli/ScheduledTaskRegistrarTests.cs` | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Tests/Cli/SchedulerSchedulingTests.cs` | M.PSST-T66 | assigned | its Migrate tests go with M.PSST-T78 |
| `MindAttic.Psst.Tests/Cli/WatchTests.cs` | M.PSST-T41 | assigned | credit stood (one inbox-subject test belongs to M.PSST-T63) |
| `MindAttic.Psst.Tests/Configuration/` | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Contacts/ContactTests.cs` | M.PSST-T64 | assigned | M.PSST-T2 describes it but is unparented |
| `MindAttic.Psst.Tests/FixtureLifeCycle.cs` | M.PSST-T73 | assigned | test infrastructure (M.PSST-T12 unparented) |
| `MindAttic.Psst.Tests/MindAttic.Psst.Tests.csproj` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst.Tests/NotifyResultTests.cs` | M.PSST-T75 | assigned | tests FirstSuccess, which the debt removes |
| `MindAttic.Psst.Tests/PsstNotifierTests.cs` | M.PSST-T75 | assigned | send tests plus the fallback-chain tests (:69-114) the debt removes |
| `MindAttic.Psst.Tests/RepoScriptsTests.cs` | M.PSST-T74 | assigned |  |
| `MindAttic.Psst.Tests/Time/DurationParserTests.cs` | M.PSST-T71 | assigned |  |
| `MindAttic.Psst.Tests/Time/ScheduleTimeParserTests.cs` | M.PSST-T25 | assigned | credit stood |
| `MindAttic.Psst.Tests/Time/TimeOfDayParserTests.cs` | M.PSST-T71 | assigned |  |
| `MindAttic.Psst/Configuration/PsstConfiguration.cs` | M.PSST-T72 | assigned | history credit to M.PSST-T41 wrong |
| `MindAttic.Psst/Configuration/PsstConfigurationSources.cs` | M.PSST-T72 | assigned |  |
| `MindAttic.Psst/Contacts/Contact.cs` | M.PSST-T64 | assigned | contacts by name; DefaultVia goes with M.PSST-T75 |
| `MindAttic.Psst/Contacts/ContactStore.cs` | M.PSST-T64 | assigned | the story's claim of skipping a bad entry does not hold: fix M.PSST-T82 |
| `MindAttic.Psst/MindAttic.Psst.csproj` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst/Properties/AssemblyInfo.cs` | M.PSST-T73 | assigned | build: InternalsVisibleTo |
| `MindAttic.Psst/PsstNotifier.cs` | M.PSST-T75 | assigned | debt: wrap and send (M.PSST-T61) plus the dead fallback chain; history credit to M.PSST-T41 wrong |
| `MindAttic.Psst/PsstVia.cs` | M.PSST-T75 | assigned | dead: one transport since f5bf41d |
| `MindAttic.Psst/Sms/CarrierGateways.cs` | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sms/EmailSmsClient.cs` | M.PSST-T63 | assigned | the SMTP transport; history credit to M.PSST-T41 wrong |
| `MindAttic.Psst/Sms/ISmsClient.cs` | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sound/PsstSoundPlayer.cs` | M.PSST-T70 | assigned |  |
| `MindAttic.Psst/Time/DurationParser.cs` | M.PSST-T77 | assigned | debt: a test-only Parse; the behaviour is M.PSST-T71 |
| `MindAttic.Psst/Time/ScheduleTimeParser.cs` | M.PSST-T77 | assigned | debt: a test-only Parse; the behaviour is M.PSST-T25 (credit stood) |
| `MindAttic.Psst/Time/TimeOfDayParser.cs` | M.PSST-T77 | assigned | debt: a test-only Parse; the behaviour is M.PSST-T71 |
| `NuGet.config` | M.PSST-T73 | assigned | build |
| `privacy.htm` | M.PSST-T79 | assigned | dead SMS-program page |
| `run.bat` | M.PSST-T50 | assigned | vendor: written by the Agency run menu |
| `run.ps1` | M.PSST-T50 | assigned | the story names it; Agency template copy |
| `terms.htm` | M.PSST-T79 | assigned | dead SMS-program page |
| `tools/codex.ps1` | M.PSST-T74 | assigned | repo tooling; a drifted copy with no owner script (R35, reported) |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `.claude/hooks/inject-digest.ps1` | accounted | M.PSST-T74 | assigned |  |
| `MindAttic.Psst.Cli/Program.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst.Cli/PsstCli.cs` | accounted | M.PSST-T76 | assigned |  |
| `MindAttic.Psst.Cli/PsstCli.When.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Scheduling/LegacyTaskMigration.cs` | accounted | M.PSST-T78 | assigned |  |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskLister.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskRegistrar.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Scheduling/SchedulerClient.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Triggers/TriggerCatalog.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Triggers/Watch.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Tests/Cli/PsstCliTests.cs` | accounted | M.PSST-T76 | assigned |  |
| `MindAttic.Psst.Tests/Cli/ScheduledTaskRegistrarTests.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Tests/Cli/SchedulerSchedulingTests.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Tests/Cli/WatchTests.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Tests/Configuration/PsstConfigurationSourcesTests.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Configuration/PsstConfigurationTests.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Contacts/ContactTests.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst.Tests/FixtureLifeCycle.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst.Tests/NotifyResultTests.cs` | accounted | M.PSST-T75 | assigned |  |
| `MindAttic.Psst.Tests/PsstNotifierTests.cs` | accounted | M.PSST-T75 | assigned |  |
| `MindAttic.Psst.Tests/RepoScriptsTests.cs` | accounted | M.PSST-T74 | assigned |  |
| `MindAttic.Psst.Tests/Time/DurationParserTests.cs` | accounted | M.PSST-T71 | assigned |  |
| `MindAttic.Psst.Tests/Time/ScheduleTimeParserTests.cs` | accounted | M.PSST-T25 | assigned |  |
| `MindAttic.Psst.Tests/Time/TimeOfDayParserTests.cs` | accounted | M.PSST-T71 | assigned |  |
| `MindAttic.Psst/Configuration/PsstConfiguration.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst/Configuration/PsstConfigurationSources.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst/Contacts/Contact.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst/Contacts/ContactStore.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst/Properties/AssemblyInfo.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst/PsstNotifier.cs` | accounted | M.PSST-T75 | assigned |  |
| `MindAttic.Psst/PsstVia.cs` | accounted | M.PSST-T75 | assigned |  |
| `MindAttic.Psst/Sms/CarrierGateways.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sms/EmailSmsClient.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sms/ISmsClient.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sound/PsstSoundPlayer.cs` | accounted | M.PSST-T70 | assigned |  |
| `MindAttic.Psst/Time/DurationParser.cs` | accounted | M.PSST-T77 | assigned |  |
| `MindAttic.Psst/Time/ScheduleTimeParser.cs` | accounted | M.PSST-T77 | assigned |  |
| `MindAttic.Psst/Time/TimeOfDayParser.cs` | accounted | M.PSST-T77 | assigned |  |
| `privacy.htm` | accounted | M.PSST-T79 | assigned |  |
| `run.ps1` | accounted | M.PSST-T50 | assigned |  |
| `terms.htm` | accounted | M.PSST-T79 | assigned |  |
| `tools/codex.ps1` | accounted | M.PSST-T74 | assigned |  |
