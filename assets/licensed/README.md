# assets/licensed/ — art that must NOT be pushed to GitHub

Everything in this folder except this README is **git-ignored**. It holds asset packs whose
licenses allow using them inside the game (including the exported `.exe`) but **forbid
redistributing the raw files**, which a public GitHub repository would do.

The game never requires these files: `Systems.ArtLibrary` loads them only if they exist and
otherwise falls back to the procedural art drawn in code, so a fresh clone still runs.
What gets loaded, and how sheets are sliced, is described in [`../art_manifest.json`](../art_manifest.json).

## Download list (week 1 "pack test")

Download each pack yourself from its page, unzip it, and put the folder at the path shown.
Keep the pack's own license/readme file inside its folder.

| # | Pack | Page | Put it in | License summary |
|---|---|---|---|---|
| 1 | CraftPix **Free Swordsman 1-3 Level Pixel Top-Down** (Bladesmith) | https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/ | `assets/licensed/craftpix/swordsman/` | Free incl. commercial, no credit needed; **no redistribution**, no AI training |
| 2 | CraftPix **Free Vampire 4-Direction Pixel Character Sprite Pack** (enemies) | https://craftpix.net/freebies/free-vampire-4-direction-pixel-character-sprite-pack/ | `assets/licensed/craftpix/vampire/` | Same CraftPix terms |
| 3 | CraftPix free **top-down Slime Mobs** pack | search "slime top-down" on https://craftpix.net/freebies/ | `assets/licensed/craftpix/slime/` | Same CraftPix terms |
| 4 | One CraftPix free **top-down crypt / undead / dungeon tileset** | search "top-down tileset" on https://craftpix.net/freebies/ | `assets/licensed/craftpix/tiles/` | Same CraftPix terms |
| 5 | Szadi **Rogue Fantasy Catacombs** (fallback crypt tiles) | https://szadiart.itch.io/rogue-fantasy-catacombs | `assets/licensed/szadi/catacombs/` | Says "public domain" but also "do not resell": kept out of git to be safe |
| 6 | CraftPix **Free Wizard** (Wanderer, Pyre Acolyte, Stormcantor) | search "wizard pixel art" on https://craftpix.net/freebies/ | `assets/licensed/craftpix/wizard/` | Same CraftPix terms |
| 7 | CraftPix **Free Knight** (Vow-Keeper) | https://craftpix.net/freebies/free-knight-character-sprites-pixel-art/ | `assets/licensed/craftpix/knight/` | Same CraftPix terms |
| 8 | CraftPix **Free Ninja** (Tithe Warden, the Sundered's soul) | https://craftpix.net/freebies/free-ninja-sprite-sheets-pixel-art/ | `assets/licensed/craftpix/ninja/` | Same CraftPix terms |
| 9 | CraftPix **Free Samurai** (the Sundered's body) | https://craftpix.net/freebies/free-samurai-pixel-art-sprite-sheets/ | `assets/licensed/craftpix/samurai/` | Same CraftPix terms |
| 10 | CraftPix **Free Yokai** (Mummer) | https://free-game-assets.itch.io/free-yokai-pixel-sprite-sheets | `assets/licensed/craftpix/yokai/` | Same CraftPix terms |

CC0 packs that *may* be committed go in [`../third_party/`](../third_party/README.md) instead
(for example 0x72's DungeonTileset II, the fallback "Lane B").

## After downloading

1. Open the project in the Godot editor once, so it imports the new images.
2. Tell Claude which packs are in place; the manifest gets filled in with the real frame
   sizes and animation rows (CraftPix doesn't publish them, so they are measured from the files).
3. The licensed files are bundled into exported builds automatically; that is allowed by every
   license above (using the art in a released game is fine, sharing the raw files is not).
