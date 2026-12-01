namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Cli.Scheduling;
using MindAttic.Psst.Time;

/// <summary>
/// <c>psst remind</c>: a reminder at a time, through a MindAttic.Scheduler job.
/// </summary>
internal static class RemindCommand
{
    /// <summary>
    /// <c>psst remind --at &lt;when&gt; [--name &lt;id&gt;] &lt;message...&gt;</c>: schedule a
    /// Scheduler job that runs <c>psst --silent test &lt;message&gt;</c> at that time.
    /// </summary>
    internal static async Task<int> RunAsync(string[] args)
    {
        string? at = null, name = null;
        var words = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] is "--at" or "--name")
            {
                if (i + 1 >= args.Length) return RemindFail($"{args[i]} needs a value");
                if (args[i] == "--at") at = args[i + 1]; else name = args[i + 1];
                i++;
            }
            else words.Add(args[i]);
        }
        if (at is null) return RemindFail("--at <when> is required");
        if (!ScheduleTimeParser.TryParse(at, DateTime.Now, out var when, out var timeError))
            return RemindFail($"--at {timeError}");
        // One line only: the message is written into a launcher .cmd, where a line break would end the command.
        var message = string.Join(' ', string.Join(' ', words).Split(new[] { (char)13, (char)10 }, StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (message.Length == 0) return RemindFail("a message is required");

        var exePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("could not resolve current psst.exe path");
        var metadata = new ScheduledTaskRegistrar.SchedulingMetadata("default recipient", message, 1, 0);
        var reg = await ScheduledTaskRegistrar.RegisterAsync(
            exePath, new[] { "--silent", "test", message }, when, metadata, name, "Psst reminder");
        if (!reg.Success)
        {
            PsstLog.For("Remind").Error("reminder for {When:yyyy-MM-dd HH:mm} could not be scheduled: {Error:l}", when, reg.Error);
            Console.Error.WriteLine($"error: could not schedule reminder — {reg.Error}");
            return 1;
        }
        var id = reg.TaskName[(reg.TaskName.LastIndexOf((char)92) + 1)..];
        PsstLog.For("Remind").Information("reminder {Id:l} scheduled for {When:yyyy-MM-dd HH:mm}", id, when);
        Console.WriteLine($"→ reminder: {message}");
        Console.WriteLine($"  ⏰ scheduled for {when:yyyy-MM-dd HH:mm} (id: {id})");
        Console.WriteLine($"  · cancel with: psst scheduled cancel {id}");
        return 0;

        static int RemindFail(string err)
        {
            Console.Error.WriteLine($"error: {err}");
            Console.Error.WriteLine(RemindUsage);
            return 1;
        }
    }

    private const string RemindUsage = "usage: psst remind --at <when> [--name <id>] <message...>";
}
