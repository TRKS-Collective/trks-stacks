using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksStacks.Shared;

/// <summary>
/// A TRKS mod that has a release on GitHub. The downloads lead directly to the zip of this version.
/// The ModDB values are empty if it has no page there, or not this version.
/// </summary>
public record PublishedMod(string ModId, string Name, string Version, string GitHubLink, string GitHubDownload, string ModDbLink, string ModDbDownload);

/// <summary>
/// Looks up all published TRKS mods on GitHub and their pages in the ModDB, when it is started and then once per hour.
/// A repository counts as a mod when it has a release with a tag like v1.2.3 and a file like trks_stacks_v1.2.3.zip.
/// The part before the version is the mod id. Underscores in it do not count, because mod ids cannot have any.
/// Runs in the background. If a site cannot be reached, nothing happens and it tries again later.
/// </summary>
public sealed class UpdateCheck : IDisposable
{
    private const string Organization = "TRKS-Collective";
    private const string GitHubApi = "https://api.github.com";
    private const string ModDb = "https://mods.vintagestory.at";
    private const string ResultKey = "trks-update-result", ModDbKey = "trks-update-moddb";

    /// <summary>In the object cache while a check of any TRKS mod runs.</summary>
    public const string SharedKey = "trks-update-check";

    // Asks the running check to look right away. Gets what to do with the result and returns false if that is not possible yet.
    private const string AskKey = "trks-update-now";

    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    // GitHub only answers a limited number of questions per hour.
    private const int MinAskIntervalMs = 60_000;

    // The patterns also keep any markup out of the chat, because these texts come from outside.
    private static readonly Regex VersionPattern = new(@"^v?(\d{1,5}\.\d{1,5}\.\d{1,5}(-(dev|pre|rc)\.\d{1,5})?)\z", RegexOptions.CultureInvariant);
    private static readonly Regex ZipPattern = new(@"^([a-z][a-z0-9_]{0,60})_v?\d{1,5}\.[A-Za-z0-9.-]{1,60}\.zip\z", RegexOptions.CultureInvariant);
    private static readonly Regex RepositoryPattern = new(@"^[A-Za-z0-9._-]{1,100}\z", RegexOptions.CultureInvariant);
    private static readonly Regex AliasPattern = new(@"^[A-Za-z0-9_-]{1,100}\z", RegexOptions.CultureInvariant);

    private static readonly Regex DownloadPattern = new("^" + Regex.Escape(ModDb) + @"/download/\d{1,10}/[A-Za-z0-9._%+-]{1,100}\z", RegexOptions.CultureInvariant);

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;
    private readonly Action<List<PublishedMod>> onResult;
    private readonly SemaphoreSlim wake = new(0);
    private readonly List<Action<bool>> waiting = new(); // only used on the main thread
    private long? lastAskMs;
    private bool isModDbReached;
    private CancellationTokenSource? stop;

    /// <param name="onResult">Runs on the main thread.</param>
    public UpdateCheck(ICoreServerAPI api, ILogger logger, Action<List<PublishedMod>> onResult)
    {
        this.api = api;
        this.logger = logger;
        this.onResult = onResult;
        DebugCommand.Add(api, "check", "debug-check", (player, language) => CheckNow(api, player, language));
    }

    /// <summary>False if the last check failed. Null before the first one is done, or if an older TRKS mod runs it.</summary>
    public static bool? LastResult(ICoreServerAPI api) => api.ObjectCache.TryGetValue(ResultKey, out object? result) ? result as bool? : null;

    /// <summary>False if the last check could not ask the ModDB. An older TRKS mod that runs the check does not say it.</summary>
    public static bool IsModDbReached(ICoreServerAPI api) => !api.ObjectCache.TryGetValue(ModDbKey, out object? isReached) || isReached is not false;

    public void Start()
    {
        // One check covers all TRKS mods, so only the first one that starts it runs.
        if (stop != null || !api.ObjectCache.TryAdd(SharedKey, true)) return;
        stop = new CancellationTokenSource();
        var token = stop.Token;
        api.ObjectCache[AskKey] = (System.Func<Action<bool>, bool>)Ask;
        Task.Run(() => Run(token));
    }

    /// <summary>No result arrives after this. Returns false if this check was not running.</summary>
    public bool Stop()
    {
        if (stop == null) return false;
        stop.Cancel();
        stop = null;
        waiting.Clear();
        api.ObjectCache.Remove(AskKey);
        api.ObjectCache.Remove(SharedKey);
        api.ObjectCache.Remove(ResultKey);
        api.ObjectCache.Remove(ModDbKey);
        return true;
    }

    public void Dispose() => Stop();

    private bool Ask(Action<bool> onDone)
    {
        long now = api.World.ElapsedMilliseconds;
        if (now - lastAskMs < MinAskIntervalMs) return false;
        lastAskMs = now;
        waiting.Add(onDone);
        wake.Release();
        return true;
    }

