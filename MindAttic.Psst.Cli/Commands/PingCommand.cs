namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Configuration;
using MindAttic.Psst.Sms;

/// <summary>
/// <c>psst ping [--offline]</c>: what is configured, and whether the mail login works. Sends nothing.
/// </summary>
internal static class PingCommand
{
    /// <summary>
    /// Print what transports would fire without sending anything, then sign in to the mail server
    /// to prove the credentials still work (<c>--offline</c> skips that). Exit 1 when they don't.
    /// </summary>
    internal static async Task<int> RunAsync(PsstConfiguration config, string[] args)
    {
        var shown = Print(config);
        if (config.Email is null || args.Contains("--offline")) return shown;
        await using var client = new EmailSmsClient(config.Email, "");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        string? problem;
        try { problem = await client.CheckLoginAsync(timeout.Token); }
        catch (OperationCanceledException) { problem = "no answer from the mail server within 30 seconds"; }
        Console.WriteLine();
        if (problem is null)
        {
            Console.WriteLine($"Mail login: ✓ {config.Email.SmtpHost} accepted {config.Email.Username}");
            return shown;
        }
        Console.WriteLine($"Mail login: ✗ {config.Email.SmtpHost} refused {config.Email.Username}");
        Console.WriteLine($"  {problem.ReplaceLineEndings(" ")}");
        Console.WriteLine("  Nothing Psst sends will arrive until this is fixed. For Gmail: make a new app password");
        Console.WriteLine("  (https://myaccount.google.com/apppasswords) and put it in MindAttic Vault under");
        Console.WriteLine($"  Credentials → Notifications → email password ({PsstConfigurationSources.GetVaultCredentialsPath()}).");
        return 1;
    }

    private static int Print(PsstConfiguration config)
    {
        var derivedFanout = CarrierGateways.BuildFanout(config.RecipientPhoneNumber);
        var effectiveEmailRecipients = CarrierGateways.Combine(config.RecipientEmailSmsAddress, derivedFanout);

        Console.WriteLine("MindAttic.Psst — config check");
        Console.WriteLine($"  Email-to-SMS:  {(config.Email is null ? "not configured" : "configured (" + config.Email.From + ")")}");
        Console.WriteLine($"  Recipient #:   {config.RecipientPhoneNumber ?? "<unset>"}");
        Console.WriteLine($"  Recipient @ explicit:  {config.RecipientEmailSmsAddress ?? "<unset>"}");
        Console.WriteLine($"  Email inbox (emailTo): {config.RecipientInbox ?? "<unset: announcements go out as texts only>"}");
        if (effectiveEmailRecipients is not null)
        {
            var count = effectiveEmailRecipients.Split(',').Length;
            Console.WriteLine($"  Effective fanout ({count} gateway{(count == 1 ? "" : "s")}):");
            foreach (var addr in effectiveEmailRecipients.Split(','))
                Console.WriteLine($"    · {addr}");
        }

        var settingsPath = PsstConfigurationSources.GetSettingsPath();
        Console.WriteLine();
        Console.WriteLine("Sources (lowest → highest precedence):");
        foreach (var line in SourceLines())
            Console.WriteLine(line);

        if (config.Errors.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Diagnostics:");
            foreach (var err in config.Errors)
                Console.WriteLine($"  ! {err}");
        }

        Console.WriteLine();
        if (!config.HasAnySmsTransport)
        {
            Console.WriteLine("No SMS transport configured. Set up the email-to-SMS credentials:");
            Console.WriteLine("  • In MindAttic Vault: Credentials → Notifications (email and recipient fields).");
            Console.WriteLine($"  • Or create {PsstConfigurationSources.GetVaultCredentialsPath()}");
            Console.WriteLine("      {");
            Console.WriteLine("        \"email\": {");
            Console.WriteLine("          \"smtpHost\": \"smtp.example.com\", \"smtpPort\": 587,");
            Console.WriteLine("          \"username\": \"user\", \"password\": \"***\", \"from\": \"psst@example.com\"");
            Console.WriteLine("        },");
            Console.WriteLine("        \"to\": \"+15555550101\"");
            Console.WriteLine("      }");
            Console.WriteLine($"  • Or place the same settings in {settingsPath} under MindAttic:Vault:Notifications.");
        }
        return 0;
    }

    /// <summary>
    /// The "Sources" lines of <c>psst ping</c>, each marked ✓ when its file exists. The Vault line is
    /// the Notifications credential group Psst actually reads (M.PSST-T28: it used to name
    /// <c>&lt;LLM|Brokers&gt;\providers.json</c> and never said whether the file was there).
    /// </summary>
    internal static string[] SourceLines()
    {
        var vaultPath = PsstConfigurationSources.GetVaultCredentialsPath();
        var settingsPath = PsstConfigurationSources.GetSettingsPath();
        var appPath = PsstSettings.SettingsPath;
        return
        [
            $"  {SourceMark(File.Exists(vaultPath))} vault file:     {vaultPath}",
            $"  {SourceMark(File.Exists(settingsPath))} settings.json:  {settingsPath}",
            $"  {SourceMark(File.Exists(appPath))} Vault.Desktop:  {appPath} (emailTo)",
            "  · env vars:      MindAttic__Vault__Notifications__*",
        ];

        static string SourceMark(bool found) => found ? "✓" : "·";
    }
}
