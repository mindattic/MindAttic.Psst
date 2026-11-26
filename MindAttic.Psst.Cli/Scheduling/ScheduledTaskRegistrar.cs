namespace MindAttic.Psst.Cli.Scheduling;

using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Registers a one-shot scheduled job that fires <c>psst.exe</c> at a
/// specific local time. Used to back the <c>--schedule</c> / <c>--start</c>
/// CLI flag. The job itself is made by MindAttic.Scheduler
/// (<see cref="SchedulerClient"/>), never by Psst calling schtasks.
///
/// <para>
/// Implementation note: rather than round-trip the message text through
/// another command line's escaping rules for embedded quotes, the
/// registrar writes a small companion <c>.cmd</c> launcher to
/// <c>%LOCALAPPDATA%\MindAttic\Psst\scheduled\&lt;id&gt;.cmd</c> and
/// schedules <em>that file</em>. The launcher invokes
/// <c>psst.exe</c> with the exact argv it received, so we never round-trip
/// the message text through the scheduler's fragile command-line quoting layer.
/// </para>
///
/// <para>
/// The launcher cancels its own Scheduler job once the send is done. The
/// launcher <c>.cmd</c> stays behind on disk; it's a few hundred bytes, and
/// leaving it provides a paper trail for users who want to inspect what was
/// scheduled.
/// </para>
/// </summary>
public static class ScheduledTaskRegistrar
{
    // Characters that force an argument to be double-quoted in the launcher
    // .cmd: whitespace and quote (so CommandLineToArgvW keeps the arg intact)
    // plus cmd.exe metacharacters (so cmd treats them literally rather than as
    // redirection/piping/grouping/separators).
    private static readonly char[] CmdSpecialChars = { ' ', '\t', '"', '\n', '\v', '&', '|', '<', '>', '^', '(', ')' };

