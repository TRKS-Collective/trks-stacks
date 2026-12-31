> **From 0.3.0 on:** `/op-trks stacks`, `/op-trks reload stacks`, `/trks-stacks`, `/help stacks` and the dot commands. 0.2.4 only has `/stacks`.

| Command | Who | What it does |
|---|---|---|
| `/stacks` | Everyone | Opens the window. Needs both mods in your own game too. |
| `/op-trks stacks list` | Admins | Shows the factor and all own values. |
| `/op-trks stacks info {code}` | Admins | Shows the current and the original size of an item, or how many items a group has. |
| `/op-trks stacks factor {number}` | Admins | Changes the factor, for example `2.5`. |
| `/op-trks stacks set {code} {size}` | Admins | Gives an item or a group its own size, for example `game:ingot-* 128`. |
| `/op-trks stacks remove {code}` | Admins | Removes an own value, the factor counts again. |
| `/op-trks stacks {setting} {value}` | Admins | Changes a setting, for example `Multiplier 3`. |
| `/op-trks reload stacks` | Admins | Reads the settings file again without a restart. |
| `/help stacks`, `/trks-stacks` | Everyone | Lists the commands you may use. |

- Admins are players with the `controlserver` privilege. `/op-trks stacks` and `/op-trks reload stacks` also work in the server console, and without the mod in your own game.
- When an admin changes sizes, all players read it in the chat, for example `TRKS Stacks changed by Alva: Stick: now 256 per stack`. It does not matter if it was the window, a command or the file. Several changes in a row become one message. `ChangeMessage` in `trkscore.json` switches it off or shows it only to admins.
- Every command also has a long name that starts with `/trks-stacks`: `/trks-stacks open` does the same as `/stacks`. The long names always work. If another mod already uses a short name, only that one is missing, and the start message in the server console tells you.
- `/op-trks` lists the admin commands of all TRKS mods.
- If you have the mod in your own game, every command also works with a dot, `.stacks` is the same as `/stacks`.
- The commands under `/op-trks` that count for all TRKS mods, such as `/op-trks updates`, belong to [TRKS Core](https://github.com/TRKS-Collective/trks-core#commands).
- With [TRKS Essentials](https://github.com/TRKS-Collective/trks-essentials) 0.6.1 or newer the chat also completes the commands, item codes included, with `Tab`.

The commands for the test mode are listed under [Updates and Test Mode](Updates-and-Test-Mode).
