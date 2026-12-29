using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks.Shared;

/// <summary>Texts from assets/trksstacks/lang in the language of each player.</summary>
public static class PlayerText
{
    public static string Translate(this IServerPlayer player, string key, params object[] args)
        => In(player.LanguageCode, key, args);

    /// <summary>For commands that also work in the server console, where no player is.</summary>
    public static string LanguageOf(Caller caller) => (caller.Player as IServerPlayer)?.LanguageCode ?? Lang.CurrentLocale;

    public static string In(string language, string key, params object[] args) => Lang.GetL(language, $"{TrksStacksModSystem.LangDomain}:{key}", args);

    public static void Tell(this IServerPlayer player, string key, params object[] args)
        => player.SendMessage(GlobalConstants.GeneralChatGroup, player.Translate(key, args), EnumChatType.Notification);
}
