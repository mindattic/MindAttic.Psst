namespace MindAttic.Psst.Cli.Commands;

using System.Globalization;
using MindAttic.Psst.Cli.Scheduling;
using MindAttic.Psst.Configuration;
using MindAttic.Psst.Contacts;
using MindAttic.Psst.Sms;
using MindAttic.Psst.Time;
using Serilog.Events;

/// <summary>
/// <c>psst sms</c>: a text to a contact or a number, now, repeated or scheduled.
/// </summary>
internal static class SmsCommand
{
    /// <summary>
    /// One-line usage hint reused by every error path in <see cref="RunAsync"/>
    /// and <see cref="ParseSmsFlags"/>. Kept in one place so the canonical
    /// flag spelling never drifts between the parser and the help text.
    /// </summary>
    private const string SmsUsage =
        "usage: psst sms [--repeat N] [--interval|--every <30s|5m|2h|1d>] " +
        "[--schedule|--start <10:30am|2027-03-01|2027-03-01T14:30|+30d>] <name-or-phone> <message...>";

    /// <summary>
    /// Result of parsing the <c>sms</c> subcommand's argv. Carries both the
    /// extracted flag values and two derived argv lists:
    /// <list type="bullet">
    ///   <item>
    ///     <see cref="Positional"/> — non-flag args in original order. The
    ///     first is the recipient, the rest are the message words.
    ///   </item>
    ///   <item>
    ///     <see cref="ArgsWithoutSchedule"/> — every original arg
    ///     <em>except</em> the <c>--schedule</c> / <c>--start</c> pair.
    ///     Used when registering a scheduled task, so the deferred
    ///     invocation runs the send path instead of recursively scheduling
    ///     itself.
    ///   </item>
    /// </list>
    /// On parse failure <see cref="Error"/> is populated and all other
    /// fields hold sentinel values.
    /// </summary>
    private sealed record ParsedSmsFlags(
        string[] Positional,
        int Repeat,
        TimeSpan Interval,
        DateTime? ScheduledFor,
        string[] ArgsWithoutSchedule,
        string? Error);

