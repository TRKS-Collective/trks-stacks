Drücke `Strg+Umschalt+L` oder gib im Chat `/stacks` ein. Die Taste lässt sich in der Steuerung des Spiels ändern. Das Fenster braucht TRKS Stacks und TRKS Core auch in deinem eigenen Spiel, `/stacks` sagt dir, wenn sie dort fehlen.

- Ändere den Faktor für alles, oder wähle ein Item aus der Liste und gib ihm eine eigene Größe.
- Tippe einen Code mit `*` ein, um eine ganze Gruppe zu ändern, zum Beispiel `game:ingot-*`. Das Fenster zeigt, wie viele Items betroffen sind.
- Änderungen gelten sofort und werden in der Datei mit den Einstellungen gespeichert.
- Kein Fenster zur Hand? `/op-trks stacks` kann dasselbe im Chat und in der Server-Konsole.
- Nur Admins können Werte ändern, genauer Spieler mit dem Recht `controlserver`. Alle anderen können nur nachsehen.

> **Hinweis:** Mitspieler ohne die Mod sehen nach einer Änderung bis zum nächsten Neustart des Servers noch die alte Grenze in ihrem Inventar. Der Server rechnet schon mit der neuen.

> **Version 0.2.4:** Dort öffnet `Strg+K` das Fenster, und `/op-trks stacks` gibt es noch nicht.

## Beispiele

Diese Befehle gehen im Chat und in der Server-Konsole, ab 0.3.0.

| Ziel | Befehl |
|---|---|
| Alles dreimal so hoch | `/op-trks stacks factor 3` |
| Stöcke bis 256 | `/op-trks stacks set game:stick 256` |
| Alle Barren bis 128 | `/op-trks stacks set game:ingot-* 128` |
| Den Wert für Barren zurücknehmen | `/op-trks stacks remove game:ingot-*` |
| Sehen, was gerade gilt | `/op-trks stacks list` |

Den Code eines Items findest du mit `.edi` im Chat. Danach zeigt ihn der Tooltip.

Was sich nie ändert, steht unter [Stapelregeln](Stapelregeln).
