using System;
using System.Collections.Generic;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Words = System.Func<Vintagestory.API.Server.IServerPlayer, string[], System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, string>>>;

namespace TrksStacks.Shared;

/// <summary>
/// The commands of the other TRKS mods. TRKS Essentials completes them in the chat and lets them work with a dot too. Every mod has its
/// own copy of this class, so the shared list only uses types of the game and of .NET.
/// </summary>
public static class SharedCommands
{
    private const string SharedKey = "trks-commands";

    /// <summary>By command, without the slash.</summary>
    public static IReadOnlyDictionary<string, Words> All(ICoreServerAPI api) => Mine(api);

    /// <param name="words">Gets the player and the finished arguments, and returns the possible next words with a hint for each.</param>
    public static void Add(ICoreServerAPI api, string command, Words words) => Mine(api)[command] = words;

    private static SortedDictionary<string, Words> Mine(ICoreServerAPI api)
        => ObjectCacheUtil.GetOrCreate(api, SharedKey, () => new SortedDictionary<string, Words>(StringComparer.OrdinalIgnoreCase));
}
