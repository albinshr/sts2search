# Search: design (MVP)

## Goal

Add a search button to the in-run top bar. It opens a card browser that lists every card the
game has loaded, including cards added by other mods. You can search by name or text, filter,
and sort by type, rarity, cost and A to Z. The mod keeps no card list of its own: it reads the
game's live model database.

Use case: a friend names a card ("Demon Form") and you look it up during a run.

## What the game already gives us

Found by decompiling `sts2.dll` (game v0.115.0) and `WhoCarried.dll` v2.2.0 with ilspycmd
(REA static metadata pass first).

| Need | Game piece | Notes |
|---|---|---|
| Every loaded card, mods included | `ModelDb.AllCards` | All card pools plus starting decks. Mod pools register here. |
| Card browser with search, filters, sort | `NCardLibrary` (`screens/card_library/card_library` scene) | Search bar (`NSearchBar`), pool/type/rarity/cost filters, sort buttons, card detail on click. This is the Compendium card library. |
| Open it during a run | `NRunSubmenuStack.GetSubmenuType<NCardLibrary>()`, then `Initialize(runState)` and `Push` | Same path the pause menu Compendium uses (`NPauseMenu.OnCompendiumButtonPressed`). |
| Top bar button | `NTopBar.Map` parent container | Who Carried inserts its node next to the map button. We copy that. |
| Hover tip | `NHoverTipSet.CreateAndShow` | Same as Who Carried. |
| Icon | `res://images/packed/common_ui/cursor_inspect.png` (magnifier cursor) | Fallback: `submenu_compendium_card_library.png`. Check both in game, pick the one that reads best at 64 px. |

So the MVP is mostly glue. We build no grid, no card renderer and no search logic.

## The two gaps

1. **Unlock gating.** `NCardLibraryGrid.GetCardVisibility` returns `Locked` or `NotSeen` for cards
   the profile hasn't unlocked or seen, and they show as silhouettes. A friend's card is often
   one we haven't seen.
   Fix: a Harmony postfix on `GetCardVisibility` that returns `ModelVisibility.Visible`, but only
   while our button opened the library. A static flag is set on open and cleared on close
   (`OnSubmenuClosed`). The normal Compendium stays untouched.

2. **Mod cards in custom pools.** The pool filters are hard-coded to the 6 vanilla characters,
   colorless, ancient and misc (by rarity). A card from a modded character pool matches none
   of them, so it may never show.
   Fix: a postfix on the library's filter so that, in our mode, a non-empty search query skips
   the pool filter. Type, rarity and cost filters still apply. Searching "Demon Form" then finds
   it whatever its pool. Confirm the exact method (`UpdateFilter` / the predicate it builds)
   when implementing.

`ShouldShowInCardLibrary` (in `NCardLibraryGrid._Ready`) still hides cards the game marks as
not for the library, such as status or event cards. That's fine for the MVP.

## Components

```
ModEntry          [ModInitializer] -> Harmony.PatchAll
TopBarPatch       postfix on NTopBar setup -> SearchButton.AddTo(bar)
SearchButton      80x80 Control + TextureRect icon, hover scale/brightness, tooltip, click -> Open()
Open()            get NRunSubmenuStack, GetSubmenuType<NCardLibrary>, Initialize(runState), set flag, Push
LibraryPatches    GetCardVisibility postfix (flag) ; pool-filter bypass (flag + query) ; clear flag on close
```

Roughly 150 to 250 lines of C#. No `.pck` and no custom scenes.

## Layout

Top bar, right side, before the map (same slot pattern as Who Carried):

```
  [podium] [search] [map] [deck 11] [gear]
```

Clicking it opens the game's own card library screen (filters left, sort bar top, grid,
search box). The screen looks exactly like the Compendium because it is the Compendium.

## Packaging and install

Mod folder layout (what `ModManager` loads):

```
SearchCards/
  SearchCards.dll
  SearchCards.json  { id:"SearchCards", name:"Search", author, description, version, has_pck:false, has_dll:true,
                     min_game_version, dependencies:[], affects_gameplay:false }
```

- Local test on macOS: copy the folder to
  `.../Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/` (the game loads `mods/` next to
  the executable).
- Steam: publish the same folder as a Workshop item. The game scans subscribed items
  recursively.
- Build: `net9.0` class library that references the game's `sts2.dll`, `GodotSharp.dll` and
  `0Harmony.dll` from `data_sts2_macos_arm64` (private=false). Add a `make install` style script
  that builds and copies into `mods/`.

## Risks

- The run submenu stack lookup: find how `NPauseMenu` gets `_stack` (likely
  `NCapstoneSubmenuStack.Stack` or a global) and reuse the same path. If no stack is reachable
  outside the pause menu, open the pause menu and push from there.
- Game updates rename private members. Each patch gets its own try/catch and logs on failure,
  like Who Carried does, so a broken patch costs one feature and never the run.
- Multiplayer: read-only UI with `affects_gameplay:false`, so it should be safe. Still test in co-op.

## Out of scope (MVP)

Hotkey, relic and potion search, custom pool filter buttons for modded characters, settings.

## Naming

- Display name (in game and manifest `name`): `Search`
- Workshop title: `Search (All Cards)`. A bare "Search" gets buried in Workshop results.
- Mod id, folder and dll: `SearchCards`. Players never see it, and it must never change.
