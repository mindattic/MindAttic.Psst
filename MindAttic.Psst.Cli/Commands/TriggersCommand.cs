namespace MindAttic.Psst.Cli.Commands;

using System.Text.Json;
using MindAttic.Psst.Cli.Triggers;

/// <summary>
/// <c>psst triggers [--json]</c> lists the trigger catalog; <c>psst triggers check</c> looks at one once.
/// </summary>
internal static class TriggersCommand
{
    /// <summary><c>psst triggers [--json]</c> lists the catalog; <c>psst triggers check &lt;spec&gt;</c> looks once.</summary>
    internal static int Run(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("check", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length < 2) { Console.Error.WriteLine(WhenCommand.Usage); return 1; }
            var (triggerName, triggerArgs, parseError) = TriggerCatalog.Parse(args[1]);
            triggerArgs = triggerArgs.Concat(args.Skip(2)).ToArray();
            var def = parseError is null ? TriggerCatalog.Find(triggerName) : null;
            if (def is null) { Console.Error.WriteLine($"error: {parseError ?? $"no trigger named '{triggerName}'"}"); return 1; }
            if (triggerArgs.Length < def.MinArgs || triggerArgs.Length > def.MaxArgs)
            {
                Console.Error.WriteLine($"error: {def.Name} takes {(def.MaxArgs == 0 ? "no arguments" : def.ArgsHelp)}");
                return 1;
            }
            var now = DateTime.Now;
            var probe = def.Probe(triggerArgs, new TriggerContext(now, now, null));
            var answer = !probe.Ok ? "cannot be read" : def.Kind == TriggerKind.Change ? $"value {probe.Fingerprint}" : probe.Holds ? "holds" : "does not hold";
            Console.WriteLine($"{TriggerCatalog.Describe(def.Name, triggerArgs)}: {answer}{(probe.Detail.Length > 0 ? $" — {probe.Detail}" : "")}");
            return probe.Ok ? 0 : 1;
        }

        if (args.Contains("--json"))
        {
            Console.WriteLine(JsonSerializer.Serialize(TriggerCatalog.All.Select(t => new
            {
                name = t.Name, aliases = t.Aliases, args = t.ArgsHelp, kind = t.Kind.ToString(), summary = t.Summary,
            }), new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        Console.WriteLine("Triggers for `psst when <Trigger[(args)]> [message]`:");
        Console.WriteLine();
        foreach (var t in TriggerCatalog.All)
        {
            var kind = t.Kind switch { TriggerKind.Change => "on change", TriggerKind.Pulse => "clock", _ => "when true" };
            Console.WriteLine($"  {(t.ArgsHelp.Length > 0 ? $"{t.Name}({t.ArgsHelp})" : t.Name)}   [{kind}]");
            Console.WriteLine($"      {t.Summary}");
        }
        Console.WriteLine();
        Console.WriteLine("Names match whatever the case or punctuation. Once by default; --recurring keeps watching.");
        Console.WriteLine("A single moment in time is `psst remind --at <when> <message>`.");
        return 0;
    }
}