    /// <summary>A real check for /op-trks debug, whichever TRKS mod runs it.</summary>
    private static (bool Success, string Text) CheckNow(ICoreServerAPI api, IServerPlayer? player, string language)
    {
        string Text(string key, params object[] args) => PlayerText.In(language, key, args);
        void Tell(string text)
        {
            if (player == null) api.Logger.Notification("{0}", text);
            else if (player.ConnectionState == EnumClientState.Playing) player.SendMessage(GlobalConstants.GeneralChatGroup, text, EnumChatType.Notification);
        }

        if (!api.ObjectCache.ContainsKey(SharedKey)) return (false, Text("debug-check-off"));
        if (!api.ObjectCache.TryGetValue(AskKey, out object? value) || value is not System.Func<Action<bool>, bool> ask) return (false, Text("debug-check-old"));
        bool isAsked = ask(success =>
        {
            var updates = ActiveModsMessage.FindUpdates(api);
            foreach (var update in updates) Tell(Text("console-update", update.Name, update.Installed, update.Newest, update.GitHubDownload));
            if (!success) Tell(Text("console-updates-failed"));
            else if (updates.Count == 0) Tell(Text("console-updates-none"));
        });
        return isAsked ? (true, Text("debug-check-done")) : (false, Text("debug-check-wait"));
    }

    private async Task Run(CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("TRKS-Mods");
        try
        {
            while (true)
            {
                await CheckOnce(http, token);
                await wake.WaitAsync(Interval, token);
            }
        }
        catch (OperationCanceledException)
        {
            // The server stops or an admin turned the check off.
        }
    }

    private async Task CheckOnce(HttpClient http, CancellationToken token)
    {
        var mods = new List<PublishedMod>();
        bool success = true;
        isModDbReached = true;
        try
        {
            using var repositories = await GetJson(http, $"{GitHubApi}/orgs/{Organization}/repos?per_page=100", token);
            foreach (var repository in repositories.RootElement.EnumerateArray())
            {
                string name = repository.GetProperty("name").GetString() ?? "";
                if (repository.GetProperty("fork").GetBoolean() || repository.GetProperty("archived").GetBoolean() || !RepositoryPattern.IsMatch(name)) continue;

                using var releases = await GetJson(http, $"{GitHubApi}/repos/{Organization}/{name}/releases?per_page=30", token);
                if (FindNewest(releases) is not var (modId, version, tag, file)) continue;

                string link = $"https://github.com/{Organization}/{name}";
                var (modDbLink, modDbDownload) = await FindInModDb(http, modId, version, token);
                mods.Add(new PublishedMod(modId, DisplayName(name), version, link, $"{link}/releases/download/{tag}/{file}", modDbLink, modDbDownload));
            }
        }
        catch (Exception e) when (!token.IsCancellationRequested)
        {
            success = false;
            logger.VerboseDebug("Update check failed, next try in one hour: {0}", e.Message);
        }

        // Also after an error, because the mods found until then are still correct.
        api.Event.EnqueueMainThreadTask(() =>
        {
            if (token.IsCancellationRequested) return;
            onResult(mods);
            api.ObjectCache[ResultKey] = success;
            api.ObjectCache[ModDbKey] = isModDbReached;
            waiting.ForEach(onDone => onDone(success));
            waiting.Clear();
        }, SharedKey);
    }

    // Pre-releases count too, because the mods target pre-releases of the game.
    private static (string ModId, string Version, string Tag, string File)? FindNewest(JsonDocument releases)
    {
        (string ModId, string Version, string Tag, string File)? newest = null;
        foreach (var release in releases.RootElement.EnumerateArray())
        {
            var version = VersionPattern.Match(release.GetProperty("tag_name").GetString() ?? "");
            var zip = release.GetProperty("assets").EnumerateArray()
                .Select(file => ZipPattern.Match(file.GetProperty("name").GetString() ?? ""))
                .FirstOrDefault(match => match.Success);
            if (release.GetProperty("draft").GetBoolean() || !version.Success || zip == null) continue;

            string number = version.Groups[1].Value;
            if (newest == null || GameVersion.IsNewerVersionThan(number, newest.Value.Version)) newest = (zip.Groups[1].Value.Replace("_", ""), number, version.Value, zip.Value);
        }
        return newest;
    }

    private async Task<(string Link, string Download)> FindInModDb(HttpClient http, string modId, string version, CancellationToken token)
    {
        try
        {
            using var answer = await GetJson(http, $"{ModDb}/api/mod/{modId}", token);
            if (!answer.RootElement.TryGetProperty("mod", out var mod)) return ("", "");

            string alias = mod.GetProperty("urlalias").GetString() ?? "";
            string link = AliasPattern.IsMatch(alias) ? $"{ModDb}/{alias}" : $"{ModDb}/show/mod/{mod.GetProperty("assetid").GetInt32()}";
            string download = mod.GetProperty("releases").EnumerateArray()
                .Where(release => release.GetProperty("modversion").GetString() == version)
                .Select(release => release.GetProperty("mainfile").GetString() ?? "")
                .FirstOrDefault(DownloadPattern.IsMatch) ?? "";
            return (link, download);
        }
        catch (Exception e) when (!token.IsCancellationRequested)
        {
            // A mod without a page there is no failure.
            if (e is not HttpRequestException { StatusCode: HttpStatusCode.NotFound }) isModDbReached = false;
            logger.VerboseDebug("Could not look up {0} in the ModDB: {1}", modId, e.Message);
            return ("", "");
        }
    }

    private async Task<JsonDocument> GetJson(HttpClient http, string address, CancellationToken token) => JsonDocument.Parse(await http.GetStringAsync(address, token));

    // "trks-stacks" becomes "TRKS Stacks". Only used for mods that are not installed.
    private static string DisplayName(string repository)
        => string.Join(' ', repository.Split('-', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Equals("trks", StringComparison.OrdinalIgnoreCase) ? "TRKS" : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(word)));
}