    /// <summary>
    /// Send a one-off SMS to a contact (by name) or an arbitrary US phone
    /// number via the email-to-SMS carrier fanout transport. No audio cue.
    ///
    /// <para>Supported flags (parsed by <see cref="ParseSmsFlags"/>):</para>
    /// <list type="bullet">
    ///   <item><c>--repeat N</c> — send the message <c>N</c> times total. Default <c>1</c>.</item>
    ///   <item><c>--interval D</c> / <c>--every D</c> — delay between sends. Required when <c>--repeat &gt; 1</c>.</item>
    ///   <item><c>--schedule T</c> / <c>--start T</c> — defer the first send to local time <c>T</c> (next occurrence) via Windows Task Scheduler. Combines with <c>--repeat</c>/<c>--interval</c>: the cadence loop runs starting from the scheduled fire time.</item>
    /// </list>
    /// </summary>
    internal static async Task<int> RunAsync(string[] args, PsstConfiguration config)
    {
        var parse = ParseSmsFlags(args);
        if (parse.Error is not null)
        {
            Console.Error.WriteLine($"error: {parse.Error}");
            Console.Error.WriteLine(SmsUsage);
            return 1;
        }

        if (parse.Positional.Length < 2)
        {
            Console.Error.WriteLine(SmsUsage);
            return 1;
        }

        var recipient = parse.Positional[0];
        var message = string.Join(' ', parse.Positional.Skip(1));

        // Recipient resolution: contact-book lookup first (case-insensitive),
        // falling back to bare US phone-number parsing. Anything that isn't
        // either is a hard error — we don't want to silently send to a typo.
        var smsLoad = ContactStore.TryLoad();
        if (smsLoad.Error is not null)
            Console.Error.WriteLine($"warning: {smsLoad.Error}");
        var book = smsLoad.Book;
        var contact = book.Find(recipient);
        var log = PsstLog.For("Sms");
        // The contact's name, never the number itself.
        var logLabel = contact?.Name ?? "an unlisted number";

        string phone;
        string label;
        if (contact is not null)
        {
            phone = contact.Phone;
            label = $"{contact.Name} ({contact.Phone})";
        }
        else
        {
            var digits = CarrierGateways.NormalizeTo10Digits(recipient);
            if (digits is null)
            {
                log.Warning("sms not sent: the recipient is neither a contact nor a US phone number");
                Console.Error.WriteLine($"'{recipient}' is not a known contact and doesn't look like a US phone number.");
                Console.Error.WriteLine("Add a contact with:  psst contacts add <name> <phone>");
                return 1;
            }
            phone = "+1" + digits;
            label = phone;
        }

        if (config.Email is null)
        {
            log.Warning("sms to {Recipient:l} not sent: the email transport is not configured", logLabel);
            Console.Error.WriteLine("email transport is not configured — can't send SMS.");
            Console.Error.WriteLine("Run `psst ping` to see setup hints.");
            return 1;
        }

        // --schedule / --start path: hand off to Windows Task Scheduler and
        // exit. The scheduled invocation will run the send-and-loop path
        // below (because ArgsWithoutSchedule has the schedule flag stripped).
        if (parse.ScheduledFor.HasValue)
        {
            var exePath = Environment.ProcessPath
                ?? throw new InvalidOperationException("could not resolve current psst.exe path");
            var scheduledArgs = new List<string> { "sms" };
            scheduledArgs.AddRange(parse.ArgsWithoutSchedule);

            // Stash human-readable metadata next to the launcher so
            // `psst scheduled` can list the pending send without
            // reverse-engineering the .cmd file.
            var metadata = new ScheduledTaskRegistrar.SchedulingMetadata(
                Recipient:       label,
                Message:         message,
                Repeat:          parse.Repeat,
                // Saturate: an unchecked cast of a huge --every (e.g. 99999d) wraps negative.
                IntervalSeconds: (int)Math.Min(parse.Interval.TotalSeconds, int.MaxValue));

            var reg = await ScheduledTaskRegistrar.RegisterAsync(
                exePath, scheduledArgs.ToArray(), parse.ScheduledFor.Value, metadata);
            if (!reg.Success)
            {
                log.Error("sms to {Recipient:l} could not be scheduled: {Error:l}", logLabel, reg.Error);
                Console.Error.WriteLine($"error: could not schedule task — {reg.Error}");
                return 1;
            }
            log.Information("sms to {Recipient:l} scheduled for {When:yyyy-MM-dd HH:mm} ({Repeat} send(s), task {Task:l})",
                logLabel, parse.ScheduledFor.Value, parse.Repeat, reg.TaskName);
            Console.WriteLine($"→ {label}: {message}");
            Console.WriteLine($"  ⏰ scheduled for {parse.ScheduledFor.Value:yyyy-MM-dd HH:mm} (task: {reg.TaskName})");
            if (parse.Repeat > 1)
                Console.WriteLine($"  ↻ then will repeat {parse.Repeat - 1} more time(s) every {DurationParser.Format(parse.Interval)}");
            Console.WriteLine($"  · launcher: {reg.LauncherPath}");
            return 0;
        }

        // Send path. Replace just the recipient phone for this send; null
        // out any explicit `toEmail` so the fanout is purely the override
        // number's carrier gateways.
        var overridden = config with
        {
            RecipientPhoneNumber = phone,
            RecipientEmailSmsAddress = null,
            // A text to someone else is not copied to the owner's own mailbox.
            RecipientInbox = null,
        };
        // `await using` so the underlying email transport gets a chance to
        // QUIT its SMTP session at the end of a --repeat loop instead of
        // having the OS yank the socket at process exit.
        await using var notifier = new PsstNotifier(overridden);

        var allSucceeded = true;
        for (var i = 0; i < parse.Repeat; i++)
        {
            // Inter-send delay. Printed before the sleep so the user sees
            // progress in the terminal even when the loop is long-running.
            if (i > 0)
            {
                Console.WriteLine($"  · sleeping {DurationParser.Format(parse.Interval)} before send {i + 1} of {parse.Repeat}…");
                try { await DelayAsync(parse.Interval); }
                catch (TaskCanceledException) { return 1; }
            }

            var result = await notifier.NotifyAsync(message, silent: true);
            var sendLabel = parse.Repeat == 1 ? "" : $" [{i + 1}/{parse.Repeat}]";
            Console.WriteLine($"→ {label}{sendLabel}: {message}");
            if (result.Sms is { } a)
            {
                Console.WriteLine($"  {(a.Success ? "✓" : "✗")} {a.Transport}: {a.Detail}");
                log.Write(a.Success ? LogEventLevel.Information : LogEventLevel.Error,
                    "sms {Send}/{Of} to {Recipient:l} via {Transport:l}: {Result:l}",
                    i + 1, parse.Repeat, logLabel, a.Transport, a.Success ? "sent" : "failed");
            }
            // No attempt at all means the phone didn't normalize to a US number
            // (e.g. a contact saved as "555"); say so instead of failing silently.
            else
            {
                log.Error("sms {Send}/{Of} to {Recipient:l} not sent: the phone is not a 10-digit US number", i + 1, parse.Repeat, logLabel);
                Console.Error.WriteLine($"  ✗ '{phone}' is not a 10-digit US phone number — nothing was sent");
            }
            if (!result.SmsSent) allSucceeded = false;
        }
        return allSucceeded ? 0 : 1;
    }

