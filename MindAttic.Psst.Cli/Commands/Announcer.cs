namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Configuration;
using Serilog.Events;

/// <summary>
/// The announcement every notifying command makes: the sound, the text and the lines it prints.
/// </summary>
internal static class Announcer
{
    internal static async Task<NotifyResult> NotifyAsync(PsstConfiguration config, string message, bool silent)
    {
        await using var notifier = new PsstNotifier(config);
        var result = await notifier.NotifyAsync(message, silent: silent);
        Console.WriteLine(message);
        if (result.SoundPlayed) Console.WriteLine("  ♪ played Psst");
        var log = PsstLog.For("Announcer");
        if (result.Sms is { } a)
        {
            Console.WriteLine($"  {(a.Success ? "✓" : "✗")} {a.Transport}: {a.Detail}");
            log.Write(a.Success ? LogEventLevel.Information : LogEventLevel.Error,
                "announcement to the default recipient via {Transport:l}: {Result:l}", a.Transport, a.Success ? "sent" : "failed");
        }
        else
        {
            Console.WriteLine("  · no SMS transport configured — run `psst ping` for setup hints");
            log.Warning("announcement not sent: no SMS transport is configured");
        }
        return result;
    }
}
