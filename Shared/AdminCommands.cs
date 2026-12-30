using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Describe = System.Func<string, System.Collections.Generic.KeyValuePair<string, string>>;
using Words = System.Func<Vintagestory.API.Server.IServerPlayer, string[], System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>>>;

namespace TrksStacks.Shared;

/// <summary>
/// "/op-trks" holds the admin commands of all TRKS mods, for example "/op-trks guilds list" or "/op-trks reload guilds". Alone it lists
/// all of them. The first mod that starts creates it, the others add their part.
/// </summary>
public static class AdminCommands
{
    public const string Command = "op-trks";

    // Every TRKS mod has its own copy of this class, so the shared list only uses types of the game and of .NET.
    private const string SharedKey = "trks-admin";

    /// <param name="area">The word behind /op-trks: the mod, or what all mods share.</param>
    /// <param name="describe">Gets a language and returns the syntax and what the command does.</param>
    /// <param name="words">Gets the player and the finished arguments behind the area, and returns the possible next words.</param>
    /// <returns>The part to fill. Two mods can add the same one. Null if a mod of somebody else owns the command.</returns>
    public static IChatCommand? Add(ICoreServerAPI api, ILogger logger, string area, Describe describe, Words words)
    {
        var areas = ObjectCacheUtil.GetOrCreate(api, SharedKey, () => new SortedDictionary<string, KeyValuePair<Describe, Words>>(StringComparer.OrdinalIgnoreCase));
        var command = api.ChatCommands.Get(Command);
        if (areas.Count == 0)
        {
            if (command != null)
            {
                logger.Warning("/{0} is not available for the TRKS mods, because another mod already uses it.", Command);
                return null;
            }
            command = api.ChatCommands.Create(Command)
                .WithDescription(PlayerText.In(Lang.CurrentLocale, "op-description"))
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(args => TextCommandResult.Success(List(areas, args.Caller)));
            SharedCommands.Add(api, Command, (player, arguments) => Suggest(areas, player, arguments));
        }
        areas.TryAdd(area, new(describe, words));
        return command!.BeginSubCommand(area);
    }

    /// <summary>Lets a part with subcommands list them if none or an unknown one follows. The list of the game has links without a slash.</summary>
    /// <param name="describe">Gets the language and the name of a subcommand.</param>
    public static void ListSubcommands(IChatCommand command, string area, System.Func<string, string, string> describe)
        => command.IgnoreAdditionalArgs().HandleWith(args =>
        {
            string language = PlayerText.LanguageOf(args.Caller);
            var text = new StringBuilder(CommandHelp.Title($"/{Command} {area}"));
            foreach (string name in command.AllSubcommands.Keys) text.Append(CommandHelp.Line($"{Command} {area} {name}", "", describe(language, name)));
            return TextCommandResult.Success(CommandHelp.For(args.Caller, text.ToString()));
        });

    private static IEnumerable<KeyValuePair<string, string>> Suggest(SortedDictionary<string, KeyValuePair<Describe, Words>> areas, IServerPlayer player, string[] arguments)
    {
        if (arguments.Length == 0) return areas.Select(area => KeyValuePair.Create(area.Key, area.Value.Key(player.LanguageCode).Value));
        return areas.TryGetValue(arguments[0], out var found) ? found.Value(player, arguments[1..]) : [];
    }

    private static string List(SortedDictionary<string, KeyValuePair<Describe, Words>> areas, Caller caller)
    {
        string language = PlayerText.LanguageOf(caller);
        var text = new StringBuilder(CommandHelp.Title(PlayerText.In(language, "op-title")));
        foreach (var (area, value) in areas)
        {
            var (syntax, description) = value.Key(language);
            text.Append(CommandHelp.Line($"{Command} {area}", syntax, description));
        }
        return CommandHelp.For(caller, text.ToString());
    }
}
