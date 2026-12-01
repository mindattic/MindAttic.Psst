namespace MindAttic.Psst;

using MindAttic.Psst.Configuration;
using MindAttic.Psst.Sms;
using MindAttic.Psst.Sound;

/// <summary>
/// Orchestrates the notification pipeline: kicks off the Psst sound and the
/// SMS dispatch concurrently, then dispatches the message through the
/// email-to-SMS transport, the only one Psst has.
/// </summary>
public sealed class PsstNotifier : IAsyncDisposable
{
    private readonly ISmsClient? _client;
    private readonly Func<CancellationToken, Task<PsstPlayResult>> _playSound;

    public PsstNotifier(PsstConfiguration config)
        : this(BuildClient(config), PsstSoundPlayer.PlayAsync)
    {
    }

    /// <summary>
    /// Test seam: inject the SMS transport (null when none is configured) and
    /// the sound-playing function directly. Not exposed publicly to keep the
    /// supported API surface limited to the configuration-driven constructor.
    /// </summary>
    internal PsstNotifier(
        ISmsClient? client,
        Func<CancellationToken, Task<PsstPlayResult>> playSound)
    {
        _client = client;
        _playSound = playSound;
    }

    /// <summary>
    /// Play the Psst sound (unless <paramref name="silent"/>) and dispatch
    /// <paramref name="message"/> through the SMS transport when one is configured.
    /// Sound and SMS run concurrently; neither blocks the other.
    /// </summary>
    public async Task<NotifyResult> NotifyAsync(
        string message,
        bool silent = false,
        CancellationToken cancellationToken = default)
    {
        var soundTask = silent
            ? Task.FromResult(PsstPlayResult.Fail("silent"))
            : _playSound(cancellationToken);

        var smsTask = _client is null
            ? Task.FromResult<SmsResult?>(null)
            : SendAsync(_client, message, cancellationToken);

        await Task.WhenAll(soundTask, smsTask);
        return new NotifyResult(silent ? null : soundTask.Result, smsTask.Result);
    }

    private static async Task<SmsResult?> SendAsync(ISmsClient client, string message, CancellationToken cancellationToken) =>
        await client.SendAsync(message, cancellationToken);

    /// <summary>
    /// Tear down the client when it holds an open resource (e.g.
    /// <see cref="EmailSmsClient"/>'s persistent SMTP session).
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_client is IAsyncDisposable ad)
        {
            try { await ad.DisposeAsync(); }
            catch { /* best effort: the process is usually exiting */ }
        }
    }

    private static ISmsClient? BuildClient(PsstConfiguration config)
    {
        // Recipients = explicit `toEmail` (if any) plus the auto-fanout derived
        // from `to`'s 10-digit form across every known US carrier gateway.
        // Wrong-carrier gateways silently drop; the recipient's real carrier
        // delivers. When nothing is wired up (missing creds, no recipient) there
        // is no client and the caller reports "no SMS transport configured".
        var derived = CarrierGateways.BuildFanout(config.RecipientPhoneNumber);
        var combined = CarrierGateways.Combine(config.RecipientEmailSmsAddress, derived);
        // `emailTo` mailboxes ride the same SMTP session, as ordinary emails with a subject.
        if (config.Email is not null && (!string.IsNullOrWhiteSpace(combined) || config.RecipientInbox is not null))
            return new EmailSmsClient(config.Email, combined ?? "", config.RecipientInbox);
        return null;
    }
}

/// <summary>Snapshot of one <see cref="PsstNotifier.NotifyAsync"/> call.</summary>
/// <param name="Sound">The sound result, or null when the call was silent.</param>
/// <param name="Sms">The send result, or null when no SMS transport is configured.</param>
public sealed record NotifyResult(PsstPlayResult? Sound, SmsResult? Sms)
{
    public bool SoundPlayed => Sound?.Success == true;
    public bool SmsSent => Sms?.Success == true;
}
