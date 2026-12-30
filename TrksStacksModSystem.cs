using System.Collections.Generic;
using TrksStacks.Feature;
using TrksStacks.Shared;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks;

/// <summary>Runs the stack size feature as a standalone mod. No other mod is needed, TRKS Essentials only adds chat completion for the commands.</summary>
public class TrksStacksModSystem : ModSystem
{
    public const string LangDomain = "trksstacks";

    private const string HelpTopic = "stacks";
    private const string Repository = "https://github.com/TRKS-Collective/trks-stacks";
    private const string ModDbPage = "https://mods.vintagestory.at/trkscollectivestacks";

    private SettingsFile? settings;
    private StackSizeServer? server;
    private StackSizeClient? client;
    private ModCommands? commands;
    private UpdateCheck? updateCheck;

    // Late, so changes other mods make to stack sizes are already in place.
    public override double ExecuteOrder() => 10;

    public override void AssetsFinalize(ICoreAPI api)
    {
        if (api is not ICoreServerAPI sapi) return;

        settings = new SettingsFile(sapi, Mod.Logger);
        server = new StackSizeServer(sapi, settings.Current, Mod.Logger, settings.IsReadable ? settings.Save : null);
        server.Apply();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        if (settings == null || server == null) return;
        new ConsoleReport(api, Mod, settings.Current.ConsoleReport, settings.Current.ConsoleLogo, ConsoleNotes);
        UpdatePopup.Start(api, settings.Current.UpdatePopup);
        if (settings.Current.JoinMessage) StartModList(api, settings.Current, server);
        server.Start();
        StartCommands(api, settings, server);
    }

    private IEnumerable<KeyValuePair<string, string>> ConsoleNotes(string language)
        => [.. settings!.IsReadable ? new KeyValuePair<string, string>[0] : [new(ConsoleReport.Warning, PlayerText.In(language, "console-config", SettingsFile.FileName))], .. commands?.ConsoleNotes(language) ?? []];

    private void StartCommands(ICoreServerAPI api, SettingsFile settings, StackSizeServer server)
    {
        commands = new ModCommands(api, Mod.Logger, HelpTopic);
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
        ReloadCommand.Register(commands, language => settings.Reload(language, server.UpdateNotifications?.Set, () => server.Refresh(settings.Save)));
        DebugCommand.Register(commands);
        server.Commands = () => commands.Names;
        new CommandHelp(commands, Mod.Info!).Start();
    }

    private void StartModList(ICoreServerAPI api, TrksStacksConfig config, StackSizeServer server)
    {
        var message = new ActiveModsMessage(api, Mod.Info!, Repository, ModDbPage);
        updateCheck = new UpdateCheck(api, Mod.Logger, message.SetPublishedMods);
        if (config.UpdateCheck) updateCheck.Start();

        server.UpdateNotifications = (() => config.UpdateCheck, enabled =>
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
        UpdatePopup.Start(api);
    }

    public override void Dispose()
    {
        client?.Dispose();
        updateCheck?.Dispose();
    }
}

/// <summary>The settings file of the standalone mod.</summary>
public class TrksStacksConfig : StackSizeConfig
{
    /// <summary>Shows the list of TRKS mods with their versions and links in chat when an admin joins.</summary>
    public bool JoinMessage { get; set; } = true;

    /// <summary>Looks for newer versions and other TRKS mods on GitHub and in the ModDB and shows them in the same message. Can be switched in the window and with /op-trks stacks updates.</summary>
    public bool UpdateCheck { get; set; } = true;

    /// <summary>Shows the TRKS logo and the state of all TRKS mods in the console of a dedicated server. False in one TRKS mod switches it off for all.</summary>
    public bool ConsoleReport { get; set; } = true;

    /// <summary>The logo in it: "auto" takes simple characters if the console cannot show the real logo, "full" and "plain" force one of them, "off" leaves it out.</summary>
    public string ConsoleLogo { get; set; } = "auto";

    /// <summary>Who sees a popup in the game when there is a new version: "admins", "all" or "off". It is the same popup for all TRKS mods, so "off" in one of them counts for all.</summary>
    public string UpdatePopup { get; set; } = "admins";
}
