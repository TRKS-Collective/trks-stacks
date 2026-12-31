> **Ab 0.3.0:** `/op-trks stacks`, `/op-trks reload stacks`, `/trks-stacks`, `/help stacks` und die Befehle mit Punkt. In 0.2.4 gibt es nur `/stacks`.

| Befehl | Für wen | Was er macht |
|---|---|---|
| `/stacks` | Alle | Öffnet das Fenster. Braucht beide Mods auch in deinem eigenen Spiel. |
| `/op-trks stacks list` | Admins | Zeigt den Faktor und alle eigenen Werte. |
| `/op-trks stacks info {Code}` | Admins | Zeigt die aktuelle und die ursprüngliche Größe eines Items, oder wie viele Items eine Gruppe hat. |
| `/op-trks stacks factor {Zahl}` | Admins | Ändert den Faktor, zum Beispiel `2.5`. |
| `/op-trks stacks set {Code} {Größe}` | Admins | Gibt einem Item oder einer Gruppe eine eigene Größe, zum Beispiel `game:ingot-* 128`. |
| `/op-trks stacks remove {Code}` | Admins | Entfernt einen eigenen Wert, dann zählt wieder der Faktor. |
| `/op-trks stacks {Einstellung} {Wert}` | Admins | Ändert eine Einstellung, zum Beispiel `Multiplier 3`. |
| `/op-trks reload stacks` | Admins | Liest die Datei mit den Einstellungen ohne Neustart neu ein. |
| `/help stacks`, `/trks-stacks` | Alle | Zeigt die Befehle, die du nutzen darfst. |

- Admins sind Spieler mit dem Recht `controlserver`. `/op-trks stacks` und `/op-trks reload stacks` gehen auch in der Server-Konsole und ohne die Mod im eigenen Spiel.
- Ändert ein Admin Größen, lesen es alle Spieler im Chat, zum Beispiel `TRKS Stacks geändert von Alva: Stock: jetzt 256 pro Stapel`. Ob im Fenster, mit einem Befehl oder in der Datei, ist egal. Mehrere Änderungen kurz hintereinander werden eine Meldung. `ChangeMessage` in `trkscore.json` schaltet sie aus oder zeigt sie nur Admins.
- Jeder Befehl hat auch einen langen Namen, der mit `/trks-stacks` beginnt: `/trks-stacks open` macht dasselbe wie `/stacks`. Die langen Namen gehen immer. Belegt eine andere Mod schon einen kurzen, fehlt nur dieser, und die Startmeldung in der Server-Konsole sagt es dir.
- `/op-trks` listet die Admin-Befehle aller TRKS-Mods auf.
- Hast du die Mod in deinem Spiel, geht jeder Befehl auch mit Punkt, `.stacks` ist dasselbe wie `/stacks`.
- Die Befehle unter `/op-trks`, die für alle TRKS-Mods gelten, zum Beispiel `/op-trks updates`, gehören zu [TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md#befehle).
- Mit [TRKS Essentials](https://github.com/TRKS-Collective/trks-essentials) ab 0.6.1 ergänzt der Chat die Befehle samt Item-Codes mit `Tab`.

Die Befehle für den Testmodus stehen unter [Updates und Testmodus](Updates-und-Testmodus).
