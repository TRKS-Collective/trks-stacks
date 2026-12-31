using TrksCore.Api;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace TrksStacks;

/// <summary>Texts from assets/trksstacks/lang in the language of each player.</summary>
public static class PlayerText
{
    public static readonly ModTexts Texts = new(TrksStacksModSystem.LangDomain);

    public static string Translate(this IServerPlayer player, string key, params object[] args) => Texts.For(player, key, args);

    public static string LanguageOf(Caller caller) => ModTexts.LanguageOf(caller);

    public static string In(string language, string key, params object[] args) => Texts.In(language, key, args);
}
