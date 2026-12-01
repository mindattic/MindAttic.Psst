using MindAttic.Psst.Cli;
using NUnit.Framework;

/// <summary>
/// Points psst's log at a temp file for the whole run, so tests that drive the CLI never
/// write into the MindAttic.Log.db Vault assigns the real app (M.PSST-T17).
/// </summary>
[SetUpFixture]
public sealed class LogFixture
{
    private string? directory;

    [OneTimeSetUp]
    public void OpenTempLog()
    {
        directory = Path.Combine(Path.GetTempPath(), "psst-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        PsstLog.Open(Path.Combine(directory, "MindAttic.Log.db"));
    }

    [OneTimeTearDown]
    public void CloseTempLog()
    {
        PsstLog.Close();
        try { if (directory is not null) Directory.Delete(directory, recursive: true); }
        catch (IOException) { /* SQLite may still hold the file a moment; the temp folder is the OS's to clear */ }
    }
}