    /// <summary>
    /// <see cref="Task.Delay(TimeSpan)"/> for any length: it throws for spans
    /// over ~49.7 days, which `--every 60d` reaches, so wait in chunks.
    /// </summary>
    private static async Task DelayAsync(TimeSpan interval)
    {
        var chunk = TimeSpan.FromDays(30);
        while (interval > chunk)
        {
            await Task.Delay(chunk);
            interval -= chunk;
        }
        await Task.Delay(interval);
    }

    /// <summary>
    /// Walk the <c>sms</c> argv once, peeling off recognized flags and
    /// returning everything else as positional args. Flags may appear in
    /// any position, but a flag's value must immediately follow it.
    ///
    /// <para>
    /// Accepted flags (case-sensitive — matches the rest of the CLI):
    /// </para>
    /// <list type="bullet">
    ///   <item><c>--repeat &lt;positive-int&gt;</c></item>
    ///   <item><c>--interval &lt;duration&gt;</c> or <c>--every &lt;duration&gt;</c></item>
    ///   <item><c>--schedule &lt;time&gt;</c> or <c>--start &lt;time&gt;</c></item>
    /// </list>
    ///
    /// <para>
    /// Validation rules enforced here (so the call site stays linear):
    /// </para>
    /// <list type="bullet">
    ///   <item><c>--repeat</c> must be ≥ 1.</item>
    ///   <item><c>--interval</c> / <c>--every</c> must be a strictly positive duration.</item>
    ///   <item><c>--repeat &gt; 1</c> requires <c>--interval</c> / <c>--every</c> — otherwise a typo could fire a flood of messages with no spacing.</item>
    /// </list>
    ///
    /// <para>
    /// Convenience rule: if <c>--interval</c> / <c>--every</c> is present
    /// but <c>--schedule</c> / <c>--start</c> is not, the parser fills in
    /// an implicit "schedule for now" — specifically the next whole-minute
    /// boundary (reminders fire on whole minutes, as Task Scheduler's
    /// /ST always required). This makes a drip loop detach into a scheduled task
    /// instead of blocking the originating shell process.
    /// </para>
    /// </summary>
    private static ParsedSmsFlags ParseSmsFlags(string[] args)
    {
        var positional = new List<string>();
        var withoutSchedule = new List<string>();
        var repeat = 1;
        var interval = TimeSpan.Zero;
        var hasInterval = false;
        DateTime? scheduledFor = null;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];

