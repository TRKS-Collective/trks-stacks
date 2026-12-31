## Build

Install the .NET 10 SDK, and set the environment variable `VINTAGE_STORY` to the game folder. The mod also needs `TrksCore.dll`: clone [trks-core](https://github.com/TRKS-Collective/trks-core) next to this folder and build it first, or set `TRKS_CORE` to a folder with the unpacked zip of TRKS Core. Then run:

```
dotnet build -c Release
```

The finished zip is in `Releases/`.

## License

No license is granted, all rights reserved. You may play with the mod, but please ask before reusing the code.
