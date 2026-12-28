using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace TrksStacks.Feature;

/// <summary>
/// Coloured chat message with all TRKS mods when an admin joins: version, available update and links to GitHub and the Mod DB.
/// Published TRKS mods that are not installed are listed below. Admins also get a line when an update appears while they play.
/// Independent of the other features: copy this file, UpdateCheck.cs and assets/trks into any TRKS mod.
/// The mods share a list of plain strings, so they need no reference to each other and only one message appears.
/// </summary>
public class ActiveModsMessage
{
    // Every TRKS mod has to use the same key and the same order of the values. Unknown values are "".
    private const string SharedListKey = "trks-mod-list";
    private const int ModId = 0, Name = 1, InstalledVersion = 2, NewestVersion = 3, GitHubLink = 4, ModDbLink = 5;

    // Colours of the TRKS logo.
    private const string Orange = "ff9d1c", Violet = "8b3ff0", Cyan = "22c8ff";

    private readonly ICoreServerAPI api;
    private readonly List<string[]> mods;

    /// <summary>Create it in StartServerSide.</summary>
    /// <param name="gitHubLink">Address of the repository.</param>
    public ActiveModsMessage(ICoreServerAPI api, ModInfo mod, string gitHubLink)
    {
        this.api = api;
        mods = ObjectCacheUtil.GetOrCreate(api, SharedListKey, () => new List<string[]>());
        mods.Add(new[] { mod.ModID!, mod.Name!, mod.Version!, "", gitHubLink, "" });
        if (mods.Count > 1) return; // The first mod already sends the message for everyone.

        api.Event.PlayerNowPlaying += player => SendToAdmin(player, DescribeAll(player.LanguageCode));
    }

    /// <summary>Takes the result of the update check. Call it on the main thread.</summary>
    public void SetPublishedMods(IEnumerable<PublishedMod> publishedMods)
    {
        foreach (var published in publishedMods)
        {
            string[]? mod = mods.Find(entry => entry[ModId] == published.ModId);
            if (mod == null)
            {
                mod = new[] { published.ModId, published.Name, "", "", "", "" };
                mods.Add(mod);
            }

            bool isNews = mod[NewestVersion] != published.Version;
            mod[NewestVersion] = published.Version;
            mod[GitHubLink] = published.GitHubLink;
            if (published.ModDbLink != "") mod[ModDbLink] = published.ModDbLink;

            if (!isNews || !IsInstalled(mod) || !HasUpdate(mod)) continue;
            foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>()) SendToAdmin(player, Describe(mod, player.LanguageCode));
        }
    }

    /// <summary>Back to the installed mods only, for when the update check is turned off.</summary>
    public void ForgetPublishedMods()
    {
        mods.RemoveAll(mod => !IsInstalled(mod));
        foreach (var mod in mods) mod[NewestVersion] = "";
    }

    private string DescribeAll(string language)
    {
        var text = new StringBuilder($"{Colored(Orange, "<strong>TRKS Mods:</strong>")}{Colored(Cyan, " " + Text(language, "active"))}");
        foreach (var mod in mods.Where(IsInstalled)) text.Append("\r\n").Append(Describe(mod, language));

        var others = mods.Where(mod => !IsInstalled(mod)).ToList();
        if (others.Count > 0) text.Append("\r\n").Append(Colored(Orange, Text(language, "not-installed")));
        foreach (var mod in others) text.Append("\r\n").Append(Describe(mod, language));
        return text.ToString();
    }

    private static string Describe(string[] mod, string language)
    {
        string version = IsInstalled(mod) ? mod[InstalledVersion] : mod[NewestVersion];
        var text = new StringBuilder($"{Colored(Violet, "<strong>»</strong>")} {mod[Name]}{Colored(Cyan, " v" + version)}");

        if (IsInstalled(mod) && mod[NewestVersion] != "")
        {
            text.Append(HasUpdate(mod)
                ? Colored(Orange, " " + Text(language, "update", mod[NewestVersion]))
                : " " + Text(language, "up-to-date"));
        }

        if (mod[GitHubLink] != "") text.Append(Separator).Append(Link(mod[GitHubLink], "GitHub"));
        if (mod[ModDbLink] != "") text.Append(Separator).Append(Link(mod[ModDbLink], "ModDB"));
        return text.ToString();
    }

    // The game drops a space that stands alone between two tags, so spaces are always inside of one.
    private static string Separator => Colored(Violet, " | ");

    private static bool IsInstalled(string[] mod) => mod[InstalledVersion] != "";

    private static bool HasUpdate(string[] mod) => GameVersion.IsNewerVersionThan(mod[NewestVersion], mod[InstalledVersion]);

    private static string Text(string language, string key, params object[] args) => Lang.GetL(language, "trks:" + key, args);

    private static string Colored(string color, string text) => $"<font color=\"#{color}\">{text}</font>";

    private static string Link(string address, string text) => $"<a href=\"{address}\">{text}</a>";

    private static void SendToAdmin(IServerPlayer player, string text)
    {
        if (player.HasPrivilege(Privilege.controlserver)) player.SendMessage(GlobalConstants.GeneralChatGroup, text, EnumChatType.Notification);
    }
}
