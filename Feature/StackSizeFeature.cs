using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Util;

namespace TrksStacks.Feature;

/// <summary>
/// Changes the maximum stack size of items and blocks.
/// Not a ModSystem on purpose: any mod can create it in AssetsFinalize on the server and call Apply().
/// The server sends the sizes to every client on join, so clients do not need the mod.
/// </summary>
public class StackSizeFeature
{
    // Same as the default limit of an item slot, a larger stack would not fit anywhere.
    private const int UpperLimit = 999999;

    private readonly ICoreAPI api;
    private readonly StackSizeConfig config;
    private readonly ILogger logger;

    public StackSizeFeature(ICoreAPI api, StackSizeConfig config, ILogger logger)
    {
        this.api = api;
        this.config = config;
        this.logger = logger;
    }

    /// <summary>Call once per server start, in AssetsFinalize. Later changes would not reach the clients.</summary>
    public void Apply()
    {
        double multiplier = ValidMultiplier();
        var rules = ValidRules();
        var usedRules = new HashSet<Rule>();
        int changed = 0;

        foreach (var collectible in api.World.Collectibles)
        {
            if (collectible?.Code == null) continue;

            var rule = FindRule(rules, collectible.Code);
            if (rule != null) usedRules.Add(rule);
            if (IsProtected(collectible))
            {
                if (rule is { IsExact: true })
                {
                    logger.Warning("Stack size of {0} stays at {1}: liquids and tools, weapons or armor with durability cannot be changed.", collectible.Code, collectible.MaxStackSize);
                }
                continue;
            }

            int size = rule?.Size ?? Multiply(collectible.MaxStackSize, multiplier);
            if (size == collectible.MaxStackSize) continue;

            collectible.MaxStackSize = size;
            changed++;
        }

        foreach (var rule in rules.Where(rule => !usedRules.Contains(rule)))
        {
            logger.Warning("Stack size entry \"{0}\" has no effect: no item or block uses it. Check the spelling.", rule.Code);
        }
        logger.Notification("Changed the stack size of {0} items and blocks (multiplier {1}, {2} own values).", changed, multiplier, rules.Count);
    }

    // Liquids are limited by their container in litres. Stacked tools would share one durability value,
    // so the whole stack would vanish when it breaks. Armor parts have durability too, but stack in the base game.
    private static bool IsProtected(CollectibleObject collectible)
        => collectible.MatterState == EnumMatterState.Liquid || (collectible.Durability > 1 && collectible.MaxStackSize <= 1);

    // A size of 1 usually has a reason, for example filled meal bowls. Only an own value changes it.
    private static int Multiply(int original, double multiplier)
        => original <= 1 ? original : (int)Math.Clamp(Math.Round(original * multiplier), 1, UpperLimit);

    private static Rule? FindRule(List<Rule> rules, AssetLocation code)
        => rules.Find(rule => rule.IsExact && rule.Code.Equals(code))
           ?? rules.Find(rule => !rule.IsExact && WildcardUtil.Match(rule.Code, code));

    private double ValidMultiplier()
    {
        if (config.Multiplier > 0 && double.IsFinite(config.Multiplier)) return config.Multiplier;
        logger.Warning("Multiplier {0} is not valid, using 1.", config.Multiplier);
        return 1;
    }

    private List<Rule> ValidRules()
    {
        var rules = new List<Rule>();
        foreach (var (code, size) in config.StackSizes ?? new())
        {
            if (string.IsNullOrWhiteSpace(code) || size < 1 || size > UpperLimit)
            {
                logger.Warning("Ignoring stack size entry \"{0}\": {1}. The size must be between 1 and {2}.", code, size, UpperLimit);
                continue;
            }
            rules.Add(new Rule(new AssetLocation(code.Trim()), size));
        }
        return rules;
    }

    private sealed record Rule(AssetLocation Code, int Size)
    {
        public bool IsExact { get; } = !Code.ToString().Contains('*');
    }
}
