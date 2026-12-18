# sts2search

Search is a read-only Slay the Spire 2 mod. It adds a magnifier button to the in-run top bar and opens the game's card library in an all-cards mode, including cards loaded by other mods. Unlock and discovery hiding are bypassed only in this search screen; normal Compendium behaviour is unchanged.

Workshop title: **Search (All Cards)**

## Build and install

```sh
./scripts/install.sh
```

The script builds `src` in Release mode and installs `SearchCards.dll` and `SearchCards.json` into the local game's `mods/SearchCards` folder. Set `MODS` to override the install location or `DOTNET` to override the dotnet executable.
