# TRKS: Regeln für alle Mods

Diese Datei gilt für Alex, Kjano und jede KI, die an einer TRKS-Mod arbeitet. Lies sie, bevor du etwas änderst. Widerspricht ein Auftrag diesen Regeln, sag das, bevor du anfängst.

Die Datei ist in allen TRKS-Mods gleich. Geändert wird sie nur im Repository [TRKS-Collective/.github](https://github.com/TRKS-Collective/.github/tree/main/standard), von dort kommt sie in jede Mod.

## Der TRKS-Standard

Jede TRKS-Mod hat diese Teile, vom ersten Release an:

- [ ] **Startmeldung** in der Server-Konsole, mit Logo, allen TRKS-Mods, Abhängigkeiten und Kontakt (`ConsoleReport`)
- [ ] **Update-Prüfung** bei GitHub und in der ModDB (`UpdateCheck`)
- [ ] **Update-Popup** im Spiel, auf dem Server und beim Spieler gestartet (`UpdatePopup`)
- [ ] **Chatmeldung** für Admins mit allen TRKS-Mods (`ActiveModsMessage`)
- [ ] **Testmodus** `/op-trks debug` (`DebugCommand`). Neue Funktionen, die man schwer ausprobieren kann, bekommen dort mit `DebugCommand.Add` einen eigenen Test. Ein Test zeigt nur Beispiele und speichert nichts.
- [ ] **Hauptbefehl** `/trks-{mod}` mit allen Befehlen der Mod und ihren Kurzbefehlen (`ModCommands`)
- [ ] **`/op-trks reload {mod}`** liest die Einstellungen neu (`ReloadCommand`)
- [ ] **`/help {mod}`** und `/trks-{mod}` listen alle Befehle (`CommandHelp`)
- [ ] **Einstellungen** mit diesen Namen und Standardwerten: `JoinMessage` = `true`, `UpdateCheck` = `true`, `ConsoleReport` = `true`, `ConsoleLogo` = `"auto"`, `UpdatePopup` = `"admins"`

Eine neue Mod startet aus der Vorlage `trks-mod-template`. Dort ist alles davon schon drin.

### Gemeinsamer Code

Die Dateien des Standards liegen im Ordner `Shared` und sind bis auf den Namen der Mod überall gleich. Ändere sie nie nur in einer Mod:

1. Ändere sie in `TRKS-Collective/.github` unter `standard/files`.
2. Hol sie von dort in jede Mod. Wie das geht, steht in der README daneben.

Eigene Dateien der Mod dürfen auch in `Shared` liegen, sie werden nicht geprüft.

Die Mods tauschen Daten über den `ObjectCache` aus und kennen den Code der anderen nicht. Deshalb nur Typen von .NET und vom Spiel hineinlegen und vorhandene Schlüssel nie umbenennen.

### Automatische Prüfung

Bei jedem Pull Request prüft GitHub, ob ein Teil des Standards fehlt, verändert oder veraltet ist. Sie liest nur die Dateien. Ob die Mod im Spiel läuft, muss trotzdem jemand testen.

## Arbeitsweise

Niemand arbeitet direkt auf `main`. Immer in dieser Reihenfolge:

1. Neuesten Stand von `main` holen.
2. Neuen Branch anlegen, vor der ersten Änderung.
3. Coden.
4. Commit.
5. Push in den eigenen Branch.

Jeder Push erscheint auf unserem Discord. Sammle kleine Änderungen und schreib verständliche Commit-Titel.

## Code und Texte

- Code und Kommentare sind auf Englisch.
- Alle sichtbaren Texte gibt es auf Deutsch und Englisch, mit denselben Schlüsseln in `de.json` und `en.json`.
- Weitere Sprachen sind Übersetzungen und dürfen unvollständig sein, siehe unten.
- Befehle gibt es nur auf Englisch, zum Beispiel `/guild`.
- Jeder Befehl gehört zum Hauptbefehl der Mod, zum Beispiel `/trks-essentials home`, und hat dazu einen Kurzbefehl, zum Beispiel `/home`. Beides legt `ModCommands` an. Es prüft auch, ob eine andere Mod den kurzen Namen schon hat. Dann fehlt nur dieser Kurzbefehl.
- Admin-Befehle liegen unter `/op-trks {mod}`, zum Beispiel `/op-trks guilds list`.
- Befehle nie direkt mit `api.ChatCommands.Create` anlegen.
- Beschreibungen sagen klar, ob etwas auf dem Server, beim Spieler oder auf beiden Seiten läuft.
- Kontakt läuft zuerst über [Discord](https://discord.gg/jAdVBVCfq), dann über [GitHub](https://github.com/TRKS-Collective). Die Website ist [trks-collective.dev](https://trks-collective.dev).

### Übersetzungen

Spieler können Sprachen anfragen oder selbst übersetzen. Die Anleitung für sie ist [TRANSLATING.md](https://github.com/TRKS-Collective/.github/blob/main/TRANSLATING.md), das Formular öffnet sich bei jeder Mod unter „New issue“.

- Die Datei heißt nach dem Kürzel des Spiels, zum Beispiel `ru.json` oder `pt-br.json`. Andere Namen wie `russian.json` lädt das Spiel nicht.
- Fehlt ein Text, zeigt das Spiel ihn auf Englisch. Deshalb keine englischen Texte als Platzhalter in eine Übersetzung schreiben.
- Ändert sich der Sinn eines englischen Textes, lösche den Schlüssel in allen Übersetzungen, die du nicht selbst anpassen kannst.
- Texte immer im Code über Schlüssel holen und mit Platzhaltern wie `{0}` füllen. Nie Sätze aus Teilen zusammensetzen, die Wortstellung ist in jeder Sprache anders.
- Gemeinsame Texte einer neuen Sprache gehören in den Standard, damit sie für jede Mod nur einmal übersetzt werden.

## Versionen und Zips

- Versionsnummern folgen [Semantic Versioning 2.0.0](https://semver.org/lang/de/), also `Major.Minor.Patch`:
  - **Patch** (0.6.1 → 0.6.2): nur Fehlerbehebungen.
  - **Minor** (0.6.1 → 0.7.0): neue Funktionen, auch kleine. Vor 1.0.0 auch alles, was nicht mehr zum Alten passt, zum Beispiel ein umbenannter Befehl. Patch beginnt wieder bei 0.
  - **Major** (→ 1.0.0): erst, wenn Alex und Kjano die Mod als stabil ansehen. Danach steigt Major, wenn etwas nicht mehr zum Alten passt.
- Nach 0.9.0 kommt 0.10.0, nicht 1.0.0.
- Die Nummer steigt nur einmal pro Release. Bis dahin sammeln sich alle Änderungen unter ihr. Kommt zu Fehlerbehebungen eine neue Funktion dazu, wird aus dem geplanten Patch ein Minor.
- Eine veröffentlichte Version wird nie mehr geändert. Jede Korrektur bekommt eine neue Nummer.
- Die Version steht gleich in `modinfo.json`, in der `.csproj` und als Überschrift in `CHANGELOG.md`.
- `CHANGELOG.md` ist für Spieler und Admins. Neue Einträge auf `main` und jeder Release erscheinen von selbst in unserem Changelog-Kanal auf Discord. Schreib deshalb kurz und leicht verständlich, was sich im Spiel ändert, und nichts über Code oder interne Arbeiten. Einträge beginnen mit `New:`, `Changed:` oder `Fixed:`, danach werden sie dort sortiert.
- Die Zip heißt `trks_<mod>_vX.Y.Z.zip`, der Tag auf GitHub `vX.Y.Z`. Sonst findet die Update-Prüfung die neue Version nicht.
- Vor jedem Release noch einmal den neuesten Stand von GitHub holen.

## Noch offen

Aufgabenverteilung, gegenseitiges Prüfen und wer veröffentlicht, legen Alex und Kjano noch fest. Diese Regeln kommen dann hier dazu.
