using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Notes = System.Func<string, System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>>>;

namespace TrksStacks.Shared;

/// <summary>
/// The start message of all TRKS mods in the console of a dedicated server: logo, server, every installed TRKS mod with its state, mods of
/// others that ours work with, missing dependencies, the update check and where to reach us. The result of the update check follows as a
/// table as soon as it is there. Single player never shows it.
/// To use it in another TRKS mod: copy this file, ConsoleMods.cs, ConsoleText.cs, UpdateNews.cs, DebugCommand.cs and the texts "console-...".
/// The mods share plain .NET types, so they need no reference to each other. The newest copy of this class on the server prints for all.
/// </summary>
public class ConsoleReport
{
    /// <summary>Kinds of notes below a mod. A copy that does not know a kind shows the text without a mark.</summary>
    public const string Off = "off", Info = "info", Warning = "warning";

    /// <summary>
    /// Kinds of notes about a mod of somebody else that ours works with, or should. They have their own section. The text is the name of that
    /// mod, a line break and what it is about.
    /// </summary>
    public const string Works = "works", Incompatible = "incompatible";

    // Raise it with every change of the output, so the newest copy prints.
    private const int Revision = 2;

    // Every TRKS mod has to use the same keys and types.
    private const string PrintersKey = "trks-console-printers", NotesKey = "trks-console-notes", SettingsKey = "trks-console-settings";
    private const string ReportSetting = "report", LogoSetting = "logo";

    private const string UpdateSources = "GitHub / Vintage Story ModDB";

    // The first one is the best way to reach us.
    private static readonly (string Name, string Address)[] Links =
    [
        ("Discord", "https://discord.gg/jAdVBVCfq"),
        ("GitHub", "https://github.com/TRKS-Collective"),
        ("Website", "https://trks-collective.dev")
    ];

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;
    private readonly ConsoleMods mods;
    private readonly Dictionary<string, Notes> notes;
    private readonly Dictionary<string, string> settings;
    private UpdateNews? news;

