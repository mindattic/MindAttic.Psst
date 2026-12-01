namespace MindAttic.Psst.Cli;

using MindAttic.Log;
using MindAttic.Log.Extensions;
using MindAttic.Vault.Paths;
using Serilog;
using Serilog.Core;

/// <summary>
/// psst's log: rows go to the standalone MindAttic.Log.db Vault assigns Psst
/// (<see cref="VaultPaths.LoggingDbPath"/>) through MindAttic.Log, each tagged with the
/// component that wrote it (M.PSST-T17). Nothing logged here is a credential, a message
/// body or a full phone number: recipients are logged by their label.
/// </summary>
internal static class PsstLog
{
    internal const string Application = "MindAttic.Psst";

    private static Logger? logger;
    private static bool hooked;

    /// <summary>
    /// Opens the log at <paramref name="dbPath"/>, or at the path Vault assigns Psst when it is null,
    /// and logs unhandled and unobserved-task exceptions from then on. Tests pass a temp file.
    /// </summary>
    internal static void Open(string? dbPath = null)
    {
        Close();
        logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteToMindAtticLog(new MindAtticLogOptions
            {
                Application = Application,
                DbPath = dbPath ?? VaultPaths.LoggingDbPath(Application),
            })
            .CreateLogger();

        if (hooked) return;
        hooked = true;
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            For("AppDomain").Fatal(e.ExceptionObject as Exception, "unhandled exception (terminating: {Terminating})", e.IsTerminating);
            Close();
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
            For("TaskScheduler").Error(e.Exception, "unobserved task exception");
    }

    /// <summary>A logger whose rows carry <paramref name="component"/> as their Category.</summary>
    internal static ILogger For(string component) =>
        ((ILogger?)logger ?? Logger.None).ForContext(Constants.SourceContextPropertyName, component);

    /// <summary>Flushes the queued rows and closes the log.</summary>
    internal static void Close()
    {
        var open = logger;
        logger = null;
        open?.Dispose();
    }
}
