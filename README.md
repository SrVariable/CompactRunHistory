# Compact Run History

A Slay the Spire 2 mod that replaces the run history screen with a compact,
scrollable list: every run on one row, so you can skim your history at a glance.

![Compact Run History](docs/cover.png)

## What each row shows

- The character with its ascension level, with a green border for wins and a
  red one for losses.
- HP, gold, run time and floors reached.
- Relic and card counts, and the potions held at the end.
- The path taken through the map, one icon per room.
- Date, seed, game mode and game version.

> [!NOTE]
> In multiplayer runs every player's portrait is shown, and the stats are those
> of the local player. Click another portrait to see that player's HP, gold,
> relics, cards and potions instead.

Click a row to open that run in the game's own run history screen. Going back
returns you to the compact list, scrolled to the run you were looking at.

The mod is visual only and does not affect gameplay.

## Installation

Copy `CompactRunHistory.dll` and `CompactRunHistory.json` into
`<Slay the Spire 2>/mods/CompactRunHistory/`.

## Building

```sh
dotnet build
```

The build copies the mod into the game's `mods` folder. If the game is not in
the default Steam location, pass it with `-p:Sts2GameDir=/path/to/Slay the Spire 2`.

## Publishing to the Steam Workshop

Needs Steam running and
[ModUploader](https://github.com/megacrit/sts2-mod-uploader) on `PATH` (or
pointed to with `MOD_UPLOADER`).

```sh
scripts/steam-upload.sh               # build, stage into steam/content and upload
scripts/steam-upload.sh --stage-only  # build and stage, without uploading
scripts/steam-upload.sh --status      # review status of the last upload
```

The Workshop page is set by `steam/workshop.json` and `steam/description.txt`,
and its preview image is `steam/image.png`. The first upload creates
`steam/mod_id.txt`: commit it, so later uploads update the same item.
