using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks.Shared;

/// <summary>Client to server: "I can show the popup."</summary>
[ProtoContract]
public class UpdatePopupReady
{
}

/// <summary>Server to client: what the popup shows.</summary>
[ProtoContract]
public class UpdatePopupContent
{
    [ProtoMember(1)] public List<AvailableUpdate> Updates { get; set; } = new();

    /// <summary>The updates are invented. The popup says so, and the player still sees real ones later.</summary>
    [ProtoMember(2)] public bool IsTest { get; set; }
}

/// <summary>Client to server: the player had the popup on the screen.</summary>
[ProtoContract]
public class UpdatePopupSeen
{
}

/// <summary>
/// Shows admins, or all players if the settings say so, a popup when there are new versions of TRKS mods, once per version. All TRKS mods share one popup, the first one that starts
/// takes care of it. Players without a TRKS mod in their own game only have the chat message.
/// To use it in another TRKS mod: copy this file, UpdatePopupHud.cs, UpdateNews.cs, DebugCommand.cs and the texts "popup-...".
/// </summary>
public class UpdatePopup
{
    // Every TRKS mod has to use the same names and the same order of the messages.
    private const string ChannelName = "trks-updates", SharedKey = "trks-update-popup", AudienceKey = "trks-update-popup-audience", SeenKey = "trks-updates-seen";

    private readonly ICoreServerAPI api;
    private readonly IServerNetworkChannel channel;
    private readonly Dictionary<string, List<AvailableUpdate>> shown = new(); // by player UID
    private readonly HashSet<string> ready = new();

    private UpdatePopup(ICoreServerAPI api)
    {
        this.api = api;
        channel = api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<UpdatePopupReady>()
            .RegisterMessageType<UpdatePopupContent>()
            .RegisterMessageType<UpdatePopupSeen>()
            .SetMessageHandler<UpdatePopupReady>((player, _) =>
            {
                ready.Add(player.PlayerUID);
                Offer(player);
            })
            .SetMessageHandler<UpdatePopupSeen>((player, _) => Remember(player));
        api.Event.PlayerDisconnect += player =>
        {
            ready.Remove(player.PlayerUID);
            shown.Remove(player.PlayerUID);
        };
        new UpdateNews(api, _ =>
        {
            foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>().Where(player => ready.Contains(player.PlayerUID))) Offer(player);
        }).Start();
        DebugCommand.Add(api, "popup", "debug-popup", ShowSample);
    }

    /// <summary>Server part. Call it in StartServerSide.</summary>
    /// <param name="audience">"admins", "all" or "off". All TRKS mods share the popup, so "off" beats "all", and "all" beats "admins".</param>
    public static void Start(ICoreServerAPI api, string? audience)
    {
        audience = audience?.Trim().ToLowerInvariant();
        if (audience == "off" || audience == "all" && Audience(api) != "off") api.ObjectCache[AudienceKey] = audience;
        if (api.ObjectCache.TryAdd(SharedKey, true)) _ = new UpdatePopup(api);
    }

    /// <summary>Client part. Call it in StartClientSide.</summary>
    public static void Start(ICoreClientAPI api)
    {
        if (!api.ObjectCache.TryAdd(SharedKey, true)) return;

        UpdatePopupHud? popup = null;
        var channel = api.Network.RegisterChannel(ChannelName)
            .RegisterMessageType<UpdatePopupReady>()
            .RegisterMessageType<UpdatePopupContent>()
            .RegisterMessageType<UpdatePopupSeen>();
        channel.SetMessageHandler<UpdatePopupContent>(message =>
        {
            popup ??= new UpdatePopupHud(api, () => channel.SendPacket(new UpdatePopupSeen()));
            popup.Show(message.Updates, message.IsTest);
        });
        api.Event.LevelFinalize += () =>
        {
            if (channel.Connected) channel.SendPacket(new UpdatePopupReady());
        };
    }

    private (bool Success, string Text) ShowSample(IServerPlayer? asking, string language)
    {
        var receivers = DebugCommand.Receivers(api, asking).Where(player => ready.Contains(player.PlayerUID)).ToList();
        if (receivers.Count == 0) return (false, PlayerText.In(language, asking != null ? "debug-popup-nomod" : "debug-nobody-mod"));

        var content = new UpdatePopupContent { Updates = UpdateNews.Samples(api), IsTest = true };
        foreach (var player in receivers) channel.SendPacket(content, player);
        string text = PlayerText.In(language, "debug-popup-done", string.Join(", ", receivers.Select(player => player.PlayerName)));
        return (true, Audience(api) == "off" ? $"{text} {PlayerText.In(language, "debug-popup-off")}" : text);
    }

    private void Offer(IServerPlayer player)
    {
        string? audience = Audience(api);
        if (audience == "off" || audience != "all" && !player.HasPrivilege(Privilege.controlserver)) return;

        var seen = Seen(player);
        var updates = ActiveModsMessage.FindUpdates(api);
        if (updates.All(update => seen.GetValueOrDefault(update.ModId) == update.Newest)) return;
        shown[player.PlayerUID] = updates;
        channel.SendPacket(new UpdatePopupContent { Updates = updates }, player);
    }

    private void Remember(IServerPlayer player)
    {
        if (!shown.Remove(player.PlayerUID, out var updates)) return;
        var seen = Seen(player);
        foreach (var update in updates) seen[update.ModId] = update.Newest;
        player.SetModData(SeenKey, seen);
    }

    private static string? Audience(ICoreServerAPI api) => api.ObjectCache.GetValueOrDefault(AudienceKey) as string;

    private static Dictionary<string, string> Seen(IServerPlayer player) => player.GetModData<Dictionary<string, string>>(SeenKey) ?? new();
}
