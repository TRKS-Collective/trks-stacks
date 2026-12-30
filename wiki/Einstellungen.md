> **Ab 0.2.6:** `ConsoleReport`, `ConsoleLogo` und `UpdatePopup`. Auch `/op-trks reload stacks` ist neu. In 0.2.4 gelten Änderungen in der Datei nach einem Neustart.

Die Datei ist `ModConfig/trksstacks.json` im Datenordner. Nach einer Änderung in der Datei gibst du `/op-trks reload stacks` ein. Nur `JoinMessage`, `ConsoleReport`, `ConsoleLogo` und `UpdatePopup` brauchen einen Neustart. Hat die Datei einen Fehler, gelten die alten Einstellungen weiter und die Antwort sagt, was nicht stimmt.

```json
{
  "Multiplier": 2.0,
  "StackSizes": {
    "game:stick": 256,
    "game:ingot-*": 64,
    "game:ore-*": 512
  },
  "JoinMessage": true,
  "UpdateCheck": true,
  "ConsoleReport": true,
  "ConsoleLogo": "auto",
  "UpdatePopup": "admins"
}
```

| Einstellung | Standard | Bedeutung |
|---|---|---|
| `Multiplier` | `2` | Faktor für alles, was schon stapelbar ist. `1` lässt die Originalgrößen. |
| `StackSizes` | leer | Feste Größen nach Code. Sie ersetzen den Faktor. `*` steht für beliebigen Text. |
| `JoinMessage` | `true` | Zeigt Admins die Chatmeldung. |
| `UpdateCheck` | `true` | Sucht auf GitHub und in der ModDB nach neueren Versionen und weiteren TRKS-Mods. Auch im Fenster und mit `/op-trks stacks updates` umschaltbar. Nur zusammen mit `JoinMessage` aktiv. |
| `ConsoleReport` | `true` | Zeigt die Startmeldung in der Konsole eines eigenständigen Servers. `false` in einer TRKS-Mod schaltet sie für alle ab. |
| `ConsoleLogo` | `auto` | Das Logo darin. `auto` nimmt einfache Zeichen, wenn die Konsole das echte nicht zeigen kann, `full` und `plain` erzwingen eins davon, `off` lässt das Logo weg. |
| `UpdatePopup` | `admins` | Wer das Popup im Spiel sieht, wenn es ein Update gibt: `admins`, `all` (alle) oder `off` (niemand). `off` in einer TRKS-Mod gilt für alle. Braucht `UpdateCheck`. |

- Ein genauer Code schlägt einen mit `*`. Passen mehrere mit `*`, zählt der oberste. Das Fenster setzt neue Einträge nach oben.
- Ohne Angabe vor dem Doppelpunkt ist `game:` gemeint. Items anderer Mods brauchen deren Mod-ID, `*:ingot-*` gilt für alle Mods.
- Tippfehler und ungültige Werte stehen als Warnung im Server-Log, und `/op-trks reload stacks` nennt ihre Anzahl.
- Lies die Datei neu ein, bevor du etwas im Spiel änderst. Eine Änderung im Spiel schreibt die ganze Datei neu.

> **Tipp:** Gib im Chat `.edi` ein, dann zeigt der Tooltip den Code eines Items.
