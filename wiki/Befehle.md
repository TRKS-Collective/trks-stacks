> **Ab 0.3.0:** `/op-trks stacks`, `/op-trks reload stacks`, `/trks-stacks`, `/help stacks` und die Befehle mit Punkt. In 0.2.4 gibt es nur `/stacks`.

| Befehl | Für wen | Was er macht |
|---|---|---|
| `/stacks` | Alle | Öffnet das Fenster. Braucht die Mod auch in deinem eigenen Spiel. |
| `/op-trks stacks list` | Admins | Zeigt den Faktor und alle eigenen Werte. |
| `/op-trks stacks info {Code}` | Admins | Zeigt die aktuelle und die ursprüngliche Größe eines Items, oder wie viele Items eine Gruppe hat. |
| `/op-trks stacks factor {Zahl}` | Admins | Ändert den Faktor, zum Beispiel `2.5`. |
| `/op-trks stacks set {Code} {Größe}` | Admins | Gibt einem Item oder einer Gruppe eine eigene Größe, zum Beispiel `game:ingot-* 128`. |
| `/op-trks stacks remove {Code}` | Admins | Entfernt einen eigenen Wert, dann zählt wieder der Faktor. |
| `/op-trks stacks updates {on\|off}` | Admins | Schaltet die Update-Hinweise ein oder aus. |
| `/op-trks reload stacks` | Admins | Liest die Datei mit den Einstellungen ohne Neustart neu ein. |
| `/help stacks`, `/trks-stacks` | Alle | Zeigt die Befehle, die du nutzen darfst. |

- Admins sind Spieler mit dem Recht `controlserver`. `/op-trks stacks` und `/op-trks reload stacks` gehen auch in der Server-Konsole und ohne die Mod im eigenen Spiel.
- Jeder Befehl hat auch einen langen Namen, der mit `/trks-stacks` beginnt: `/trks-stacks open` macht dasselbe wie `/stacks`. Die langen Namen gehen immer. Belegt eine andere Mod schon einen kurzen, fehlt nur dieser, und die Startmeldung in der Server-Konsole sagt es dir.
- `/op-trks` listet die Admin-Befehle aller TRKS-Mods auf.
- Hast du die Mod in deinem Spiel, geht jeder Befehl auch mit Punkt, `.stacks` ist dasselbe wie `/stacks`.
- Eine andere Mod brauchst du nicht. Mit [TRKS Essentials](https://github.com/TRKS-Collective/trks-essentials) ab 0.6.1 ergänzt der Chat die Befehle samt Item-Codes mit `Tab`.

Die Befehle für den Testmodus stehen unter [Updates und Testmodus](Updates-und-Testmodus).
