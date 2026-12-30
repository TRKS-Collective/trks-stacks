using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Note = System.Collections.Generic.KeyValuePair<string, string>;
using FindNotes = System.Func<string, System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>>>;
using FindText = System.Func<string, object[], string>;

namespace TrksStacks.Shared;

public enum ConsoleModState
{
    Active,

    /// <summary>It runs, but decided to do nothing.</summary>
    Off,

    /// <summary>An admin switched it off in the settings of the server.</summary>
    Disabled,
    Failed,
    MissingDependency,
    NotLoaded,

    /// <summary>A second file of a mod that is loaded.</summary>
    Duplicate
}

/// <param name="Notes">Kind and text, see the kinds in ConsoleReport.</param>
public sealed record ConsoleMod(string Id, string Name, string Version, ConsoleModState State, List<Note> Notes);

/// <summary>Finds out for the start message which TRKS mods are there and how they are doing. It only collects, ConsoleReport shows it.</summary>
public class ConsoleMods
{
    private const string IdPrefix = "trks", Author = "TRKS-Collective";
    private static readonly string[] OlderMods = ["afkmod"];

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;

    private sealed record ModFile(string FileName, string Id, string Name, string Version, List<ModDependency> Dependencies);

    public ConsoleMods(ICoreServerAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    public List<Mod> Loaded => api.ModLoader.Mods.Where(mod => IsOurs(mod.Info!.ModID!, mod.Info!.Authors)).OrderBy(mod => mod.Info!.Name).ToList();

    /// <param name="findNotes">Returns what a loaded mod says about itself.</param>
    /// <param name="text">Returns a text of the start message.</param>
    public List<ConsoleMod> Find(FindNotes findNotes, FindText text)
    {
        var loaded = Loaded;
        var found = loaded.Select(mod => Describe(mod, findNotes(mod.Info!.ModID!).ToList(), text)).ToList();
        var files = FindOtherFiles(loaded);
        var disabled = files.Count == 0 ? [] : FindDisabled();
        found.AddRange(files.Select(file => Describe(file, loaded.Find(mod => mod.Info!.ModID == file.Id), disabled, text)));
        return found.OrderBy(mod => mod.Name).ToList();
    }

    private ConsoleMod Describe(Mod mod, List<Note> notes, FindText text)
    {
        var state = notes.Exists(note => note.Key == ConsoleReport.Off) ? ConsoleModState.Off : ConsoleModState.Active;

        // The game takes a mod system off its list when an error stops its start.
        if (mod.Info!.Type == EnumModType.Code && !api.ModLoader.Systems.Any(system => system.Mod == mod))
        {
            state = ConsoleModState.Failed;
            notes.Insert(0, new(ConsoleReport.Off, text("failed", [])));
        }
        return new ConsoleMod(mod.Info!.ModID!, mod.Info!.Name!, mod.Info!.Version!, state, notes);
    }

    private ConsoleMod Describe(ModFile file, Mod? active, HashSet<string> disabled, FindText text)
    {
        ConsoleMod Result(ConsoleModState state, params string[] notes)
            => new(file.Id, file.Name, file.Version, state, notes.Select(note => new Note(ConsoleReport.Off, note)).ToList());

        if (active != null) return Result(ConsoleModState.Duplicate, text("duplicate", [file.FileName, active.Info!.Version!]));

        // The game takes both forms.
        if (disabled.Contains(file.Id) || disabled.Contains($"{file.Id}@{file.Version}")) return Result(ConsoleModState.Disabled);

        var missing = file.Dependencies.Where(dependency => !IsThere(dependency)).ToList();
        if (missing.Count == 0) return Result(ConsoleModState.NotLoaded, text("not-loaded", [file.FileName]));
        return Result(ConsoleModState.MissingDependency, missing
            .Select(dependency => dependency.Version is "" or "*" ? text("missing-any", [dependency.ModID]) : text("missing", [dependency.ModID, dependency.Version])).ToArray());
    }

    private static bool IsOurs(string modId, IEnumerable<string>? authors)
        => modId.StartsWith(IdPrefix, StringComparison.Ordinal) || OlderMods.Contains(modId) || authors?.Contains(Author) == true;

    private bool IsThere(ModDependency dependency)
        => api.ModLoader.GetMod(dependency.ModID) is { } mod
            && (dependency.Version is "" or "*" || mod.Info!.Version == dependency.Version || GameVersion.IsNewerVersionThan(mod.Info!.Version, dependency.Version));

    /// <summary>The API does not hand out this setting, so it is read from the file.</summary>
    private HashSet<string> FindDisabled()
    {
        try
        {
            var config = JObject.Parse(File.ReadAllText(Path.Combine(GamePaths.Config, "serverconfig.json")));
            return config["WorldConfig"]?["DisabledMods"] is JArray mods ? mods.Select(mod => mod.ToString()).ToHashSet() : [];
        }
        catch (Exception e)
        {
            // Then the mod counts as not loaded.
            logger.VerboseDebug("Could not read which mods are switched off: {0}", e.Message);
            return [];
        }
    }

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
