#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UPLOADER="${MOD_UPLOADER:-$HOME/tools/sts2-mod-uploader/ModUploader}"

if pgrep -f "SlayTheSpire2.app/Contents/MacOS/Slay the Spire 2" >/dev/null; then
  echo "Quit Slay the Spire 2 before uploading; Steam Workshop uploads can hang while the game is running." >&2
  exit 1
fi

if [[ ! -x "$UPLOADER" ]]; then
  echo "ModUploader not found at $UPLOADER" >&2
  echo "Install it or set MOD_UPLOADER=/path/to/ModUploader." >&2
  exit 1
fi

if ! pgrep -f "Steam.AppBundle/Steam/Contents/MacOS/steam_osx" >/dev/null; then
  echo "Open Steam and sign in before uploading." >&2
  exit 1
fi

"$ROOT/scripts/build-workshop.sh"
"$UPLOADER" upload -w "$ROOT/workshop"
