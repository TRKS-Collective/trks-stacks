> **From 0.3.0 on:** `/op-trks reload stacks`, and the settings of TRKS Core. In 0.2.4 `JoinMessage` and `UpdateCheck` are still in this file, and changes in the file count after a restart.

The file is `ModConfig/trksstacks.json` in the data folder. After changing the file, type `/op-trks reload stacks`. If the file has a mistake, the old settings stay active and the answer says what is wrong.

Admins can also change them in the game, without touching the file: `/op-trks stacks Multiplier 3`. It is saved and counts right away. If a setting needs a restart, the answer says so. `/op-trks stacks` lists all settings with their values, and with only the name you see what a setting allows. Own sizes are changed with `/op-trks stacks set`.

```json
{
  "Multiplier": 2.0,
  "StackSizes": {
    "game:stick": 256,
    "game:ingot-*": 64,
    "game:ore-*": 512
  }
}
```

| Setting | Default | Meaning |
|---|---|---|
| `Multiplier` | `2` | Factor for everything that is already stackable. `1` keeps the original sizes. |
| `StackSizes` | empty | Fixed sizes by code. They replace the multiplier. `*` stands for any text. |
The chat message, the update check, the popup and the start message are set in `ModConfig/trkscore.json`, once for all TRKS mods. [TRKS Core](https://github.com/TRKS-Collective/trks-core#settings) takes over your old values at the first start.

- An exact code beats one with `*`. If several with `*` match, the topmost counts. The window puts new entries at the top.
- Without a prefix, `game:` is assumed. Items of other mods need their mod id, `*:ingot-*` matches all mods.
- Typos and invalid values are reported as warnings in the server log, and `/op-trks reload stacks` says how many there are.
- Reload before you change something in game, because a change in game writes the whole file again.

> **Tip:** Type `.edi` in the chat to see the code of an item in its tooltip.
