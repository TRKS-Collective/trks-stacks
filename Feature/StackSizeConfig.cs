using TrksCore.Api;
using System.Collections.Generic;

namespace TrksStacks.Feature;

/// <summary>Settings of the stack size feature. A host mod can embed this in its own config class.</summary>
public class StackSizeConfig
{
    /// <summary>Factor for everything that is stackable in the base game. 1 keeps the original sizes.</summary>
    [SettingRange(0.01, StackSizeFeature.UpperMultiplier)]
    public double Multiplier { get; set; } = 2;

    /// <summary>
    /// Fixed sizes by item or block code, "*" is a wildcard: "game:stick": 256, "game:ingot-*": 128.
    /// They replace the multiplier. An exact code beats a wildcard, otherwise the first match counts.
    /// </summary>
    public Dictionary<string, int> StackSizes { get; set; } = new();
}
