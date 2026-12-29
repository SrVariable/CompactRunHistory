#!/usr/bin/env sh
# Builds the mod, stages it into the Steam Workshop workspace (steam/) and uploads it with ModUploader.
#
# Usage: scripts/steam-upload.sh [--stage | --status]
#
# Environment:
#   MOD_UPLOADER   ModUploader executable (default: ModUploader on PATH)
#   STS2_GAME_DIR  Slay the Spire 2 install path, if not in the default Steam location
set -eu

REPO_ROOT=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd -P)
STEAM_DIR="$REPO_ROOT/steam"
CONTENT_DIR="$STEAM_DIR/content"
MOD_ID=CompactRunHistory
MOD_UPLOADER=${MOD_UPLOADER:-ModUploader}

MODE=upload
case "${1:-}" in
	"") ;;
	--stage) MODE=stage ;;
	--status) MODE=status ;;
	*) echo "Usage: $0 [--stage | --status]" >&2; exit 1 ;;
esac

require_uploader() {
	if ! command -v "$MOD_UPLOADER" >/dev/null 2>&1; then
		echo "Error: '$MOD_UPLOADER' not found. Put ModUploader on PATH or set MOD_UPLOADER." >&2
		exit 1
	fi
}

if [ "$MODE" = status ]; then
	require_uploader
	cd "$STEAM_DIR"
	exec "$MOD_UPLOADER" status -w .
fi

if [ "$MODE" = upload ]; then require_uploader; fi

if [ -n "${STS2_GAME_DIR:-}" ]; then
	dotnet build "$REPO_ROOT" -c Release -p:Sts2GameDir="$STS2_GAME_DIR"
else
	dotnet build "$REPO_ROOT" -c Release
fi

# The README cover doubles as the Workshop preview, so there is only one copy of the image in the repo.
cp "$REPO_ROOT/docs/cover.png" "$STEAM_DIR/image.png"
if [ "$(wc -c < "$STEAM_DIR/image.png")" -ge 1048576 ]; then
	echo "Error: docs/cover.png must be under 1 MB for the Workshop." >&2
	exit 1
fi

rm -rf "$CONTENT_DIR"
mkdir -p "$CONTENT_DIR"
cp "$REPO_ROOT/bin/Release/$MOD_ID.dll" "$REPO_ROOT/$MOD_ID.json" "$CONTENT_DIR/"

if [ "$MODE" = stage ]; then
	ls -la "$CONTENT_DIR"
	exit 0
fi

# Steam's API looks for steam_appid.txt in the working directory.
cd "$STEAM_DIR"
"$MOD_UPLOADER" upload -w .
