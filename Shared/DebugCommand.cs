using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Describe = System.Func<string, string>;
using Run = System.Func<Vintagestory.API.Server.IServerPlayer?, string, System.Collections.Generic.KeyValuePair<bool, string>>;

namespace TrksStacks.Shared;

/// <summary>
/// "/op-debug" lets admins try things on demand that otherwise need a new version or other players. It is off until an admin types
/// "/op-debug on", and off again after a restart. All TRKS mods share the command and add their own tests.
/// A test only shows samples that are marked as such. It must never change or save anything of the world, the players or the settings.
/// </summary>
public static class DebugCommand
{
    public const string Command = "op-debug";

    // Goes in front of every sample.
    public const string Mark = "[Test] ";

    private const string On = "on", Off = "off";

    // Every TRKS mod has its own copy of this class, so the shared values only use types of the game and of .NET.
    private const string TestsKey = "trks-debug", StateKey = "trks-debug-on";

    /// <summary>Creates the command, or joins the one of another TRKS mod.</summary>
    /// <returns>False if a mod of somebody else owns the command.</returns>
    public static bool Register(ICoreServerAPI api, ILogger logger)
    {
        if (api.ChatCommands.Get(Command) != null)
        {
            if (SharedCommands.All(api).ContainsKey(Command)) return true;
            logger.Warning("/{0} is not available for the TRKS mods, because another mod already uses it.", Command);
            return false;
        }

        api.ChatCommands.Create(Command)
            .WithDescription(PlayerText.In(Lang.CurrentLocale, "help-" + Command))
            .RequiresPrivilege(Privilege.controlserver)
            .WithArgs(api.ChatCommands.Parsers.OptionalWord("test"))
            .HandleWith(args => Handle(api, logger, args));
        SharedCommands.Add(api, Command, (player, arguments) => arguments.Length > 0 ? [] : Words(api, player.LanguageCode));
        return true;
    }

    /// <summary>Adds a test. If two mods bring the same one, the first counts.</summary>
    /// <param name="textKey">The text that says what it shows.</param>
    /// <param name="run">Gets the player, or null in the server console, and the language. Returns whether it worked and the answer.</param>
    public static void Add(ICoreServerAPI api, string name, string textKey, System.Func<IServerPlayer?, string, (bool Success, string Text)> run)
        => Tests(api).TryAdd(name, new(language => PlayerText.In(language, textKey), (player, language) =>
        {
            var (success, text) = run(player, language);
            return new(success, text);
        }));

    /// <summary>The player who asked, or all admins in the game if the test was started in the server console.</summary>
    public static List<IServerPlayer> Receivers(ICoreServerAPI api, IServerPlayer? player)
        => player != null
            ? [player]
            : api.World.AllOnlinePlayers.OfType<IServerPlayer>().Where(other => other.ConnectionState == EnumClientState.Playing && other.HasPrivilege(Privilege.controlserver)).ToList();

    private static SortedDictionary<string, KeyValuePair<Describe, Run>> Tests(ICoreServerAPI api)
        => ObjectCacheUtil.GetOrCreate(api, TestsKey, () => new SortedDictionary<string, KeyValuePair<Describe, Run>>(StringComparer.OrdinalIgnoreCase));

    private static bool IsOn(ICoreServerAPI api) => api.ObjectCache.ContainsKey(StateKey);

    private static IEnumerable<KeyValuePair<string, string>> Words(ICoreServerAPI api, string language)
        => IsOn(api) ? Tests(api).Select(test => KeyValuePair.Create(test.Key, test.Value.Key(language))).Append(new(Off, "")) : [new(On, "")];

    private static TextCommandResult Handle(ICoreServerAPI api, ILogger logger, TextCommandCallingArgs args)
    {
        string language = PlayerText.LanguageOf(args.Caller);
        string Text(string key, params object[] values) => PlayerText.In(language, "debug-" + key, values);

        string word = args.Parsers[0].IsMissing ? "" : (args[0] as string ?? "").Trim().ToLowerInvariant();
        if (word is On or Off)
        {
            if (word == On) api.ObjectCache[StateKey] = true;
            else api.ObjectCache.Remove(StateKey);
            logger.Notification("{0} switched the test mode {1}.", args.Caller.GetName(), word);
            return TextCommandResult.Success(word == On ? $"{Text("on")}\n{List(api, language)}" : Text("off"));
        }

        if (!IsOn(api)) return TextCommandResult.Error(Text("is-off"));
        if (word == "") return TextCommandResult.Success($"{Text("is-on")}\n{List(api, language)}");
        if (!Tests(api).TryGetValue(word, out var test)) return TextCommandResult.Error($"{Text("unknown")}\n{List(api, language)}");
        try
        {
            var (success, text) = test.Value(args.Caller.Player as IServerPlayer, language);
            return success ? TextCommandResult.Success(text) : TextCommandResult.Error(text);
        }
        catch (Exception e)
        {
            logger.Error("The test \"{0}\" failed.", word);
            logger.Error(e);
            return TextCommandResult.Error(Text("failed"));
        }
    }

    private static string List(ICoreServerAPI api, string language)
    {
        var text = new StringBuilder();
        foreach (var (name, test) in Tests(api)) text.Append($"/{Command} {name}: {test.Key(language)}\n");
        return text.ToString().TrimEnd();
    }
}
