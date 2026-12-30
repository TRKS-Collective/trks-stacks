using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TrksStacks.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Answer = (bool Success, string Text);

namespace TrksStacks;

/// <summary>Reads and writes trksstacks.json, at the start, for changes in game and again for "/op-trks reload stacks".</summary>
public class SettingsFile
{
    public const string FileName = "trksstacks.json";

    private readonly ICoreServerAPI api;
    private readonly ILogger logger;

    public SettingsFile(ICoreServerAPI api, ILogger logger)
    {
        this.api = api;
        this.logger = logger;
        try
        {
            Current = Read();
            Save();
            IsReadable = true;
        }
        catch (Exception e)
        {
            // Do not write from here on, so a file with a typo is not overwritten.
            logger.Error("Could not read {0}, using default settings.", FileName);
            logger.Error(e);
        }
    }

    /// <summary>A reload changes this object instead of replacing it.</summary>
    public TrksStacksConfig Current { get; } = new();

    /// <summary>False if the file has a mistake. Nothing may be saved then.</summary>
    public bool IsReadable { get; private set; }

    public void Save() => api.StoreModConfig(Current, FileName);

    /// <summary>Takes over what changed in the file. If it cannot be read, everything stays as it is.</summary>
    /// <param name="setUpdateCheck">Switches the update check while the server runs, or null if that needs a restart.</param>
    /// <param name="apply">Uses the new sizes. Returns how many entries of the file have no effect.</param>
    public Answer Reload(string language, Action<bool>? setUpdateCheck, System.Func<int> apply)
    {
        TrksStacksConfig fresh;
        try
        {
            fresh = Read();
        }
        catch (Exception e)
        {
            logger.Warning("Could not read {0} again, the settings stay as they are: {1}", FileName, e.Message);
            
            // The game formats every answer once more, so braces in it would be an error.
            string reason = e.Message.Replace("<", "&lt;").Replace('{', '(').Replace('}', ')');
            return (false, PlayerText.In(language, "reload-broken", FileName, reason));
        }
        IsReadable = true;

        var changed = new List<string>();
        var waiting = new List<string>();
        if (fresh.Multiplier != Current.Multiplier) changed.Add($"{nameof(Current.Multiplier)} = {fresh.Multiplier.ToString(CultureInfo.InvariantCulture)}");

        // The order counts too, because the first matching group wins.
        if (!SizesOf(fresh).SequenceEqual(SizesOf(Current))) changed.Add($"{nameof(Current.StackSizes)} ({SizesOf(fresh).Count})");
        if (fresh.UpdateCheck != Current.UpdateCheck) (setUpdateCheck == null ? waiting : changed).Add(Describe(nameof(Current.UpdateCheck), fresh.UpdateCheck));
        if (fresh.JoinMessage != Current.JoinMessage) waiting.Add(Describe(nameof(Current.JoinMessage), fresh.JoinMessage));
        if (fresh.ConsoleReport != Current.ConsoleReport) waiting.Add(Describe(nameof(Current.ConsoleReport), fresh.ConsoleReport));
        if (fresh.ConsoleLogo != Current.ConsoleLogo) waiting.Add($"{nameof(Current.ConsoleLogo)} = {fresh.ConsoleLogo}");
        if (fresh.UpdatePopup != Current.UpdatePopup) waiting.Add($"{nameof(Current.UpdatePopup)} = {fresh.UpdatePopup}");

        // What needs a restart is taken over too, otherwise the next change in game would write the old value back into the file.
        if (fresh.UpdateCheck != Current.UpdateCheck) setUpdateCheck?.Invoke(fresh.UpdateCheck);
        Current.Multiplier = fresh.Multiplier;
        Current.StackSizes = fresh.StackSizes;
        Current.UpdateCheck = fresh.UpdateCheck;
        Current.JoinMessage = fresh.JoinMessage;
        Current.ConsoleReport = fresh.ConsoleReport;
        Current.ConsoleLogo = fresh.ConsoleLogo;
        Current.UpdatePopup = fresh.UpdatePopup;
        int problems = apply();
        logger.Notification("Settings read again. Changed: {0}. Need a restart: {1}.", ListOf(changed), ListOf(waiting));

        var lines = new List<string>();
        if (changed.Count > 0) lines.Add(PlayerText.In(language, "reload-changed", ListOf(changed)));
        if (waiting.Count > 0) lines.Add(PlayerText.In(language, "reload-restart", ListOf(waiting)));
        if (lines.Count == 0) lines.Add(PlayerText.In(language, "reload-same"));
        if (problems > 0) lines.Add(PlayerText.In(language, "reload-problems", problems));
        return (true, string.Join('\n', lines));
    }

    private TrksStacksConfig Read() => api.LoadModConfig<TrksStacksConfig>(FileName) ?? new TrksStacksConfig();

    private static Dictionary<string, int> SizesOf(TrksStacksConfig config) => config.StackSizes ?? new();

    private static string Describe(string name, bool value) => $"{name} = {(value ? "true" : "false")}";

    private static string ListOf(List<string> settings) => settings.Count == 0 ? "-" : string.Join(", ", settings);
}
