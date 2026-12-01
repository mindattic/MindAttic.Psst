using MindAttic.Psst.Cli;

PsstLog.Open();
try
{
    return await new PsstCli().RunAsync(args);
}
finally
{
    PsstLog.Close();
}
