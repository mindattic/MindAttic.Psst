# Code ledger: MindAttic.Psst

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger MindAttic.Psst`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 55 of 55 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `.claude/hooks/inject-digest.ps1` | M.PSST-T74 | assigned | repo tooling; a drifted copy with no owner script (R35, reported) |
| `.claude/settings.json` | M.PSST-T74 | assigned |  |
| `.editorconfig` | M.PSST-T73 | assigned | build |
| `.github/brochure.json` | M.PSST-T68 | assigned | vendor |
| `.github/workflows/ci.yml` | M.PSST-T73 | assigned | build |
| `.github/workflows/docs.yml` | M.PSST-T68 | assigned | vendor: Agency brochure workflow (M.PSST-T58 parented only in MAT-T356, R73) |
| `MindAttic.Psst.Cli/Commands/Announcer.cs` | M.PSST-T61 | assigned | the announcement wrap, test and watch-tick share (moved by M.PSST-T76) |
| `MindAttic.Psst.Cli/Commands/ContactsCommand.cs` | M.PSST-T64 | assigned | moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/PingCommand.cs` | M.PSST-T72 | assigned | the Sources lines fixed by M.PSST-T28; moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/RemindCommand.cs` | M.PSST-T66 | assigned | moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/ScheduledCommand.cs` | M.PSST-T71 | assigned | moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/SmsCommand.cs` | M.PSST-T63 | assigned | its --repeat/--schedule flags are M.PSST-T71; moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/SoundCommand.cs` | M.PSST-T70 | assigned | moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/TestCommand.cs` | M.PSST-T60 | assigned | send on demand; moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/TriggersCommand.cs` | M.PSST-T41 | assigned | credit stood; moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/WatchTickCommand.cs` | M.PSST-T41 | assigned | credit stood; moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/WhenCommand.cs` | M.PSST-T41 | assigned | credit stood; was PsstCli.When.cs, moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/Commands/WrapCommand.cs` | M.PSST-T62 | assigned | moved by M.PSST-T76 |
| `MindAttic.Psst.Cli/MindAttic.Psst.Cli.csproj` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst.Cli/Program.cs` | M.PSST-T73 | assigned | built membrane: the CLI entry joining all three epics |
| `MindAttic.Psst.Cli/PsstCli.cs` | M.PSST-T73 | assigned | dispatch only after M.PSST-T76: configuration chain, usage, one line per command |
| `MindAttic.Psst.Cli/PsstLog.cs` | M.PSST-T17 | assigned | the MindAttic.Log.db the CLI writes to |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskLister.cs` | M.PSST-T66 | assigned | serves stories all under F2.1 |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskRegistrar.cs` | M.PSST-T66 | assigned | serves stories all under F2.1 |
| `MindAttic.Psst.Cli/Scheduling/SchedulerClient.cs` | M.PSST-T66 | assigned | R: lookup fixed by M.PSST-T80 |
| `MindAttic.Psst.Cli/Triggers/` | M.PSST-T41 | assigned | credit stood; C:\Apps defaults fixed by M.PSST-T81 |
| `MindAttic.Psst.slnx` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst.Tests/Cli/PingCommandTests.cs` | M.PSST-T72 | assigned | split from PsstCliTests by M.PSST-T76 |
| `MindAttic.Psst.Tests/Cli/PsstCliTests.cs` | M.PSST-T73 | assigned | the usage test, after the M.PSST-T76 split |
| `MindAttic.Psst.Tests/Cli/ScheduledTaskRegistrarTests.cs` | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Tests/Cli/SchedulerSchedulingTests.cs` | M.PSST-T66 | assigned | its Migrate tests go with M.PSST-T78 |
| `MindAttic.Psst.Tests/Cli/WatchTests.cs` | M.PSST-T41 | assigned | credit stood (one inbox-subject test belongs to M.PSST-T63) |
| `MindAttic.Psst.Tests/Cli/WrapCommandTests.cs` | M.PSST-T62 | assigned | split from PsstCliTests by M.PSST-T76 |
| `MindAttic.Psst.Tests/Configuration/` | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Contacts/ContactTests.cs` | M.PSST-T64 | assigned | M.PSST-T2 describes it but is unparented |
| `MindAttic.Psst.Tests/FixtureLifeCycle.cs` | M.PSST-T73 | assigned | test infrastructure (M.PSST-T12 unparented) |
| `MindAttic.Psst.Tests/LogFixture.cs` | M.PSST-T17 | assigned | points the log at a temp file |
| `MindAttic.Psst.Tests/MindAttic.Psst.Tests.csproj` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst.Tests/NotifyResultTests.cs` | M.PSST-T61 | assigned | rewritten for one transport by M.PSST-T75 |
| `MindAttic.Psst.Tests/PsstNotifierTests.cs` | M.PSST-T61 | assigned | fallback tests removed by M.PSST-T75 |
| `MindAttic.Psst.Tests/RepoScriptsTests.cs` | M.PSST-T74 | assigned |  |
| `MindAttic.Psst.Tests/Time/DurationParserTests.cs` | M.PSST-T71 | assigned |  |
| `MindAttic.Psst.Tests/Time/ScheduleTimeParserTests.cs` | M.PSST-T25 | assigned | credit stood |
| `MindAttic.Psst.Tests/Time/TimeOfDayParserTests.cs` | M.PSST-T71 | assigned |  |
| `MindAttic.Psst/Configuration/PsstConfiguration.cs` | M.PSST-T72 | assigned | history credit to M.PSST-T41 wrong |
| `MindAttic.Psst/Configuration/PsstConfigurationSources.cs` | M.PSST-T72 | assigned |  |
| `MindAttic.Psst/Contacts/Contact.cs` | M.PSST-T64 | assigned | contacts by name; DefaultVia removed by M.PSST-T75 |
| `MindAttic.Psst/Contacts/ContactStore.cs` | M.PSST-T64 | assigned | the story's claim of skipping a bad entry does not hold: fix M.PSST-T82 |
| `MindAttic.Psst/MindAttic.Psst.csproj` | M.PSST-T73 | assigned | build |
| `MindAttic.Psst/Properties/AssemblyInfo.cs` | M.PSST-T73 | assigned | build: InternalsVisibleTo |
| `MindAttic.Psst/PsstNotifier.cs` | M.PSST-T61 | assigned | wrap and send; the fallback chain removed by M.PSST-T75 |
| `MindAttic.Psst/Sms/CarrierGateways.cs` | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sms/EmailSmsClient.cs` | M.PSST-T63 | assigned | the SMTP transport; history credit to M.PSST-T41 wrong |
| `MindAttic.Psst/Sms/ISmsClient.cs` | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sound/PsstSoundPlayer.cs` | M.PSST-T70 | assigned |  |
| `MindAttic.Psst/Time/DurationParser.cs` | M.PSST-T77 | assigned | debt: a test-only Parse; the behaviour is M.PSST-T71 |
| `MindAttic.Psst/Time/ScheduleTimeParser.cs` | M.PSST-T77 | assigned | debt: a test-only Parse; the behaviour is M.PSST-T25 (credit stood) |
| `MindAttic.Psst/Time/TimeOfDayParser.cs` | M.PSST-T77 | assigned | debt: a test-only Parse; the behaviour is M.PSST-T71 |
| `NuGet.config` | M.PSST-T73 | assigned | build |
| `run.bat` | M.PSST-T50 | assigned | vendor: written by the Agency run menu |
| `run.ps1` | M.PSST-T50 | assigned | the story names it; Agency template copy |
| `tools/codex.ps1` | M.PSST-T74 | assigned | repo tooling; a drifted copy with no owner script (R35, reported) |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `.claude/hooks/inject-digest.ps1` | accounted | M.PSST-T74 | assigned |  |
| `MindAttic.Psst.Cli/Commands/Announcer.cs` | accounted | M.PSST-T61 | assigned |  |
| `MindAttic.Psst.Cli/Commands/ContactsCommand.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst.Cli/Commands/PingCommand.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Cli/Commands/RemindCommand.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Commands/ScheduledCommand.cs` | accounted | M.PSST-T71 | assigned |  |
| `MindAttic.Psst.Cli/Commands/SmsCommand.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst.Cli/Commands/SoundCommand.cs` | accounted | M.PSST-T70 | assigned |  |
| `MindAttic.Psst.Cli/Commands/TestCommand.cs` | accounted | M.PSST-T60 | assigned |  |
| `MindAttic.Psst.Cli/Commands/TriggersCommand.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Commands/WatchTickCommand.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Commands/WhenCommand.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Commands/WrapCommand.cs` | accounted | M.PSST-T62 | assigned |  |
| `MindAttic.Psst.Cli/Program.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst.Cli/PsstCli.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst.Cli/PsstLog.cs` | accounted | M.PSST-T17 | assigned |  |
| `MindAttic.Psst.Cli/PsstSettings.cs` | accounted | M.PSST-T87 | name |  |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskLister.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Scheduling/ScheduledTaskRegistrar.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Scheduling/SchedulerClient.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Cli/Triggers/TriggerCatalog.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Triggers/Watch.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Cli/Workspace.cs` | accounted | M.PSST-T80 | history | M.PSST-T80 |
| `MindAttic.Psst.Tests/Cli/PingCommandTests.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Cli/PsstCliTests.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst.Tests/Cli/ScheduledTaskRegistrarTests.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Tests/Cli/SchedulerSchedulingTests.cs` | accounted | M.PSST-T66 | assigned |  |
| `MindAttic.Psst.Tests/Cli/WatchTests.cs` | accounted | M.PSST-T41 | assigned |  |
| `MindAttic.Psst.Tests/Cli/WrapCommandTests.cs` | accounted | M.PSST-T62 | assigned |  |
| `MindAttic.Psst.Tests/Configuration/PsstConfigurationSourcesTests.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Configuration/PsstConfigurationTests.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst.Tests/Contacts/ContactTests.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst.Tests/FixtureLifeCycle.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst.Tests/LogFixture.cs` | accounted | M.PSST-T17 | assigned |  |
| `MindAttic.Psst.Tests/NotifyResultTests.cs` | accounted | M.PSST-T61 | assigned |  |
| `MindAttic.Psst.Tests/PsstNotifierTests.cs` | accounted | M.PSST-T61 | assigned |  |
| `MindAttic.Psst.Tests/RepoScriptsTests.cs` | accounted | M.PSST-T74 | assigned |  |
| `MindAttic.Psst.Tests/Time/DurationParserTests.cs` | accounted | M.PSST-T71 | assigned |  |
| `MindAttic.Psst.Tests/Time/ScheduleTimeParserTests.cs` | accounted | M.PSST-T25 | assigned |  |
| `MindAttic.Psst.Tests/Time/TimeOfDayParserTests.cs` | accounted | M.PSST-T71 | assigned |  |
| `MindAttic.Psst/Configuration/PsstConfiguration.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst/Configuration/PsstConfigurationSources.cs` | accounted | M.PSST-T72 | assigned |  |
| `MindAttic.Psst/Contacts/Contact.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst/Contacts/ContactStore.cs` | accounted | M.PSST-T64 | assigned |  |
| `MindAttic.Psst/Properties/AssemblyInfo.cs` | accounted | M.PSST-T73 | assigned |  |
| `MindAttic.Psst/PsstNotifier.cs` | accounted | M.PSST-T61 | assigned |  |
| `MindAttic.Psst/Sms/CarrierGateways.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sms/EmailSmsClient.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sms/ISmsClient.cs` | accounted | M.PSST-T63 | assigned |  |
| `MindAttic.Psst/Sound/PsstSoundPlayer.cs` | accounted | M.PSST-T70 | assigned |  |
| `MindAttic.Psst/Time/DurationParser.cs` | accounted | M.PSST-T77 | assigned |  |
| `MindAttic.Psst/Time/ScheduleTimeParser.cs` | accounted | M.PSST-T77 | assigned |  |
| `MindAttic.Psst/Time/TimeOfDayParser.cs` | accounted | M.PSST-T77 | assigned |  |
| `run.ps1` | accounted | M.PSST-T50 | assigned |  |
| `tools/codex.ps1` | accounted | M.PSST-T74 | assigned |  |
