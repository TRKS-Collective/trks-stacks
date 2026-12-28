using System;
using TrksStacks.Feature;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksStacks;

/// <summary>Thin wrapper that runs the stack size feature as a standalone mod.</summary>
public class TrksStacksModSystem : ModSystem
{
    private const string ConfigFile = "trksstacks.json";
    private const string Repository = "https://github.com/TRKS-Collective/trks-stacks";
    private const string ModDbPage = "https://mods.vintagestory.at/trkscollectivestacks";

    private TrksStacksConfig config = new();
    private bool configReadable = true;
    private StackSizeServer? server;
    private StackSizeClient? client;
    private UpdateCheck? updateCheck;

    // Late, so changes other mods make to stack sizes are already in place.
    public override double ExecuteOrder() => 10;

    public override void AssetsFinalize(ICoreAPI api)
    {
        if (api is not ICoreServerAPI sapi) return;

        LoadConfig(sapi);
        server = new StackSizeServer(sapi, config, Mod.Logger, configReadable ? () => sapi.StoreModConfig(config, ConfigFile) : null);
        server.Apply();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (config.JoinMessage) StartModList(api);
        server?.Start();
    }

    private void StartModList(ICoreServerAPI api)
    {
        var message = new ActiveModsMessage(api, Mod.Info!, Repository, ModDbPage);
        updateCheck = new UpdateCheck(api, Mod.Logger, message.SetPublishedMods);
        if (config.UpdateCheck) updateCheck.Start();

        if (server != null) server.UpdateNotifications = (() => config.UpdateCheck, enabled =>
        {
            config.UpdateCheck = enabled;
            if (enabled) updateCheck.Start();
            else if (updateCheck.Stop()) message.ForgetPublishedMods();
        });
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        client = new StackSizeClient(api, Mod.Logger);
        client.Start();
    }

    public override void Dispose()
    {
        client?.Dispose();
        updateCheck?.Dispose();
    }

    private void LoadConfig(ICoreAPI api)
    {
        try
        {
            config = api.LoadModConfig<TrksStacksConfig>(ConfigFile) ?? new TrksStacksConfig();
            api.StoreModConfig(config, ConfigFile);
        }
        catch (Exception e)
        {
            // Do not write from here on, so a file with a typo is not overwritten.
            configReadable = false;
            Mod.Logger.Error("Could not read {0}, using default settings.", ConfigFile);
            Mod.Logger.Error(e);
        }
    }
}

/// <summary>The settings file of the standalone mod.</summary>
public class TrksStacksConfig : StackSizeConfig
{
    /// <summary>Shows the list of TRKS mods with their versions and links in chat when an admin joins.</summary>
    public bool JoinMessage { get; set; } = true;

    /// <summary>Looks for newer versions and other TRKS mods on GitHub and in the ModDB and shows them in the same message. Can be switched in the window.</summary>
    public bool UpdateCheck { get; set; } = true;
}
