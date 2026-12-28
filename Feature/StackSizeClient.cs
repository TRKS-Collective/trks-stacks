using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksStacks.Feature;

/// <summary>Client part: keeps the sizes equal to the server and opens the window. Only for players who installed the mod.</summary>
public class StackSizeClient : IDisposable
{
    private const string HotkeyCode = "trksstacks";

    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private IClientNetworkChannel? channel;
    private StackSizeFeature? feature;
    private StackSizeDialog? dialog;

    public StackSizeClient(ICoreClientAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
    }

    public static string Text(string key, params object[] args) => Lang.Get("trksstacks:" + key, args);

    /// <summary>Call in StartClientSide.</summary>
    public void Start()
    {
        channel = api.Network.RegisterChannel(StackSizeNetwork.ChannelName);
        foreach (var type in StackSizeNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<SettingsMessage>(OnSettings);
        channel.SetMessageHandler<ChangeReply>(reply => dialog?.ShowReply(reply));
        channel.SetMessageHandler<OpenWindow>(_ => dialog?.TryOpen());

        api.Event.LevelFinalize += () =>
        {
            if (channel.Connected) channel.SendPacket(new OpenRequest());
        };

        api.Input.RegisterHotKey(HotkeyCode, Text("hotkey"), GlKeys.K, HotkeyType.GUIOrOtherControls, ctrlPressed: true);
        api.Input.SetHotKeyHandler(HotkeyCode, _ => ToggleDialog());
        api.ChatCommands.Create("stacks").WithDescription(Text("command")).HandleWith(_ =>
        {
            ToggleDialog();
            return TextCommandResult.Success();
        });
    }

    public void Dispose() => dialog?.Dispose();

    private void OnSettings(SettingsMessage message)
    {
        if (message.OriginalBlockSizes != null && message.OriginalItemSizes != null)
        {
            feature = new StackSizeFeature(api.World, logger, message.OriginalBlockSizes, message.OriginalItemSizes);
        }
        if (feature == null) return;

        var config = new StackSizeConfig { Multiplier = message.Multiplier };
        foreach (var (code, size) in message.Codes.Zip(message.Sizes)) config.StackSizes[code] = size;
        feature.Apply(config);

        dialog ??= new StackSizeDialog(api, feature, request => channel!.SendPacket(request), HotkeyCode);
        dialog.ShowSettings(config, message.ReadOnlyReason, message.UpdateNotifications);
    }

    private bool ToggleDialog()
    {
        if (dialog == null) api.TriggerIngameError(this, "trksstacks-notready", Text("error-notready"));
        else dialog.Toggle();
        return true;
    }
}
