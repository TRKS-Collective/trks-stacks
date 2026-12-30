using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Answer = (bool Success, string Text);

namespace TrksStacks.Shared;

/// <summary>
/// "/op-trks reload {mod}" reads the settings file of a TRKS mod again while the server runs. It cannot replace the mod itself, because
/// the game loads the code of a mod only once.
/// </summary>
public static class ReloadCommand
{
    public const string Area = "reload";

    // The name before /op-trks. Remove it in the version after the next release.
    private const string OldCommand = "reload";

    // Every TRKS mod has its own copy of this class, so the shared list only uses types of .NET.
    private const string SharedKey = "trks-reload";

    /// <param name="reload">Gets the language of the answer.</param>
    /// <returns>False if another mod owns /op-trks.</returns>
    public static bool Register(ModCommands commands, System.Func<string, Answer> reload)
    {
        var mods = ObjectCacheUtil.GetOrCreate(commands.Api, SharedKey, () => new SortedDictionary<string, System.Func<string, Answer>>(StringComparer.OrdinalIgnoreCase));
        mods[commands.Name] = reload;

        IEnumerable<KeyValuePair<string, string>> Words(IServerPlayer player, string[] arguments) => arguments.Length > 0 ? [] : mods.Keys.Select(name => KeyValuePair.Create(name, ""));
        IChatCommand SetUp(IChatCommand command, OnCommandDelegate handler) => command
            .WithDescription(PlayerText.In(Lang.CurrentLocale, "reload-description"))
            .RequiresPrivilege(Privilege.controlserver)
            .WithArgs(new WordArgParser("mod", false, [.. mods.Keys]))
            .HandleWith(handler);

        commands.AddShortcut(OldCommand, $"{AdminCommands.Command} {Area}",
            () => SetUp(commands.Api.ChatCommands.Create(OldCommand), ModCommands.Renamed(args => Run(mods, args), $"/{AdminCommands.Command} {Area}")), Words, isOptional: true);

        if (commands.AddAdmin(Area, Words) is not { } command) return false;
        SetUp(command, args => Run(mods, args));
        return true;
    }

    private static TextCommandResult Run(SortedDictionary<string, System.Func<string, Answer>> mods, TextCommandCallingArgs args)
    {
        string language = PlayerText.LanguageOf(args.Caller);
        if (!mods.TryGetValue(args[0] as string ?? "", out var reload)) return TextCommandResult.Error(PlayerText.In(language, "reload-which", string.Join(", ", mods.Keys)));
        var (success, text) = reload(language);
        return success ? TextCommandResult.Success(text) : TextCommandResult.Error(text);
    }
}
