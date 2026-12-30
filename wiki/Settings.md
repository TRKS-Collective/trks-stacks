> **From 0.2.6 on:** `ConsoleReport`, `ConsoleLogo` and `UpdatePopup`. `/op-trks reload stacks` is new too. In 0.2.4 changes in the file count after a restart.

The file is `ModConfig/trksstacks.json` in the data folder. After changing the file, type `/op-trks reload stacks`. Only `JoinMessage`, `ConsoleReport`, `ConsoleLogo` and `UpdatePopup` need a restart. If the file has a mistake, the old settings stay active and the answer says what is wrong.

```json
{
  "Multiplier": 2.0,
  "StackSizes": {
    "game:stick": 256,
    "game:ingot-*": 64,
    "game:ore-*": 512
  },
  "JoinMessage": true,
  "UpdateCheck": true,
  "ConsoleReport": true,
  "ConsoleLogo": "auto",
  "UpdatePopup": "admins"
}
```

| Setting | Default | Meaning |
|---|---|---|
| `Multiplier` | `2` | Factor for everything that is already stackable. `1` keeps the original sizes. |
| `StackSizes` | empty | Fixed sizes by code. They replace the multiplier. `*` stands for any text. |
| `JoinMessage` | `true` | Shows the chat message for admins. |
| `UpdateCheck` | `true` | Looks for newer versions and other TRKS mods on GitHub and in the ModDB. Can be switched in the window and with `/op-trks stacks updates`. Only active together with `JoinMessage`. |
| `ConsoleReport` | `true` | Shows the start message in the console of a dedicated server. `false` in one TRKS mod switches it off for all of them. |
| `ConsoleLogo` | `auto` | The logo in it. `auto` uses simple characters if the console cannot show the real one, `full` and `plain` force one of them, `off` leaves the logo out. |
| `UpdatePopup` | `admins` | Who sees the popup in the game when there is an update: `admins`, `all` or `off`. `off` in one TRKS mod counts for all of them. Needs `UpdateCheck`. |

- An exact code beats one with `*`. If several with `*` match, the topmost counts. The window puts new entries at the top.
- Without a prefix, `game:` is assumed. Items of other mods need their mod id, `*:ingot-*` matches all mods.
- Typos and invalid values are reported as warnings in the server log, and `/op-trks reload stacks` says how many there are.
- Reload before you change something in game, because a change in game writes the whole file again.

> **Tip:** Type `.edi` in the chat to see the code of an item in its tooltip.
