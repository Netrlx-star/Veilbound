# Free animated character, enemy and boss sprite packs for Veilbound (top-down dark-fantasy roguelite, Godot 4)

Research date: 2026-12-18. Pages were read only; nothing was downloaded. Access notes: the itch.io tag/browse pages (e.g. `itch.io/game-assets/free/tag-dark-fantasy/tag-top-down`) and OpenGameArt.org pages returned HTTP 403 to the fetch tool, so OGA-hosted details come only from search snippets. Individual itch.io asset pages and craftpix.net pages loaded fine.

## Q1. Candidate packs: name, author, URL, license, size, animations, view, directions

### Takeaway
Very few free packs are top-down, dark-fantasy, fully animated (idle/run/attack/hurt/death) and redistributable all at once. The closest set is CraftPix's free 2025 top-down 4-direction character series. The only CC0 (safe for a public repo) top-down sets with heroes, enemies and bosses are 16x16 and lower detail: 0x72 DungeonTileset II, Ninja Adventure and the Pixel Crawler free pack. The 128x128 top-down sets (Admurin, 10KStudios) are the most "HD", but they ban redistribution and have very little free content.

### Cited Findings

**A. Top-down, free, verified on the page**

- **CraftPix: Free Swordsman 1-3 Level Pixel Top-Down Sprite Character** (Bladesmith candidate). 3 characters (Lv1 Novice, Lv2 Brawler, Lv3 Hero). Animations: idle, walk, attack, walk-attack, run, hurt, run-attack, death. 4 directions (front, back, left, right). Top-down 2D pixel art, PNG + PSD. Created 21 July 2025; updated 08.11.2025 ("Added a PNG version without shadow"). License line: "Download this item grants you royalty free usage in unlimited projects." Frame size and frame counts are not stated on the page. — [CraftPix](https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/)
- **CraftPix: Free Vampire 4-direction Pixel Character Sprite Pack**. 3 characters: The Crimson Count, The Wild Spawn, The Dark Enchantress (a possible caster/shooter enemy, or even a "sovereign" stand-in). Animations: idle, flight, attack, hurt, walk, death. 4 directions, listed under "Top-Down Sprites". PNG + PSD. Created 12 February 2025, shadowless PNG added 08.27.25. Same royalty-free license line. Frame size is not stated. — [CraftPix](https://craftpix.net/freebies/free-vampire-4-direction-pixel-character-sprite-pack/)
- **Other CraftPix free top-down characters/mobs** linked from the same pages: Free Top-Down Orc Game Character Pixel Art, Free Slime Mobs Pixel Art Top-Down Sprite Pack, Free Predator Plant Mobs Pixel Art Pack, Free Pixel Citizens for Top-Down Tower Defense, Free Base 4-Direction Male / Female Character Pixel Art. — [CraftPix swordsman page](https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/)
  - The itch.io mirror of the orc pack, by "Free Game Assets (GUI, Sprite, Tilesets)", is tagged "16-bit, 2D, 4-direction, Animation, Characters, orc, Pixel Art, Retro, Sprites, Top-Down". — [itch.io mirror (search snippet)](https://free-game-assets.itch.io/free-top-down-orc-game-character-pixel-art)
- **CraftPix free top-down environments in the same house style**: Free Undead Tileset Top Down, Free Cursed Land Top-Down Tileset, Free Chapel Top-Down, Free Ruined Temple Top-Down, Free 2D Top-Down Pixel Dungeon, Free Top-Down Ruins, Free Top-Down Pixel Art Cave Objects. These are useful for style matching with another researcher's tileset notes. — [CraftPix vampire page](https://craftpix.net/freebies/free-vampire-4-direction-pixel-character-sprite-pack/)
- **Caution on the CraftPix itch mirror**: the itch "Free Vampire Pixel Sprites" page (free-game-assets.itch.io) is tagged "Side Scroller", gives no frame size, and points to craftpix.net/file-licenses for its license. It may be a different, older side-view vampire set (its demo GIF path suggests March 2023), not the 2025 4-direction pack. — [itch.io](https://free-game-assets.itch.io/free-vampire-pixel-art-sprite-sheets)

- **0x72: 16x16 DungeonTileset II (v1.7)**. "Name your own price" (free download possible). License: "Creative Commons Zero v1.0 Universal" for assets, MIT for code. Author: "You can use this tileset for whatever you like … Credit is not necessary." The gallery shows heroes (archers, knights, wizards, warriors), demons, undead and orcs; the changelog adds dwarfs and slugs. **The author confirmed there is no attack animation, and no death animation yet.** Latest devlog: "Version 1.7 - autotiles!", Mar 11, 2024. Zip is 406 kB. — [itch.io](https://0x72.itch.io/dungeontileset-ii)
  - Frame counts and directions are not on the page. The "big demon / ogre / big zombie" boss-sized sprites were not named on the page (see Gaps).

- **Pixel-Boy & AAA: Ninja Adventure - Asset Pack**. "Name your own price". License: "released under the Creative Commons Zero (CC0) license … Attribution is not required but appreciated." Contents: 50+ characters (animated, with facesets), 30+ monsters, **9 animated bosses**, 100+ items, tilesets, 30+ VFX, 100+ SFX, 37 music tracks, UI, 2 fonts, and a **Godot 4 example project** (30 MB). Tagged 16x16, top-down; a user comment says many characters are 4-way. Page says "No generative AI was used." Updated "12 days ago" relative to the fetch date. Theme is a bright ninja/Asian-fantasy look, not gothic. — [itch.io](https://pixel-boy.itch.io/ninja-adventure-asset-pack)

- **Anokolisa: Free - Pixel Art Asset Pack - Topdown Tileset - 16x16 Sprites ("Pixel Crawler" free pack)**. Free; described as "over 500 sprites, 3 Hero, 8 Enemies and 50 Weapons".
  - Hero (4-direction, WIP): Run, Walk, Idle, Hit, Collect, Death, Fishing, Watering, Slice, Crush, Pierce, Carry.
  - Enemies: Skeleton (Base/Mage/Warrior/Rogue) and Orc (Base/Mage/Warrior/Rogue), each with Death, Run, Idle only. No enemy attack animations are listed.
  - NPC: Peasant (side view only).
  - License: the page links to a "Terms" document whose text was not on the page. The latest devlog was "38 days ago". — [itch.io](https://anokolisa.itch.io/free-pixel-art-asset-pack-topdown-tileset-rpg-16x16-sprites)
  - Anokolisa's separate Castle Prison page says: "All assets here are totally free for commercial use, studies or editing. Credits are optional but appreciated." That is a different product line. — [itch.io (search snippet)](https://anokolisa.itch.io/castle-prison)

- **Admurin: FREE: Monster Pack**. Free / name your own price. **128x128 px, top-down, 3 directional animations per action** (the 4th is presumably a mirror). Contents: Rabbit (Idle 4f x3 dirs, Run 6f x3) and Horned Rabbit (Idle, Run, Attack 6f x3); 15 animations, 78 frames in total.
  - License: "You can use this asset in any game project, personal or commercial"; "DO NOT resell or redistribute AS A GAME ASSET"; "Credit not necessary but appreciated". NFT use and AI training are prohibited.
  - Latest devlog: Sep 10, 2023 ("making the monsters topdown"). — [itch.io](https://admurin.itch.io/monster-pack)
  - Admurin also lists FREE: Monster Pack Character, FREE: Monster Pack Character 2, FREE Enemy: Winter Canines, "[Mega Pack] Admurins Freebies" and "Bosses – Cat" as free items, and "[Mega Pack] Top Down Monsters" (150+ animated top-down enemies) as paid. — [Admurin itch profile](https://admurin.itch.io/)
  - OGA copies of Admurin's "Monster Pack Main Character" packs are reported (search snippets only; OGA returned 403) as CC-BY 4.0, top-down, 128x128. — [OGA (snippet)](https://opengameart.org/content/monster-pack-main-character-2)

- **Pixel_Poem: 2D Pixel Dungeon Asset Pack ("PIXEL_POEM DUNGEON TILESET II")**. Name your own price; the old version stays free and the new version is $2. Tagged Top-Down, 2D, 16-bit.
  - Free content: a character set with 3 idle animations and a monster set with 4 idle animations.
  - A free "New Animations Set" (devlog, Mar 10, 2025) adds Vampire, Skeleton swordsman and Reaper with Idle, Walk, Attack, Take damage, Death.
  - License: "This asset pack can be used in free and commercial projects." "Credit is not necessary, but appreciated." "**You may not redistribute it or resell it.**"
  - An author comment answers "Yes, you can" to hosting the assets on GitHub in an MIT project, which conflicts with the redistribution clause.
  - Sprite size and directions are not stated. — [itch.io](https://pixel-poem.itch.io/dungeon-assetpuck)

- **10KStudios: Free Pixel Art Warrior** (file StandIn_Swordsman_v01.png). Free. **128x128 per frame**, top-down. Idle, Run, Attack in 4 directions; no hurt or death animations.
  - License: "You can use this asset in a commercial or personal project." "You can modify this asset to suit your project." "**You cannot sell/redistribute this asset.**" Attribution is not mentioned. — [itch.io](https://10kstudios.itch.io/free-top-down-warrior-animated)
  - The same author has a "Free Pixel Art Enemy" page (not opened). — [itch.io (search result)](https://10kstudios.itch.io/free-pixel-art-enemy)

- **Universal LPC Spritesheet Character Generator (Liberated Pixel Cup)**. 3/4 top-down RPG characters. The original LPC animations are spellcast, slash, thrust, walk, shoot and hurt for the adult bases, which covers the needs of both the mage and the knight.
  - Art is mainly CC-BY-SA 3.0 / GPL 3.0 (dual-licensed in the original LPC rules). The README asks you to credit the authors, not to encrypt/DRM the art, and to release derivatives under CC-BY-SA.
  - The generator exports a credits/license CSV for the parts you selected. Some parts carry other licenses (e.g. OGA-BY). — [GitHub README (via search)](https://github.com/LiberatedPixelCup/Universal-LPC-Spritesheet-Character-Generator)
  - An "[LPC] Necromancer Sprite" exists on OGA (snippet only). — [OGA](https://opengameart.org/content/lpc-necromancer-sprite)

**B. Free but side-view (verified), so only flyers or "side-flippable" use**

- **LuizMelo: Monsters Creatures Fantasy**. Name your own price, in the Free category. License: "Creative Commons Zero v1.0 Universal … can be used in commercial and non-commercial projects", credits not required. Tagged "Side Scroller".
  - Skeleton: Idle 4, Walk 4, Attack 8, Shield 4, Take Hit 4, Death 4.
  - Mushroom and Goblin: Idle 4, Run 8, Attack 8, Take Hit 4, Death 4.
  - **Flying Eye**: Flight 8, Attack 8, Take Hit 4, Death 4. A flying eye reads fine from a top-down camera and could fill the fly/eye slot. — [itch.io](https://luizmelo.itch.io/monsters-creatures-fantasy)
- **Kronovi-: Boss: Undead Executioner [FREE]**. Free boss/mini-boss with 6 animations, plus 3 for a summoned spirit. Tags: Metroidvania, Pixel Art, Boss battle, so it is side-view. The page restricts redistributing and reselling the sprite. — [itch.io (search snippet)](https://darkpixel-kronovi.itch.io/undead-executioner)

**C. Found by search but not opened (verify before use)**

- smallscaleint "FREE TopDown 8-directional Knight character": "30 different animations in 8 directions"; license not seen. — [itch.io](https://smallscaleint.itch.io/topdown-8-directional-knight-character)
- i-am-44 "FREE 1 bit top-down knight": idle, walk, block, attack, hurt, death. It is 1-bit, so a style mismatch. — [itch.io](https://i-am-44.itch.io/1)
- bobddadoo "Tiny Questers Warrior": top-down warrior, "free for commercial use" per snippet. — [itch.io](https://bobddadoo.itch.io/tiny-questers-warrior)
- BDragon1727 "Topdown Monsters Part 1". — [itch.io](https://bdragon1727.itch.io/topdown-monsters-part-1)
- cioarkeyiem "Top Down Dungeon Crawler Enemies". — [itch.io](https://cioarkeyiem.itch.io/top-down-dungeon-crawler-enemies)
- CraftPix-attributed "Top-Down RPG Slime Creatures" and "4-Direction Vampire Pixel Pack 2" on OGA, reportedly OGA-BY 3.0 (snippet only). — [OGA](https://opengameart.org/content/4-direction-vampire-pixel-pack-2)
- ssjin3 "NightBorne Warrior (Free) VERSION HD": dark-fantasy tagged; view and size not confirmed. — [itch.io](https://ssjin3.itch.io/nightborne-warrior-free-version-hd)
- infinitivemagic "Top down boss crystal golem" (price not seen). — [itch.io](https://infinitivemagic.itch.io/top-down-boss-crystal-golem)

### Inferences
- CraftPix's 2025 top-down series is the only free source found that covers hero + enemies + hurt/death animations in 4 directions, made by one studio in one style. Its environment freebies (undead, cursed land, chapel, ruined temple) also fit "crypts + sanctum".
- The 128x128 top-down packs (Admurin, 10KStudios) are the closest match to the "HD pixel art" goal in detail level. However, their free content is a handful of sprites, not a roster.
- 16x16 CC0 sets (0x72, Ninja Adventure, Pixel Crawler) are low-detail and would not deliver the requested "Blasphemous / Children of Morta" look. They are a legally safe fallback, or a source of placeholders.

### Gaps
- Frame pixel sizes for the CraftPix top-down packs are not stated on the product pages; they need checking after download.
- 0x72 boss-size sprites (big demon, ogre, big zombie) and exact frame counts could not be confirmed from the itch page text.
- The Anokolisa free-pack "Terms" text was not visible.
- The OGA license deeds could not be loaded (403), so CC-BY claims for Admurin/CraftPix OGA mirrors come from snippets only.
- No free, verified top-down **spider/arachnid boss** or **winged angelic/demonic knight boss** was found.
- The search result mentioning a free "Dark fantasy character [128 x 128]" top-down warrior and a "Dreadknight series" (said to be non-commercial) could not be traced to a page.

## Q2. Which authors have large, consistent free catalogs in a top-down dark-fantasy style, and which are side-view only?

### Takeaway
No author offers a large free catalog that is top-down, dark-fantasy and HD. CraftPix has the broadest free top-down character set in one style. 0x72 and Pixel-Boy are CC0 but 16x16. Admurin's top-down catalog is large but almost entirely paid. LuizMelo, Penusbmic (except one paid hero), Kronovi and ELV Games' "Rogue Adventure" use side-view or left/right-only sprites.

### Cited Findings
- **CraftPix (craftpix.net / free-game-assets.itch.io)**: verified free top-down 4-direction characters include Swordsman 1-3, Vampire (3 chars), Orc, Slime Mobs, Predator Plant Mobs, Pixel Citizens and Base Male/Female, plus many matching top-down environment freebies. The packs were created or updated in 2025. — [CraftPix swordsman](https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/); [CraftPix vampire](https://craftpix.net/freebies/free-vampire-4-direction-pixel-character-sprite-pack/)
  - A paid follow-up "Swordsman Level 4-6 … Top-Down" exists. — [CraftPix (search snippet)](https://craftpix.net/?p=87906)
  - A "Top-Down Graveyard Monsters Pixel Art Sprite Pack" exists; its price was not seen. — [CraftPix (search snippet)](https://craftpix.net/?p=58574)
  - A "Golem Pixel Art Top-Down Sprite Pack" on the Free Game Assets itch account has a $4.90 minimum. — [search result](https://free-game-assets.itch.io/golem-pixel-art-top-down-sprite-pack)
- **0x72**: one big CC0 16x16 dungeon set (heroes, demons, undead, orcs) with no attack/death animations. — [itch.io](https://0x72.itch.io/dungeontileset-ii)
- **Pixel-Boy**: CC0, 16x16 top-down, 50+ characters, 30+ monsters, 9 bosses; ninja theme rather than gothic. — [itch.io](https://pixel-boy.itch.io/ninja-adventure-asset-pack)
- **Admurin**:
  - Top-down catalog: "[Mega Pack] Top Down Monsters (150+ animated top-down enemies)", Monster Packs 85-105 in the "Top down" section, and a $30 top-down Character Creator Tool.
  - The "Platformer" section (Battler Monster Packs, Enemy Galore I-VI, Bosses – Mantis) is side-view.
  - Free items are few. — [Admurin profile](https://admurin.itch.io/)
  - A Sept 2023 devlog says the monster packs were being converted to top-down. — [Admurin devlog (snippet)](https://admurin.itch.io/monster-pack/devlog/587357/making-the-monsters-topdown)
- **Anokolisa**: the Pixel Crawler free pack is 16x16 top-down (3 heroes, 8 enemies). The full "Pixel Crawler Complete Collection" is paid. — [itch.io](https://anokolisa.itch.io/free-pixel-art-asset-pack-topdown-tileset-rpg-16x16-sprites)
- **Pixel_Poem**: one top-down dungeon pack; free vampire, skeleton swordsman and reaper animations. — [itch.io](https://pixel-poem.itch.io/dungeon-assetpuck)
- **LuizMelo**: 48 packs. The free ones checked are CC0 but side-view (e.g. Monsters Creatures Fantasy is tagged "Side Scroller"). — [LuizMelo profile](https://luizmelo.itch.io/); [Monsters Creatures Fantasy](https://luizmelo.itch.io/monsters-creatures-fantasy)
- **Penusbmic**: the DARK Series is side-view except "The DARK Series - Top Down Hero - The Hunter". That pack is 4-direction with run, attack, dash and death, has a $3 minimum, and is not free. Other packs include one free sprite each (e.g. a Free Skeleton Warrior). — [itch.io (search snippet)](https://penusbmic.itch.io/the-dark-series-top-down-hero-hunter)
- **Elthen**: mostly paid single-creature packs ($0.50-$10; e.g. Hell Guard Demon $2.50, Wood Wyrm $2.50). No visible listing is marked free. Licensing is explained in a Patreon post, and perspective is rarely stated. — [Elthen profile](https://elthen.itch.io/)
- **Szadi art**: the dungeon/top-down packs found (Rogue Fantasy Castle, Magic Pixels Dungeon) are paid (~$2.40-$2.70 on sale). Whether "Rogue Fantasy Catacombs" is free could not be confirmed. — [search snippet](https://itch.io/games-like/490232/rogue-fantasy-castle)
- **ELV Games (Rogue Adventure)**: tagged top-down, but the seller says sprites only face left/right. — [itch.io](https://elvgames.itch.io/rogue-adventure-world)

### Inferences
- For a top-down twin-stick shooter, 4-direction sprites (CraftPix) or 3-direction + mirror sprites (Admurin) are ideal. Left/right-only sprites (ELV Games, LuizMelo, Penusbmic) can still work in a Binding-of-Isaac-style camera, because Isaac itself mostly flips sprites horizontally. Players will notice the missing up/down facing on the hero, though.

### Gaps
- **Not verified this session** (no pages opened): chierit, rvros, ansimuz (Gothicvania), Kenney (Tiny Dungeon) and Penzilla ("Dark Fantasy Enemies", seen only as a title in a search snippet). Their view, license and free status should be confirmed before relying on them.

## Q3. Most coherent combination, and remaining gaps

### Takeaway
**Recommended free anchor: CraftPix's 2025 top-down 4-direction series.** It provides the Bladesmith, a base character for the mage, vampires (including a caster), orcs, slimes and predator plants, all in one style and one view with idle/walk/attack/hurt/death. Gaps remain for the mage casting animation, flies/bats, a horned charger, a spider boss, a winged boss and possibly the merchant. These would need code-drawn art, recolors/edits, or a paid pack. Its biggest drawback is the license (see Q5).

### Cited Findings
- **Hero B (Bladesmith)**: CraftPix Swordsman Lv1-3, 4-direction, with idle/walk/attack/run/hurt/death and combined walk- and run-attacks. — [CraftPix](https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/)
- **Hero A (cloaked mage)**: the closest free CraftPix pieces are the Base 4-Direction Male/Female characters (contents not opened), or the vampire "Dark Enchantress" as a style reference. — [CraftPix](https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/); [CraftPix vampire](https://craftpix.net/freebies/free-vampire-4-direction-pixel-character-sprite-pack/)
  - LPC has a real spellcast animation in 4 directions, but in a different style and under share-alike terms. — [LPC generator](https://github.com/LiberatedPixelCup/Universal-LPC-Spritesheet-Character-Generator)
- **Enemies**:
  - Slimes: CraftPix Slime Mobs.
  - Ghoul / melee chasers: CraftPix Orc, or the Vampire "Wild Spawn".
  - Ranged caster: Vampire "Dark Enchantress".
  - Stationary turret: Predator Plant Mobs is a plausible fit (by name; behaviour not verified). — [CraftPix](https://craftpix.net/freebies/free-swordsman-1-3-level-pixel-top-down-sprite-character/)
  - Flying eye: LuizMelo's CC0 Flying Eye. It is side-view but a flyer, so it reads acceptably top-down. — [LuizMelo](https://luizmelo.itch.io/monsters-creatures-fantasy)
- **Boss 1 (Veil Goliath)**: CraftPix's top-down Golem pack is paid ($4.90 minimum). — [search result](https://free-game-assets.itch.io/golem-pixel-art-top-down-sprite-pack)
- **Alternative low-res CC0 combination**: 0x72 DungeonTileset II for heroes/enemies, plus Ninja Adventure for 9 bosses and a ready Godot 4 project. Both are 16x16 CC0 and safe for a public repo, but have a different theme (0x72 has no attack/death animations; Ninja Adventure has a ninja theme). — [0x72](https://0x72.itch.io/dungeontileset-ii); [Ninja Adventure](https://pixel-boy.itch.io/ninja-adventure-asset-pack)
- **Alternative HD combination**: Admurin 128x128 top-down (free Monster Pack + Monster Pack Character 1/2; the Horned Rabbit has an Attack animation and could stand in for a small "horned charger") plus 10KStudios 128x128 warrior. Both ban redistribution. — [Admurin](https://admurin.itch.io/monster-pack); [10KStudios](https://10kstudios.itch.io/free-top-down-warrior-animated)

### Inferences
- **Pixel density warning**: Veilbound currently draws 32x32 sprites. CraftPix frame sizes are unverified. Admurin and 10KStudios use 128x128 frames, where the character usually fills only part of the frame. 0x72 and Ninja Adventure are 16x16. Mixing 16x16 and 128x128 sources would look incoherent, so pick one density family.
- **Gaps that no verified free pack fills**:
  - Spider sorceress boss ("Shadow Weaver").
  - Winged angelic/demonic sovereign boss ("Veil Sovereign").
  - Hooded merchant (CraftPix Pixel Citizens or a recolored base character might work, but this is unverified).
  - Bat/fly swarm (no free top-down CraftPix one seen).
  - Charging horned beast in dark style.
  - Mage casting animation in the CraftPix style.
- These gaps suggest either keeping code-drawn bosses, upscaling them with a better palette and shading, or using paid boss packs.
- The CraftPix vampires (Crimson Count) could be repurposed as a "Veil Sovereign" placeholder if wings are added via the "flight" animation. This is speculative and depends on the actual art.

### Gaps
- Whether CraftPix Base 4-Direction Male/Female includes a cast or attack animation was not checked.
- Whether Predator Plant Mobs are stationary was not checked.
- Contents of CraftPix "Pixel Citizens" were not checked.

## Q4. Paid packs that are markedly better for this exact need (max 3)

### Takeaway
No paid pack found is overwhelmingly better on every axis (top-down + dark gothic + HD + 4/8 directions + bosses). The three strongest paid options are below.

### Cited Findings
1. **Admurin: [Mega Pack] Top Down Monsters**: "150+ animated top-down enemies", 128x128 top-down with 3-direction animations (judging by the free sample). It is also in a "Top Down Monsters bundle (75% off)". The price was not shown on the profile page. Admurin's license bans redistribution as a game asset and AI training. — [Admurin profile](https://admurin.itch.io/); [free sample terms](https://admurin.itch.io/monster-pack)
2. **ELV Games: Rogue Adventure World!**:
   - Price: $19.99 minimum (listed down from $39.99), or inside a $59.99 296-pack bundle. Released Dec 26, 2024.
   - Contents: 30 heroes, 24 monsters, 10 bosses, 15,000+ 16x16 tiles; 6-frame animations (monsters/bosses: Idle, Walk, Attack, Damage, Dead).
   - **Only left/right facing** per seller comments.
   - License is on a separate page (elv-games.itch.io/terms) that was not read. — [itch.io](https://elvgames.itch.io/rogue-adventure-world)
   - The related "Rogue Adventure Boss Osiris" is described as dark, Dark Souls/Diablo-inspired. — [search snippet](https://elvgames.itch.io/rogue-adventure-boss-osiris)
3. **CraftPix paid top-down add-ons** (same style as the free anchor): Golem Pixel Art Top-Down Sprite Pack ($4.90 minimum), Swordsman Level 4-6 Top-Down, Top-Down Graveyard Monsters. — [Golem (search result)](https://free-game-assets.itch.io/golem-pixel-art-top-down-sprite-pack); [Swordsman 4-6](https://craftpix.net/?p=87906); [Graveyard Monsters](https://craftpix.net/?p=58574)
- **Honourable mention**: Penusbmic "The DARK Series - Top Down Hero - The Hunter" ($3 minimum; 4-direction run/attack/dash/death). It is the only top-down entry in a strongly dark-fantasy, Blasphemous-like series. — [search snippet](https://penusbmic.itch.io/the-dark-series-top-down-hero-hunter)

### Inferences
- If the developer later buys one thing, the choice depends on the target detail level. For the "HD" goal, Admurin's top-down Mega Pack is likely the best value. For staying in one style with the free anchor, the CraftPix Golem plus Graveyard Monsters packs fit best.

### Gaps
- Exact prices for the Admurin Mega Pack and CraftPix Graveyard Monsters were not found.
- No paid top-down spider-sorceress or winged-knight boss was verified.
- The ELV Games license text was not read.

## Q5. Licensing gotchas (public GitHub repo, in-game credit, AI training, personal-use-only)

### Takeaway
Because Veilbound's repo is public, only the CC0 packs (0x72, Ninja Adventure, LuizMelo's free packs) can be committed without worry. LPC can be committed but brings attribution and share-alike duties. CraftPix, Admurin, 10KStudios, Pixel_Poem and Kronovi all forbid redistribution or resale in some form. Committing their PNGs to a public repo is a real risk unless the assets are kept out of the repo or the author gives written permission.

### Cited Findings
- **CraftPix** (applies to the free items too):
  - "You are permitted to use the resources in any number of personal and commercial projects."
  - "No attribution or link back to this site is required."
  - "You can NOT resell the art source files (PNG, JPG, EPS, Adobe Illustrator, etc) or slightly modified version of the art."
  - "An app that allows the user to save or export a modified version of the artwork itself is not fine."
  - Assets "whether provided as free or premium content" may not be used for "training, fine-tuning, developing, testing" AI.
  - The license page does not explicitly address open-source or public repos. — [CraftPix license](https://craftpix.net/file-licenses/)
- **Admurin**: "DO NOT resell or redistribute AS A GAME ASSET". Credit is optional; NFT use and AI training are prohibited. — [itch.io](https://admurin.itch.io/monster-pack)
- **10KStudios**: "You cannot sell/redistribute this asset." — [itch.io](https://10kstudios.itch.io/free-top-down-warrior-animated)
- **Pixel_Poem**: "You may not redistribute it or resell it". The author, however, told a commenter "Yes, you can" host the assets on GitHub in an MIT project, which conflicts with that clause. — [itch.io](https://pixel-poem.itch.io/dungeon-assetpuck)
- **Kronovi- Undead Executioner**: redistribution and resale of the sprite are restricted (per search snippet). — [itch.io](https://darkpixel-kronovi.itch.io/undead-executioner)
- **CC0 (safe to commit, no credit needed)**:
  - 0x72: "Credit is not necessary." — [itch.io](https://0x72.itch.io/dungeontileset-ii)
  - Ninja Adventure: "Attribution is not required but appreciated." — [itch.io](https://pixel-boy.itch.io/ninja-adventure-asset-pack)
  - LuizMelo Monsters Creatures Fantasy: credits "greatly appreciated" but not required. — [itch.io](https://luizmelo.itch.io/monsters-creatures-fantasy)
- **LPC (CC-BY-SA 3.0 / GPL 3.0)**: credit the authors (the generator exports a credits CSV), do not DRM the art, and release modified art under CC-BY-SA. Some parts are OGA-BY instead. — [GitHub](https://github.com/LiberatedPixelCup/Universal-LPC-Spritesheet-Character-Generator)
- **Non-commercial-only trap**: "MiniFantasy Dungeon" (krishna-palacio) is "completely free to use for non-commercial projects", and commercial use needs a separate license (per search snippet). — [itch.io](https://krishna-palacio.itch.io/minifantasy-dungeon)
  - A "Dreadknight series" was described in one search summary as free for non-commercial use only, but the page could not be found. — [itch.io search (unverified)](https://itch.io/game-assets/free/tag-dark-fantasy/tag-top-down)
- **Unknown terms**:
  - Anokolisa Pixel Crawler free pack: the "Terms" document was not visible. — [itch.io](https://anokolisa.itch.io/free-pixel-art-asset-pack-topdown-tileset-rpg-16x16-sprites)
  - ELV Games: terms are on a separate page that was not read. — [itch.io](https://elvgames.itch.io/rogue-adventure-world)
  - Elthen: terms are in a Patreon post. — [Elthen profile](https://elthen.itch.io/)
- **Required in-game credit**: none of the verified free packs *require* credit except LPC (CC-BY-SA) and any OGA-BY / CC-BY mirrors.

### Inferences
- A practical mitigation for no-redistribution packs is to keep third-party art outside the public repo. Options: a git-ignored `assets/thirdparty/` folder, a private git submodule, or a README listing download links so a builder fetches the packs themselves. Exported game builds are generally fine under all these licenses, since they permit use in released games. Alternatively, make the repo private before the defense, or email the author for written permission (Pixel_Poem has already said yes in a comment).
- The AI-training bans (CraftPix, Admurin) do not restrict normal game use. They are worth noting in a CREDITS/LICENSES file so that anyone reusing the repo is warned.
- For a diploma project that will be shown publicly, a `CREDITS.md` listing every pack, author, URL and license is good practice even where credit is optional.

### Gaps
- No primary statement was found from CraftPix, Admurin or 10KStudios on whether hosting their assets in a public, non-commercial source repo counts as "redistribution". Direct confirmation from the authors would be needed.
