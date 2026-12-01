namespace MindAttic.Psst.Cli.Commands;

using MindAttic.Psst.Contacts;

/// <summary>
/// <c>psst contacts [list|add|rm]</c>: the contact book.
/// </summary>
internal static class ContactsCommand
{
    /// <summary>Top-level dispatch for the <c>contacts</c> subcommand.</summary>
    internal static int Run(string[] args)
    {
        var sub = args.Length == 0 ? "list" : args[0].ToLowerInvariant();
        return sub switch
        {
            "list" or "ls"               => ContactsList(),
            "add"                        => ContactsAdd(args.Skip(1).ToArray()),
            "rm" or "remove" or "del"    => ContactsRemove(args.Skip(1).ToArray()),
            _                            => ContactsUsage(sub),
        };
    }

    private static int ContactsList()
    {
        var load = ContactStore.TryLoad();
        var book = load.Book;
        var path = ContactStore.GetPath();
        if (load.Error is not null)
            Console.Error.WriteLine($"warning: {load.Error}");
        Console.WriteLine($"Contact book ({path}):");
        if (book.Contacts.Count == 0)
        {
            Console.WriteLine("  (empty)");
            Console.WriteLine();
            Console.WriteLine("Add one with:  psst contacts add <name> <phone>");
            return 0;
        }
        var nameWidth = book.Contacts.Max(c => c.Name.Length);
        var phoneWidth = book.Contacts.Max(c => c.Phone.Length);
        foreach (var c in book.Contacts)
            Console.WriteLine($"  {c.Name.PadRight(nameWidth)}  {c.Phone.PadRight(phoneWidth)}");
        return 0;
    }

    private static int ContactsAdd(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("usage: psst contacts add <name> <phone>");
            return 1;
        }

        var (requestedName, phone) = (args[0], args[1]);

        var addLoad = ContactStore.TryLoad();
        if (addLoad.Error is not null)
        {
            PsstLog.For("Contacts").Error("contact {Name:l} not added: the contact book is unreadable", requestedName);
            Console.Error.WriteLine($"error: {addLoad.Error}");
            Console.Error.WriteLine("Refusing to add — fix or remove contacts.json first to avoid clobbering existing entries.");
            return 1;
        }
        var book = addLoad.Book;

        // Case-insensitive collision check: if "Ryan" exists and the user
        // adds "ryan", auto-suffix to the first available "<name>N" (N≥2)
        // and warn. Matches the convention the user wanted: ryan, ryan2,
        // ryan3, … — first instance unsuffixed.
        var finalName = NextAvailableContactName(book, requestedName);
        if (!finalName.Equals(requestedName, StringComparison.Ordinal))
            Console.Error.WriteLine($"warning: '{requestedName}' already exists (case-insensitive); saving as '{finalName}'");

        try
        {
            var added = book.WithAdded(new Contact(finalName, phone));
            ContactStore.Save(added);
            PsstLog.For("Contacts").Information("contact {Name:l} added", finalName);
            Console.WriteLine($"added '{finalName}' → {phone}");
            return 0;
        }
        catch (Exception ex)
        {
            PsstLog.For("Contacts").Error(ex, "contact {Name:l} could not be added", finalName);
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Walk numeric suffixes starting at 2 and return the first
    /// <c>baseName + N</c> that isn't already taken (case-insensitive).
    /// Returns <paramref name="baseName"/> unchanged when no collision
    /// exists.
    /// </summary>
    private static string NextAvailableContactName(ContactBook book, string baseName)
    {
        bool Exists(string name) =>
            book.Contacts.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (!Exists(baseName)) return baseName;
        var n = 2;
        while (Exists(baseName + n)) n++;
        return baseName + n;
    }

    private static int ContactsRemove(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("usage: psst contacts rm <name>");
            return 1;
        }
        var rmLoad = ContactStore.TryLoad();
        if (rmLoad.Error is not null)
        {
            Console.Error.WriteLine($"error: {rmLoad.Error}");
            return 1;
        }
        var book = rmLoad.Book;
        var updated = book.WithoutContact(args[0]);
        if (updated is null)
        {
            Console.Error.WriteLine($"no contact named '{args[0]}'");
            return 1;
        }
        ContactStore.Save(updated);
        PsstLog.For("Contacts").Information("contact {Name:l} removed", args[0]);
        Console.WriteLine($"removed '{args[0]}'");
        return 0;
    }

    private static int ContactsUsage(string sub)
    {
        Console.Error.WriteLine($"unknown contacts subcommand: {sub}");
        Console.Error.WriteLine();
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  psst contacts [list]             List all contacts");
        Console.Error.WriteLine("  psst contacts add <name> <phone> Add a contact");
        Console.Error.WriteLine("  psst contacts rm <name>          Remove a contact");
        return 1;
    }
}
