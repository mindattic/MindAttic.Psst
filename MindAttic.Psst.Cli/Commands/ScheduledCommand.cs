namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Cli.Scheduling;
using MindAttic.Psst.Time;

/// <summary>
/// <c>psst scheduled</c> (alias <c>pending</c>): list and cancel pending reminders, sends and watches.
/// </summary>
internal static class ScheduledCommand
{
    /// <summary>
    /// Dispatch for the <c>scheduled</c> / <c>pending</c> subcommand.
    /// Subcommands:
    /// <list type="bullet">
    ///   <item><c>list</c> (default) — render a table of pending Psst tasks.</item>
    ///   <item><c>cancel &lt;task-name&gt;</c> (also: <c>rm</c>, <c>delete</c>) — remove one.</item>
    ///   <item><c>clear</c> — cancel every pending Psst task at once.</item>
    /// </list>
    /// </summary>
    internal static async Task<int> RunAsync(string[] args)
    {
        var sub = args.Length == 0 ? "list" : args[0].ToLowerInvariant();
        return sub switch
        {
            "list" or "ls"                       => await ScheduledListAsync(),
            "cancel" or "rm" or "delete" or "del" => await ScheduledCancelAsync(args.Skip(1).ToArray()),
            "clear"                              => await ScheduledClearAsync(),
            _                                    => ScheduledUsage(sub),
        };
    }

    /// <summary>
    /// Print the pending task list. Empty list is a soft success with a
    /// hint, not an error — "nothing pending" is a perfectly valid state.
    /// </summary>
    private static async Task<int> ScheduledListAsync()
    {
        var pending = await ScheduledTaskLister.ListAsync();
        if (pending.Count == 0)
        {
            Console.WriteLine("No pending Psst tasks.");
            Console.WriteLine();
            Console.WriteLine("Schedule one with:");
            Console.WriteLine("  psst sms <to> \"<message>\" --schedule 10:30am");
            Console.WriteLine("  psst sms <to> \"<message>\" --schedule 2027-03-01   # or 2027-03-01T14:30, +30d, +1y");
            Console.WriteLine("  psst remind --at +30d --name rent \"pay rent\"");
            Console.WriteLine("  psst sms <to> \"<message>\" --repeat 3 --every 5m   # implicit `--schedule now`");
            Console.WriteLine("  psst when NoActiveClisDetected \"every CLI is done\"   # an event; `psst triggers` lists them");
            return 0;
        }

        Console.WriteLine($"Pending Psst tasks ({pending.Count}):");
        Console.WriteLine();
        foreach (var t in pending)
        {
            var fire = (t.NextRunTime ?? t.FireTimeFromSidecar)?.ToString("yyyy-MM-dd HH:mm")
                       ?? "<unknown>";
            Console.WriteLine($"  ⏰ {fire}   {t.TaskName}");
            if (WhenCommand.WatchLines(t.TaskName) is { Count: > 0 } watchLines)
            {
                foreach (var line in watchLines) Console.WriteLine(line);
            }
            else if (t.Metadata is not null)
            {
                Console.WriteLine($"     → {t.Metadata.Recipient}: \"{Truncate(t.Metadata.Message, 60)}\"");
                if (t.Metadata.Repeat > 1)
                {
                    var iv = TimeSpan.FromSeconds(t.Metadata.IntervalSeconds);
                    Console.WriteLine($"     ↻ {t.Metadata.Repeat} sends every {DurationParser.Format(iv)}");
                }
            }
            else
            {
                Console.WriteLine($"     · launcher: {t.LauncherPath}");
            }
        }
        Console.WriteLine();
        Console.WriteLine("Cancel one:  psst scheduled cancel <task-name>");
        Console.WriteLine("Cancel all:  psst scheduled clear");
        return 0;
    }

    /// <summary>Cancel a single task by name.</summary>
    private static async Task<int> ScheduledCancelAsync(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("usage: psst scheduled cancel <task-name>");
            Console.Error.WriteLine("       (run `psst scheduled` to see task names)");
            return 1;
        }
        var taskName = args[0];
        var error = await ScheduledTaskLister.CancelAsync(taskName);
        if (error is not null)
        {
            PsstLog.For("Scheduled").Error("{Task:l} could not be cancelled: {Error:l}", taskName, error);
            Console.Error.WriteLine($"error: {error}");
            return 1;
        }
        PsstLog.For("Scheduled").Information("{Task:l} cancelled", taskName);
        Console.WriteLine($"cancelled '{taskName}'");
        return 0;
    }

    /// <summary>
    /// Cancel every pending Psst task. Loud about which tasks were
    /// dropped — silent mass-cancel is a footgun.
    /// </summary>
    private static async Task<int> ScheduledClearAsync()
    {
        var pending = await ScheduledTaskLister.ListAsync();
        if (pending.Count == 0)
        {
            Console.WriteLine("No pending Psst tasks to clear.");
            return 0;
        }
        var failures = 0;
        foreach (var t in pending)
        {
            var err = await ScheduledTaskLister.CancelAsync(t.TaskName);
            if (err is null)
            {
                PsstLog.For("Scheduled").Information("{Task:l} cancelled (clear)", t.TaskName);
                Console.WriteLine($"  ✓ cancelled {t.TaskName}");
            }
            else
            {
                PsstLog.For("Scheduled").Error("{Task:l} could not be cancelled (clear): {Error:l}", t.TaskName, err);
                Console.Error.WriteLine($"  ✗ {t.TaskName}: {err}");
                failures++;
            }
        }
        return failures == 0 ? 0 : 1;
    }

    private static int ScheduledUsage(string sub)
    {
        Console.Error.WriteLine($"unknown scheduled subcommand: {sub}");
        Console.Error.WriteLine();
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  psst scheduled [list]               List pending Psst tasks");
        Console.Error.WriteLine("  psst scheduled cancel <task-name>   Cancel one task");
        Console.Error.WriteLine("  psst scheduled clear                Cancel every pending Psst task");
        Console.Error.WriteLine();
        Console.Error.WriteLine("`pending` is an alias for `scheduled`.");
        return 1;
    }

    internal static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..(max - 1)] + "…";
}
