# sts2search

[![prompts](https://howmanyprompts.dev/github/albinshr/sts2search.svg)](https://howmanyprompts.dev/github/albinshr/sts2search)

Search (All Cards) is a read-only Slay the Spire 2 mod. It adds a magnifier button to the in-run top bar and opens the game's card library in a search-focused mode. Cards loaded by other mods are included when the game exposes them to the library.

![Card library opened by the mod](docs/images/card-library.png)

## What it does

- Adds the magnifier next to the map button.
- Uses the game's own card library, search, filters, sorting, and card detail screen.
- Makes locked and undiscovered cards visible only in the search screen opened by the mod. The normal Compendium keeps its usual unlock and discovery rules.
- Reads the live card database, so the mod has no bundled card list, `.pck`, or custom scene.
- Shows every pool in the browse view when no pool filter is selected.
- Ignores pool selections while search text is present. This lets a query find cards from modded pools that the built-in pool buttons do not represent. Type, rarity, cost, and multiplayer filters still apply.
- Puts cards whose titles match the search before cards that match only in rules text.

Cards that the game excludes from the card library, such as some non-deck cards, can still be hidden.

![Magnifier button in the in-run top bar](docs/images/top-bar-search-button.png)

## Requirements

- Slay the Spire 2 v0.115.0 or newer
- .NET 9 SDK
- A local copy of the game assemblies

The install script uses the macOS game paths by default. Other layouts can be used by overriding the paths below.

## Build and install

```sh
./scripts/install.sh
```

The script builds `src` in Release mode and copies `SearchCards.dll` and `SearchCards.json` into the local game's `mods/SearchCards` folder.

Default paths:

- Game data: `$HOME/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/Resources/data_sts2_macos_arm64`
- Mods: `$HOME/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods`
- dotnet: `$HOME/.dotnet/dotnet`

Override them when needed:

```sh
env DOTNET=/path/to/dotnet \
  MODS=/path/to/mods \
  GameDataDir=/path/to/data_sts2_macos_arm64 \
  ./scripts/install.sh
```

## Use

Start a run, then click the magnifier next to the map button. Search by card name or rules text, use the library filters, and click a card for its detail screen. Back returns to the run.

## Compatibility

The manifest declares `min_game_version` as `0.115.0` and `affects_gameplay` as `false`. The mod uses private game members through Harmony, so game updates can break individual patches. Patch failures are logged and isolated where possible; one failed patch should not stop the run or disable the whole mod.

## Project layout

- `src/ModEntry.cs` applies the Harmony patches independently.
- `src/TopBarPatch.cs` hooks run top bar initialization.
- `src/SearchButton.cs` adds the magnifier and opens the card library.
- `src/LibraryPatches.cs` changes visibility, filtering, result ordering, and card detail behavior only while search mode is active.
- `src/SearchCards.json` is the mod manifest.
- `scripts/build-workshop.sh` builds and stages files for Steam Workshop upload.
- `scripts/build-nexus.sh` builds the Nexus Mods release archive.
- `workshop/` contains the Steam Workshop metadata and preview images. Generated content is ignored.
- `docs/DESIGN.md` contains the reverse-engineering notes and design constraints.
- `docs/WORKSHOP.md` contains the Steam Workshop maintainer steps.
- `docs/NEXUS.md` contains the Nexus Mods maintainer steps.
