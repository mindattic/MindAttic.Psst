namespace MindAttic.Psst.Cli;

using System;
using System.IO;
using MindAttic.Vault.Settings;

/// <summary>
/// Where the MindAttic workspace (the folder holding every repo) is, for the parts of psst that
/// run another repo's tool: the Scheduler's <c>scheduler.ps1</c> and the trigger commands.
/// A copy run from inside the workspace finds it by walking up from itself; the installed copy
/// under <c>&lt;Release folder&gt;\MindAttic.Psst</c> is outside it, so it falls back to Vault's
/// Global <c>WorkspaceRoot</c> setting, the one every MindAttic app shares (M.PSST-T80).
/// </summary>
internal static class Workspace
{
    /// <summary>The workspace root, or null when neither a parent folder nor Vault names one.</summary>
    public static string? Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            // The repo, not the installed <Release folder>\MindAttic.Scheduler, which ships no scheduler.ps1.
            if (File.Exists(Path.Combine(dir.FullName, "MindAttic.Scheduler", "scheduler.ps1"))) return dir.FullName;

        try
        {
            var configured = MindAtticGlobalSettings.Resolve(null, g => g.WorkspaceRoot);
            if (configured is not null && Directory.Exists(configured)) return Path.GetFullPath(configured);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            // An unreadable Global settings file names no workspace; callers fall back further.
        }
        return null;
    }
}
