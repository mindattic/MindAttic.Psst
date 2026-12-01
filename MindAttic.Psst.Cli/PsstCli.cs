namespace MindAttic.Psst.Cli;

using System.Text;
using Microsoft.Extensions.Configuration;
using MindAttic.Psst.Cli.Commands;
using MindAttic.Psst.Configuration;
using MindAttic.Vault.Configuration;
using MindAttic.Vault.Paths;

/// <summary>
/// Top-level CLI for the <c>psst</c> tool. Wraps a command line, runs it to
/// completion, then plays the ICQ Psst sound and fires an SMS via the
/// email-to-SMS carrier fanout transport.
///
/// <para>Usage:</para>
/// <code>
///   psst [--silent] -- &lt;command&gt; [args...]
///                                       Run the command, notify on exit.
///   psst [--silent] test [message]      Fire a test notification immediately.
///   psst ping                           Show what's configured + what would fire.
///   psst sound                          Play just the Psst sound (sanity check).
///   psst contacts [list|add|rm]         Manage the contact book.
///   psst sms [flags] &lt;to&gt; &lt;message...&gt;   Send a one-off SMS.
/// </code>
///
/// <para>
/// The <c>sms</c> subcommand also supports repetition and scheduling via
/// <c>--repeat</c>, <c>--interval</c> (alias <c>--every</c>), and
/// <c>--schedule</c> (alias <c>--start</c>). See
/// <see cref="SmsCommand"/>. Each command has its own handler under <c>Commands/</c>.
/// </para>
/// </summary>
public sealed class PsstCli
{
    private const string WriteSettingsManifestSwitch = "--write-settings-manifest";

