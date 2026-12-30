## In eine andere Mod einbauen

1. Die Ordner `Feature`, `Shared` und `assets/trksstacks` in das Projekt der anderen Mod kopieren und die Verweise aus `TrksStacks.csproj` übernehmen. `Shared/PlayerText.cs` und `Shared/CommandHelp.cs` nutzen die Konstante `LangDomain` aus `TrksStacksModSystem`, dort `"trksstacks"` einsetzen.
2. Im eigenen `ModSystem` starten:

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

`config.Stacks` ist hier eine `StackSizeConfig` in der Config der anderen Mod. Für `/op-trks stacks` und `/stacks` zusätzlich in `StartServerSide` ein `ModCommands` anlegen, so wie `StartCommands` in `TrksStacksModSystem.cs`. Die Chatmeldung (`ActiveModsMessage.cs` und `UpdateCheck.cs`) funktioniert unabhängig davon und passt in jede TRKS-Mod. Dafür auch `assets/trks` kopieren. Mehrere TRKS-Mods teilen sich eine Meldung.

> **Wichtig:** Die einzelne `trksstacks`-Mod danach entfernen, sonst wird der Faktor doppelt angewendet.

## Bauen

.NET 10 SDK installieren, die Umgebungsvariable `VINTAGE_STORY` auf den Spielordner setzen, dann:

```
dotnet build -c Release
```

Die fertige Zip liegt danach in `Releases/`.

## Lizenz

Es gibt keine Lizenz, alle Rechte vorbehalten. Spielen ist erlaubt, vor dem Weiterverwenden des Codes bitte fragen.
