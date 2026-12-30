using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Words = System.Func<Vintagestory.API.Server.IServerPlayer, string[], System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>>>;

namespace TrksStacks.Shared;

/// <summary>
/// The commands of this mod. All of them are part of one main command such as "/trks-guilds", whose name nobody else uses. Shortcuts such
/// as "/guild" do the same. If another mod already has the name of a shortcut, only that shortcut is missing.
/// </summary>
public class ModCommands
{
    private const string Prefix = "trks-";

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;
    private readonly List<Shortcut> shortcuts = new();
    private readonly List<Shortcut> taken = new();
    private readonly HashSet<string> created = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (string TextKey, Words Words)> subcommands = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<HelpLine> help = new();
    private readonly List<string> adminAreas = new();

    private sealed record Shortcut(string Name, string LongName, System.Func<IChatCommand> Create, Words Words, bool IsOptional);

    /// <summary>One line in the help, without slashes.</summary>
    /// <param name="Short">Shown if this mod got the name.</param>
    /// <param name="Long">Shown otherwise.</param>
    /// <param name="TextKey">The texts help-key and syntax-key describe it.</param>
    /// <param name="SameAsShort">The long form that does exactly the same as the short one alone.</param>
    public sealed record HelpLine(string Short, string Long, string TextKey, string SameAsShort);

    /// <summary>Create it in StartServerSide. The shortcuts follow when all mods have started, so every other mod can take its names first.</summary>
    /// <param name="name">The mod without "trks", as in "/help guilds".</param>
    public ModCommands(ICoreServerAPI api, ILogger logger, string name)
    {
        this.api = api;
        this.logger = logger;
        Name = name;
        Main = Prefix + name;
        Root = api.ChatCommands.Create(Main)
            .WithDescription(PlayerText.In(Lang.CurrentLocale, "help-description"))
            .RequiresPrivilege(Privilege.chat);
        created.Add(Main);
        SharedCommands.Add(api, Main, Suggest);
        api.Event.ServerRunPhase(EnumServerRunPhase.GameReady, CreateShortcuts);
    }

    public ICoreServerAPI Api => api;

    public ILogger Logger => logger;

    /// <summary>The mod as in "/help guilds".</summary>
    public string Name { get; }

    /// <summary>The main command without the slash.</summary>
    public string Main { get; }

    /// <summary>The main command. CommandHelp answers it if nothing follows.</summary>
    public IChatCommand Root { get; }

    /// <summary>Only for mods that fill Root themselves: the words behind the main command.</summary>
    public Words? OwnWords { get; set; }

    /// <summary>All commands that belong to this mod, without the slash. The shortcuts are missing until all mods have started.</summary>
    public IEnumerable<string> Names => api.ChatCommands.Get(AdminCommands.Command) != null && adminAreas.Count > 0 ? created.Append(AdminCommands.Command) : created;

    /// <summary>Lines for CommandHelp.</summary>
    public IReadOnlyList<HelpLine> Help => help;

    /// <summary>What this mod added to /op-trks.</summary>
    public IReadOnlyList<string> AdminAreas => adminAreas;

    /// <summary>Adds "/trks-mod name" and its shortcut "/shortcut". The texts help-shortcut and syntax-shortcut describe both.</summary>
    /// <param name="words">What the chat can offer behind it. Gets the player and the finished arguments.</param>
    /// <returns>The command, still without description, privilege and handler.</returns>
    public IChatCommand Add(string name, string shortcut, Words? words = null)
    {
        var command = Root.BeginSubCommand(name);
        subcommands[name] = (shortcut, words ?? ((_, _) => []));
        AddShortcut(shortcut, $"{Main} {name}", () => command.WithRootAlias(shortcut), (player, arguments) => Suggest(player, [name, .. arguments]));
        AddHelp(new(shortcut, $"{Main} {name}", shortcut, $"{Main} {name}"));
        return command;
    }

    /// <summary>The same with the same name for both.</summary>
    public IChatCommand Add(string name, Words? words = null) => Add(name, name, words);

