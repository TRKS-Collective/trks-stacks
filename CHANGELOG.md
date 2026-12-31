# Changelog

## 0.3.0

- Changed: TRKS Stacks now needs [TRKS Core](https://github.com/TRKS-Collective/trks-core), the shared base of all TRKS mods. Put its zip into the same `Mods` folder, on the server and, if you use the window, in your own game too. Without it the game leaves TRKS Stacks out.
- New: when an admin changes stack sizes, all players read in the chat who changed what, no matter if it was in the window, with a command or in the file. `ChangeMessage` in `trkscore.json` switches it off or shows it only to admins.
- New: the admin who switches on the test mode loses no health, hunger or thirst until it is off again.
- Changed: the settings for messages and updates moved to `trkscore.json` and count for all TRKS mods. Your old values are taken over. `/op-trks updates` replaces the switch in the window.
- Fixed: updates are also found if the chat message for admins is switched off.
- Changed: admin commands of all TRKS mods are now together under `/op-trks`. `/op-stacks` became `/op-trks stacks`, `/reload stacks` became `/op-trks reload stacks`. `/reload` still works for now and tells you the new name.
- New: admins can change the settings in the game, for example with `/op-trks stacks Multiplier 3`. It is saved and counts right away, or the answer says that it needs a restart. `/op-trks stacks` lists all settings.
- New: `/trks-stacks` lists the commands, and `/trks-stacks open` is the long form of `/stacks`. If another mod already uses `/stacks`, the long one still works.
- New: start message in the console of a dedicated server. It shows the TRKS logo, the server, every installed TRKS mod with its version and state, mods of others that ours work with, missing dependencies, and links to our Discord, GitHub and website. The result of the update check follows as a table with download links. All TRKS mods share one message. Consoles that cannot show the logo get a plain one.
- New: a popup in the game when there is an update, with links to GitHub and the ModDB. It appears once per new version and closes by itself after a minute. By default only admins see it, in single player that is you. It needs TRKS Core in your own game.
- New: test mode for admins. `/op-trks debug on` switches it on until the next restart, then `/op-trks debug popup`, `chat`, `console` and `check` show the popup and the messages on demand. Samples are marked and nothing is saved.
- New: settings for the popup and the start message, `UpdatePopup`, `ConsoleReport` and `ConsoleLogo` in `trkscore.json`.
- Changed: the window now opens with `Ctrl+Shift+L` instead of `Ctrl+K`, which another mod uses too. A key you chose yourself stays. `/stacks` works as before.
- Fixed: the key opens the window even if another mod uses the same one.
- Changed: later updates of TRKS Stacks work without a restart of the whole game: leave the world, replace the zip, join again. Only an update of TRKS Core needs one.

## 0.2.5

The commands now work the same way as in TRKS Essentials and TRKS Guilds.

- `/op-stacks` for admins: `list`, `info`, `factor`, `set`, `remove` and `updates`. It does everything the window can, also from the server console and without the mod in your own game.
- `/reload stacks` for admins: reads the settings file again without a restart. After a mistake in the file was fixed, changes in game are possible again too.
- `/help stacks` lists all commands.
- `.stacks` with a dot works again if you have the mod in your own game, also without TRKS Essentials. So do `.op-stacks` and `.reload`.
- With TRKS Essentials 0.6.1 or newer, `Tab` completes the new commands, item codes included.

## 0.2.4

- The zip is now called `trks_stacks_v0.2.4.zip`. The update check understands the old and the new names of all TRKS mods.
- `.stacks` with a dot is gone. `/stacks` and `Ctrl+K` open the same window.

## 0.2.3

- If an update is available, the (GitHub) and (ModDB) links in the chat message lead directly to the download of the new version.
- The ModDB page of the mod is always linked, also when the update check is off.

## 0.2.2

- New switch "Show update notifications" in the window, for admins only. It works without a restart and is saved as `UpdateCheck` in the settings file.

## 0.2.1

- The chat message is now a list in the TRKS colours: every installed TRKS mod with version, update status and links to GitHub and the ModDB, and published TRKS mods you do not have yet.
- `/stacks` opens the window too, and explains what to do if the mod is missing in your own game.
- The chat message follows the language of each player (English or German).

## 0.2.0

- New window to change stack sizes in game (`Ctrl+K` or `.stacks`), for admins only. Changes are active without a restart.
- New chat message for admins: active TRKS mods, their versions and available updates.
- The mod can now be installed on the client too, which is only needed for the window. Players can still join without it.
- New settings `JoinMessage` and `UpdateCheck`. Settings from 0.1.0 are kept.

## 0.1.0

First release, built for Vintage Story 1.23.0-pre.5.

- Multiplies the stack size of everything that is stackable in the base game (default: 2x).
- Own sizes for single items or whole groups with `*` wildcards.
- Server side only, players do not need to install it.
- Liquids and tools, weapons or armor with durability are never changed.
