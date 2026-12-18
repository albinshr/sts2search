#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(python3 -c 'import json, sys; print(json.load(open(sys.argv[1]))["version"])' "$ROOT/src/SearchCards.json")"
DIST="$ROOT/dist"
STAGE="$DIST/nexus-stage"
ARCHIVE="$DIST/SearchCards-$VERSION-nexus.zip"

"$ROOT/scripts/build-workshop.sh"

rm -rf "$STAGE"
mkdir -p "$STAGE/mods/SearchCards"
cp "$ROOT/workshop/content/SearchCards.dll" "$STAGE/mods/SearchCards/SearchCards.dll"
cp "$ROOT/workshop/content/SearchCards.json" "$STAGE/mods/SearchCards/SearchCards.json"

cat > "$STAGE/README.txt" <<EOF_README
Search (All Cards) $VERSION

Install:
1. Open the Slay the Spire 2 game folder.
2. Copy this archive's mods folder into that folder.
3. The result should be mods/SearchCards/SearchCards.dll and mods/SearchCards/SearchCards.json.

Game folder locations:
- Windows/Linux: steamapps/common/Slay the Spire 2/
- macOS: steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/

Launch the game and enable the mod in the game's mod menu if needed.
During a run, click the magnifier in the top bar.

Read-only; does not affect gameplay. Requires Slay the Spire 2 v0.115.0 or newer.
Source: https://github.com/albinshr/sts2search
EOF_README

rm -f "$ARCHIVE"
(
  cd "$STAGE"
  zip -q -r "$ARCHIVE" .
)

echo "Built $ARCHIVE"
shasum -a 256 "$ARCHIVE"
