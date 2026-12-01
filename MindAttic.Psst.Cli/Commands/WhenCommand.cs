namespace MindAttic.Psst.Cli.Commands;

using System.Globalization;
using MindAttic.Psst.Cli.Scheduling;
using MindAttic.Psst.Cli.Triggers;
using MindAttic.Psst.Time;

/// <summary>
/// <c>psst when</c>: an announcement tied to an event rather than a time (M.PSST-T41).
/// </summary>
internal static class WhenCommand
{
    internal const string Usage =
        "usage: psst when <Trigger[(args)]> [--arg <value>]... [--recurring] [--poll <1m|5m>] [--cooldown <10m>]\n" +
        "                 [--expires <when>] [--name <id>] [message...]\n" +
        "       psst triggers                  lists every trigger\n" +
        "       psst triggers check <Trigger[(args)]>   looks once, announces nothing";

    /// <summary>Shortest and longest gap between looks: Scheduler repeats no faster than a minute.</summary>
    private static readonly TimeSpan MinPoll = TimeSpan.FromMinutes(1), MaxPoll = TimeSpan.FromHours(12);

    /// <summary>
    /// <c>psst when &lt;Trigger&gt; [message]</c>: registers a Scheduler job that looks at the
    /// trigger every <c>--poll</c> and announces (sound, text and email) when it happens. Once by
    /// default; <c>--recurring</c> keeps it watching.
    /// </summary>
    internal static async Task<int> RunAsync(string[] args, bool silent)
    {
        string? spec = null, name = null, pollText = null, cooldownText = null, expiresText = null;
        var extra = new List<string>();
        var words = new List<string>();
        bool recurring = false, force = false;
        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (a is "--arg" or "--poll" or "--cooldown" or "--expires" or "--name")
            {
                if (i + 1 >= args.Length) return WhenFail($"{a} needs a value");
                var v = args[++i];
                switch (a)
                {
                    case "--arg": extra.Add(v); break;
                    case "--poll": pollText = v; break;
                    case "--cooldown": cooldownText = v; break;
                    case "--expires": expiresText = v; break;
                    default: name = v; break;
                }
            }
            else if (a is "--recurring" or "--repeat" or "--always") recurring = true;
            else if (a == "--once") recurring = false;
            else if (a == "--force") force = true;
            else if (spec is null) spec = a;
            else words.Add(a);
        }
        if (spec is null) return WhenFail("a trigger is required");

        var (triggerName, specArgs, parseError) = TriggerCatalog.Parse(spec);
        if (parseError is not null) return WhenFail(parseError);
        var def = TriggerCatalog.Find(triggerName);
        if (def is null) return WhenFail($"no trigger named '{triggerName}' (run `psst triggers` for the list; CommandSucceeds covers anything else)");
        var triggerArgs = specArgs.Concat(extra).ToArray();
        if (triggerArgs.Length < def.MinArgs || triggerArgs.Length > def.MaxArgs)
            return WhenFail($"{def.Name} takes {(def.MaxArgs == 0 ? "no arguments" : def.ArgsHelp)} (got {triggerArgs.Length})");

        var poll = MinPoll;
        if (pollText is not null && (!DurationParser.TryParse(pollText, out poll) || poll < MinPoll || poll > MaxPoll))
            return WhenFail($"--poll '{pollText}' must be between 1m and 12h");
        var cooldown = TimeSpan.Zero;
        if (cooldownText is not null && (!DurationParser.TryParse(cooldownText, out cooldown) || cooldown < TimeSpan.Zero))
            return WhenFail($"--cooldown '{cooldownText}' is not a duration (10m, 2h)");
        DateTime? expires = null;
        if (expiresText is not null)
        {
            if (!ScheduleTimeParser.TryParse(expiresText, DateTime.Now, out var until, out var timeError)) return WhenFail($"--expires {timeError}");
            expires = until;
        }
        if (name is not null && !ScheduledTaskRegistrar.IsValidName(name))
            return WhenFail($"invalid --name '{name}': use letters, digits, '.', '_' or '-' (up to 64, starting with a letter or digit)");

