namespace MindAttic.Psst.Tests;

using MindAttic.Psst;
using MindAttic.Psst.Sms;
using MindAttic.Psst.Sound;
using NUnit.Framework;

public class NotifyResultTests
{
    [Test]
    public void SmsSent_FalseWhenNoTransport()
    {
        var r = new NotifyResult(null, null);
        Assert.That(r.SmsSent, Is.False);
        Assert.That(r.SoundPlayed, Is.False);
    }

    [Test]
    public void SmsSent_FalseWhenTheSendFailed()
    {
        var r = new NotifyResult(PsstPlayResult.Ok("MP3"), new SmsResult(false, "Email-to-SMS", "smtp boom"));
        Assert.That(r.SmsSent, Is.False);
        Assert.That(r.SoundPlayed, Is.True);
    }

    [Test]
    public void SmsSent_TrueWhenTheSendSucceeded()
    {
        var r = new NotifyResult(PsstPlayResult.Ok("MP3"), new SmsResult(true, "Email-to-SMS", "sent"));
        Assert.That(r.SmsSent, Is.True);
    }

    [Test]
    public void SoundPlayed_FalseWhenSoundFailed()
    {
        var r = new NotifyResult(PsstPlayResult.Fail("no audio"), null);
        Assert.That(r.SoundPlayed, Is.False);
    }
}
