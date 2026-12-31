## Welche Version beschreibt dieses Wiki?

Version **0.3.0**, die [neueste zum Herunterladen](https://github.com/TRKS-Collective/trks-stacks/releases/tag/v0.3.0). Neu seit 0.2.4:

- Sie braucht [TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md), die gemeinsame Basis aller TRKS-Mods
- `Strg+Umschalt+L` öffnet das Fenster statt `Strg+K`
- `/op-trks stacks`, `/op-trks reload stacks`, `/trks-stacks`, `/help stacks` und Befehle mit Punkt
- Neue Startmeldung in der Konsole eines eigenständigen Servers
- Update-Popup im Spiel
- Testmodus `/op-trks debug`
- Eine Chatmeldung, wenn ein Admin Stapelgrößen ändert
- Die Einstellungen für Meldungen und Updates stehen jetzt in `trkscore.json`, einmal für alle TRKS-Mods

Alle Änderungen stehen im [Changelog](https://github.com/TRKS-Collective/trks-stacks/blob/main/CHANGELOG.md) (englisch).

## Wie du von Updates erfährst

Betritt ein Admin den Server, zeigt eine farbige Liste die installierten TRKS-Mods mit Version, verfügbarem Update und Links zu GitHub und zur ModDB. Gibt es ein Update, lädt ein Klick auf einen der Links die neue Version im Browser herunter. Darunter stehen veröffentlichte TRKS-Mods, die noch nicht installiert sind:

```
TRKS Mods: installiert & aktiv
» TRKS Stacks v0.3.0 (aktuell) (GitHub) (ModDB)
```

Dafür fragt der Server beim Start und danach einmal pro Stunde bei GitHub und der ModDB nach. Ohne Internet zeigt die Liste nur die installierten Mods. Die Meldung kommt von TRKS Core. Admins schalten die Suche mit `/op-trks updates off` ab, die ganze Meldung in den [Einstellungen von TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md#einstellungen).

Die Meldung, das Fenster und die Antworten der Befehle folgen der Sprache des jeweiligen Spielers. Deutsch und Englisch sind dabei, Texte ohne Übersetzung erscheinen auf Englisch.

Ab 0.3.0 kommen zwei Stellen dazu:

- **Popup im Spiel:** Es erscheint einmal pro neuer Version und schließt sich nach einer Minute von selbst. Standardmäßig sehen es nur Admins, im Einzelspieler bist das du. Es braucht TRKS Core in deinem eigenen Spiel.
- **Startmeldung:** Die Konsole eines eigenständigen Servers zeigt alle TRKS-Mods mit Version, fehlende Abhängigkeiten und das Ergebnis der Update-Prüfung.

Alles davon änderst du in den [Einstellungen von TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md#einstellungen).

## Testmodus

Ab 0.3.0.

Mit `/op-trks debug on` probieren Admins aus, was sonst eine neue Version oder andere Spieler braucht. Der Befehl geht auch in der Server-Konsole, und alle TRKS-Mods teilen ihn sich. Beispiele sind mit `[Test]` markiert. Nichts davon wird gespeichert, und echte neue Versionen meldet das Popup danach trotzdem. `/op-trks debug off` oder ein Neustart des Servers schaltet den Testmodus wieder aus. Solange er an ist, verliert der Admin, der ihn eingeschaltet hat, kein Leben, keinen Hunger und keinen Durst.

| Befehl | Was er macht |
|---|---|
| `/op-trks debug popup` | Das Update-Popup mit erfundenen Versionen. |
| `/op-trks debug chat` | Die Chatmeldung mit erfundenen Versionen. |
| `/op-trks debug console` | Die Startmeldung noch einmal in der Server-Konsole, dazu erfundene Updates. |
| `/op-trks debug check` | Startet sofort eine echte Update-Prüfung, höchstens einmal pro Minute. |
