namespace MindAttic.Psst.Tests.Cli;

using System;
using System.IO;
using System.Linq;
using MindAttic.Psst.Cli.Commands;
using NUnit.Framework;

public class PingCommandTests
{
    // ---- psst ping: the Vault source is the Notifications credential group (M.PSST-T28) ----

    [Test]
    public void PingSourceLines_NameVaultNotificationsProvidersJson_AndMarkItFound()
    {
        var envVar = MindAttic.Vault.Paths.VaultPaths.RoamingRootEnvVar;
        var tempRoot = Path.Combine(Path.GetTempPath(), $"psst-ping-{Guid.NewGuid():N}");
        var prior = Environment.GetEnvironmentVariable(envVar);
        Environment.SetEnvironmentVariable(envVar, tempRoot);
        try
        {
            var expected = Path.Combine(tempRoot, "Notifications", "providers.json");
            Assert.That(MindAttic.Psst.Configuration.PsstConfigurationSources.GetVaultCredentialsPath(), Is.EqualTo(expected));

            var missing = PingCommand.SourceLines();
            Assert.That(string.Join("\n", missing), Does.Not.Contain("<LLM|Brokers>"));
            Assert.That(missing.Single(l => l.Contains(expected)), Does.StartWith("  · vault file:"));

            Directory.CreateDirectory(Path.GetDirectoryName(expected)!);
            File.WriteAllText(expected, "{}");
            Assert.That(PingCommand.SourceLines().Single(l => l.Contains(expected)), Does.StartWith("  ✓ vault file:"));
        }
        finally
        {
            Environment.SetEnvironmentVariable(envVar, prior);
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
        }
    }
}
