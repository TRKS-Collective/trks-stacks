using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Notes = System.Func<string, System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>>>;

namespace TrksStacks.Shared;

/// <summary>
/// The start message of all TRKS mods in the console of a dedicated server: logo, every installed TRKS mod with its state, missing
/// dependencies, the result of the update check as soon as it is there, and where to reach us. Single player never shows it.
/// To use it in another TRKS mod: copy this file, ConsoleText.cs, UpdateNews.cs, DebugCommand.cs and the texts "console-...".
/// The mods share plain .NET types, so they need no reference to each other. The newest copy of this class on the server prints for all.
/// </summary>
public class ConsoleReport
{
    /// <summary>Kinds of notes below a mod. A copy that does not know a kind shows the text without a mark.</summary>
    public const string Off = "off", Info = "info", Works = "works", Warning = "warning";

    // Raise it with every change of the output, so the newest copy prints.
    private const int Revision = 1;

    // Every TRKS mod has to use the same keys and types.
    private const string PrintersKey = "trks-console-printers", NotesKey = "trks-console-notes", SettingsKey = "trks-console-settings";
    private const string ReportSetting = "report", LogoSetting = "logo";

    private const string IdPrefix = "trks", Author = "TRKS-Collective";
    private static readonly string[] OlderMods = ["afkmod"];

    // Below the message. The first one is the best way to reach us.
    private static readonly (string Name, string Address)[] Links =
    [
        ("Discord", "https://discord.gg/jAdVBVCfq"),
        ("GitHub", "https://github.com/TRKS-Collective"),
        ("Website", "https://trks-collective.dev")
    ];

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;
    private readonly Dictionary<string, Notes> notes;
    private readonly Dictionary<string, string> settings;
    private UpdateNews? news;

    private sealed record ModFile(string FileName, string Id, string Name, string Version, List<ModDependency> Dependencies);

