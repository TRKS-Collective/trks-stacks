using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Util;

namespace TrksStacks.Feature;

/// <summary>
/// Calculates and sets the maximum stack size of items and blocks.
/// It remembers the original sizes, so Apply() can run again at any time with new settings.
/// Server and client both use it, which keeps their results equal.
/// </summary>
public class StackSizeFeature
{
    // Same as the default limit of an item slot, a larger stack would not fit anywhere.
    public const int UpperLimit = 999999;
    public const double UpperMultiplier = 10000;

    private readonly IWorldAccessor world;
    private readonly ILogger logger;
    private List<Rule> rules = new();

    /// <summary>Original sizes, the index is the block id or item id.</summary>
    public int[] OriginalBlockSizes { get; }
    public int[] OriginalItemSizes { get; }

    /// <summary>How many settings had no effect when they were last applied with logProblems.</summary>
    public int ProblemCount { get; private set; }

    /// <summary>For the server, in AssetsFinalize: takes the current sizes as the original ones.</summary>
    public StackSizeFeature(IWorldAccessor world, ILogger logger)
        : this(world, logger, SizesOf(world.Blocks), SizesOf(world.Items))
    {
    }

    /// <summary>For the client: the server has already changed the sizes, so it also sends the original ones.</summary>
    public StackSizeFeature(IWorldAccessor world, ILogger logger, int[] originalBlockSizes, int[] originalItemSizes)
    {
        this.world = world;
        this.logger = logger;
        OriginalBlockSizes = originalBlockSizes;
        OriginalItemSizes = originalItemSizes;
    }

    /// <summary>Sets all sizes. Returns how many items and blocks differ from their original size.</summary>
    public int Apply(StackSizeConfig config, bool logProblems = false)
    {
        ProblemCount = 0;
        double multiplier = IsValidMultiplier(config.Multiplier) ? config.Multiplier : 1;
        if (logProblems && multiplier != config.Multiplier) ReportProblem("Multiplier {0} is not valid, using 1.", config.Multiplier);
        rules = ReadRules(config, logProblems);
        var usedRules = new HashSet<Rule>();
        int changed = 0;

        foreach (var collectible in Collectibles())
        {
            int original = OriginalSize(collectible);
            var rule = FindRule(collectible.Code);
            if (rule != null) usedRules.Add(rule);

            if (IsProtected(collectible))
            {
                if (logProblems && rule is { IsExact: true })
                {
                    ReportProblem("Stack size of {0} stays at {1}: liquids and tools, weapons or armor with durability cannot be changed.", collectible.Code, original);
                }
                continue;
            }

            collectible.MaxStackSize = rule?.Size ?? Multiply(original, multiplier);
            if (collectible.MaxStackSize != original) changed++;
        }

        if (logProblems)
        {
            foreach (var rule in rules.Where(rule => !usedRules.Contains(rule)))
            {
                ReportProblem("Stack size entry \"{0}\" has no effect: no item or block uses it. Check the spelling.", rule.Code);
            }
        }
        return changed;
    }

    /// <summary>All items and blocks whose size an entry with this code would change.</summary>
    public List<CollectibleObject> FindChangeable(string code)
    {
        var rule = new Rule(new AssetLocation(code), 1);
        return Collectibles().Where(collectible => rule.Matches(collectible.Code) && !IsProtected(collectible)).ToList();
    }

    public bool HasOwnValue(CollectibleObject collectible) => FindRule(collectible.Code) != null;

    public int OriginalSize(CollectibleObject collectible)
    {
        var sizes = collectible.ItemClass == EnumItemClass.Block ? OriginalBlockSizes : OriginalItemSizes;
        return collectible.Id < sizes.Length ? sizes[collectible.Id] : collectible.MaxStackSize;
    }

    // Liquids are limited by their container in litres. Stacked tools would share one durability value,
    // so the whole stack would vanish when it breaks. Armor parts have durability too, but stack in the base game.
    public bool IsProtected(CollectibleObject collectible)
        => collectible.MatterState == EnumMatterState.Liquid || (collectible.Durability > 1 && OriginalSize(collectible) <= 1);

    public static bool IsValidMultiplier(double multiplier) => multiplier is > 0 and <= UpperMultiplier;

    public static bool IsValidSize(int size) => size is >= 1 and <= UpperLimit;

    public static bool IsGroup(string code) => code.Contains('*');

    private void ReportProblem(string text, params object[] args)
    {
        ProblemCount++;
        logger.Warning(text, args);
    }

    private IEnumerable<CollectibleObject> Collectibles() => world.Collectibles.Where(collectible => collectible?.Code != null);

    // A size of 1 usually has a reason, for example filled meal bowls. Only an own value changes it.
    private static int Multiply(int original, double multiplier)
        => original <= 1 ? original : (int)Math.Clamp(Math.Round(original * multiplier), 1, UpperLimit);

    private Rule? FindRule(AssetLocation code)
        => rules.Find(rule => rule.IsExact && rule.Matches(code)) ?? rules.Find(rule => !rule.IsExact && rule.Matches(code));

    private List<Rule> ReadRules(StackSizeConfig config, bool logProblems)
    {
        var result = new List<Rule>();
        foreach (var (code, size) in config.StackSizes ?? new())
        {
            if (string.IsNullOrWhiteSpace(code) || !IsValidSize(size))
            {
                if (logProblems) ReportProblem("Ignoring stack size entry \"{0}\": {1}. The size must be between 1 and {2}.", code, size, UpperLimit);
                continue;
            }
            result.Add(new Rule(new AssetLocation(code.Trim()), size));
        }
        return result;
    }

    private static int[] SizesOf<T>(IList<T> collectibles) where T : CollectibleObject
        => collectibles.Select(collectible => collectible?.MaxStackSize ?? 0).ToArray();

    private sealed record Rule(AssetLocation Code, int Size)
    {
        public bool IsExact { get; } = !IsGroup(Code.ToString());

        public bool Matches(AssetLocation code) => IsExact ? Code.Equals(code) : WildcardUtil.Match(Code, code);
    }
}
