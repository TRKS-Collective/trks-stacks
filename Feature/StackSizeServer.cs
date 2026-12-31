using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
    private const int MaxCodeLength = 200;

    private readonly ICoreServerAPI api;
    private readonly StackSizeConfig config;
    private readonly ILogger logger;
    private readonly System.Func<bool> canSave;
    private readonly Action saveConfig;
    private readonly StackSizeFeature feature;
    private readonly HashSet<string> playersWithMod = new();
    private IServerNetworkChannel? channel;

    // What the players know, to find out what is new.
    private double toldMultiplier;
    private Dictionary<string, int> toldSizes = new();

    public StackSizeConfig Config => config;

    public StackSizeFeature Feature => feature;

    /// <summary>Tells the players about a change: what changed, a text for a language, and the admin, if it was one.</summary>
    public Action<string, System.Func<string, string>, IPlayer?>? Tell { get; set; }

    /// <param name="canSave">False while the settings file has a mistake. Changes in game are not possible then.</param>
    /// <param name="saveConfig">Writes the settings file.</param>
    public StackSizeServer(ICoreServerAPI api, StackSizeConfig config, ILogger logger, System.Func<bool> canSave, Action saveConfig)
    {
        this.api = api;
        this.config = config;
        this.logger = logger;
        this.canSave = canSave;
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
    public int Refresh()
    {
        Apply();
        int problems = feature.ProblemCount;
        SendSettingsToAll();
        TellChanges(null);
        return problems;
    }

    public void Start()
    {
        RememberTold();
        channel = api.Network.RegisterChannel(StackSizeNetwork.ChannelName);
        foreach (var type in StackSizeNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<OpenRequest>(OnOpenRequest);
        channel.SetMessageHandler<ChangeRequest>(OnChangeRequest);
        api.Event.PlayerDisconnect += player => playersWithMod.Remove(player.PlayerUID);
    }

    // The window is part of the client, so the server can only open it for players who installed the mod.
    public TextCommandResult OnCommand(TextCommandCallingArgs args)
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
        channel!.SendPacket(MayChange(player) ? Change(Caller.FromPlayer(player), request) : Failed("error-permission"), player);
    }

    /// <summary>Makes a change, saves it and tells all players. The caller has to check the privilege.</summary>
    public ChangeReply Change(Caller caller, ChangeRequest request)
    {
        var reply = TryChange(caller.Player?.PlayerName ?? caller.GetName(), request);
        if (!reply.Success) return reply;

        feature.Apply(config);
        SendSettingsToAll();
        TellChanges(caller.Player);
        return reply;
    }

    private void RememberTold() => (toldMultiplier, toldSizes) = (config.Multiplier, new(config.StackSizes ?? new()));

    /// <summary>One line for everything that is different now, no matter how it was changed.</summary>
    private void TellChanges(IPlayer? admin)
    {
        var sizes = config.StackSizes ?? new();
        if (config.Multiplier != toldMultiplier)
        {
            string factor = config.Multiplier.ToString(CultureInfo.InvariantCulture);
            Tell?.Invoke("", language => PlayerText.In(language, "told-factor", factor), admin);
        }
        foreach (string code in toldSizes.Keys.Union(sizes.Keys).Where(IsUsableCode))
        {
            bool isOwn = sizes.TryGetValue(code, out int size);
            if (isOwn && toldSizes.TryGetValue(code, out int told) && told == size) continue;

            var found = feature.FindChangeable(code.Trim());
            var item = found.Count == 1 ? found[0] : null;
            if (!isOwn && item != null) size = item.MaxStackSize;
            string key = isOwn || item != null ? "told-size" : "told-removed";
            Tell?.Invoke(code, language => PlayerText.In(language, key, NameOf(item, language) ?? code, size), admin);
        }
        RememberTold();
    }

    /// <summary>Not every item has a name.</summary>
    private static string? NameOf(CollectibleObject? item, string language)
    {
        if (item == null) return null;
        string key = $"{item.Code.Domain}:{item.ItemClass.Name()}-{item.Code.Path}";
        string name = Lang.GetMatchingL(language, key);
        return name == key ? null : name;
    }

    private ChangeReply TryChange(string who, ChangeRequest request)
    {
        if (!canSave()) return Failed("error-config");

        double oldMultiplier = config.Multiplier;
        var oldSizes = config.StackSizes;
        var reply = request.Change switch
        {
            StackSizeChange.SetMultiplier => SetMultiplier(request.Multiplier),
            StackSizeChange.SetSize => SetSize(request.Code, request.Size),
            StackSizeChange.RemoveSize => RemoveSize(request.Code),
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
            return Failed("error-save");
        }

        object value = request.Change switch
        {
            StackSizeChange.SetMultiplier => request.Multiplier,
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
            OriginalBlockSizes = withOriginals ? feature.OriginalBlockSizes : null,
            OriginalItemSizes = withOriginals ? feature.OriginalItemSizes : null
        }, player);
    }

    private string ReadOnlyReason(IServerPlayer player)
    {
        if (!MayChange(player)) return "error-permission";
        return canSave() ? "" : "error-config";
    }

    private static bool MayChange(IServerPlayer player) => player.HasPrivilege(Privilege.controlserver);

    private static ChangeReply Done(string textKey, int affected = 0) => new() { Success = true, TextKey = textKey, AffectedCount = affected };

    private static ChangeReply Failed(string textKey) => new() { TextKey = textKey };
}
