namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Configuration;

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
        if (result.Sms is { } a)
            Console.WriteLine($"  {(a.Success ? "✓" : "✗")} {a.Transport}: {a.Detail}");
        else
            Console.WriteLine("  · no SMS transport configured — run `psst ping` for setup hints");
        return result;
    }
}