            if (a == "--repeat")
            {
                if (i + 1 >= args.Length)
                    return Fail("--repeat needs a positive integer");
                if (!int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 1)
                    return Fail($"--repeat needs a positive integer (got '{args[i + 1]}')");
                repeat = n;
                withoutSchedule.Add(a);
                withoutSchedule.Add(args[i + 1]);
                i++;
                continue;
            }

            if (a == "--interval" || a == "--every")
            {
                if (i + 1 >= args.Length)
                    return Fail($"{a} needs a duration (e.g. 30s, 5m, 2h, 1d)");
                if (!DurationParser.TryParse(args[i + 1], out var d) || d <= TimeSpan.Zero)
                    return Fail($"{a} got '{args[i + 1]}' — expected something like 30s, 5m, 2h, 1d");
                interval = d;
                hasInterval = true;
                withoutSchedule.Add(a);
                withoutSchedule.Add(args[i + 1]);
                i++;
                continue;
            }

            if (a == "--schedule" || a == "--start")
            {
                if (i + 1 >= args.Length)
                    return Fail($"{a} needs a time (e.g. 10:30am, 22:30, 2027-03-01, 2027-03-01T14:30, +30d)");
                if (!ScheduleTimeParser.TryParse(args[i + 1], DateTime.Now, out var when, out var timeError))
                    return Fail($"{a} {timeError}");
                scheduledFor = when;
                // Intentionally do NOT add --schedule/--start to
                // withoutSchedule — the scheduled-fire invocation must not
                // recursively re-schedule itself.
                i++;
                continue;
            }

            positional.Add(a);
            withoutSchedule.Add(a);
        }

        if (repeat > 1 && !hasInterval)
            return Fail("--repeat > 1 requires --interval / --every (e.g. --interval 30m)");

        // Implicit `--schedule now` when an interval is present but no
        // explicit schedule. Hands the drip loop off to Task Scheduler so
        // the originating shell doesn't have to stay open.
        //
        // Skip this branch when we're already running as the deferred
        // child of a scheduled task (marker set by the launcher .cmd) —
        // otherwise the fire would just re-schedule itself instead of
        // sending, which is the worst kind of bug: silent infinite
        // recursion that never reaches the actual SMS path.
        if (hasInterval && !scheduledFor.HasValue && !IsFromScheduler())
            scheduledFor = NextMinuteBoundary(DateTime.Now);

        return new ParsedSmsFlags(
            positional.ToArray(),
            repeat,
            interval,
            scheduledFor,
            withoutSchedule.ToArray(),
            Error: null);

        static ParsedSmsFlags Fail(string err) =>
            new(Array.Empty<string>(), 1, TimeSpan.Zero, null, Array.Empty<string>(), err);
    }

    /// <summary>
    /// True iff this <c>psst</c> process was spawned by a launcher
    /// <c>.cmd</c> registered by <see cref="ScheduledTaskRegistrar"/>.
    /// The launcher sets <c>PSST_FROM_SCHEDULE=1</c> in its environment
    /// before invoking <c>psst.exe</c> so deferred fires can suppress
    /// the implicit <c>--schedule now</c> branch and actually run the
    /// send path instead of recursively re-scheduling themselves.
    /// </summary>
    private static bool IsFromScheduler() =>
        string.Equals(
            Environment.GetEnvironmentVariable("PSST_FROM_SCHEDULE"),
            "1",
            StringComparison.Ordinal);

    /// <summary>
    /// Earliest fire-time for a scheduled send, which fires on whole minutes
    /// (the precision Task Scheduler's /ST had). Returns the next whole-minute boundary
    /// strictly after <paramref name="now"/>, with a one-minute cushion
    /// when we're within 5 seconds of the boundary so the registration
    /// call doesn't race the trigger.
    /// </summary>
    private static DateTime NextMinuteBoundary(DateTime now)
    {
        var next = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Local)
            .AddMinutes(1);
        if (next - now < TimeSpan.FromSeconds(5))
            next = next.AddMinutes(1);
        return next;
    }
}
