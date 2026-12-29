using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks.Shared;

/// <summary>
/// "/help {topic}" lists all commands of this mod in the colours of the TRKS chat message, in the language of the player.
/// A command with the same name shows the same list, in case another mod or a new game version changes /help.
/// </summary>
public class CommandHelp
{
    // Colours of the TRKS logo.
    private const string Orange = "ff9d1c", Violet = "8b3ff0", Cyan = "22c8ff";

    private readonly ICoreServerAPI api;
    private readonly ModInfo mod;
    private readonly string topic;
    private readonly string[] commands;

    /// <param name="topic">Name of the own command, and the word behind /help.</param>
    /// <param name="commands">Without the slash. Each needs the texts help-command and syntax-command in the language files.</param>
    public CommandHelp(ICoreServerAPI api, ModInfo mod, string topic, IEnumerable<string> commands)
    {
        this.api = api;
        this.mod = mod;
        this.topic = topic;
        this.commands = [.. commands];
    }

    /// <summary>Call it after the commands are registered.</summary>
    public void Start(ILogger logger)
    {
        if (api.ChatCommands.Get(topic) == null)
        {
            api.ChatCommands.Create(topic)
                .WithDescription(Lang.Get($"{TrksStacksModSystem.LangDomain}:help-description"))
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args => TextCommandResult.Success(Describe(args)));
        }

        // The game has no way to add a topic to /help, so its handler gets a small one in front that only takes this topic.
        var help = api.ChatCommands.Get("help");
        if (help == null || AccessTools.Field(help.GetType(), "handler")?.GetValue(help) is not OnCommandDelegate original)
        {
            logger.Warning("\"/help {0}\" is not available in this game version, use /{0} instead.", topic);
            return;
        }
        help.HandleWith(args => (args[0] as string)?.ToLowerInvariant() == topic ? TextCommandResult.Success(Describe(args)) : original(args));
    }

    private string Describe(TextCommandCallingArgs args)
    {
        string language = PlayerText.LanguageOf(args.Caller);
        string Text(string key) => PlayerText.In(language, key);

        var text = new StringBuilder($"{Colored(Orange, $"<strong>{mod.Name}</strong>")}{Colored(Cyan, " v" + mod.Version)}");
        foreach (string command in commands.Where(command => api.ChatCommands.Get(command)?.IsAvailableTo(args.Caller) == true))
        {
            // The game drops a space that stands alone between two tags, so spaces are inside of one.
            // The syntax is saved without braces, because they have a meaning in language files.
            string syntax = string.Concat(Text($"syntax-{command}").Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(word => $" {{{word}}}"));
            text.Append($"\r\n{Colored(Violet, "<strong>»</strong>")}{Colored(Orange, $"<strong> /{command}</strong>")}")
                .Append(syntax == "" ? "" : Colored(Cyan, syntax + " "))
                .Append($" {Text($"help-{command}")}");
        }
        text.Append("\r\n").Append(Colored(Orange, Text("help-keys")));
        if (args.Caller.Player != null) return text.ToString();

        // The server console shows tags as text and cannot write braces.
        return Regex.Replace(text.ToString(), "<[^>]+>", "").Replace('{', '[').Replace('}', ']');
    }

    private static string Colored(string color, string text) => $"<font color=\"#{color}\">{text}</font>";
}
