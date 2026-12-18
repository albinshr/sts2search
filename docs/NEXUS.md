# Nexus Mods release

Use `scripts/build-nexus.sh` to build the Nexus archive. The archive contains:

```text
mods/
  SearchCards/
    SearchCards.dll
    SearchCards.json
README.txt
```

That layout works for manual installation. It also matches the Slay the Spire 2 Vortex extension because the archive has a root `mods` folder.

## Build the file

```sh
./scripts/build-nexus.sh
```

The script prints the archive path and SHA-256 hash. For version `0.1.0`, the file is:

```text
dist/SearchCards-0.1.0-nexus.zip
```

`dist/` is generated and ignored by git.

## Create the Nexus draft

1. Sign in to Nexus Mods.
2. Open the [Slay The Spire II mods page](https://www.nexusmods.com/games/slaythespire2/mods).
3. Click the upload or add mod button.
4. Choose a new mod, not a translation.
5. Use these draft values:

```text
Title: Search (All Cards)
Game: Slay The Spire II
Category: Miscellaneous
```

If Nexus offers a more specific user interface or quality-of-life category, use that instead.

Short description:

```text
Search the full card library during a run, including locked, undiscovered, and eligible modded cards. Read-only; does not affect gameplay.
```

## Full description

Paste this into the description field:

```bbcode
Search (All Cards) adds a magnifier button to the in-run top bar. Click it to open the game's card library in a search-focused mode during a run.

[b]Features[/b]
[list]
[*] Search by card name or rules text without leaving the run
[*] Show locked and undiscovered cards in this search screen only
[*] Include eligible cards loaded by other mods
[*] Browse every pool when no pool filter is selected
[*] See title matches before rules-text matches
[*] Use type, rarity, cost, and multiplayer filters
[*] Read-only; does not affect gameplay
[/list]

The normal Compendium keeps its usual unlock and discovery rules. Cards that the game excludes from the card library, such as some non-deck cards, can still be hidden.

[b]Installation[/b]

1. Extract the downloaded zip.
2. Copy the archive's [b]mods[/b] folder into the Slay the Spire 2 game folder.
3. The result should be [b]mods/SearchCards/SearchCards.dll[/b] and [b]mods/SearchCards/SearchCards.json[/b].

Windows/Linux game folder:

[code]steamapps/common/Slay the Spire 2/[/code]

macOS game folder:

[code]steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/[/code]

Launch the game and enable the mod in the game's mod menu if needed.

[b]Use[/b]

Start a run and click the magnifier next to the map button. Search by card name or rules text, use the library filters, and click a card for its detail screen.

Requires Slay the Spire 2 v0.115.0 or newer. Future game updates can break compatibility until the mod is updated.

Source code: [url=https://github.com/albinshr/sts2search]github.com/albinshr/sts2search[/url]
```

## Add the file

In the file or Manage Files section:

```text
File name: Search (All Cards)
File version: 0.1.0
File category: Main Files
File description: Initial release.
```

Enable:

- latest version of the mod
- main Vortex file

Upload:

```text
dist/SearchCards-0.1.0-nexus.zip
```

Use ZIP format. Do not upload a self-extracting archive.

## Add images

Upload these screenshots as page media, in this order:

```text
docs/images/nexus-search-results.jpg
docs/images/nexus-all-cards.jpg
docs/images/nexus-modded-pool.jpg
docs/images/nexus-top-bar.jpg
```

The search-results image leads because it shows the feature in use. The other images show the full library, modded pools, and the top-bar button.

## Requirements and permissions

Requirements: none. Players do not need the .NET SDK. It is only needed to build the mod from source.

Do not list Steam Workshop as a requirement. The Nexus file is standalone.

Set reuse permissions according to how you want other people to use the code or files. The source repository is public at:

```text
https://github.com/albinshr/sts2search
```

## Publish

1. Preview the draft.
2. Check the file list inside the zip on the Nexus page.
3. Check both images.
4. Publish the mod.

Nexus scans uploaded files. If the file is quarantined, wait for moderator review or check the virus-scan result. The archive contains only a .NET DLL, the JSON manifest, and a text readme.

## Update an existing Nexus release

1. Increment `version` in `src/SearchCards.json`.
2. Run:

```sh
./scripts/build-nexus.sh
```

3. Open the existing Nexus mod page.
4. Add the new zip as a main file.
5. Mark it as the latest version.
6. Add a short file description or changelog entry.
