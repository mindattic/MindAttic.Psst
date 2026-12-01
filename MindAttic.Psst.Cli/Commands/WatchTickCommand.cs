namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Cli.Scheduling;
using MindAttic.Psst.Cli.Triggers;
using MindAttic.Psst.Configuration;

/// <summary>
/// <c>psst watch-tick &lt;id&gt;</c>: one look at a watch, run by its Scheduler job.
/// </summary>
internal static class WatchTickCommand
{
    /// <summary>
    /// <c>psst watch-tick &lt;id&gt;</c>: what a watch's Scheduler job runs. Looks at the trigger,
    /// announces if it is time, and removes a one-time watch once its announcement has gone out.
    /// </summary>
    internal static async Task<int> RunAsync(string[] args, PsstConfiguration config)
    {
        if (args.Length != 1 || !ScheduledTaskRegistrar.IsValidName(args[0]))
        {
            Console.Error.WriteLine("usage: psst watch-tick <id>   (run by a watch's Scheduler job)");
            return 1;
        }
        var id = args[0];

        // One look at a time: a slow look must not be overtaken by the next one.
        FileStream? guard;
        try
        {
            Directory.CreateDirectory(ScheduledTaskRegistrar.ScheduledDirectory());
            guard = new FileStream(WatchStore.PathOf(id) + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException) { return 0; }

        using (guard)
        {
            var watch = WatchStore.Load(id, out var busy);
            if (watch is null && busy)
            {
                // Unreadable for the moment, not gone: keep the watch and look again next time.
                Console.Error.WriteLine($"watch '{id}' could not be read just now; trying again at the next look");
                return 1;
            }
            if (watch is null)
            {
                // The watch file is gone (or unreadable): nothing to look at, so the job goes too.
                await SchedulerClient.CancelAsync(id);
                Console.Error.WriteLine($"watch '{id}' has no readable file; its job was cancelled");
                guard.Dispose();
                WatchStore.Delete(id);
                return 1;
            }

            var now = DateTime.Now;
            if (watch.Expires is { } expires && now >= expires)
            {
                await SchedulerClient.CancelAsync(id);
                guard.Dispose();
                WatchStore.Delete(id);
                Console.WriteLine($"watch '{id}' expired unannounced");
                return 0;
            }

            var def = TriggerCatalog.Find(watch.Trigger);
            var probe = def is null
                ? TriggerProbe.Failed($"no trigger named '{watch.Trigger}' in this psst")
                : def.Probe(watch.Args, new TriggerContext(now, watch.Created, watch.LastFired));
            watch.LastChecked = now;
            watch.LastDetail = probe.Ok ? probe.Detail : watch.LastDetail;
            watch.LastError = probe.Ok ? null : probe.Detail;

            if (def is not null && watch.ShouldFire(def, probe, now))
            {
                var result = await Announcer.NotifyAsync(config, watch.Announcement(def, probe), watch.Silent);
                // Unsent (SMTP down, say): left as it was, so the next look tries again.
                if (result.SmsSent)
                {
                    watch.Fired(def, probe, now);
                    if (!watch.KeepsGoing(def))
                    {
                        await SchedulerClient.CancelAsync(id);
                        guard.Dispose();
                        WatchStore.Delete(id);
                        return 0;
                    }
                }
                else watch.LastError = "not sent, trying again at the next look: " +
                    (result.Sms is { } sms ? (sms.Detail ?? "no detail").ReplaceLineEndings(" ") : "no transport is configured (psst ping)");
            }
            else if (!probe.Ok) Console.Error.WriteLine($"{watch.Describe()}: {probe.Detail}");

            WatchStore.Save(watch);
        }
        return 0;
    }
}