    /// <summary>Create it first in StartServerSide, also if the mod then decides to stay off.</summary>
    /// <param name="enabled">False switches the message off for all TRKS mods.</param>
    /// <param name="logo">"auto", "full", "plain" or "off". The first mod that says something else than "auto" decides.</param>
    /// <param name="ownNotes">Gets a language and returns kind and text of each line below the mod. Asked when the server is ready.</param>
    public ConsoleReport(ICoreServerAPI api, Mod mod, bool enabled, string? logo, Notes ownNotes)
    {
        this.api = api;
        logger = mod.Logger;
        notes = ObjectCacheUtil.GetOrCreate(api, NotesKey, () => new Dictionary<string, Notes>());
        settings = ObjectCacheUtil.GetOrCreate(api, SettingsKey, () => new Dictionary<string, string>());
        if (!api.Server.IsDedicated) return;

        notes[mod.Info!.ModID!] = ownNotes;
        if (!enabled) settings[ReportSetting] = "off";
        if (!string.IsNullOrWhiteSpace(logo) && !logo.Equals("auto", StringComparison.OrdinalIgnoreCase)) settings.TryAdd(LogoSetting, logo.ToLowerInvariant());

        var printers = ObjectCacheUtil.GetOrCreate(api, PrintersKey, () => new List<KeyValuePair<int, Action>>());
        printers.Add(new(Revision, Print));
        if (printers.Count > 1) return;

        // All mods have started then, whatever the order was.
        void PrintNewest() => printers.MaxBy(printer => printer.Key).Value();
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, PrintNewest);
        DebugCommand.Add(api, "console", "debug-console", (_, language) =>
        {
            if (settings.GetValueOrDefault(ReportSetting) == "off") return (false, PlayerText.In(language, "debug-console-off"));
            PrintNewest();
            foreach (var update in UpdateNews.Samples(api)) api.Logger.Notification("{0}{1}", DebugCommand.Mark, Describe(update));
            return (true, PlayerText.In(language, "debug-console-done"));
        });
    }

    private static string Text(string key, params object[] args) => PlayerText.In(Lang.CurrentLocale, "console-" + key, args);

    private void Print()
    {
        if (settings.GetValueOrDefault(ReportSetting) == "off") return;
        try
        {
            var text = new ConsoleText();
            AddMods(text);
            text.Line().Add("   ").Add(Text("updates") + " ", ConsoleColor.Yellow).Add(Text(UpdateNews.IsRunning(api) ? "updates-running" : "updates-off"));
            AddLinks(text);
            text.Print(api.Logger, settings.GetValueOrDefault(LogoSetting));

            if (!UpdateNews.IsRunning(api)) return;
            if (news != null)
            {
                // A test prints the message again. The check goes on by itself, so only repeat what is known.
                if (UpdateCheck.LastResult(api) is { } success) PrintFirstResult(success, ActiveModsMessage.FindUpdates(api));
                return;
            }
            news = new UpdateNews(api, PrintUpdates, PrintFirstResult);
            news.Start();
        }
        catch (Exception e)
        {
            // It is only a message. The server must start in any case.
            logger.Warning("Could not show the start message: {0}", e.Message);
        }
    }

    private static void AddLinks(ConsoleText text)
    {
        text.Line();
        text.Line().Add("   ").Add(Text("credits", Author), ConsoleColor.White);
        int width = Links.Max(link => link.Name.Length);
        foreach (var (name, address) in Links) text.Line().Add($"   {name.PadRight(width)}  ", ConsoleColor.Magenta).Add(address, ConsoleColor.Cyan);
    }

    private void AddMods(ConsoleText text)
    {
        var loaded = api.ModLoader.Mods.Where(mod => IsOurs(mod.Info!.ModID!, mod.Info!.Authors)).OrderBy(mod => mod.Info!.Name).ToList();
        var others = FindOtherFiles(loaded);
        int nameWidth = loaded.Select(mod => mod.Info!.Name!.Length).Concat(others.Select(file => file.Name.Length)).DefaultIfEmpty().Max();
        int versionWidth = loaded.Select(mod => mod.Info!.Version!.Length).Concat(others.Select(file => file.Version.Length)).DefaultIfEmpty().Max();
        void AddMod(string name, string version, bool active) => text.Line()
            .Add($"   {name.PadRight(nameWidth)}  ", ConsoleColor.Magenta)
            .Add($"{version.PadRight(versionWidth)}  ", ConsoleColor.Cyan)
            .Add(Text(active ? "active" : "inactive"), active ? ConsoleColor.Green : ConsoleColor.Red);

        foreach (var mod in loaded)
        {
            var lines = notes.TryGetValue(mod.Info!.ModID!, out var find) ? find(Lang.CurrentLocale).ToList() : [];

            // The game takes a mod system off its list when an error stops its start.
            bool hasStarted = mod.Info!.Type != EnumModType.Code || api.ModLoader.Systems.Any(system => system.Mod == mod);
            if (!hasStarted) lines.Insert(0, new(Off, Text("failed")));
            AddMod(mod.Info!.Name!, mod.Info!.Version!, lines.All(line => line.Key != Off));
            foreach (var (kind, line) in lines) AddNote(text, kind, line);
        }
        foreach (var file in others)
        {
            var newer = loaded.Find(mod => mod.Info!.ModID == file.Id);
            AddMod(file.Name, file.Version, false);
            var missing = file.Dependencies.Where(dependency => !IsThere(dependency)).ToList();
            foreach (var dependency in missing) AddNote(text, Off, Text(dependency.Version is "" or "*" ? "missing-any" : "missing", dependency.ModID, dependency.Version));
            if (missing.Count == 0) AddNote(text, Off, newer != null ? Text("duplicate", file.FileName, newer.Info!.Version!) : Text("not-loaded", file.FileName));
        }

        text.Line();
        bool complete = others.All(file => file.Dependencies.All(IsThere));
        text.Line().Add("   ").Add(Text("dependencies") + " ", ConsoleColor.Yellow).Add(complete ? Text("dependencies-ok", GameVersion.ShortGameVersion) : Text("dependencies-missing"));
    }

    private static void AddNote(ConsoleText text, string kind, string note)
    {
        var (mark, color) = kind switch
        {
            Works => ("+", ConsoleColor.Green),
            Warning or Off => ("!", ConsoleColor.Yellow),
            _ => ("-", ConsoleColor.Gray)
        };
        text.Line().Add($"     {mark} ", color).Add(note);
    }

    private void PrintFirstResult(bool success, List<AvailableUpdate> updates)
    {
        if (updates.Count > 0) PrintUpdates(updates);
        else api.Logger.Notification("{0}", Text(success ? "updates-none" : "updates-failed"));
    }

    // As ordinary log lines, because the server is already running and other lines are around them.
    private void PrintUpdates(List<AvailableUpdate> updates)
    {
        foreach (var update in updates) api.Logger.Notification("{0}", Describe(update));
    }

    private static string Describe(AvailableUpdate update)
        => Text("update", update.Name, update.Installed, update.Newest, update.GitHubDownload != "" ? update.GitHubDownload : update.ModDbLink);

    private static bool IsOurs(string modId, IEnumerable<string>? authors)
        => modId.StartsWith(IdPrefix, StringComparison.Ordinal) || OlderMods.Contains(modId) || authors?.Contains(Author) == true;

    private bool IsThere(ModDependency dependency)
        => api.ModLoader.GetMod(dependency.ModID) is { } mod
            && (dependency.Version is "" or "*" || mod.Info!.Version == dependency.Version || GameVersion.IsNewerVersionThan(mod.Info!.Version, dependency.Version));

    /// <summary>The game only hands out the mods that it loaded, so the others are read from the Mods folders.</summary>
    private List<ModFile> FindOtherFiles(List<Mod> loaded)
    {
        var found = new List<ModFile>();
        var folders = api.ModLoader.GetType().GetProperty("ModSearchPaths")?.GetValue(api.ModLoader) as IEnumerable<string> ?? [GamePaths.DataPathMods];
        var loadedFiles = loaded.Select(mod => mod.SourcePath).ToHashSet();
        foreach (string path in folders.Select(Path.GetFullPath).Distinct().Where(Directory.Exists).SelectMany(Directory.EnumerateFileSystemEntries))
        {
            string fileName = Path.GetFileName(path);
            if (fileName.StartsWith('.') || !fileName.Contains(IdPrefix, StringComparison.OrdinalIgnoreCase) || loadedFiles.Contains(path)) continue;
            try
            {
                if (ReadInfo(path) is { } file && IsOurs(file.Id, null)) found.Add(file);
            }
            catch (Exception e)
            {
                logger.VerboseDebug("Could not read the mod info of {0}: {1}", fileName, e.Message);
            }
        }
        return found;
    }

    private static ModFile? ReadInfo(string path)
    {
        string json;
        if (Directory.Exists(path))
        {
            string file = Path.Combine(path, "modinfo.json");
            if (!File.Exists(file)) return null;
            json = File.ReadAllText(file);
        }
        else
        {
            if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return null;
            using var zip = ZipFile.OpenRead(path);
            if (zip.GetEntry("modinfo.json") is not { } entry) return null;
            using var reader = new StreamReader(entry.Open());
            json = reader.ReadToEnd();
        }

        var info = JObject.Parse(json);
        string Value(string name) => info.GetValue(name, StringComparison.OrdinalIgnoreCase)?.ToString() ?? "";
        var dependencies = info.GetValue("dependencies", StringComparison.OrdinalIgnoreCase) as JObject;
        return new ModFile(Path.GetFileName(path), Value("modid"), Value("name"), Value("version"),
            dependencies?.Properties().Select(property => new ModDependency(property.Name, property.Value.ToString())).ToList() ?? []);
    }
}
