#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOTNET="${DOTNET:-$HOME/.dotnet/dotnet}"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"

"$DOTNET" build "$ROOT/src" -c Release

mkdir -p "$ROOT/workshop/content"
cp "$ROOT/src/bin/Release/net9.0/SearchCards.dll" "$ROOT/workshop/content/SearchCards.dll"
cp "$ROOT/src/SearchCards.json" "$ROOT/workshop/content/SearchCards.json"

echo "Staged Workshop content in $ROOT/workshop/content"
