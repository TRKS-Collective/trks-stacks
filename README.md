# TRKS Stacks

Erhöht die Stapelgrößen von Items und Blöcken, mit einem Faktor für alles und eigenen Werten für einzelne Items oder Gruppen.
Gebaut für Vintage Story 1.23.0-pre.5 (.NET 10).

## Installieren

`trksstacks_0.1.0.zip` in den `Mods`-Ordner legen, im Einzelspieler unter `VintagestoryData/Mods`,
sonst in den `Mods`-Ordner des Servers. Die Mod läuft nur auf der Serverseite, Mitspieler müssen nichts installieren.

## Einstellungen

Nach dem ersten Start liegt `ModConfig/trksstacks.json` im Datenordner. Änderungen gelten nach einem Neustart
des Servers, im Einzelspieler nach dem erneuten Laden der Welt.

```json
{
  "Multiplier": 2.0,
  "StackSizes": {
    "game:stick": 256,
    "game:ingot-*": 64,
    "game:ore-*": 512
  }
}
```

| Einstellung | Standard | Bedeutung |
|---|---|---|
| `Multiplier` | `2` | Faktor für alles, was im Grundspiel stapelbar ist. `1` lässt die Originalgrößen. |
| `StackSizes` | leer | Feste Größen nach Code. Sie ersetzen den Faktor. `*` steht für beliebigen Text. |

- Ein genauer Code schlägt einen mit `*`. Passen mehrere mit `*`, zählt der oberste.
- Ohne Angabe vor dem Doppelpunkt ist `game:` gemeint. Items anderer Mods brauchen deren Mod-ID, `*:ingot-*` gilt für alle.
- Den Code eines Items zeigt das Spiel im Tooltip, nachdem du im Chat `.edi` eingegeben hast.
- Tippfehler und ungültige Werte stehen als Warnung im Server-Log.

## Verhalten

- Items mit Originalgröße 1 ändert der Faktor nicht, nur ein eigener Wert.
  Vorsicht bei Behältern mit Inhalt, zum Beispiel gefüllten Schüsseln, und bei `"*"`, das auch diese trifft.
- Flüssigkeiten bleiben immer unverändert, ihre Menge begrenzt der Behälter.
- Werkzeuge, Waffen und Rüstung mit Haltbarkeit bleiben bei 1. Ein Stapel hätte nur einen gemeinsamen
  Haltbarkeitswert und wäre beim Kaputtgehen komplett weg.
- Haufen in der Welt (Barren, Bretter, Kohle usw.) haben eigene Grenzen im Spiel und bleiben gleich.
- Wird die Mod entfernt oder ein Wert gesenkt, bleiben zu große Stapel erhalten. Man kann sie nur nicht weiter auffüllen.

## In eine andere Mod einbauen

1. Den Ordner `Feature` in das Projekt der anderen Mod kopieren.
2. Im eigenen `ModSystem` in `AssetsFinalize` starten, nur auf dem Server:

```csharp
using TrksStacks.Feature;

public override void AssetsFinalize(ICoreAPI api)
{
    if (api.Side != EnumAppSide.Server) return;
    new StackSizeFeature(api, new StackSizeConfig(), Mod.Logger).Apply();
}
```

`StackSizeConfig` kann als Eigenschaft in die Config der großen Mod wandern.
Die einzelne `trksstacks`-Mod danach entfernen, sonst wird der Faktor doppelt angewendet.

## Bauen

.NET 10 SDK installieren, die Umgebungsvariable `VINTAGE_STORY` auf den Spielordner setzen, dann:

```
dotnet build -c Release
```

Die fertige Zip liegt danach in `Releases/`.
