## Which version does this wiki describe?

Version **0.3.0**, the [newest download](https://github.com/TRKS-Collective/trks-stacks/releases/tag/v0.3.0). New since 0.2.4:

- It needs [TRKS Core](https://github.com/TRKS-Collective/trks-core), the shared base of all TRKS mods
- The window opens with `Ctrl+Shift+L` instead of `Ctrl+K`
- `/op-trks stacks`, `/op-trks reload stacks`, `/trks-stacks`, `/help stacks` and commands with a dot
- New start message in the console of a dedicated server
- Update popup in the game
- Test mode `/op-trks debug`
- A chat message when an admin changes stack sizes
- The settings for messages and updates are now in `trkscore.json`, once for all TRKS mods

The full list of changes is in the [changelog](https://github.com/TRKS-Collective/trks-stacks/blob/main/CHANGELOG.md).

## How you hear about updates

When an admin joins, a coloured list shows the installed TRKS mods with version, available update and links to GitHub and the ModDB. If an update is available, a click on a link downloads the new version in the browser. Published TRKS mods that are not installed are listed below:

```
TRKS Mods: installed & active
» TRKS Stacks v0.3.0 (up to date) (GitHub) (ModDB)
```

For this the server asks GitHub and the ModDB at start and then once per hour. Without an internet connection the list only shows the installed mods. The message comes from TRKS Core. Admins can switch the search off with `/op-trks updates off`, and the whole message in the [settings of TRKS Core](https://github.com/TRKS-Collective/trks-core#settings).

The message, the window and the answers of the commands follow the language of each player. English and German are included, texts without a translation appear in English.

From 0.3.0 on there are two more places:

- **Popup in the game:** It appears once per new version and closes by itself after a minute. By default only admins see it, in single player that is you. It needs TRKS Core in your own game.
- **Start message:** The console of a dedicated server shows all TRKS mods with their versions, missing dependencies and the result of the update check.

You can change all of this in the [settings of TRKS Core](https://github.com/TRKS-Collective/trks-core#settings).

## Test mode

From 0.3.0 on.

With `/op-trks debug on` admins can try what otherwise needs a new version or other players. The command also works in the server console, and all TRKS mods share it. Samples are marked with `[Test]`. Nothing of them is saved, and the popup still tells you about real new versions later. `/op-trks debug off` or a restart of the server ends the test mode. As long as it is on, the admin who switched it on loses no health, hunger or thirst.

| Command | What it does |
|---|---|
| `/op-trks debug popup` | The update popup with invented versions. |
| `/op-trks debug chat` | The chat message with invented versions. |
| `/op-trks debug console` | The start message again in the server console, with invented updates. |
| `/op-trks debug check` | Starts a real update check right away, at most once per minute. |
