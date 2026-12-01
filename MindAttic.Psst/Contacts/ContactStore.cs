namespace MindAttic.Psst.Contacts;

using System.Text.Json;
using System.Text.Json.Serialization;
using MindAttic.Psst.Configuration;

/// <summary>
/// JSON persistence for the Psst contact book. The file lives next to
/// <c>settings.json</c> in the per-app roaming bucket so it's user-editable
/// by hand.
///
/// <para>Path: <c>%APPDATA%\MindAttic\Psst\contacts.json</c></para>
/// <para>Schema:</para>
/// <code>
/// {
///   "contacts": [
///     { "name": "Ryan",  "phone": "+19203764617" },
///     { "name": "Alice", "phone": "+15551234567", "defaultVia": "email" }
///   ]
/// }
/// </code>
/// <para>
/// <c>defaultVia</c> is optional and serialized as the lowercase
/// <see cref="PsstVia"/> name; omitted or null means "no per-contact
/// preference" (falls back to the project default).
/// </para>
/// </summary>
public static class ContactStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters =
        {
            // Serialize PsstVia as a lowercase string ("email") so the
            // on-disk schema stays human-editable and matches the values
            // PsstViaResolver accepts.
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
        },
    };

    /// <summary>Full path to <c>%APPDATA%\MindAttic\Psst\contacts.json</c>.</summary>
    public static string GetPath() =>
        Path.Combine(PsstConfigurationSources.GetAppDataDirectory(), "contacts.json");

    /// <summary>
    /// Read the contact book from disk. Returns <see cref="ContactBook.Empty"/>
    /// when the file doesn't exist or fails to parse — callers that need to
    /// distinguish "no file" from "broken file" should use <see cref="TryLoad"/>.
    /// </summary>
    public static ContactBook Load() => TryLoad().Book;

    /// <summary>
    /// Outcome of a contacts.json read. <see cref="Book"/> is always populated
    /// (falls back to <see cref="ContactBook.Empty"/> on missing/broken file);
    /// <see cref="Error"/> is non-null when malformed entries were skipped
    /// (the book then holds the good ones, M.PSST-T82) or when the file
    /// existed but failed to parse — letting the CLI surface "your contacts.json is broken"
    /// instead of silently pretending the user has no contacts.
    /// </summary>
    public sealed record LoadResult(ContactBook Book, string? Error);

    /// <summary>
    /// Read the contact book and report whether parsing the on-disk file
    /// failed. Missing file is <em>not</em> an error (it's the empty-state
    /// case); skipped malformed entries, malformed JSON or I/O failure populate <see cref="LoadResult.Error"/>.
    /// </summary>
    public static LoadResult TryLoad()
    {
        var path = GetPath();
        if (!File.Exists(path)) return new LoadResult(ContactBook.Empty, null);
        try
        {
            var json = File.ReadAllText(path);
            var doc = JsonSerializer.Deserialize<ContactsFile>(json, JsonOptions);
            var contacts = doc?.Contacts ?? new List<Contact>();
            // A hand-edited entry with no name or phone would crash every lookup later: skip it and say
            // so, keeping every good contact (M.PSST-T64, M.PSST-T82).
            var good = new List<Contact>();
            var skipped = new List<int>();
            for (var i = 0; i < contacts.Count; i++)
            {
                if (contacts[i] is null || string.IsNullOrWhiteSpace(contacts[i].Name) || string.IsNullOrWhiteSpace(contacts[i].Phone))
                    skipped.Add(i + 1);
                else
                    good.Add(contacts[i]);
            }
            var warning = skipped.Count == 0 ? null
                : $"{path}: skipped contact{(skipped.Count == 1 ? "" : "s")} #{string.Join(", #", skipped)} (no name or phone)";
            return new LoadResult(new ContactBook(good), warning);
        }
        catch (Exception ex)
        {
            return new LoadResult(ContactBook.Empty, $"could not read {path}: {ex.Message}");
        }
    }

    /// <summary>
    /// Write the contact book to disk, creating the directory if needed.
    /// Overwrites the file atomically via a temp-file swap so a crash mid-
    /// write can't truncate the user's contact list.
    /// </summary>
    public static void Save(ContactBook book)
    {
        var path = GetPath();
        var dir = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(dir);

        var doc = new ContactsFile { Contacts = book.Contacts.ToList() };
        var json = JsonSerializer.Serialize(doc, JsonOptions);

        var tmp = path + ".tmp";
        File.WriteAllText(tmp, json);
        if (File.Exists(path)) File.Replace(tmp, path, destinationBackupFileName: null);
        else File.Move(tmp, path);
    }

    private sealed class ContactsFile
    {
        public List<Contact> Contacts { get; set; } = new();
    }
}