    /// <summary>UTF-8 without a BOM: the only UTF-8 a <c>.cmd</c> launcher can be written in.</summary>
    internal static readonly Encoding LauncherEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);


    /// <summary>
    /// Outcome of a <see cref="RegisterAsync"/> call. Either the task was
    /// created (<see cref="Success"/> = true and <see cref="TaskName"/>
    /// populated), or <see cref="Error"/> describes what went wrong.
    /// </summary>
    public sealed record RegistrationResult(
        bool Success,
        string TaskName,
        string LauncherPath,
        DateTime FireTime,
        string? Error);

    /// <summary>
    /// Human-meaningful info about <em>what</em> a scheduled task will
    /// send. Written alongside the launcher <c>.cmd</c> as a JSON sidecar
    /// so <c>psst scheduled</c> can render a useful listing without
    /// reverse-parsing the command line.
    /// </summary>
    public sealed record SchedulingMetadata(
        string Recipient,
        string Message,
        int Repeat,
        int IntervalSeconds);

    /// <summary>
    /// Create a one-shot scheduled task that runs
    /// <paramref name="psstExePath"/> with <paramref name="psstArgs"/> at
    /// <paramref name="fireTime"/> (local).
    /// </summary>
    /// <param name="psstExePath">
    /// Absolute path to the <c>psst.exe</c> that should run when the task
    /// fires. Normally <c>Environment.ProcessPath</c>.
    /// </param>
    /// <param name="psstArgs">
    /// The argv (excluding the exe itself) that psst should receive. Must
    /// already have <c>--schedule</c> / <c>--start</c> stripped, otherwise
    /// the scheduled invocation would recursively schedule itself.
    /// </param>
    /// <param name="fireTime">
    /// The local wall-clock time at which to fire. Must be in the future;
    /// callers should resolve "next occurrence" semantics before calling.
    /// </param>
    public static async Task<RegistrationResult> RegisterAsync(
        string psstExePath,
        string[] psstArgs,
        DateTime fireTime,
        SchedulingMetadata? metadata = null,
        string? name = null,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(psstExePath))
            return new RegistrationResult(false, "", "", fireTime, "psst exe path was empty");
        if (!File.Exists(psstExePath))
            return new RegistrationResult(false, "", "", fireTime, $"psst exe not found at '{psstExePath}'");
        if (fireTime <= DateTime.Now)
            return new RegistrationResult(false, "", "", fireTime, $"fire time {fireTime:yyyy-MM-dd HH:mm} is not in the future");

        // Unique-ish job and launcher names. The hex slice keeps the task
        // name short enough to fit comfortably in Task Scheduler's UI.
        // Scheduler files the job at \MindAttic\Scheduler\Psst\<id>.
        // A caller-chosen name makes the job replaceable: Scheduler overwrites
        // an existing job of the same name, and the launcher and sidecar are
        // rewritten below.
        if (name is not null && !IsValidName(name))
            return new RegistrationResult(false, "", "", fireTime, $"invalid name '{name}': use letters, digits, '.', '_' or '-' (up to 64, starting with a letter or digit)");
        var id = name ?? Guid.NewGuid().ToString("N")[..12];
        var taskName = SchedulerClient.TaskFolder + id;

        string cancelLine;
        try { cancelLine = SchedulerClient.CancelCommandLine(id); }
        catch (FileNotFoundException ex) { return new RegistrationResult(false, taskName, "", fireTime, ex.Message); }

        var launcherPath = await WriteLauncherCmdAsync(id, cancelLine, psstExePath, psstArgs);

        // Optional sidecar JSON. Only written when the caller supplies
        // metadata — we don't synthesize one from psstArgs so the
        // registrar stays a pure scheduling primitive.
        if (metadata is not null)
            await WriteSidecarAsync(id, taskName, fireTime, launcherPath, metadata);

        var added = await SchedulerClient.AddAsync(id, fireTime, launcherPath, description: description);
        if (!added.Success)
            return new RegistrationResult(false, taskName, launcherPath, fireTime, $"scheduler job add failed: {added.Error}");

        return new RegistrationResult(true, taskName, launcherPath, fireTime, null);
    }

    /// <summary>
    /// True when <paramref name="name"/> can be a job id: it is also a file name
    /// (launcher and sidecar) and a Task Scheduler task name, so only a safe subset.
    /// </summary>
    public static bool IsValidName(string? name) =>
        !string.IsNullOrEmpty(name) && System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$");

    /// <summary>
    /// Returns the directory where launcher <c>.cmd</c> files and their
    /// JSON sidecars live: <c>%LOCALAPPDATA%\MindAttic\Psst\scheduled</c>.
    /// Centralized here so callers (registrar and lister) agree.
    /// </summary>
    public static string ScheduledDirectory() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MindAttic", "Psst", "scheduled");

    /// <summary>
    /// Materialize the launcher <c>.cmd</c> file. The file invokes
    /// <c>psst.exe</c> with the original argv, then cancels its own
    /// Scheduler job and deletes the JSON sidecar so the system doesn't
    /// accumulate stale entries.
    ///
    /// <para>
    /// Scheduler keeps a one-shot job registered after it runs until its
    /// owner cancels it, so the launcher does that as its last step;
    /// cancelling never stops the run under way.
    /// </para>
    /// </summary>
    private static async Task<string> WriteLauncherCmdAsync(
        string id,
        string cancelLine,
        string psstExePath,
        string[] psstArgs)
    {
        var dir = ScheduledDirectory();
        Directory.CreateDirectory(dir);

        var launcherPath = Path.Combine(dir, $"{id}.cmd");
        var sidecarPath = Path.Combine(dir, $"{id}.json");

        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        // Switch the active code page to UTF-8 before the args reach
        // psst.exe. Without this, cmd.exe parses the .cmd file as the
        // OEM code page (typically CP437 / CP1252), turning any non-ASCII
        // character in the message text into mojibake by the time it
        // reaches the SMS payload. The `>nul` suppresses chcp's noisy
        // "Active code page: 65001" status line so the launcher stays
        // quiet under Task Scheduler.
        sb.AppendLine("chcp 65001 >nul");
        // Mark this invocation as scheduler-spawned so psst skips the
        // "implicit --schedule now when --interval is given" logic.
        // Without this, the deferred fire would just register another
        // scheduled task instead of actually running the send loop —
        // recursion that never reaches the SMS path.
        sb.AppendLine("set PSST_FROM_SCHEDULE=1");
        // Run psst with the original argv.
        sb.AppendLine(BuildInvocationLine(psstExePath, psstArgs));
        sb.AppendLine("set PSST_EXIT=%ERRORLEVEL%");
        // Self-cleanup: cancel the Scheduler job and delete the JSON sidecar.
        // Errors are swallowed — the cleanup is best-effort and we don't
        // want a missing file to mask the psst exit code.
        sb.AppendLine(SelfCancelLine(cancelLine));
        // %-doubled like the other lines, so a profile path holding a '%' survives batch expansion.
        sb.AppendLine($"del /Q \"{sidecarPath.Replace("%", "%%")}\" >nul 2>nul");
        sb.AppendLine("exit /b %PSST_EXIT%");

        // No BOM: cmd.exe does not understand one, so a BOM glued to the first
        // line turns "@echo off" into an unknown command and echo stays on.
        await File.WriteAllTextAsync(launcherPath, sb.ToString(), LauncherEncoding);
        return launcherPath;
    }

    /// <summary>
    /// Write the sidecar JSON next to the launcher. Carries the
    /// human-meaningful "what" of the scheduled send (recipient, message,
    /// repeat, interval) so <c>psst scheduled</c> can render it without
    /// reverse-engineering the command line.
    /// </summary>
    private static async Task WriteSidecarAsync(
        string id,
        string taskName,
        DateTime fireTime,
        string launcherPath,
        SchedulingMetadata metadata)
    {
        var sidecarPath = Path.Combine(ScheduledDirectory(), $"{id}.json");
        var payload = new
        {
            id,
            taskName,
            fireTime = fireTime.ToString("o"), // ISO 8601 round-trip with local offset
            launcherPath,
            recipient = metadata.Recipient,
            message = metadata.Message,
            repeat = metadata.Repeat,
            intervalSeconds = metadata.IntervalSeconds,
        };
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
        });
        await File.WriteAllTextAsync(sidecarPath, json, Encoding.UTF8);
    }

    /// <summary>
    /// The launcher line that cancels its own job: the Scheduler call with
    /// output silenced and every <c>%</c> doubled so a path holding one
    /// survives cmd's batch percent-expansion.
    /// </summary>
    internal static string SelfCancelLine(string cancelLine) =>
        cancelLine.Replace("%", "%%") + " >nul 2>nul";

    /// <summary>
    /// Build the line that invokes <c>psst.exe</c> inside the launcher
    /// <c>.cmd</c>. Quotes the exe path and each argument for the
    /// <c>CommandLineToArgvW</c> parser, then doubles every <c>%</c> so
    /// cmd.exe's batch percent-expansion — which runs <em>before</em> psst's
    /// argv parser and which double quotes do <em>not</em> suppress — leaves
    /// literal percents and <c>%VAR%</c> sequences in the message intact
    /// instead of eating them or splicing environment variables into the SMS.
    /// (<c>%%</c> reduces back to a single <c>%</c> on a batch-file line.)
    /// </summary>
    internal static string BuildInvocationLine(string psstExePath, string[] psstArgs)
    {
        var sb = new StringBuilder();
        // Quote the exe path even when it has no spaces — cheap, and removes
        // any ambiguity about where the exe ends and the args begin.
        sb.Append('"').Append(psstExePath).Append('"');
        // A line break ends the command on a batch-file line even inside quotes
        // (the rest would run as a separate command), so each arg is flattened
        // to one line first — the same rule `psst remind` applies to its message.
        foreach (var a in psstArgs)
            sb.Append(' ').Append(CaretEscapeOutsideQuotes(QuoteForWindowsCommandLine(FlattenLineBreaks(a))));
        return sb.ToString().Replace("%", "%%");
    }

    /// <summary>
    /// cmd.exe toggles its quote state on every double quote, including the <c>\"</c> that
    /// CommandLineToArgvW quoting emits, so after an embedded quote a following <c>&amp; | &lt; &gt; ^ ( )</c>
    /// sits outside cmd's quotes and would run as a separate command. Caret-escape those (and only those).
    /// </summary>
    internal static string CaretEscapeOutsideQuotes(string quoted)
    {
        var sb = new StringBuilder(quoted.Length + 4);
        var inQuote = false;
        foreach (var c in quoted)
        {
            if (c == '"') inQuote = !inQuote;
            else if (!inQuote && c is '&' or '|' or '<' or '>' or '^' or '(' or ')') sb.Append('^');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string FlattenLineBreaks(string arg) =>
        arg.IndexOfAny(LineBreaks) < 0
            ? arg
            : string.Join(' ', arg.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries));

    private static readonly char[] LineBreaks = { '\r', '\n' };

    /// <summary>
    /// Quote a single argument using Windows <c>CommandLineToArgvW</c>
    /// rules: surround with double quotes if needed, escape embedded
    /// quotes as <c>\"</c>, and double-up any trailing backslashes that
    /// precede an embedded quote so they don't combine.
    /// </summary>
    internal static string QuoteForWindowsCommandLine(string arg)
    {
        // Args with nothing the argv parser splits on (whitespace/quotes) and
        // nothing cmd.exe treats specially can be passed through verbatim.
        // The cmd metacharacters & | < > ^ ( ) must force quoting: wrapped in
        // double quotes cmd treats them literally, whereas a bare "a&b" would
        // otherwise be parsed as the command `a` followed by a separate
        // command `b`. (Percent is handled separately by %%-doubling above.)
        if (arg.Length > 0 && arg.IndexOfAny(CmdSpecialChars) < 0)
            return arg;

        var sb = new StringBuilder();
        sb.Append('"');
        var backslashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\')
            {
                backslashes++;
                continue;
            }

            if (c == '"')
            {
                // 2N+1 backslashes — N pairs survive, plus one escapes the quote.
                sb.Append('\\', backslashes * 2 + 1);
                sb.Append('"');
            }
            else
            {
                sb.Append('\\', backslashes);
                sb.Append(c);
            }
            backslashes = 0;
        }
        // Trailing backslashes have to be doubled too, because the closing
        // quote we're about to append would otherwise be eaten by them.
        sb.Append('\\', backslashes * 2);
        sb.Append('"');
        return sb.ToString();
    }
}
