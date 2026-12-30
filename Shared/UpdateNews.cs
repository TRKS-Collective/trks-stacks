using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Vintagestory.API.Server;

namespace TrksStacks.Shared;

/// <summary>
/// Tells the console and the popup about new versions of the installed TRKS mods. It reads the list that all TRKS mods share, so it also
/// works when an older TRKS mod runs the update check.
/// </summary>
public class UpdateNews
{
    // The check gives up after some seconds per request. Older versions of it do not say that it failed.
    private const int GiveUpAfterMs = 90_000;
    private const int IntervalMs = 1000;

    private readonly ICoreServerAPI api;
    private readonly Action<List<AvailableUpdate>> onNew;
    private readonly Action<bool, List<AvailableUpdate>>? onFirstResult;
    private readonly HashSet<(string, string)> known = new();
    private long startMs;
    private bool hasResult;

    /// <param name="onNew">Runs for every update that was not there before.</param>
    /// <param name="onFirstResult">Runs once instead, with false if the check failed. Not every mod has been checked then.</param>
    public UpdateNews(ICoreServerAPI api, Action<List<AvailableUpdate>> onNew, Action<bool, List<AvailableUpdate>>? onFirstResult = null)
    {
        this.api = api;
        this.onNew = onNew;
        this.onFirstResult = onFirstResult;
    }

    public static bool IsRunning(ICoreServerAPI api) => api.ObjectCache.ContainsKey(UpdateCheck.SharedKey);

    /// <summary>An invented new version of every installed TRKS mod, for the tests of /op-trks debug. The links lead to real pages.</summary>
    public static List<AvailableUpdate> Samples(ICoreServerAPI api) => api.ModLoader.Mods
        .Where(mod => mod.Info!.ModID!.StartsWith("trks", StringComparison.Ordinal))
        .OrderBy(mod => mod.Info!.Name)
        .Select(mod => new AvailableUpdate
        {
            ModId = mod.Info!.ModID!,
            Name = mod.Info!.Name!,
            Installed = mod.Info!.Version!,
            Newest = NextVersion(mod.Info!.Version!),
            GitHubDownload = "https://github.com/TRKS-Collective"
        }).ToList();

    // "0.6.2" becomes "0.6.3".
    private static string NextVersion(string version)
        => Regex.Replace(version, @"^(\d+\.\d+\.)(\d{1,8}).*$", match => match.Groups[1].Value + (int.Parse(match.Groups[2].Value) + 1));

    public void Start()
    {
        startMs = api.World.ElapsedMilliseconds;
        api.Event.RegisterGameTickListener(_ => Look(), IntervalMs);
    }

    private void Look()
    {
        if (!hasResult && onFirstResult != null)
        {
            bool? success = UpdateCheck.LastResult(api) ?? (ActiveModsMessage.HasNewestVersions(api) ? true : null);
            if (success == null && api.World.ElapsedMilliseconds - startMs < GiveUpAfterMs) return;
            hasResult = true;
            onFirstResult(success == true, FindNew());
            return;
        }

        var updates = FindNew();
        if (updates.Count > 0) onNew(updates);
    }

    private List<AvailableUpdate> FindNew() => ActiveModsMessage.FindUpdates(api).Where(update => known.Add((update.ModId, update.Newest))).ToList();
}
