using System;
using System.Collections.Generic;
using System.Linq;
using TrksStacks.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks.Feature;

/// <summary>
/// Server part: owns the settings, applies changes while the game is running and tells the players.
/// Not a ModSystem on purpose: any mod can create it in AssetsFinalize, call Apply(), and call Start() in StartServerSide.
/// </summary>
public class StackSizeServer
{
    public const string Command = "stacks";

    private const int MaxCodeLength = 200;

    private readonly ICoreServerAPI api;
    private readonly StackSizeConfig config;
    private readonly ILogger logger;
    private Action? saveConfig;
    private readonly StackSizeFeature feature;
    private readonly HashSet<string> playersWithMod = new();
    private IServerNetworkChannel? channel;

    /// <summary>Optional: lets admins switch update notifications in the window. The mod changes its own setting in Set.</summary>
    public (Func<bool> Get, Action<bool> Set)? UpdateNotifications { get; set; }

    /// <summary>Commands of the mod without the slash, so players who installed it can use them with a dot too.</summary>
    public IReadOnlyList<string> Commands { get; set; } = [Command];

    public StackSizeConfig Config => config;

    public StackSizeFeature Feature => feature;

    /// <param name="saveConfig">Writes the settings file, or null if changes in game are not possible.</param>
    public StackSizeServer(ICoreServerAPI api, StackSizeConfig config, ILogger logger, Action? saveConfig)
    {
        this.api = api;
        this.config = config;
        this.logger = logger;
        this.saveConfig = saveConfig;
        feature = new StackSizeFeature(api.World, logger);
    }

    public static bool IsUsableCode(string? code) => !string.IsNullOrWhiteSpace(code) && code.Length <= MaxCodeLength;

    /// <summary>Call in AssetsFinalize. The game sends these sizes to every player, with or without the mod.</summary>
    public void Apply()
    {
        int changed = feature.Apply(config, logProblems: true);
        logger.Notification("Changed the stack size of {0} items and blocks (multiplier {1}, {2} own values).", changed, config.Multiplier, config.StackSizes?.Count ?? 0);
    }

    /// <summary>Call after the settings were read again. Returns how many of them have no effect.</summary>
    public int Refresh(Action save)
    {
        saveConfig = save;
        Apply();
        int problems = feature.ProblemCount;
        SendSettingsToAll();
        return problems;
    }

    public void Start()
    {
        channel = api.Network.RegisterChannel(StackSizeNetwork.ChannelName);
        foreach (var type in StackSizeNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<OpenRequest>(OnOpenRequest);
        channel.SetMessageHandler<ChangeRequest>(OnChangeRequest);
        api.Event.PlayerDisconnect += player => playersWithMod.Remove(player.PlayerUID);

        api.ChatCommands.Create(Command)
            .WithDescription(Lang.Get("trksstacks:command"))
            .RequiresPrivilege(Privilege.chat)
            .HandleWith(OnCommand);
    }

    // The window is part of the client, so the server can only open it for players who installed the mod.
    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player) return TextCommandResult.Error(Lang.Get("trksstacks:error-console"));
        if (!playersWithMod.Contains(player.PlayerUID)) return TextCommandResult.Success(Lang.GetL(player.LanguageCode, "trksstacks:error-noclient"));

