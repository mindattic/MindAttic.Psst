namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Sound;

/// <summary>
/// <c>psst sound</c>: play the Psst sound alone.
/// </summary>
internal static class SoundCommand
{
    /// <summary>Play the Psst sound and exit. No SMS.</summary>
    internal static async Task<int> RunAsync()
    {
        var result = await PsstSoundPlayer.PlayAsync();
        if (result.Success)
        {
            Console.WriteLine($"played via {result.Transport}.");
            return 0;
        }
        Console.Error.WriteLine($"could not play: {result.Error}");
        return 1;
    }
}
