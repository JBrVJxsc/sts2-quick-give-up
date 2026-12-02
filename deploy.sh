#!/usr/bin/env bash
# Build QuickGiveUp and copy it into the Steam Deck's local mods folder.
#   ./deploy.sh                 # deck@steamdeck.local
#   DECK=deck@<deck-ip> ./deploy.sh
set -euo pipefail

DECK="${DECK:-deck@steamdeck.local}"
REMOTE_DIR='.local/share/Steam/steamapps/common/Slay the Spire 2/mods/QuickGiveUp'
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT="$HERE/bin/Release/net9.0"

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build "$HERE/QuickGiveUp.csproj" -c Release

# COPYFILE_DISABLE stops macOS tar emitting ._* AppleDouble files. The mod loader recurses the mods folder for
# *.json, so a stray ._QuickGiveUp.json would be parsed as a broken manifest.
COPYFILE_DISABLE=1 tar --no-xattrs -czf - -C "$OUT" QuickGiveUp.dll QuickGiveUp.json QuickGiveUp.pdb \
  | ssh -o BatchMode=yes "$DECK" "mkdir -p \"\$HOME/$REMOTE_DIR\" && tar xzf - -C \"\$HOME/$REMOTE_DIR\" && ls -la \"\$HOME/$REMOTE_DIR\" && sha256sum \"\$HOME/$REMOTE_DIR/QuickGiveUp.dll\""

shasum -a 256 "$OUT/QuickGiveUp.dll"
echo "Deployed. Restart Slay the Spire 2 to load it."