    public async Task<int> RunAsync(string[] args)
    {
        // Make the ✓/✗/♪ glyphs render correctly in legacy code-page consoles.
        try { Console.OutputEncoding = Encoding.UTF8; } catch { /* redirected */ }

        // run.ps1's deploy step: seed the settings (from the older settings.json first, so its inbox is
        // kept) and write the manifest Vault.Desktop lists (M.PSST-T84).
        if (args.Contains(WriteSettingsManifestSwitch)) BuildConfiguration();
        if (MindAttic.Vault.Settings.Manifest.SettingsManifestCommand.TryRun<PsstSettings>(args)) return 0;

        if (args.Length == 0 || IsHelp(args[0]))
        {
            PrintUsage();
            return 0;
        }

        // Strip --silent from anywhere among the leading args. Historically
        // we only accepted it as the very first token; users who typed
        // `psst test --silent "msg"` got it silently swallowed into the
        // message body. Stop short of the `--` argv divider so wrapped
        // commands receive their own `--silent` (if any) intact.
        var silent = false;
        var filtered = new List<string>(args.Length);
        var sawArgvDivider = false;
        foreach (var a in args)
        {
            if (sawArgvDivider) { filtered.Add(a); continue; }
            if (a == "--")     { sawArgvDivider = true; filtered.Add(a); continue; }
            if (a == "--silent") { silent = true; continue; }
            filtered.Add(a);
        }
        args = filtered.ToArray();

        if (args.Length == 0)
        {
            PrintUsage();
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        var logged = command == "--" ? "wrap" : command;
        var log = PsstLog.For("Cli");
        log.Information("psst started: {Command:l}", logged);

        var configuration = BuildConfiguration();
        var psstConfig = PsstConfiguration.Load(configuration);

        try
        {
            return command switch
            {
                "--"                       => await WrapCommand.RunAsync(args.Skip(1).ToArray(), psstConfig, silent),
                "test"                     => await TestCommand.RunAsync(args.Skip(1).ToArray(), psstConfig, silent),
                "ping"                     => await PingCommand.RunAsync(psstConfig, args.Skip(1).ToArray()),
                "sound"                    => await SoundCommand.RunAsync(),
                "contacts"                 => ContactsCommand.Run(args.Skip(1).ToArray()),
                "remind"                   => await RemindCommand.RunAsync(args.Skip(1).ToArray()),
                "when"                     => await WhenCommand.RunAsync(args.Skip(1).ToArray(), silent),
                "triggers" or "trigger"    => TriggersCommand.Run(args.Skip(1).ToArray()),
                "watch-tick"               => await WatchTickCommand.RunAsync(args.Skip(1).ToArray(), psstConfig),
                "sms"                      => await SmsCommand.RunAsync(args.Skip(1).ToArray(), psstConfig),
                "scheduled" or "pending"   => await ScheduledCommand.RunAsync(args.Skip(1).ToArray()),
                _                          => UnknownCommand(args[0]),
            };
        }
        catch (Exception ex)
        {
            log.Error(ex, "{Command:l} failed", logged);
            Console.Error.WriteLine($"error: {ex.Message}");
            return 2;
        }
    }

    /// <summary>
    /// Build the canonical MindAttic.Vault configuration chain. Sources, lowest
    /// precedence first (later wins):
    /// <list type="number">
    ///   <item><description>
    ///     <c>AddMindAtticVaultFiles()</c> — legacy <c>%APPDATA%/MindAttic/&lt;bucket&gt;/providers.json</c>
    ///     (LLM, Brokers, etc.). A no-op for Psst-only users; lets shared family secrets flow in if present.
    ///   </description></item>
    ///   <item><description><c>%APPDATA%/MindAttic/Psst/settings.json</c> — primary Psst config, lives outside the repo.</description></item>
    ///   <item><description>Environment variables — final override, useful for CI / containers.</description></item>
    /// </list>
    /// </summary>
    private static IConfiguration BuildConfiguration()
    {
        var builder = new ConfigurationBuilder();

        // 1. Vault file source (legacy %APPDATA%\MindAttic\<bucket>\providers.json).
        builder.AddMindAtticVaultFiles();

        // 2. Primary settings.json under %APPDATA%\MindAttic\Psst. Never an appsettings.json from the
        //    current folder: psst -- <cmd> runs inside other projects, whose settings are not Psst's (M.PSST-T83).
        builder.AddJsonFile(PsstConfigurationSources.GetSettingsPath(), optional: true, reloadOnChange: false);

        // 3. Psst's settings app in Vault.Desktop (%APPDATA%\MindAttic\MindAttic.Psst\settings.json, M.PSST-T84).
        builder.AddInMemoryCollection(PsstSettings.LoadOrSeed(builder.Build()).AsConfiguration());

        // 4. Environment variables (highest priority).
        builder.AddEnvironmentVariables();

        return builder.Build();
    }

    private static int UnknownCommand(string cmd)
    {
        PsstLog.For("Cli").Warning("unknown command {Command:l}", cmd);
        Console.Error.WriteLine($"unknown command: {cmd}");
        Console.Error.WriteLine();
        PrintUsage();
        return 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("psst — MindAttic.Psst CLI");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  [--silent] -- <command> [args...]   Run a command. Play Psst + SMS when it exits.");
        Console.WriteLine("  [--silent] test [message]           Fire a notification right now.");
        Console.WriteLine("  remind --at <when> [--name <id>] <message...>");
        Console.WriteLine("                                      Notify the default recipient at <when> (any future time).");
        Console.WriteLine("                                      Same --name again replaces that reminder.");
        Console.WriteLine("  when <Trigger[(args)]> [--recurring] [--poll <1m>] [--name <id>] [message...]");
        Console.WriteLine("                                      Notify when an event happens (every CLI done, an app");
        Console.WriteLine("                                      redeployed, a file, a process, a URL, any command...).");
        Console.WriteLine("                                      A Scheduler job looks at it every --poll. Once by default.");
        Console.WriteLine("  triggers [check <Trigger>]          List every trigger, or look at one now.");
        Console.WriteLine("  ping [--offline]                    Show what is configured and test the mail login (sends nothing).");
        Console.WriteLine("  sound                               Just play the Psst sound.");
        Console.WriteLine("  contacts [list|add|rm]              Manage the contact book.");
        Console.WriteLine("  sms [flags] <name-or-phone> <message...>");
        Console.WriteLine("                                      Send a one-off SMS via email-to-SMS carrier fanout.");
        Console.WriteLine("  scheduled / pending [list|cancel|clear]");
        Console.WriteLine("                                      Inspect / cancel pending scheduled sends.");
        Console.WriteLine();
        Console.WriteLine("Global flags:");
        Console.WriteLine("  --silent   Skip the audio cue. Place before the subcommand.");
        Console.WriteLine();
        Console.WriteLine("`sms` flags (may appear anywhere among the sms args):");
        Console.WriteLine("  --repeat N                  Send the message N times total. Default 1.");
        Console.WriteLine("  --interval D / --every D    Delay between repeats. D = 30s | 5m | 2h | 1d.");
        Console.WriteLine("                              Required whenever --repeat > 1.");
        Console.WriteLine("  --schedule T / --start T    Defer first send to T through a MindAttic.Scheduler job.");
        Console.WriteLine("                              T = 10:30am | 22:30 (next occurrence)");
        Console.WriteLine("                                | 2027-03-01 (09:00) | 2027-03-01T14:30 | 2027-03-01 14:30");
        Console.WriteLine("                                | +30d | +2h | +45m | +2w | +1y (offset from now).");
        Console.WriteLine("                              Any future time works, years ahead included.");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  psst -- dotnet test");
        Console.WriteLine("  psst -- npm run build");
        Console.WriteLine("  psst --silent test \"deploy finished\"");
        Console.WriteLine("  psst sms jordan \"MFE.\"");
        Console.WriteLine("  psst sms jordan \"ping\" --repeat 12 --every 5m");
        Console.WriteLine("  psst sms jordan \"good morning\" --schedule 10:30am");
        Console.WriteLine("  psst sms jordan \"standup\" --start 9:00am --repeat 5 --every 1m");
        Console.WriteLine("  psst sms jordan \"renew the cert\" --schedule 2027-03-01");
        Console.WriteLine("  psst remind --at +30d --name rent \"pay rent\"");
        Console.WriteLine("  psst when NoActiveClisDetected \"every CLI is done\"");
        Console.WriteLine("  psst when OrchestratorRedeployed --recurring");
        Console.WriteLine("  psst when \"Weekdays(9am)\" \"standup\"");
        Console.WriteLine("  psst when CommandSucceeds --arg \"gh run watch 123 --exit-status\" \"CI is green\"");
        Console.WriteLine("  psst contacts add jordan +15551234567");
        Console.WriteLine();
        Console.WriteLine(CredentialChainHelp);
    }

    /// <summary>
    /// Usage text describing where credentials come from. Must match the source
    /// order in <see cref="BuildConfiguration"/> (lowest precedence first).
    /// </summary>
    internal const string CredentialChainHelp =
        """
        Credentials come from the MindAttic.Vault chain (lowest -> highest precedence):
          vault files (%APPDATA%\MindAttic\<bucket>\providers.json),
          %APPDATA%\MindAttic\Psst\settings.json, Psst's settings in Vault.Desktop
          (%APPDATA%\MindAttic\MindAttic.Psst\settings.json: emailTo), env vars (MindAttic__Vault__Notifications__*).
        Section: MindAttic:Vault:Notifications. `psst ping` shows which sources exist.
        """;

    private static bool IsHelp(string a) =>
        a is "-h" or "--help" or "help" or "/?";
}