    /// <summary>Create it first in StartServerSide, also if the mod then decides to stay off.</summary>
    /// <param name="enabled">False switches the message off for all TRKS mods.</param>
    /// <param name="logo">"auto", "full", "plain" or "off". The first mod that says something else than "auto" decides.</param>
    /// <param name="ownNotes">Gets a language and returns kind and text of each note of the mod. Asked when the server is ready.</param>
    public ConsoleReport(ICoreServerAPI api, Mod mod, bool enabled, string? logo, Notes ownNotes)
    {
        this.api = api;
        logger = mod.Logger;
        mods = new ConsoleMods(api, logger);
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
            PrintUpdates(true, UpdateNews.Samples(api));
            return (true, PlayerText.In(language, "debug-console-done"));
        });
    }

    private static string Text(string key, params object[] args) => PlayerText.In(Lang.CurrentLocale, "console-" + key, args);

    private static string Status(string key) => $"[ {Text("state-" + key)} ]";

    private void Print()
    {
        if (settings.GetValueOrDefault(ReportSetting) == "off") return;
        try
        {
            var found = mods.Find(id => notes.TryGetValue(id, out var find) ? find(Lang.CurrentLocale) : [], Text);
            var text = new ConsoleText().Banner();
            AddEnvironment(text);
            AddMods(text, found);
            AddIntegrations(text, found);
            AddDependencies(text, found);
            AddUpdateService(text);
            AddLinks(text);
            AddEnd(text, found);
            text.Print(api.Logger, settings.GetValueOrDefault(LogoSetting));

            if (!UpdateNews.IsRunning(api)) return;
            if (news != null)
            {
                // A test prints the message again. The check goes on by itself, so only repeat what is known.
                if (UpdateCheck.LastResult(api) is { } success) PrintUpdates(success);
                return;
            }
            news = new UpdateNews(api, _ => PrintUpdates(UpdateCheck.LastResult(api) ?? true), (success, _) => PrintUpdates(success));
            news.Start();
        }
        catch (Exception e)
        {
            // It is only a message. The server must start in any case.
            logger.Warning("Could not show the start message: {0}", e.Message);
        }
    }

    /// <summary>Names on the left, values on the right.</summary>
    private static void AddPairs(ConsoleText text, params (string Name, string Value, ConsoleColor Color)[] pairs)
    {
        int width = Math.Max(20, Width(pairs.Select(pair => pair.Name)));
        foreach (var (name, value, color) in pairs) text.Line().Add($"   {name.PadRight(width)}", ConsoleText.Quiet).Add(value, color);
    }

    /// <summary>The longest text and some space behind it.</summary>
    private static int Width(IEnumerable<string> texts) => texts.Max(text => text.Length) + 3;

    private void AddEnvironment(ConsoleText text)
    {
        // The constants in GameVersion are those of the version that this mod was built for.
        string game = api.ModLoader.GetMod("game")?.Info?.Version ?? GameVersion.ShortGameVersion;
        string channel = GameVersion.GetReleaseType(game) switch
        {
            EnumReleaseType.Stable => "stable",
            EnumReleaseType.Candidate => "candidate",
            EnumReleaseType.Preview => "preview",
            _ => "development"
        };
        text.Section(Text("environment"));
        AddPairs(text,
            (Text("game-version"), "Vintage Story " + game, ConsoleText.Cyan),
            (Text("server-type"), Text("server-dedicated"), ConsoleText.Main),
            (Text("channel"), Text("channel-" + channel), ConsoleText.Main),
            (Text("runtime"), ".NET " + Environment.Version, ConsoleText.Main),
            (Text("revision"), $"{Revision}.0", ConsoleText.Main));
    }

    private static void AddMods(ConsoleText text, List<ConsoleMod> found)
    {
        text.Section(Text("mods"));
        int nameWidth = Math.Max(25, Width(found.Select(mod => mod.Name).Append(Text("mod"))));
        int versionWidth = Math.Max(15, Width(found.Select(mod => "v" + mod.Version).Append(Text("version"))));
        text.Line().Add($"   {Text("mod").PadRight(nameWidth)}{Text("version").PadRight(versionWidth)}{Text("status")}", ConsoleText.Quiet);
        foreach (var mod in found)
        {
            var (state, color) = mod.State switch
            {
                ConsoleModState.Active => ("active", ConsoleText.Good),
                ConsoleModState.Off => ("off", ConsoleText.Quiet),
                ConsoleModState.Disabled => ("disabled", ConsoleText.Quiet),
                ConsoleModState.Duplicate => ("duplicate", ConsoleText.Warning),
                ConsoleModState.Failed => ("failed", ConsoleText.Bad),
                ConsoleModState.MissingDependency => ("missing", ConsoleText.Bad),
                _ => ("not-loaded", ConsoleText.Bad)
            };
            text.Line().Add("   " + mod.Name.PadRight(nameWidth), ConsoleText.Violet).Add(("v" + mod.Version).PadRight(versionWidth), ConsoleText.Cyan).Add(Status(state), color);
            foreach (var (kind, note) in mod.Notes.Where(note => !IsIntegration(note.Key)))
            {
                bool needsAttention = kind is Warning or Off;
                text.Line().Add(needsAttention ? "     ! " : "     - ", needsAttention ? ConsoleText.Warning : ConsoleText.Quiet).Add(note, needsAttention ? ConsoleText.Main : ConsoleText.Quiet);
            }
        }

        // A second file of the same mod is not another mod.
        int all = found.Count(mod => mod.State != ConsoleModState.Duplicate), active = found.Count(mod => mod.State == ConsoleModState.Active);
        text.Line();
        AddPairs(text,
            (Text("mods-found"), all.ToString(), ConsoleText.Main),
            (Text("mods-active"), active.ToString(), active == all ? ConsoleText.Good : ConsoleText.Main),
            (Text("mods-inactive"), (all - active).ToString(), all == active ? ConsoleText.Quiet : ConsoleText.Warning));
    }

    private static bool IsIntegration(string kind) => kind is Works or Incompatible;

    private static ConsoleText AddMark(ConsoleText text, bool isGood)
        => text.Line().Add(isGood ? $"   [{ConsoleText.Check}] " : "   [!] ", isGood ? ConsoleText.Good : ConsoleText.Warning);

    private static void AddIntegrations(ConsoleText text, List<ConsoleMod> found)
    {
        text.Section(Text("integrations"));
        var integrations = found.SelectMany(mod => mod.Notes).Where(note => IsIntegration(note.Key)).ToList();
        if (integrations.Count == 0) text.Line().Add("   " + Text("integrations-none"), ConsoleText.Quiet);
        foreach (var (kind, note) in integrations)
        {
            // Older copies have everything in one line.
            string[] parts = note.Split('\n', 2);
            AddMark(text, kind == Works).Add(parts[0], ConsoleText.Main);
            if (parts.Length > 1) text.Line().Add("       " + parts[1], ConsoleText.Quiet);
        }
    }

    private static void AddDependencies(ConsoleText text, List<ConsoleMod> found)
    {
        text.Section(Text("dependencies"));
        bool isComplete = found.TrueForAll(mod => mod.State != ConsoleModState.MissingDependency);
        AddMark(text, isComplete).Add(Text(isComplete ? "dependencies-ok" : "dependencies-missing"), ConsoleText.Main);
    }

    private void AddUpdateService(ConsoleText text)
    {
        // The result can already be there, for example when a test prints the message again.
        var (state, color) = !UpdateNews.IsRunning(api) ? ("disabled", ConsoleText.Quiet) : UpdateCheck.LastResult(api) switch
        {
            null => ("checking", ConsoleText.Warning),
            true => ("checked", ConsoleText.Good),
            false => ("check-failed", ConsoleText.Bad)
        };
        text.Section(Text("updates"));
        AddPairs(text,
            (Text("updates-sources"), UpdateSources, ConsoleText.Main),
            (Text("updates-interval"), Text("minutes", (int)UpdateCheck.Interval.TotalMinutes), ConsoleText.Main),
            (Text("updates-status"), Status(state), color));
    }

    private static void AddLinks(ConsoleText text)
    {
        text.Section(Text("community"));
        int width = Width(Links.Select(link => link.Name));
        foreach (var (name, address) in Links) text.Line().Add($"   {name.PadRight(width)}", ConsoleText.Quiet).Add(address, ConsoleText.Cyan);
    }

    /// <summary>It only speaks for the TRKS mods, because the game still starts its last parts.</summary>
    private static void AddEnd(ConsoleText text, List<ConsoleMod> found)
    {
        // A mod that an admin switched off is not a problem.
        bool isFine = found.TrueForAll(mod => mod.State is ConsoleModState.Active or ConsoleModState.Disabled
            && mod.Notes.TrueForAll(note => note.Key is not (Warning or Incompatible or Off)));
        text.Line().Rule(isDouble: true)
            .Ends("TRKS COLLECTIVE", ConsoleText.Main, Status(isFine ? "complete" : "problems"), isFine ? ConsoleText.Good : ConsoleText.Warning)
            .Rule(isDouble: true);
    }

    /// <summary>The result of the update check for every loaded TRKS mod.</summary>
    /// <param name="success">False if the check stopped before it had seen all mods.</param>
    /// <param name="samples">Invented updates for a test.</param>
    private void PrintUpdates(bool success, List<AvailableUpdate>? samples = null)
    {
        try
        {
            var published = samples ?? ActiveModsMessage.FindPublished(api);
            var rows = mods.Loaded.Select(mod => (Mod: mod.Info!, Published: published.Find(update => update.ModId == mod.Info!.ModID))).ToList();
            var versions = rows.Select(row => row.Published == null ? "-" : "v" + row.Published.Newest).ToList();
            int nameWidth = Width(rows.Select(row => row.Mod.Name!).Append(Text("mod")));
            int installedWidth = Width(rows.Select(row => "v" + row.Mod.Version).Append(Text("installed")));
            int newestWidth = Width(versions.Append(Text("available")));

            var text = new ConsoleText().Section($"TRKS COLLECTIVE {ConsoleText.Dot} {(samples == null ? "" : DebugCommand.Mark)}{Text("report")}");
            text.Line().Add($"   {Text("mod").PadRight(nameWidth)}{Text("installed").PadRight(installedWidth)}{Text("available").PadRight(newestWidth)}{Text("status")}", ConsoleText.Quiet);
            int updates = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var (mod, newest) = rows[i];
                var (state, color) = Compare(mod.Version!, newest?.Newest, success);
                bool hasUpdate = state == "update";
                text.Line().Add("   " + mod.Name!.PadRight(nameWidth), ConsoleText.Violet).Add(("v" + mod.Version).PadRight(installedWidth), ConsoleText.Cyan)
                    .Add(versions[i].PadRight(newestWidth), hasUpdate ? ConsoleText.Good : ConsoleText.Quiet).Add(Text("state-" + state), color);
                if (!hasUpdate) continue;
                updates++;
                if (newest!.GitHubDownload != "") text.Line().Add("     GitHub  ", ConsoleText.Quiet).Add(newest.GitHubDownload, ConsoleText.Cyan);
                if (newest.ModDbLink != "") text.Line().Add("     ModDB   ", ConsoleText.Quiet).Add(newest.ModDbLink, ConsoleText.Cyan);
            }

            text.Line();
            AddPairs(text,
                (Text("report-checked"), rows.Count(row => row.Published != null).ToString(), ConsoleText.Main),
                (Text("report-updates"), updates.ToString(), updates > 0 ? ConsoleText.Good : ConsoleText.Main),
                (Text("updates-sources"), UpdateSources, ConsoleText.Main));
            text.Line();
            AddMark(text, success).Add(success ? Text("report-done") : Text("report-failed", (int)UpdateCheck.Interval.TotalMinutes), ConsoleText.Main);
            if (samples == null && success && !UpdateCheck.IsModDbReached(api)) AddMark(text, false).Add(Text("report-no-moddb"), ConsoleText.Main);
            text.Rule().Print(api.Logger, settings.GetValueOrDefault(LogoSetting));
        }
        catch (Exception e)
        {
            logger.Warning("Could not show the update report: {0}", e.Message);
        }
    }

    private static (string State, ConsoleColor Color) Compare(string installed, string? newest, bool success)
    {
        // A check that stopped halfway is still right about the mods it has seen.
        if (newest == null) return success ? ("unknown", ConsoleText.Quiet) : ("check-failed", ConsoleText.Bad);
        if (GameVersion.IsNewerVersionThan(newest, installed)) return ("update", ConsoleText.Good);
        return GameVersion.IsNewerVersionThan(installed, newest) ? ("unreleased", ConsoleText.Cyan) : ("up-to-date", ConsoleText.Cyan);
    }
}
