## Bauen

.NET 10 SDK installieren, die Umgebungsvariable `VINTAGE_STORY` auf den Spielordner setzen. Die Mod braucht außerdem `TrksCore.dll`: [trks-core](https://github.com/TRKS-Collective/trks-core) neben diesen Ordner klonen und zuerst bauen, oder `TRKS_CORE` auf einen Ordner mit der entpackten Zip von TRKS Core setzen. Dann:

```
dotnet build -c Release
```

Die fertige Zip liegt danach in `Releases/`.

## Lizenz

Es gibt keine Lizenz, alle Rechte vorbehalten. Spielen ist erlaubt, vor dem Weiterverwenden des Codes bitte fragen.
