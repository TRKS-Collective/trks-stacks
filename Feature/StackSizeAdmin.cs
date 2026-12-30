using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TrksStacks.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Answer = (bool Success, string Text);

namespace TrksStacks.Feature;

/// <summary>
/// /op-stacks lets server admins do everything the window can, also from the server console and without the mod in their own game.
/// All TRKS mods name their admin commands like this: /op- and the name of the feature.
/// </summary>
public class StackSizeAdmin
{
    public const string Command = "op-stacks";

    private const string On = "on", Off = "off";
    private const int MaxListed = 30;

    private static readonly string[] Subcommands = ["list", "info", "factor", "set", "remove", "updates"];

    private readonly ICoreServerAPI api;
    private readonly StackSizeServer server;

    public StackSizeAdmin(ICoreServerAPI api, StackSizeServer server)
    {
        this.api = api;
        this.server = server;
    }

    public void Start()
    {
        var parsers = api.ChatCommands.Parsers;
        var command = api.ChatCommands.Create(Command)
            .WithDescription(PlayerText.In(Lang.CurrentLocale, "admin-description"))
            .RequiresPrivilege(Privilege.controlserver);

        void Add(string name, ICommandArgumentParser[] arguments, System.Func<string, string, string[], Answer> action)
            => command.BeginSubCommand(name)
                .WithDescription(PlayerText.In(Lang.CurrentLocale, $"admin-{name}-description"))
                .WithArgs(arguments)
                .HandleWith(args =>
                {
                    string[] words = arguments.Select((_, index) => (args[index] as string ?? "").Trim()).ToArray();
                    var (success, text) = action(PlayerText.LanguageOf(args.Caller), args.Caller.Player?.PlayerName ?? args.Caller.GetName(), words);
                    return success ? TextCommandResult.Success(text) : TextCommandResult.Error(text);
                })
                .EndSubCommand();

        Add("list", [], (language, _, _) => List(language));
        Add("info", [parsers.Word("code")], (language, _, words) => Info(language, words[0]));
        Add("factor", [parsers.Word("number")], (language, who, words) => SetFactor(language, who, words[0]));
        Add("set", [parsers.Word("code"), parsers.Word("size")], (language, who, words) => SetSize(language, who, words[0], words[1]));
        Add("remove", [parsers.Word("code")], (language, who, words) => Change(language, who, new ChangeRequest { Change = StackSizeChange.RemoveSize, Code = words[0] }));
        Add("updates", [parsers.Word($"{On}|{Off}")], (language, who, words) => SwitchUpdates(language, who, words[0]));
    }

    /// <summary>Possible next words with a hint for each, for the chat completion of TRKS Essentials.</summary>
    public IEnumerable<KeyValuePair<string, string>> Suggest(IServerPlayer player, string[] arguments)
    {
        if (arguments.Length == 0) return Subcommands.Select(name => KeyValuePair.Create(name, player.Translate($"admin-{name}-description")));
        if (arguments.Length > 1) return [];
        return arguments[0].ToLowerInvariant() switch
        {
            "info" or "set" => HeldCode(player).Concat(OwnCodes()).Concat(AllCodes()).DistinctBy(word => word.Key),
            "remove" => OwnCodes(),
            "updates" => [KeyValuePair.Create(On, ""), KeyValuePair.Create(Off, "")],
            _ => []
        };
    }

    private Answer List(string language)
    {
        var sizes = server.Config.StackSizes ?? new();
        var text = new StringBuilder(PlayerText.In(language, "admin-list-factor", Number(server.Config.Multiplier)));
        if (server.UpdateNotifications is { } notifications) text.Append('\n').Append(PlayerText.In(language, notifications.Get() ? "admin-list-updates-on" : "admin-list-updates-off"));
        text.Append('\n').Append(PlayerText.In(language, sizes.Count == 0 ? "admin-list-none" : "admin-list-own", sizes.Count));
        foreach (var (code, size) in sizes.Take(MaxListed)) text.Append($"\n{code} = {size}");
        if (sizes.Count > MaxListed) text.Append('\n').Append(PlayerText.In(language, "admin-list-more", sizes.Count - MaxListed));
        return (true, text.ToString());
    }

    private Answer Info(string language, string code)
    {
        if (!StackSizeServer.IsUsableCode(code)) return (false, PlayerText.In(language, "error-code"));
        var found = server.Feature.FindChangeable(code);
        if (found.Count == 0) return (false, PlayerText.In(language, "error-nomatch"));
        if (found.Count > 1) return (true, PlayerText.In(language, "admin-info-many", found.Count, found.Count(server.Feature.HasOwnValue)));

        var item = found[0];
        string key = server.Feature.HasOwnValue(item) ? "admin-info-own" : "admin-info-factor";
        return (true, PlayerText.In(language, key, item.Code.ToString(), item.MaxStackSize, server.Feature.OriginalSize(item)));
    }

    private Answer SetFactor(string language, string who, string number)
        // "2,5" is what many players would type, but the comma means something else in .NET.
        => double.TryParse(number.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double factor)
            ? Change(language, who, new ChangeRequest { Change = StackSizeChange.SetMultiplier, Multiplier = factor }, "admin-done-factor", Number(factor))
            : (false, PlayerText.In(language, "error-multiplier"));

    private Answer SetSize(string language, string who, string code, string number)
        => int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int size)
            ? Change(language, who, new ChangeRequest { Change = StackSizeChange.SetSize, Code = code, Size = size })
            : (false, PlayerText.In(language, "error-size"));

    private Answer SwitchUpdates(string language, string who, string state)
    {
        if (server.UpdateNotifications == null) return (false, PlayerText.In(language, "admin-updates-unavailable"));
        bool isOn = state.Equals(On, StringComparison.OrdinalIgnoreCase);
        if (!isOn && !state.Equals(Off, StringComparison.OrdinalIgnoreCase)) return (false, PlayerText.In(language, "admin-updates-which"));
        return Change(language, who, new ChangeRequest { Change = StackSizeChange.SetUpdateNotifications, Enabled = isOn });
    }

    /// <param name="doneKey">Another text for the answer than the window has, with the value in it.</param>
    private Answer Change(string language, string who, ChangeRequest request, string? doneKey = null, string value = "")
    {
        var reply = server.Change(who, request);
        return (reply.Success, reply.Success && doneKey != null ? PlayerText.In(language, doneKey, value) : PlayerText.In(language, reply.TextKey, reply.AffectedCount));
    }

    private static IEnumerable<KeyValuePair<string, string>> HeldCode(IServerPlayer player)
        => player.InventoryManager?.ActiveHotbarSlot?.Itemstack?.Collectible is { Code: not null } held ? [KeyValuePair.Create(held.Code.ToString(), held.MaxStackSize.ToString())] : [];

    private IEnumerable<KeyValuePair<string, string>> OwnCodes()
        => (server.Config.StackSizes ?? new()).Select(entry => KeyValuePair.Create(entry.Key, entry.Value.ToString()));

    // What the game does not stack is rarely meant, so it goes last.
    private IEnumerable<KeyValuePair<string, string>> AllCodes()
        => server.Feature.FindChangeable("*:*").OrderBy(item => server.Feature.OriginalSize(item) <= 1).Select(item => KeyValuePair.Create(item.Code.ToString(), item.MaxStackSize.ToString()));

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}
