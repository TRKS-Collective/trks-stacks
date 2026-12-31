> **Ab 0.3.0:** `/op-trks reload stacks` und die Einstellungen von TRKS Core. In 0.2.4 stehen `JoinMessage` und `UpdateCheck` noch in dieser Datei, und dort gelten Änderungen in der Datei nach einem Neustart.

Die Datei ist `ModConfig/trksstacks.json` im Datenordner. Nach einer Änderung in der Datei gibst du `/op-trks reload stacks` ein. Hat die Datei einen Fehler, gelten die alten Einstellungen weiter und die Antwort sagt, was nicht stimmt.

Admins können sie auch im Spiel ändern, ohne die Datei anzufassen: `/op-trks stacks Multiplier 3`. Das wird gespeichert und gilt sofort. Braucht eine Einstellung einen Neustart, sagt es die Antwort. `/op-trks stacks` zeigt alle Einstellungen mit ihren Werten, und nur mit dem Namen siehst du, was erlaubt ist. Eigene Größen änderst du mit `/op-trks stacks set`.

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
| `Multiplier` | `2` | Faktor für alles, was schon stapelbar ist. `1` lässt die Originalgrößen. |
| `StackSizes` | leer | Feste Größen nach Code. Sie ersetzen den Faktor. `*` steht für beliebigen Text. |
Chatmeldung, Update-Prüfung, Popup und Startmeldung stellst du in `ModConfig/trkscore.json` ein, einmal für alle TRKS-Mods. [TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md#einstellungen) übernimmt deine alten Werte beim ersten Start.

- Ein genauer Code schlägt einen mit `*`. Passen mehrere mit `*`, zählt der oberste. Das Fenster setzt neue Einträge nach oben.
- Ohne Angabe vor dem Doppelpunkt ist `game:` gemeint. Items anderer Mods brauchen deren Mod-ID, `*:ingot-*` gilt für alle Mods.
- Tippfehler und ungültige Werte stehen als Warnung im Server-Log, und `/op-trks reload stacks` nennt ihre Anzahl.
- Lies die Datei neu ein, bevor du etwas im Spiel änderst. Eine Änderung im Spiel schreibt die ganze Datei neu.

> **Tipp:** Gib im Chat `.edi` ein, dann zeigt der Tooltip den Code eines Items.
