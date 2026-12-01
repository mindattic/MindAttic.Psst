namespace MindAttic.Psst.Cli;

using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using MindAttic.Psst.Configuration;
using MindAttic.Vault.Settings;
using MindAttic.Vault.Settings.Manifest;

/// <summary>
/// Psst's own settings, at <c>%APPDATA%\MindAttic\MindAttic.Psst\settings.json</c>, edited in
/// MindAttic.Vault.Desktop's app list (M.PSST-T84). The SMTP login and the recipient number stay in
/// Vault's Notifications credentials; what is Psst's alone lives here and is laid over the
/// <c>MindAttic:Vault:Notifications</c> section ahead of environment variables.
/// </summary>
[SettingsApp(AppId, "MindAttic.Psst", Icon = "bell", Description = "Texts and emails you when a command finishes, at a time, or when something happens.")]
public sealed class PsstSettings
{
    public const string AppId = "MindAttic.Psst";

    /// <summary>Real mailboxes that get each notification as an email next to the text (config key <c>emailTo</c>).</summary>
    [Setting("Email inbox", Group = "Recipients", Order = 1,
        Help = "Comma-separated mailboxes that get every notification as an ordinary email with a subject, next to the text. Leave empty for texts only. The SMTP login and the phone number are in Vault's Notifications credentials.")]
    public string? EmailTo { get; set; }

    /// <summary>The file Vault.Desktop edits.</summary>
    internal static string SettingsPath => JsonSettingsStore<PsstSettings>.ForSettingsApp().FilePath;

    /// <summary>
    /// Loads the settings, writing the manifest Vault.Desktop renders. The first time, the file is seeded
    /// with the inbox <paramref name="earlier"/> resolves (Psst's older settings.json), so nothing changes.
    /// </summary>
    internal static PsstSettings LoadOrSeed(IConfiguration earlier)
    {
        var store = JsonSettingsStore<PsstSettings>.ForSettingsApp();
        if (!store.Exists()) store.Save(new PsstSettings { EmailTo = earlier[$"{PsstConfiguration.Section}:emailTo"] });
        return store.LoadOrSeed();
    }

    /// <summary>These settings as configuration keys under <see cref="PsstConfiguration.Section"/>; an empty
    /// value clears what an older source set.</summary>
    internal IEnumerable<KeyValuePair<string, string?>> AsConfiguration() =>
        [new($"{PsstConfiguration.Section}:emailTo", EmailTo?.Trim() ?? "")];
}
