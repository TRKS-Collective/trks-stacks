using System;
using TrksStacks.Feature;
using Vintagestory.API.Common;

namespace TrksStacks;

/// <summary>Thin wrapper that runs the stack size feature as a standalone mod.</summary>
public class TrksStacksModSystem : ModSystem
{
    private const string ConfigFile = "trksstacks.json";

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    // Late, so changes other mods make to stack sizes are already in place.
    public override double ExecuteOrder() => 10;

    public override void AssetsFinalize(ICoreAPI api)
    {
        new StackSizeFeature(api, LoadConfig(api), Mod.Logger).Apply();
    }

    private StackSizeConfig LoadConfig(ICoreAPI api)
    {
        try
        {
            var config = api.LoadModConfig<StackSizeConfig>(ConfigFile) ?? new StackSizeConfig();
            api.StoreModConfig(config, ConfigFile);
            return config;
        }
        catch (Exception e)
        {
            // Do not write here, so a file with a typo is not overwritten.
            Mod.Logger.Error("Could not read {0}, using default settings.", ConfigFile);
            Mod.Logger.Error(e);
            return new StackSizeConfig();
        }
    }
}
