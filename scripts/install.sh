#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
MODS="${MODS:-$HOME/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods}"

"$DOTNET" build "$ROOT/src" -c Release

mkdir -p "$MODS/SearchCards"
cp "$ROOT/src/bin/Release/net9.0/SearchCards.dll" "$MODS/SearchCards/SearchCards.dll"
cp "$ROOT/src/SearchCards.json" "$MODS/SearchCards/SearchCards.json"

echo "Installed SearchCards to $MODS/SearchCards"