        channel!.SendPacket(new OpenWindow(), player);
        return TextCommandResult.Success();
    }

    private void OnOpenRequest(IServerPlayer player, OpenRequest request)
    {
        // Only the first request is answered, the message with all original sizes is not small.
        if (playersWithMod.Add(player.PlayerUID)) SendSettings(player, withOriginals: true);
    }

    private void OnChangeRequest(IServerPlayer player, ChangeRequest request)
    {
        channel!.SendPacket(MayChange(player) ? Change(player.PlayerName, request) : Failed("error-permission"), player);
    }

    /// <summary>Makes a change, saves it and tells all players. The caller has to check the privilege.</summary>
    /// <param name="who">For the log.</param>
    public ChangeReply Change(string who, ChangeRequest request)
    {
        var reply = TryChange(who, request);
        if (!reply.Success) return reply;

        feature.Apply(config);
        SendSettingsToAll();
        return reply;
    }

    private ChangeReply TryChange(string who, ChangeRequest request)
    {
        if (saveConfig == null) return Failed("error-config");

        double oldMultiplier = config.Multiplier;
        var oldSizes = config.StackSizes;
        bool? oldNotifications = UpdateNotifications?.Get();
        var reply = request.Change switch
        {
            StackSizeChange.SetMultiplier => SetMultiplier(request.Multiplier),
            StackSizeChange.SetSize => SetSize(request.Code, request.Size),
            StackSizeChange.RemoveSize => RemoveSize(request.Code),
            StackSizeChange.SetUpdateNotifications when UpdateNotifications != null => SetUpdateNotifications(request.Enabled),
            _ => Failed("error-code")
        };
        if (!reply.Success) return reply;

        try
        {
            saveConfig();
        }
        catch (Exception e)
        {
            logger.Error("Could not save the stack sizes, the change was undone.");
            logger.Error(e);
            config.Multiplier = oldMultiplier;
            config.StackSizes = oldSizes;
            if (request.Change == StackSizeChange.SetUpdateNotifications) UpdateNotifications?.Set(oldNotifications == true);
            return Failed("error-save");
        }

        object value = request.Change switch
        {
            StackSizeChange.SetMultiplier => request.Multiplier,
            StackSizeChange.SetUpdateNotifications => request.Enabled,
            _ => $"{request.Code} {request.Size}"
        };
        logger.Audit("{0} changed the settings: {1} {2}", who, request.Change, value);
        return reply;
    }

    private ChangeReply SetMultiplier(double multiplier)
    {
        if (!StackSizeFeature.IsValidMultiplier(multiplier)) return Failed("error-multiplier");
        config.Multiplier = multiplier;
        return Done("done-multiplier");
    }

    private ChangeReply SetSize(string? code, int size)
    {
        if (!IsUsableCode(code)) return Failed("error-code");
        if (!StackSizeFeature.IsValidSize(size)) return Failed("error-size");

        var location = new AssetLocation(code!.Trim());
        int affected = feature.FindChangeable(location.ToString()).Count;
        if (affected == 0) return Failed("error-nomatch");

        // New entries go first, because the first matching group counts.
        var sizes = new Dictionary<string, int> { [location.ToString()] = size };
        foreach (var (otherCode, otherSize) in WithoutCode(location)) sizes[otherCode] = otherSize;
        config.StackSizes = sizes;
        return Done("done-size", affected);
    }

    private ChangeReply RemoveSize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return Failed("error-code");

        var remaining = WithoutCode(new AssetLocation(code.Trim()));
        if (remaining.Count == (config.StackSizes?.Count ?? 0)) return Failed("error-noentry");

        config.StackSizes = remaining;
        return Done("done-remove");
    }

    private ChangeReply SetUpdateNotifications(bool enabled)
    {
        UpdateNotifications!.Value.Set(enabled);
        return Done(enabled ? "done-updates-on" : "done-updates-off");
    }

    // The settings file may contain the same code in another spelling, for example without "game:".
    private Dictionary<string, int> WithoutCode(AssetLocation code)
        => (config.StackSizes ?? new())
            .Where(entry => string.IsNullOrWhiteSpace(entry.Key) || !new AssetLocation(entry.Key.Trim()).Equals(code))
            .ToDictionary(entry => entry.Key, entry => entry.Value);

    private void SendSettingsToAll()
    {
        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>().Where(player => playersWithMod.Contains(player.PlayerUID)))
        {
            SendSettings(player, withOriginals: false);
        }
    }

    private void SendSettings(IServerPlayer player, bool withOriginals)
    {
        var sizes = config.StackSizes ?? new();
        channel!.SendPacket(new SettingsMessage
        {
            Multiplier = config.Multiplier,
            Codes = sizes.Keys.ToList(),
            Sizes = sizes.Values.ToList(),
            ReadOnlyReason = ReadOnlyReason(player),
            UpdateNotifications = UpdateNotifications?.Get(),
            Commands = [.. Commands],
            OriginalBlockSizes = withOriginals ? feature.OriginalBlockSizes : null,
            OriginalItemSizes = withOriginals ? feature.OriginalItemSizes : null
        }, player);
    }

    private string ReadOnlyReason(IServerPlayer player)
    {
        if (!MayChange(player)) return "error-permission";
        return saveConfig == null ? "error-config" : "";
    }

    private static bool MayChange(IServerPlayer player) => player.HasPrivilege(Privilege.controlserver);

    private static ChangeReply Done(string textKey, int affected = 0) => new() { Success = true, TextKey = textKey, AffectedCount = affected };

    private static ChangeReply Failed(string textKey) => new() { TextKey = textKey };
}