    public void AddHelp(HelpLine line) => help.Add(line);

    /// <param name="create">Only called if the name is free.</param>
    /// <param name="isOptional">True if nobody has to know when the name is taken.</param>
    public void AddShortcut(string name, string longName, System.Func<IChatCommand> create, Words words, bool isOptional = false)
        => shortcuts.Add(new(name, longName, create, words, isOptional));

    /// <summary>A second shortcut for something that Add created.</summary>
    public void AddShortcut(string name, string subcommand)
        => AddShortcut(name, $"{Main} {subcommand}", () => Get(subcommand)!.WithRootAlias(name), (player, arguments) => Suggest(player, [subcommand, .. arguments]));

    /// <summary>Adds "/op-trks area". The texts help-op-area and syntax-op-area describe it.</summary>
    /// <returns>Null if a mod of somebody else owns /op-trks.</returns>
    public IChatCommand? AddAdmin(string area, Words words)
    {
        var command = AdminCommands.Add(api, logger, area, language => new(PlayerText.In(language, $"syntax-op-{area}"), PlayerText.In(language, $"help-op-{area}")), words);
        if (command != null) adminAreas.Add(area);
        return command;
    }

    /// <summary>The part of the main command with this name.</summary>
    public IChatCommand? Get(string name) => Root.AllSubcommands.GetValueOrDefault(name);

    /// <summary>True if the command belongs to this mod and not to another one with the same name.</summary>
    public bool Owns(string command) => created.Contains(command);

    /// <summary>How players reach a command that Add created, without the slash.</summary>
    public string Typed(string name, string? shortcut = null) => Owns(shortcut ?? name) ? shortcut ?? name : $"{Main} {name}";

    /// <summary>For the start message in the server console: shortcuts that belong to other mods.</summary>
    public IEnumerable<KeyValuePair<string, string>> ConsoleNotes(string language)
        => taken.Select(shortcut => KeyValuePair.Create(ConsoleReport.Warning, PlayerText.In(language, "console-shortcut-taken", shortcut.Name, shortcut.LongName)));

    /// <summary>Answers like the given handler and adds that the command has a new name.</summary>
    public static OnCommandDelegate Renamed(OnCommandDelegate handler, string newName) => args =>
    {
        var result = handler(args);
        string hint = PlayerText.In(PlayerText.LanguageOf(args.Caller), "command-renamed", newName);
        result.StatusMessage = string.IsNullOrEmpty(result.StatusMessage) ? hint : $"{result.StatusMessage}\n{hint}";
        return result;
    };

    private IEnumerable<KeyValuePair<string, string>> Suggest(IServerPlayer player, string[] arguments)
    {
        if (OwnWords != null) return OwnWords(player, arguments);

        var caller = Caller.FromPlayer(player);
        if (arguments.Length == 0) return subcommands.Where(entry => Get(entry.Key)!.IsAvailableTo(caller)).Select(entry => KeyValuePair.Create(entry.Key, player.Translate("help-" + entry.Value.TextKey)));
        return subcommands.TryGetValue(arguments[0], out var found) && Get(arguments[0])!.IsAvailableTo(caller) ? found.Words(player, arguments[1..]) : [];
    }

    private void CreateShortcuts()
    {
        // "/guilds" is the short form of "/trks-guilds", unless the mod uses this name for something else.
        if (!shortcuts.Exists(shortcut => shortcut.Name == Name)) AddShortcut(Name, Main, () => Root.WithRootAlias(Name), Suggest);

        foreach (var shortcut in shortcuts)
        {
            // The game would silently replace the command of the other mod.
            if (api.ChatCommands.Get(shortcut.Name) != null)
            {
                if (shortcut.IsOptional) continue;
                logger.Warning("Another mod already uses /{0}, use /{1} instead.", shortcut.Name, shortcut.LongName);
                taken.Add(shortcut);
                continue;
            }
            shortcut.Create();
            created.Add(shortcut.Name);
            SharedCommands.Add(api, shortcut.Name, shortcut.Words);
        }
    }
}
