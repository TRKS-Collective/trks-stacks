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
/// "/reload {mod}" reads the settings file of a TRKS mod again while the server runs. It cannot replace the mod itself, because
/// the game loads the code of a mod only once. All TRKS mods share the command: the first one that starts creates it, the
/// others only add their name to the list.
/// </summary>
public static class ReloadCommand
{
    public const string Command = "reload";

    // Every TRKS mod has its own copy of this class, so the shared list only uses types of .NET.
    private const string SharedKey = "trks-reload";

    /// <param name="modName">What admins type behind /reload.</param>
    /// <param name="reload">Gets the language of the answer.</param>
    /// <returns>False if another mod owns the command.</returns>
    public static bool Register(ICoreServerAPI api, ILogger logger, string modName, System.Func<string, Answer> reload)
    {
        var mods = ObjectCacheUtil.GetOrCreate(api, SharedKey, () => new SortedDictionary<string, System.Func<string, Answer>>(StringComparer.OrdinalIgnoreCase));
        bool isFirst = mods.Count == 0;
        mods[modName] = reload;

        var command = api.ChatCommands.Get(Command);
        if (isFirst)
        {
            if (command != null)
            {
                logger.Warning("/{0} is not available for the TRKS mods, because another mod already uses it.", Command);
                mods.Clear();
                return false;
            }
            command = api.ChatCommands.Create(Command)
                .WithDescription(PlayerText.In(Lang.CurrentLocale, "reload-description"))
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(args => Run(mods, args));
        }

        // The names are also what the chat offers for completion.
        command?.WithArgs(new WordArgParser("mod", false, [.. mods.Keys]));
        return command != null;
    }

    private static TextCommandResult Run(SortedDictionary<string, System.Func<string, Answer>> mods, TextCommandCallingArgs args)
    {
        string language = PlayerText.LanguageOf(args.Caller);
        if (!mods.TryGetValue(args[0] as string ?? "", out var reload)) return TextCommandResult.Error(PlayerText.In(language, "reload-which", string.Join(", ", mods.Keys)));
        var (success, text) = reload(language);
        return success ? TextCommandResult.Success(text) : TextCommandResult.Error(text);
    }
}
