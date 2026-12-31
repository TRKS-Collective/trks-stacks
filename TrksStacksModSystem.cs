using TrksCore.Api;
using TrksCore.Internal;
using TrksStacks.Feature;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks;

/// <summary>Runs the stack size feature as a standalone mod. Everything that the TRKS mods share comes from TRKS Core.</summary>
public class TrksStacksModSystem : ModSystem
{
    public const string LangDomain = "trksstacks";

    private const string SettingsFileName = "trksstacks.json";
    private const string Repository = "https://github.com/TRKS-Collective/trks-stacks";
    private const string ModDbPage = "https://mods.vintagestory.at/trkscollectivestacks";

    private SettingsFile<StackSizeConfig>? settings;
    private StackSizeServer? server;
    private StackSizeClient? client;

    // Late, so changes other mods make to stack sizes are already in place.
    public override double ExecuteOrder() => 10;

    public override void AssetsFinalize(ICoreAPI api)
    {
        if (api is not ICoreServerAPI sapi) return;

        settings = new SettingsFile<StackSizeConfig>(sapi, Mod.Logger, SettingsFileName);
        server = new StackSizeServer(sapi, settings.Current, Mod.Logger, () => settings.IsReadable, () => settings.Save());
        server.Apply();
        settings.Reloaded = (language, _) => server.Refresh() is > 0 and var problems ? PlayerText.In(language, "reload-problems", problems) : null;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        TrksMod.Register(api, Mod, Repository, ModDbPage);
        if (settings == null || server == null) return;
        server.Tell = (what, text, admin) => ChangeMessage.Add(api, Mod.Info!, what, text, admin);
        server.Start();

        var commands = new ModCommands(api, Mod, PlayerText.Texts, "trks-stacks", "stacks");
        commands.Add("open", "stacks")
            .WithDescription(Lang.Get("trksstacks:command"))
            .RequiresPrivilege(Privilege.chat)
            .HandleWith(server.OnCommand);
        var admin = new StackSizeAdmin(api, server);
        if (commands.AddAdmin(StackSizeAdmin.Area, admin.Suggest) is { } command)
        {
            admin.Register(command);
            AdminCommands.ListSubcommands(command, StackSizeAdmin.Area, (language, name) => PlayerText.In(language, $"admin-{name}-description"));
        }
        commands.UseSettings(settings, tellPlayers: false); // The server part does it, with the names of the items.
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        client = new StackSizeClient(api, Mod.Logger);
        client.Start();
    }

    public override void Dispose() => client?.Dispose();
}
