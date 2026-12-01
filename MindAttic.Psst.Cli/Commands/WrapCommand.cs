namespace MindAttic.Psst.Cli.Commands;

using System.Diagnostics;
using System.Globalization;
using MindAttic.Psst.Configuration;

/// <summary>
/// <c>psst [--silent] -- &lt;command&gt; [args...]</c>: run a command to completion and announce how it ended.
/// </summary>
internal static class WrapCommand
{
    /// <summary>Run the wrapped command, notify regardless of exit code, return the child's code.</summary>
    internal static async Task<int> RunAsync(string[] commandArgs, PsstConfiguration config, bool silent)
    {
        if (commandArgs.Length == 0)
        {
            Console.Error.WriteLine("usage: psst -- <command> [args...]");
            return 1;
        }

        var psi = new ProcessStartInfo
        {
            // Resolve through PATH/PATHEXT first. With UseShellExecute=false,
            // Process.Start only auto-appends ".exe", so a bare "npm"/"yarn"/
            // "tsc" (which ship as .cmd shims on Windows) fails with "cannot
            // find the file". Handing CreateProcess the full path — including
            // the .cmd extension — lets it launch them.
            FileName = ResolveExecutable(commandArgs[0]),
            UseShellExecute = false,
        };
        // ArgumentList escapes per-arg; avoids the quoting bugs that come from
        // hand-building a command line out of space-joined strings.
        for (var i = 1; i < commandArgs.Length; i++)
            psi.ArgumentList.Add(commandArgs[i]);

        // Suppress the default Ctrl-C terminate-immediately handler so we
        // stay alive long enough to notify when the user cancels. The child
        // process is in the same console process group and receives the same
        // Ctrl-C event, so it'll exit on its own; we just need to keep
        // running until its WaitForExitAsync returns.
        ConsoleCancelEventHandler cancelHandler = (_, e) => e.Cancel = true;
        Console.CancelKeyPress += cancelHandler;

        var sw = Stopwatch.StartNew();
        int exitCode;
        try
        {
            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException($"failed to start: {psi.FileName}");
            await proc.WaitForExitAsync();
            exitCode = proc.ExitCode;
        }
        catch (Exception ex)
        {
            sw.Stop();
            Console.CancelKeyPress -= cancelHandler;
            var failMsg = $"psst: '{psi.FileName}' failed to start — {ex.Message}";
            await Announcer.NotifyAsync(config, failMsg, silent);
            Console.Error.WriteLine(failMsg);
            return 2;
        }
        sw.Stop();
        Console.CancelKeyPress -= cancelHandler;

        var status = exitCode == 0 ? "OK" : $"FAIL ({DescribeExitCode(exitCode)})";
        var elapsed = FormatElapsed(sw.Elapsed);
        var message = $"psst: {psi.FileName} — {status} in {elapsed}";

        await Announcer.NotifyAsync(config, message, silent);
        return exitCode;
    }

    /// <summary>
    /// Map well-known Windows NTSTATUS exit codes to readable labels. Falls
    /// back to <c>exit N</c> for unknown codes. Keeps the auto-notification
    /// from showing things like <c>FAIL (exit -1073741510)</c> when the
    /// user just hit Ctrl-C.
    /// </summary>
    private static string DescribeExitCode(int exitCode) => exitCode switch
    {
        unchecked((int)0xC000013A) => "Ctrl-C",            // STATUS_CONTROL_C_EXIT
        unchecked((int)0xC0000005) => "access violation",  // STATUS_ACCESS_VIOLATION
        unchecked((int)0xC000001D) => "illegal instruction",
        unchecked((int)0xC0000094) => "divide by zero",
        unchecked((int)0xC00000FD) => "stack overflow",
        unchecked((int)0xC0000409) => "stack buffer overrun",
        unchecked((int)0xC0000374) => "heap corruption",
        _                          => $"exit {exitCode}",
    };

    /// <summary>
    /// Resolve a wrapped command name to a launchable full path using the same
    /// search cmd.exe does: the current folder first, then PATH, each × PATHEXT
    /// (so <c>psst -- build</c> finds <c>.\build.cmd</c>). The current folder is
    /// skipped when <c>NoDefaultCurrentDirectoryInExePath</c> is set, as cmd.exe
    /// skips it. Returns the original string
    /// unchanged when the input already carries a path/extension or when no
    /// match is found (so <see cref="Process.Start(ProcessStartInfo)"/> still
    /// surfaces a sensible "not found" error).
    /// </summary>
    internal static string ResolveExecutable(string command)
    {
        if (string.IsNullOrEmpty(command)) return command;

        // An explicit path (rooted or containing a separator) is handed through
        // verbatim — CreateProcess resolves it, and .NET runs a .cmd/.bat when
        // given a full path with extension.
        if (Path.IsPathRooted(command)
            || command.Contains(Path.DirectorySeparatorChar)
            || command.Contains(Path.AltDirectorySeparatorChar))
            return command;

        var pathExts = (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var pathDirs = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dirs = Environment.GetEnvironmentVariable("NoDefaultCurrentDirectoryInExePath") is null
            ? [Environment.CurrentDirectory, .. pathDirs]
            : pathDirs;

        var hasExtension = Path.HasExtension(command);
        foreach (var dir in dirs)
        {
            // Honor an explicit extension the caller already typed ("foo.exe").
            if (hasExtension)
            {
                var exact = Path.Combine(dir, command);
                if (File.Exists(exact)) return exact;
            }
            // Otherwise try each PATHEXT in order (".EXE" beats ".CMD", matching
            // the shell), so a real exe is preferred over a same-named shim.
            foreach (var ext in pathExts)
            {
                var candidate = Path.Combine(dir, command + ext);
                if (File.Exists(candidate)) return candidate;
            }
        }
        return command;
    }

    // Invariant culture so the elapsed time reads "1.5s" everywhere — without
    // it, machines whose culture uses a comma decimal separator emit "1,5s"
    // into the notification (the rest of the CLI already formats machine-facing
    // values invariantly, e.g. the Scheduler --at time).
    internal static string FormatElapsed(TimeSpan t) =>
        t.TotalMinutes >= 1
            ? string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}m{t.Seconds:00}s")
            : string.Create(CultureInfo.InvariantCulture, $"{t.TotalSeconds:0.0}s");
}
