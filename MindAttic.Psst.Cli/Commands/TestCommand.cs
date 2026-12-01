namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Configuration;

/// <summary>
/// <c>psst [--silent] test [message]</c>: announce right now.
/// </summary>
internal static class TestCommand
{
    /// <summary>Fire a notification right now with a fixed or user-supplied message.</summary>
    internal static async Task<int> RunAsync(string[] args, PsstConfiguration config, bool silent)
    {
        var message = args.Length > 0
            ? string.Join(' ', args)
            : "psst: test notification from MindAttic.Psst";
        await Announcer.NotifyAsync(config, message, silent);
        return 0;
    }
}
