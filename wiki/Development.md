## Use it in another mod

1. Copy the folders `Feature`, `Shared` and `assets/trksstacks` into the other mod's project and take over the references from `TrksStacks.csproj`. `Shared/PlayerText.cs` and `Shared/CommandHelp.cs` use the constant `LangDomain` of `TrksStacksModSystem`, replace it with `"trksstacks"`.
2. Start it in your own `ModSystem`:

```csharp
using TrksStacks.Feature;

private StackSizeServer? stacks;

public override void AssetsFinalize(ICoreAPI api)
{
    if (api is not ICoreServerAPI sapi) return;
    stacks = new StackSizeServer(sapi, config.Stacks, Mod.Logger, () => sapi.StoreModConfig(config, "mymod.json"));
    stacks.Apply();
}

public override void StartServerSide(ICoreServerAPI api) => stacks?.Start();

public override void StartClientSide(ICoreClientAPI api) => new StackSizeClient(api, Mod.Logger).Start();
```

Here `config.Stacks` is a `StackSizeConfig` in the other mod's config. For `/op-trks stacks` and `/stacks` also create a `ModCommands` in `StartServerSide`, as `StartCommands` in `TrksStacksModSystem.cs` does it. The chat message (`ActiveModsMessage.cs` and `UpdateCheck.cs`) works on its own and fits into every TRKS mod. Copy `assets/trks` for it too. Several TRKS mods share one message.

> **Important:** Remove the standalone `trksstacks` mod afterwards, otherwise the multiplier is applied twice.

## Build

Install the .NET 10 SDK, set the environment variable `VINTAGE_STORY` to the game folder, then run:

```
dotnet build -c Release
```

The finished zip is in `Releases/`.

## License

No license is granted, all rights reserved. You may play with the mod, but please ask before reusing the code.
