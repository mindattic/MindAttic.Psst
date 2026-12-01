namespace MindAttic.Psst.Tests.Cli;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MindAttic.Psst.Cli.Scheduling;
using NUnit.Framework;

/// <summary>
/// Psst schedules, lists and cancels through MindAttic.Scheduler's
/// <c>scheduler job</c> commands, never schtasks. These tests swap in a fake
/// Scheduler runner, so they see the exact argv Psst sends and never touch the
/// real Task Scheduler.
/// </summary>
public class SchedulerSchedulingTests
{
    private readonly List<string[]> _calls = new();
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "psst-scheduler-tests-" + Guid.NewGuid().ToString("N"));
    private Func<IReadOnlyList<string>, Task<SchedulerClient.Result>>? _priorRunner;
    private string? _priorLocation;

    [SetUp]
    public void SetUp()
    {
        Directory.CreateDirectory(_dir);
        // The launcher's self-cancel line names scheduler.ps1; point it at a stand-in.
        var script = Path.Combine(_dir, "scheduler.ps1");
        File.WriteAllText(script, "");
        _priorLocation = Environment.GetEnvironmentVariable(SchedulerClient.LocationVariable);
        Environment.SetEnvironmentVariable(SchedulerClient.LocationVariable, script);
        _priorRunner = SchedulerClient.Runner;
        SchedulerClient.Runner = args =>
        {
            _calls.Add(args.ToArray());
            return Task.FromResult(new SchedulerClient.Result(0, "", ""));
        };
    }

    [TearDown]
    public void TearDown()
    {
        SchedulerClient.Runner = _priorRunner!;
        Environment.SetEnvironmentVariable(SchedulerClient.LocationVariable, _priorLocation);
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    [Test]
    public async Task AddAsync_RegistersAOneShotPsstJobRunningTheLauncher()
    {
        await SchedulerClient.AddAsync("abc123", new DateTime(2026, 10, 19, 9, 30, 0), @"C:\A Dir\abc123.cmd");

        Assert.That(_calls.Single(), Is.EqualTo(new[]
        {
            "job", "add", "abc123", "--owner", "Psst", "--at", "2026-10-19T09:30:00",
            "--run", "cmd.exe /c \"C:\\A Dir\\abc123.cmd\"", "--description", "Psst scheduled send",
        }));
    }

    [TestCase("rent", true)]
    [TestCase("pay-rent.2027_a", true)]
    [TestCase("", false)]
    [TestCase("-lead", false)]
    [TestCase("has space", false)]
    [TestCase("a\b", false)]
    [TestCase("a&b", false)]
    [TestCase("..", false)]
    public void IsValidName_AllowsOnlySafeJobIds(string name, bool valid)
    {
        Assert.That(ScheduledTaskRegistrar.IsValidName(name), Is.EqualTo(valid));
    }

    [Test]
    public async Task RegisterAsync_WithAName_ReusesItSoSchedulingAgainReplaces()
    {
        var exe = Path.Combine(_dir, "psst.exe");
        File.WriteAllText(exe, "");
        var name = "psst-test-" + Guid.NewGuid().ToString("N")[..8];
        var when = DateTime.Now.AddYears(3);
        try
        {
            var first = await ScheduledTaskRegistrar.RegisterAsync(exe, new[] { "--silent", "test", "one" }, when, name: name, description: "Psst reminder");
            var second = await ScheduledTaskRegistrar.RegisterAsync(exe, new[] { "--silent", "test", "two" }, when, name: name);

            Assert.That(first.Success && second.Success, Is.True);
            Assert.That(_calls, Has.Count.EqualTo(2));
            Assert.That(_calls.Select(c => c[2]), Has.All.EqualTo(name));
            Assert.That(_calls[0], Does.Contain("Psst reminder"));
            Assert.That(File.ReadAllText(second.LauncherPath), Does.Contain(" two").And.Not.Contain(" one"));
        }
        finally
        {
            ScheduledTaskLister.CancelAsync(name).GetAwaiter().GetResult();
        }
    }

    [Test]
    public async Task RegisterAsync_RefusesABadNameAndAPastTime()
    {
        var exe = Path.Combine(_dir, "psst.exe");
        File.WriteAllText(exe, "");
        var bad = await ScheduledTaskRegistrar.RegisterAsync(exe, new[] { "test", "x" }, DateTime.Now.AddDays(1), name: "a&b");
        Assert.That(bad.Success, Is.False);
        var past = await ScheduledTaskRegistrar.RegisterAsync(exe, new[] { "test", "x" }, DateTime.Now.AddDays(-1), name: "ok");
        Assert.That(past.Success, Is.False);
        Assert.That(_calls, Is.Empty);
    }

    [Test]
    public void BuildInvocationLine_NeutralizesQuotesAndShellMetacharactersInAReminder()
    {
        var line = ScheduledTaskRegistrar.BuildInvocationLine(@"C:\psst.exe", new[] { "--silent", "test", "a \"b\" & c | d > e %PATH%" });
        Assert.That(line, Is.EqualTo(@"""C:\psst.exe"" --silent test ""a \""b\"" & c | d > e %%PATH%%"""));
    }

    [Test]
    public async Task CancelAsync_AcceptsThePrintedTaskNameOrTheBareId()
    {
        Assert.That(await ScheduledTaskLister.CancelAsync(@"\MindAttic\Scheduler\Psst\abc123"), Is.Null);
        Assert.That(await ScheduledTaskLister.CancelAsync("abc123"), Is.Null);

        Assert.That(_calls, Has.Count.EqualTo(2));
        Assert.That(_calls, Has.All.EqualTo(new[] { "job", "cancel", "abc123", "--owner", "Psst" }));
    }

    [Test]
    public async Task CancelAsync_RefusesTasksPsstDoesNotOwn()
    {
        var error = await ScheduledTaskLister.CancelAsync(@"\MindAttic\Automata\Tick");
        Assert.That(error, Does.Contain("refusing"));
        Assert.That(_calls, Is.Empty);
    }

    [Test]
    public async Task CancelAsync_ReportsSchedulersReason()
    {
        SchedulerClient.Runner = _ => Task.FromResult(new SchedulerClient.Result(1, "", "scheduler: No job 'x' for owner 'Psst'\n"));
        Assert.That(await ScheduledTaskLister.CancelAsync("x"), Is.EqualTo("scheduler: No job 'x' for owner 'Psst'"));
    }

    [Test]
    public void ParseJobs_ReadsTheJsonListAndALoneObject()
    {
        var many = SchedulerClient.ParseJobs(
            """[{"name":"a","task":"\\MindAttic\\Scheduler\\Psst\\a","nextRun":"2026-10-19T09:30:00","command":"cmd.exe /c x.cmd"},{"name":"b","nextRun":null}]""");
        Assert.That(many.Select(j => j.Name), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(many[0].NextRun, Is.EqualTo(new DateTime(2026, 10, 19, 9, 30, 0)));
        Assert.That(many[0].Command, Is.EqualTo("cmd.exe /c x.cmd"));
        Assert.That(many[1].NextRun, Is.Null);

        Assert.That(SchedulerClient.ParseJobs("""{"name":"solo"}""").Single().Name, Is.EqualTo("solo"));
        Assert.That(SchedulerClient.ParseJobs("[]"), Is.Empty);
    }

    [Test]
    public void SelfCancelLine_CancelsThisJobQuietlyAndSurvivesPercents()
    {
        var line = ScheduledTaskRegistrar.SelfCancelLine(@"powershell.exe -File ""C:\50%\scheduler.ps1"" job cancel abc --owner Psst");
        Assert.That(line, Is.EqualTo(@"powershell.exe -File ""C:\50%%\scheduler.ps1"" job cancel abc --owner Psst >nul 2>nul"));
    }

    [Test]
    public void LocateScript_PrefersTheConfiguredPath()
    {
        Assert.That(SchedulerClient.LocateScript(), Is.EqualTo(Path.Combine(_dir, "scheduler.ps1")));

        Environment.SetEnvironmentVariable(SchedulerClient.LocationVariable, _dir);
        Assert.That(SchedulerClient.LocateScript(), Is.EqualTo(Path.Combine(_dir, "scheduler.ps1")));

        Environment.SetEnvironmentVariable(SchedulerClient.LocationVariable, Path.Combine(_dir, "nope"));
        Assert.Throws<FileNotFoundException>(() => SchedulerClient.LocateScript());
    }
}
