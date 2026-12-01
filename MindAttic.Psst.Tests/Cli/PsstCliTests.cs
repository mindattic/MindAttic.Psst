namespace MindAttic.Psst.Tests.Cli;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MindAttic.Psst.Cli;
using NUnit.Framework;

public class PsstCliTests
{
    // ---- usage text: credential sources must be the real lookup chain ----

    [Test]
    public async Task Usage_ListsTheRealCredentialChain_NotUserSecrets()
    {
        var prior = Console.Out;
        var sw = new StringWriter();
        try
        {
            Console.SetOut(sw);
            Assert.That(await new PsstCli().RunAsync(new[] { "--help" }), Is.EqualTo(0));
        }
        finally
        {
            Console.SetOut(prior);
        }

        var text = sw.ToString();
        Assert.That(text, Does.Not.Contain("User Secrets").IgnoreCase);
        Assert.That(text, Does.Not.Contain("appsettings.json"), "no settings from the current folder (M.PSST-T83)");
        var order = new[] { "vault files", @"Psst\settings.json", "env vars" }
            .Select(s => text.IndexOf(s, StringComparison.Ordinal)).ToArray();
        Assert.That(order, Is.All.GreaterThanOrEqualTo(0));
        Assert.That(order, Is.EqualTo(order.OrderBy(i => i))); // lowest -> highest precedence, as BuildConfiguration adds them
        Assert.That(text, Does.Contain("MindAttic:Vault:Notifications"));
    }
}