        var now = DateTime.Now;
        var watch = new Watch
        {
            Id = name ?? Guid.NewGuid().ToString("N")[..12],
            Trigger = def.Name,
            Args = triggerArgs,
            // One line: it is read back from JSON, but a text message is one line anyway.
            Message = string.Join(' ', string.Join(' ', words).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)).Trim(),
            Recurring = recurring || def.Kind == TriggerKind.Pulse,
            PollSeconds = (int)poll.TotalSeconds,
            CooldownSeconds = (int)Math.Min(cooldown.TotalSeconds, int.MaxValue),
            Silent = silent,
            Created = now,
            Expires = expires,
        };

        // Look once now: a trigger that cannot be read (a missing tool, a bad argument) is refused
        // here rather than failing quietly every minute, and a change trigger gets its starting value.
        var probe = def.Probe(triggerArgs, new TriggerContext(now, now, null));
        if (!probe.Ok && !force)
        {
            PsstLog.For("When").Warning("watch on {Trigger:l} not registered: it cannot be read right now", watch.Trigger);
            Console.Error.WriteLine($"error: {watch.Describe()} cannot be read right now — {probe.Detail}");
            Console.Error.WriteLine("       (--force registers it anyway and keeps trying)");
            return 1;
        }
        if (probe.Ok && def.Kind == TriggerKind.Change) watch.Fingerprint = probe.Fingerprint;

        var exePath = Environment.ProcessPath ?? throw new InvalidOperationException("could not resolve current psst.exe path");
        WatchStore.Save(watch);
        var launcher = WatchStore.WriteLauncher(watch.Id, exePath);
        var added = await SchedulerClient.AddEveryAsync(watch.Id, poll, launcher, $"Psst watch: {watch.Describe()}");
        if (!added.Success)
        {
            WatchStore.Delete(watch.Id);
            PsstLog.For("When").Error("watch {Id:l} could not be scheduled: {Error:l}", watch.Id, added.Error);
            Console.Error.WriteLine($"error: could not schedule the watch — {added.Error}");
            return 1;
        }
        PsstLog.For("When").Information("watch {Id:l} registered on {Trigger:l}, looked at every {Poll:l}", watch.Id, watch.Trigger,DurationParser.Format(poll));

        Console.WriteLine($"→ when {watch.Describe()}: {watch.Announcement(def, TriggerProbe.Is(true))}");
        Console.WriteLine($"  ⏱ looked at every {DurationParser.Format(poll)}; {(watch.Recurring ? "announces every time it happens" : "announces once, then removes itself")} (id: {watch.Id})");
        if (def.Kind == TriggerKind.Condition && probe is { Ok: true, Holds: true })
            Console.WriteLine("  · it already holds, so the first look announces it");
        if (expires is { } e) Console.WriteLine($"  · gives up at {e:yyyy-MM-dd HH:mm}");
        Console.WriteLine($"  · cancel with: psst scheduled cancel {watch.Id}");
        return 0;

        static int WhenFail(string err)
        {
            Console.Error.WriteLine($"error: {err}");
            Console.Error.WriteLine(Usage);
            return 1;
        }
    }

    /// <summary>The lines <c>psst scheduled</c> prints under a job that is a watch; empty when it is not one.</summary>
    internal static IReadOnlyList<string> WatchLines(string taskName)
    {
        var id = ScheduledTaskLister.JobId(taskName);
        var watch = id is null ? null : WatchStore.Load(id);
        if (watch is null) return Array.Empty<string>();
        var lines = new List<string>
        {
            $"     ⚑ when {watch.Describe()}{(watch.Message.Length > 0 ? $": \"{ScheduledCommand.Truncate(watch.Message, 60)}\"" : "")}",
            $"     ↻ looked at every {DurationParser.Format(TimeSpan.FromSeconds(watch.PollSeconds))}; " +
                (watch.Recurring ? $"recurring, announced {watch.FireCount.ToString(CultureInfo.InvariantCulture)} time(s)" : "once"),
        };
        if (watch.LastError is { Length: > 0 } error) lines.Add($"     ! {ScheduledCommand.Truncate(error, 100)}");
        else if (watch.LastDetail is { Length: > 0 } detail) lines.Add($"     · last look: {ScheduledCommand.Truncate(detail, 100)}");
        return lines;
    }
}
