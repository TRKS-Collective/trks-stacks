Press `Ctrl+Shift+L` or type `/stacks` in the chat. The key can be changed in the controls of the game. The window needs TRKS Stacks and TRKS Core in your own game too, `/stacks` tells you if they are missing there.

- Change the factor for everything, or pick an item from the list and give it its own size.
- Type a code with `*` to change a whole group, for example `game:ingot-*`. The window shows how many items it affects.
- Changes are active right away and are saved in the settings file.
- No window at hand? `/op-trks stacks` does the same in the chat and in the server console.
- Only admins can change values, more precisely players with the `controlserver` privilege. Everyone else can only look.

> **Note:** Players without the mod see the old maximum in their inventory after a change until the server restarts. The server already uses the new one.

> **Version 0.2.4:** The window opens with `Ctrl+K` there, and `/op-trks stacks` does not exist yet.

## Examples

These commands work in the chat and in the server console, from 0.3.0 on.

| Goal | Command |
|---|---|
| Everything three times as high | `/op-trks stacks factor 3` |
| Sticks up to 256 | `/op-trks stacks set game:stick 256` |
| All ingots up to 128 | `/op-trks stacks set game:ingot-* 128` |
| Undo the value for ingots | `/op-trks stacks remove game:ingot-*` |
| See what counts right now | `/op-trks stacks list` |

To find the code of an item, type `.edi` in the chat. Its tooltip then shows the code.

What never changes is listed under [Stacking Rules](Stacking-Rules).
