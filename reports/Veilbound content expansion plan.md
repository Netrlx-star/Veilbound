# Refactor once, then grow Veilbound sideways

Veilbound should spend its first two to three weeks on a small data-driven foundation, then fill it with content. Without that foundation, every new hero, item or achievement means another hard-coded branch. The foundation has six parts: stable item IDs, a `CharacterDef` registry, a typed event hub, a stat-modifier stack, one shared hit pipeline for tears and blades, and seeded item pools. On top of it, the plan adds **6 new heroes** (8 in total), **58 new items** in five types with tiers, tags, pools, **10 named synergies and 4 set transformations**, and **43 achievements**. Nearly every achievement unlocks something. Meta-progression is horizontal: it adds variety, not power. That keeps the cloud leaderboard fair. Top roguelites point the same way. In one survey of 22 roguelites, 19 use unlocks as their persistence model. Isaac, Gungeon and Nuclear Throne add content but no permanent power ([a327ex](https://a327ex.com/posts/roguelite-design-analysis)). The best-liked character unlocks make you play in that character's style ([Brotato wiki](https://brotato.wiki.spellsandguns.com/Characters)). Today, Veilbound has the opposite of what the expansion needs:

- Heroes are an enum checked with `if (Bladesmith)` in about 6 places.
- Items are keyed by display name, with no tiers, tags or pools.
- No event exists for item pickup, synergy activation, purchase or finding a secret room.
- No progression table exists, and guests keep nothing after a run.
- Most item effects silently do nothing for the melee hero.

For the showcase in about 8 weeks, the order that gives the most visible result is:

1. Foundation (weeks 1-3).
2. Three new heroes and about 30 items with visible effects (weeks 3-5).
3. Achievements, unlock toasts, a character select with silhouettes, and completion marks (weeks 5-7).
4. A reproducible, seeded demo run (week 8).

Cloud progress sync, daily seeded runs, trials, the meta currency and the remaining heroes and items come after the showcase. They are also strong material for the defense.

*How to read this report:* the first two sections give evidence. Section one cites web sources inline. Section two cites repo files as `path:line`, from the inventory audit of HEAD 126e8c4. Sections three to seven are **design proposals**, written by me and labelled as such. Where a proposal rests on a sourced pattern, the citation appears next to it. All proposed names are original.

## Top roguelites buy variety with cheap levers and teach through unlocks

### Characters differ by one changed rule more often than by a new attack system

The reference games build distinct characters from a small set of levers, and most of the felt variety comes from the cheapest ones. **Brotato puts 74 characters on one potato body.** Each is mostly stat modifiers plus one rule or restriction, such as "can't equip melee", "one weapon only", "+50% damage while standing still but can't attack while moving" or "dies in one hit" ([Brotato wiki](https://brotato.wiki.spellsandguns.com/Characters)). Enter the Gungeon separates its default characters mainly by starting kit (two guns plus one or two items). Its unlockable Paradox gets a random starting gun, a random second gun and a random passive. Exit the Gungeon cuts each character down to **a single signature passive** ([Gungeon wiki.gg](https://enterthegungeon.wiki.gg/wiki/Gungeoneers)). Nuclear Throne gives each mutant exactly one active and one passive, and many passives are one-line rules such as "more ammo" or "sees in the dark" ([nuclearthrone.wiki](https://www.nuclearthrone.wiki/characters/nuclear-throne-characters)). Isaac's The Lost is defined almost entirely by a health rule: it starts with no health and can never gain any ([Kotaku](https://kotaku.com/the-binding-of-isaac-s-biggest-secret-nearly-broke-the-1756915840), via search summary). At the expensive end, every Risk of Rain 2 survivor is a full four-skill kit built around one hook. Examples include a survivor that "uses HP to cast skills" and one that "gathers Junk to spend on skills" ([RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Survivors)). Supergiant shows a third path. Greg Kasavin calls Hades' weapon Aspects one of his favourite systems because they change both how a weapon plays and how it looks ([GameRant](https://gamerant.com/hades-interview-early-access-release-dlc-covid/), via search summary). The pattern for a solo developer is clear. Many memorable characters change **which resource does what**, and that costs far less than a new attack system.

### Rosters start small, and the best unlock conditions preview the character

Most games start the player with a handful of characters. **Nuclear Throne starts with 2, Risk of Rain 2 with 2 of 20, and Brotato with 5 of 74** ([nuclearthrone.wiki](https://www.nuclearthrone.wiki/characters/nuclear-throne-characters); [RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Survivors); [Brotato wiki](https://brotato.wiki.spellsandguns.com/Characters)). Isaac grew from 5 characters to 34 playable forms over its expansions ([Isaac wiki.gg](https://bindingofisaacrebirth.wiki.gg/wiki/Characters)). Unlock conditions fall into families: depth reached, in-run feats, wins with a given character, cumulative counters, character chains and secrets.

The conditions that work best rehearse the character's playstyle. Brotato's Vagabond unlocks by holding 6 different weapons at once, its Engineer by having 5 turrets at once, and its Glutton by picking up 20 consumables in a run ([Brotato wiki](https://brotato.wiki.spellsandguns.com/Characters)). Isaac's early character unlocks are similar small lessons: complete 2 floors in a row without damage, skip hearts for 2 floors, or hold 55 coins at once ([Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)). Risk of Rain 2's first survivor unlock asks only that you complete the first Teleporter event 5 times ([RoR2 wiki.gg: Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)).

The patterns that are structurally frustrating are huge cumulative counters, long chains with no safety net, and undiscoverable secrets. Examples:

- RoR2's Engineer needs 30 stages ([RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Challenges)).
- Brotato's Pacifist needs 10,000 materials ([Brotato wiki](https://brotato.wiki.spellsandguns.com/Characters)).
- Gungeon's Gunslinger chain forces a retry of the whole Paradox run if you die ([Gameranx](https://gameranx.com/features/id/172785/article/enter-the-gungeon-farewell-to-arms-update-how-to-unlock-paradox-gunslinger-access-the-secret-rg-level/), via search summary).
- Players data-mined Isaac's The Lost within days because nothing in the game hinted at it ([Kotaku](https://kotaku.com/the-binding-of-isaac-s-biggest-secret-nearly-broke-the-1756915840), via search summary).

Evidence on how players feel about these is anecdotal. No survey data was found.

### Items scale through interaction density, pools and opt-in drawbacks

Isaac gets many different decisions out of one active slot just by varying how actives recharge:

- **Room-clear charges of 1, 2, 3, 4, 6 or 12 rooms.**
- Timers of 2 to 15 seconds.
- Charging by dealing damage.
- Single use.
- Paying coins or health instead of charges.

Picking up a new active leaves the old one on a pedestal, so the player must choose ([Isaac wiki: Active items](https://bindingofisaacrebirth.wiki.gg/wiki/Active_items)).

Isaac keeps a separate item pool for each room type. Nearly every item has weight 1. Most pools remove an item completely once it has been seen, and the Treasure pool is the fallback when another pool runs out ([Isaac wiki: Item Pool](https://bindingofisaacrebirth.wiki.gg/wiki/Item_Pool)). Its quality value, 0 to 4, is hidden. The wiki calls it "a largely arbitrary number", used by a few reroll effects rather than to set drop rates ([Isaac wiki: Item Quality](https://bindingofisaacrebirth.wiki.gg/wiki/Item_Quality)). Gungeon, by contrast, shifts tier odds by floor. Floor 1 chests roll D/C/B/A/S at 35/32/20/9/4%; by floor 5 the split is 0/10/42.5/35/12.5% ([Gungeon wiki: Chests](https://enterthegungeon.wiki.gg/wiki/Chests)). Hades scales the *same* boon across rarities. One damage boon gives +100%, +150%, +200% or +250% from Common to Heroic, which multiplies apparent content without new art ([Hades wiki](https://hades.wiki.fextralife.com/Boons)).

Synergies come in three families:

- **Named pairs.** Gungeon has more than 180. It signals them with an arrow above the player, a named popup, and partner items highlighted in its encyclopedia ([Gungeon wiki: Synergies](https://enterthegungeon.wiki.gg/wiki/Synergies)).
- **Emergent stacking.** Risk of Rain 2 keeps this under control with proc coefficients. Its on-hit effects scale by a per-hit coefficient, and item damage such as sticky bombs has coefficient 0.0, so it "will never activate other effects". That rule is the guard against infinite loops ([RoR2 wiki: Proc Coefficient](https://riskofrain2.wiki.gg/wiki/Proc_Coefficient)).
- **Set counts.** Isaac's transformations change the character's look and grant abilities when you collect 3 items from a themed set ([Isaac wiki: Transformations](https://bindingofisaacrebirth.wiki.gg/wiki/Transformations)).

Drawback items work best on a separate, opt-in channel. RoR2's Lunar items carry "a large penalty in exchange for a build-enabling trait". They are bought only with a meta-currency and never drop from normal chests ([Pocket Tactics](https://www.pockettactics.com/risk-of-rain-2/lunar-items)). Patrick Casey argues that good items should carry potential disadvantages and that bad-seeming items should sometimes help ([Game Developer](https://www.gamedeveloper.com/design/roguelike-item-orthogonality)). Item counts in large games run high: the original Isaac launched with about 196 items (fan wiki via [Giant Bomb](https://www.giantbomb.com/games/3030-35899/)) and Brotato's base game has 192 ([Brotato wiki: Items](https://brotato.wiki.spellsandguns.com/Items)). The more useful lesson concerns kinds of item. Items that are a "difference in kind", such as attacks that bounce around the room, beat "difference in scale" items like +10 damage ([Escapist](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/)). Gungeon co-creator Dave Crooks has also warned that the more interacting content you add, the harder each further addition gets ([PC Gamer](https://www.pcgamer.com/au/games/roguelike/as-enter-the-gungeon-celebrates-its-10th-anniversary-its-creators-have-some-choice-words-for-the-modern-roguelike-were-seeing-it-mutate-to-the-version-of-itself-that-popularity-obfuscates/), via search summary). That is an argument for automated tests.

### Achievements work best as unlock keys, and meta-progression works best when horizontal

In the reference games, nearly every achievement grants something. **On PC, each of Isaac's 641 secrets maps 1:1 to a Steam achievement** ([Isaac wiki.gg](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)). Each of Risk of Rain 2's roughly 205 challenges unlocks content and also pays 1 to 10 Lunar Coins ([RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Challenges)). Early thresholds are deliberately low. Vampire Survivors' first unlocks come at level 5 and at 1 minute survived ([VS wiki](https://vampire.survivors.wiki/w/Achievements)), and Isaac's first item comes from beating Chapter 1.

Isaac's **completion marks** form a grid per character, one mark per end boss, shown on the character-select screen. Hard marks are outlined in red and also award the Normal mark, and each mark unlocks a character-themed item ([Isaac wiki.gg: Completion Marks](https://bindingofisaacrebirth.wiki.gg/wiki/Completion_Marks)). Difficulty ladders are unlock chains in their own right:

- Slay the Spire has **20 Ascension levels per character**, each opened by a win on the previous one ([StS wiki.gg](https://slaythespire.wiki.gg/wiki/Ascension)).
- Brotato's Danger 0 to 5 unlocks one level per win ([TrueAchievements](https://www.trueachievements.com/game/Brotato/walkthrough)).
- Dead Cells' 5 Boss Cells cut healing step by step while doubling or tripling currency drops ([Dead Cells wiki.gg](https://deadcells.wiki.gg/wiki/Boss_Stem_Cells)).

Research on achievement design points the same way. Lucas Blair recommends goals that are attainable but challenging at every skill level, rewards for boring tasks, "attentional" achievements that hint at strategy, and encouraging rather than mocking names ([Blair, Part 1](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-1)). An indie design blog advises that "first unlocks should expand the item/character pool dramatically" and that currency should scale with performance, not only with wins ([StraySpark](https://www.strayspark.studio/blog/building-roguelike-ue5-procedural-progression)).

On power versus variety, a 2025-26 player thread says meta power "hides your skill level" and makes wins feel hollow. The top-voted reply counters that players with limited time like getting stronger ([Lemmy thread](https://scribe.disroot.org/comment/9255518)). Hades softens its permanent upgrades by giving each one a mutually exclusive alternative and allowing a full refund ([Prima Games](https://primagames.com/gaming/hades-guide-mirror-of-night-upgrades-fated-list-of-prophecies)). Gungeon spends its persistent currency on adding items to pools, modes and characters, not on stats ([Gungeon wiki.gg](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit)).

For presentation, the documented options are visible achievements with progress bars, which platforms describe as a tool to guide behaviour ([Android Developers](https://developer.android.com/games/pgs/achievements?hl=en)), and a "hint" state that shows the name but hides the condition ([achievements-manager docs](https://mintlify.com/ntatoud/achievements-manager/concepts/achievements)). Players complain when hidden achievements never reveal themselves ([Steam discussion](https://steamcommunity.com/discussions/forum/0/3183487594852508694)). A list of 30 to 50 is normal for a small polished indie: Celeste ships 32 ([Steam stats](https://steamcommunity.com/stats/504230/achievements)), and Steam achievement counts per game follow a log-normal distribution ([arXiv 2404.15295](https://arxiv.org/html/2404.15295v1)).

## Veilbound today: solid catalogs, but every hook is hard-wired

All findings in this section come from the read-only repo audit. Paths are relative to the repo root.

**Heroes are an enum, not data.** The two heroes are `enum PlayerClass { Wanderer, Bladesmith }` (`scripts/systems/GameManager.cs:5-9`). Only the code branches on that enum:

- The Wanderer uses the `PlayerStats` defaults: 6 half-hearts, 3.5 damage, 0.4 s between shots, speed 200, range 300 (`scripts/player/PlayerStats.cs:12-38`).
- The Bladesmith's overrides are hard-coded in `PlayerController._Ready()`: 8 half-hearts, 7.0 damage, 0.30 s, speed 215 (`scripts/player/PlayerController.cs:103-119`).
- The attack dispatch is another class check (`PlayerController.cs:549-568`), and so is the art lookup (`PlayerController.cs:127-128`).
- The main menu *toggles* between the two heroes with one button and hard-coded blurbs (`scripts/ui/MainMenu.cs:260-290, 345-416`).
- The cloud Worker whitelists `VALID_CLASSES = ["Wanderer","Bladesmith"]` and silently coerces any other value to Wanderer (`backend/src/index.js:8, 252`). Shipping a third hero without redeploying the Worker would corrupt the leaderboard.

The menu text has already drifted from the code. It says the Bladesmith does "Damage 6.0" with a "360° Slash Arc", while the code uses 7.0 damage and a 120° sweep (`MainMenu.cs:377-379` against `SwordSlashArc.cs:23`). It says the Wanderer has "Range: 420" with innate pierce and bounce, while the code has range 300 and neither (`MainMenu.cs:394-395`). `HasBladeDeflection` is never set, yet deflection is always on (`PlayerStats.cs:43`; `SwordSlashArc.cs:105-110`).

**The melee hero wastes most items.** `SlashSword` passes only Damage, Knockback and status to the arc. It ignores Multishot, Range, ProjectileSpeed, piercing, bouncing and the synergy flags (`PlayerController.cs:577-584` against `665-690`). So Twin Prism, Trinity Core, Death Scythe's pierce, Rubber Core and 4 of the 5 synergies are partly or fully dead on the Bladesmith. This is the single largest design debt the expansion must fix.

**Items are fixed fields keyed by display name.** The catalog holds:

- 12 passive relics, as a static list (`scripts/items/ItemData.cs:56-150`).
- 4 actives, dispatched by an enum `switch` inside the player (`ActiveItemData.cs:5-59`; `PlayerController.cs:281-337`).
- 4 consumables: heart, coin, bomb and key (`ConsumablePickup.cs:5-11`).
- 5 two-item synergies matched on name strings (`SynergyData.cs:19-56`).

`ItemData` has no ID, rarity, tags, pool or unlock field. Its effects are a fixed set of stat fields plus flags that `PlayerController`, `BaseEnemy` and `Projectile` check directly (`ItemData.cs:9-24`). `GetRandomItem()` draws uniformly from the whole catalog with no duplicate protection (`ItemData.cs:184-188`). Every pedestal source (treasure, boss, secret, shop) uses that one pool, with a fixed 25% active / 75% passive roll (`ItemPedestal.cs:69-80`). Status effects are a single slot, so the last status relic picked replaces the earlier one (`ItemData.cs:169`). Saves store relics by name (`SaveManager.cs:42, 111`), so renaming an item breaks saves. The `Luck` stat exists, but nothing reads it (`PlayerStats.cs:25`).

**Nothing persists between runs except scores.** Local SQLite holds only `Users` and `RunScores` (`DatabaseManager.cs:142-194`). Schema changes use an ad-hoc `EnsureColumnExists` helper (`:196-215`). `RecordCompletedRunAsync` returns early for guests (`DatabaseManager.cs:765-842`). The D1 mirror adds only `Sessions` (`backend/schema.sql:4-43`). There are no tables or files for unlocks, achievements, discovered items, meta currency or per-hero stats, and `RunScores` does not record which items were taken. The autoloads are GameManager, SettingsManager, DatabaseManager and AudioManager, with no progression manager (`project.godot:18-23`). Some useful signals already exist: `RunStarted`, `RunEnded`, `FloorChanged`, `RoomCleared`, `HealthChanged`, `PlayerDied`, `EnemyDied` and `BossDefeated` (`GameManager.cs:41-44`; `PlayerController.cs:79-84`; `BaseEnemy.cs:65`; `RoomManager.cs:84`). But item pickup, synergy activation, purchases and finding a secret room happen inline with no event (`ItemPedestal.cs:296, 310-325`; `SynergyData.cs:84`; `RoomManager.cs:785-790`). Randomness everywhere comes from the global `GD.Randf`, with no seed (`ItemData.cs:186`; `BaseEnemy.cs:567`), so daily or reproducible runs are impossible today.

**Some building blocks are ready to reuse.** The game already has data catalogs, and difficulty is a `DifficultyProfile` record dictionary that run modifiers can copy (`DifficultyScaler.cs:11-88`). The HUD has `ShowEscalationBanner` and `ShowItemBanner` for toasts (`HUD.cs:327-1202`). `CreditsModal` is built in code and is a template for Achievements and Codex windows (`MainMenu.cs:159-174`). Pedestals already show a badge when an item would complete a synergy (`ItemPedestal.cs:26-40`). The C# codebase is about 22.5k lines.

**Licensed hero art is already on disk.** Four packs sit unused under `assets/licensed/craftpix`, which is git-ignored, and none is referenced in `assets/art_manifest.json`:

- *Fire Wizard*: Idle, Walk, Run, Attack_1/2, Charge, Fireball, Flame_jet, Hurt, Dead.
- *Lightning Mage*: the same set plus Light_ball and Light_charge.
- *Swordsman_lvl1* and *Swordsman_lvl2*. The Bladesmith already uses lvl3.

Their frame sizes were not checked, and neither was their licence for redistributed builds.

**Smaller debt to clean up along the way:**

- The Bloodbound Dagger can kill the player outright.
- The orphaned `HeartPickup` is never instantiated.
- `ItemsCollected` also counts actives.
- Taken pedestals and shop stock are not saved, so a continued run may re-offer a treasure pedestal. This is inferred from the code, not observed.
- The repo has no automated tests, only `docs/QA_CHECKLIST.md`.

## Six heroes, each unlocked by rehearsing its own mechanic

*Design proposal.* The roster follows the sourced cost ladder. Most heroes are cheap: a stat profile, one changed rule, or existing items. Two spend the available licensed art on one new attack mode each. One reuses both existing attack systems. Every unlock condition is shown in game as a silhouette with a hint line, can be met within about 1 to 6 runs by a player who tries, and previews the hero's mechanic, following the Brotato and Isaac pattern cited above. Stats are relative to the Wanderer (6 half-hearts, 3.5 damage, 0.40 s fire delay, speed 200, range 300). Cost tiers: 0 = data only, 1 = one rule hook, 2 = new attack mode, 3 = new attack system.

| Hero | Art | Mechanic and kit | Stats profile | Cost | Unlock condition (what it teaches) |
|---|---|---|---|---|---|
| **Pyre Acolyte** | Fire Wizard (Charge, Fireball, Flame_jet) | *Charge attack mode:* tap fires small embers, and holding for 0.8 s releases a large fireball that pierces and explodes into Burn. The innate rule is that every hit applies Burn. Starts with the new active Ember Censer. | 6 HP, 3.0 dmg (charged ×3), 0.45 s, speed 190, range 320 | 2 | **Kindling:** kill 20 burning enemies, lifetime. Teaches Burn, the Acolyte's core. Reachable through Solar Core, Caustic Flame or the starting-pool Ember Censer. |
| **Vow-Keeper** | Swordsman_lvl1 | *Health rule:* only 1 red heart container, which can never grow. Protection comes from **Wards**, which absorb one hit each; 2 Wards regenerate on room clear, and heart pickups become Wards. Melee arc reused from the Bladesmith, with parry. | 2 HP + 2 Wards, 8.0 dmg, 0.32 s, speed 220 | 1 | **Unscarred:** clear every room of one floor without taking damage. Teaches the no-hit play the Vow requires, as Isaac's two-floor no-damage unlock does. |
| **The Mummer** | Palette-swapped Wanderer or Bladesmith, picked at random | *Random kit:* each run picks a random attack mode, stats rolled ±20%, 2 random unlocked relics and 1 random active. The Eden/Paradox pattern. | Random | 0 | **Gatherer:** pick up 15 different relics, lifetime. Teaches item variety, which is what the Mummer is made of. |
| **Stormcantor** | Lightning Mage (Light_ball, Light_charge) | *Chain shots:* every shot arcs to 1 nearby enemy for 50% damage (proc coefficient 0, so arcs never trigger on-hit items). A short-cooldown static dash stuns enemies passed through. | 5 HP, 2.4 dmg, 0.28 s, speed 225, range 260 | 2 | **Chain Reaction:** kill 4 enemies within 2 seconds. Teaches crowd clearing. |
| **Tithe Warden** | Palette-swapped Swordsman_lvl2 | *Resource swap:* coins are hit points (each hit costs 3 coins; at 0 coins, the next hit kills). Enemies drop 50% more coins and shop prices are 25% lower. | 0 HP, starts with 15 coins, 3.5 dmg, 0.40 s, speed 200 | 1 | **Hoarder:** hold 30 coins at once. Teaches valuing coins over spending. |
| **The Sundered** | Wanderer and Bladesmith art, swapped per form | *Two forms on one button:* a ranged soul form (Wanderer tears) and a melee body form (Bladesmith arc). Swapping grants 0.3 s of i-frames, and both forms share items through the common hit pipeline. | 6 HP, form stats at 85% of each base hero | 3 (but all code reused) | **Two Souls, One Road:** win once with both the Wanderer and the Bladesmith. A light chain, not an all-heroes gate. |

The two existing heroes also need data-driven stat sheets and corrected menu blurbs. Their completion marks unlock hero-themed items, as Isaac's per-character marks do (see the achievement section below). For the showcase, ship **Pyre Acolyte, Vow-Keeper and the Mummer**. The Acolyte is the most impressive on screen because its art has charge and fireball animations. The Vow-Keeper reuses the melee code and introduces Wards, which the defensive items also need. The Mummer costs almost nothing once item pools exist. The Stormcantor, Tithe Warden and Sundered follow after the showcase. Palette-swapped "mastery" skins, earned with Hard and Nightmare wins, are the cheapest second layer of goals: the RoR2 mastery-skin pattern ([RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Challenges)), built with a shader recolour. Inverted "alternate" versions of existing heroes are a good later update but are out of scope here.

## Fifty-eight items, four pools, ten synergies and four transformations

### Tiers, pools and the rule that lets every item work for melee

*Design proposal.* The plan uses three quality tiers for weighting: **Common, Uncommon and Rare**. Tier odds shift by floor, in the style of Gungeon's floor table cited above:

| Floor | Common | Uncommon | Rare |
|---|---|---|---|
| 1 | 70% | 25% | 5% |
| 2 | 50% | 35% | 15% |
| 3 and deeper | 30% | 45% | 25% |

Luck shifts each Rare roll by +2 percentage points per point of Luck, which finally gives the `Luck` stat a job. Curses have no tier. They live in their own opt-in **Shrine** pool, following RoR2's separate Lunar channel. For the showcase, a "dark bargain" is a second pedestal in secret rooms that costs one heart container; a dedicated Veiled Shrine room can come later. The pools are:

- **Treasure**: the largest pool and the fallback.
- **Shop**: economy and utility items, priced by tier at 10, 15 and 22 coins.
- **Secret**: odd, high-variance items.
- **Shrine**: curses.
- **Drop tables** for trinkets and Omens.

As in Isaac, an item leaves every pool once taken and leaves the Treasure pool once seen, so a run never repeats an item. Treasure rooms show a pedestal tier frame (bronze, silver or violet) so rarity reads at a glance.

To fix the melee debt, the item system uses a **Blade Echo** rule. Stat items and on-hit, on-kill and defensive items work unchanged for any hero, because the arc and tears go through the same hit pipeline. For projectile-shaping effects:

- Multishot widens the arc by 30° per point.
- Range scales the arc radius.
- Behaviours such as pierce, bounce, split, homing and boomerang ride on a short crescent wave that every slash emits at 40% damage while the hero holds at least one such item.

This makes every current and future projectile relic meaningful for the Bladesmith, the Vow-Keeper and the Sundered.

### The item list

Unlock-column codes: "Start" means the item is in the pool on a fresh save, and A-numbers refer to the achievement table below. "(M)" marks a melee-specific translation of the effect.

| # | Name | Type | Tier | Tags | Pool | Effect | Unlock |
|---|---|---|---|---|---|---|---|
| 1 | Hollow Comet | Passive | Uncommon | Homing, Moth | Treasure | Attacks curve gently toward the nearest enemy (M: on the Blade Echo) | A14 |
| 2 | Splinterglass | Passive | Uncommon | Split | Treasure | Shots split into 2 shards (40% dmg) on first hit; shards never split again | A11 |
| 3 | Gravebloom Seed | Passive | Rare | Split, Bone | Treasure | At max range shots burst into 6 bone shards (M: arc end bursts 3) | A36 |
| 4 | Wraithglass Lens | Passive | Uncommon | Spectral | Treasure | Attacks pass through obstacles (M: +15% arc radius) | Start |
| 5 | Returning Sickle | Passive | Rare | Boomerang | Treasure | Shots return to you and can hit again on the way back | Trial |
| 6 | Swelling Ember | Passive | Uncommon | Fire | Treasure | Shots grow up to +50% size and damage over their range (M: +20% radius) | Start |
| 7 | Sermon Bell | Passive | Rare | Burst | Treasure | Every 6th attack also releases a ring of 8 shots | A13 |
| 8 | Heavy Reliquary | Passive | Common | Damage | Treasure, Shop | +1 damage, attacks 30% larger, −10% shot speed | Start |
| 9 | Thorned Rosary | Passive | Common | Blood, Bleed | Treasure | 25% chance on hit to apply Bleed (hyperbolic stacking); gives ranged heroes Bleed | Start |
| 10 | Stormglass Vial | Passive | Uncommon | Storm | Treasure | Hits arc to 1 nearby enemy for 50% (arcs cannot proc) | A4 |
| 11 | Winter's Hymn | Passive | Uncommon | Frost | Treasure | The 3rd hit on a slowed enemy freezes it for 1.5 s | Start |
| 12 | Gilded Edge | Passive | Uncommon | Greed | Shop | +0.1 damage per 5 coins held (max +2) | A20 |
| 13 | Witchfire Wick | Passive | Uncommon | Fire | Treasure | A burning enemy that dies spreads Burn to its nearest neighbour | A16 |
| 14 | Carrion Moths | Passive | Uncommon | Moth, Orbital | Treasure | 20% of kills release a moth that seeks and strikes an enemy (proc 0.5) | Start |
| 15 | Ossuary Drum | Passive | Uncommon | Bone | Treasure | 10% of kills make the corpse explode (proc 0) | A36 |
| 16 | Bloodlust Sigil | Passive | Common | Blood | Treasure | Each kill in a room gives +4% attack rate (max 10 stacks), reset on room clear | A35 |
| 17 | Lingering Shade | Passive | Common | Spirit | Treasure | Killed enemies leave an allied ghost for 3 s | A2 |
| 18 | Executioner's Brand | Passive | Uncommon | Bone | Treasure | Enemies under 20% HP take double damage | A15 |
| 19 | Vampiric Thorn | Passive | Uncommon | Blood | Secret | Every 25th kill heals half a heart | Start |
| 20 | Candle Ward | Passive | Uncommon | Ward, Moth | Treasure | Grants 1 Ward (absorbs a hit), recharges on room clear | A1 |
| 21 | Shroud of Ash | Passive | Uncommon | Fire, Dash | Treasure | Dashing leaves a burning trail for 2 s | Start |
| 22 | Bramble Mail | Passive | Common | Thorns | Treasure | Enemies that touch you take 3× your damage | Start |
| 23 | Last Vigil | Passive | Common | Blood | Treasure | At 1 heart or less: +30% damage, +15% speed | Start |
| 24 | Bone Cage | Passive | Uncommon | Bone, Ward | Treasure | +2 Wards that never recharge (shatter armour) | A17 |
| 25 | Tithe Purse | Passive | Common | Greed | Shop | At each floor start, +1 coin per 10 held (max 5) | A33 |
| 26 | Lucky Knucklebone | Passive | Common | Luck | Treasure, Shop | +2 Luck (better drops and Rare odds) | Start |
| 27 | Gravedigger's Spade | Passive | Common | Bomb | Shop | +2 bombs; the floor's secret room is marked on the map | A30 |
| 28 | Warden's Keyring | Passive | Common | Key | Shop | +2 keys; shop doors open without a key | Start |
| 29 | Gargoyle Pup | Passive | Rare | Familiar | Treasure | A familiar copies your attacks at 35% damage and inherits projectile behaviours | A31 |
| 30 | Orbiting Skull | Passive | Uncommon | Orbital, Bone | Treasure | An orbiting skull blocks bullets and deals contact damage | A5 |
| 31 | Lantern Wisp | Passive | Common | Moth, Familiar | Secret | Lights the room; the cracked wall of a secret room glows | A3 |
| 32 | Grave Moth | Passive | Common | Moth, Familiar | Treasure | Fetches dropped pickups to you | Start |
| 33 | Spectral Blade | Passive | Rare | Orbital, Blade | Treasure | A ghost sword circles you and slashes adjacent enemies | A21 |
| 34 | Shadowstep Charm | Active (timed, 4 s) | Uncommon | Dash, Spirit | Treasure | Blink 120 px toward your aim with i-frames | A25 |
| 35 | Bellshatter | Active (1 room) | Common | Stun | Treasure | Stuns enemies within 140 px for 1.5 s and deals 5 damage | Start |
| 36 | Mirror of Rebuke | Active (3 rooms) | Uncommon | Ward | Treasure | Reflects every enemy projectile on screen | A27 |
| 37 | Rite Candle | Active (single use) | Rare | Fate | Secret | Rerolls every pedestal in the room | A18 |
| 38 | Gravecall Horn | Active (6 rooms) | Rare | Spirit, Familiar | Treasure | Summons 3 allied ghosts for 8 s | A32 |
| 39 | Coin-Eater Idol | Active (costs 5 coins) | Common | Greed | Shop | Pay 5 coins to heal 1 heart | A38 |
| 40 | Crimson Chalice | Active (costs ½ heart, never lethal) | Uncommon | Blood | Secret | +50% damage for 8 s | A40 |
| 41 | Ember Censer | Active (2 rooms) | Common | Fire | Treasure | A ring of fire around you for 4 s burns what it touches | Start |
| 42 | Cracked Bell | Trinket | Common | Stun | Drop | 8% chance on hit to stun for 0.5 s | A19 |
| 43 | Moth-Eaten Glove | Trinket | Common | Moth | Drop | Pickups drift toward you | Start |
| 44 | Wax Seal | Trinket | Uncommon | Active | Drop | Your active item starts each floor with +1 charge | A39 |
| 45 | Corroded Spur | Trinket | Common | Damage | Drop | +25% damage against champions | A37 |
| 46 | Pilgrim's Token | Trinket | Uncommon | Greed | Drop | Shops stock 1 extra consumable slot | A41 |
| 47 | Gallows Reprieve | Trinket | Rare | Ward | Secret | Once per floor a lethal hit leaves you at half a heart instead | A29 |
| 48 | Omen of the Lantern | Consumable | Common | Map | Drop, Shop | Reveals the whole floor map | A39 (family) |
| 49 | Omen of the Hearth | Consumable | Uncommon | Health | Drop, Shop | Fully heals | A39 |
| 50 | Omen of the Gate | Consumable | Uncommon | Travel | Drop, Shop | Teleports you to the treasure room | A39 |
| 51 | Omen of Plenty | Consumable | Rare | Fate | Drop | The next pedestal offers a choice of 2 | A39 |
| 52 | Omen of the Veil | Consumable | Uncommon | Ward | Drop, Shop | 6 s of invulnerability | A39 |
| 53 | Hollowed Heart | Curse | — | Blood, Cursed | Shrine | +2 damage, −1 max heart | Start |
| 54 | Pact of Hunger | Curse | — | Blood, Cursed | Shrine | Every 15th kill heals half a heart; hearts never drop | A26 |
| 55 | Gambler's Eye | Curse | — | Greed, Cursed | Shrine | Coin drops doubled; shop prices +50% | A34 |
| 56 | Blindfold Veil | Curse | — | Spectral, Cursed | Shrine | Attacks pierce and pass through obstacles; −30% range | Start |
| 57 | Bargain of Bones | Curse | — | Bone, Cursed | Shrine | Actives charge twice as fast; each use costs half a heart | A34 |
| 58 | Ember Covenant | Curse | — | Fire, Cursed | Shrine | All hits Burn; burning enemies deal double contact damage to you | A28 |

The mix is 33 passives, 8 actives, 6 trinkets, 5 consumables and 6 curses. Some notes on the design choices:

- **Actives** cover eight different charge rules (timed, 1, 2, 3 and 6 rooms, single use, coin cost, health cost), copying Isaac's cheapest source of active-item variety.
- **Picking up an active** should drop the held one on the floor instead of destroying it, as the code does today (`ItemPedestal.cs:312-318`). That creates the swap decision Isaac relies on.
- **Trinkets** need one new slot and **Omens** need one consumable slot. Both are self-contained subsystems, which is why the roadmap places them after the showcase.
- **Pure stat items** stay under 15% of the list, and each changes how the attack looks or behaves. This follows the "difference in kind" finding.
- **Fresh-save pool:** 18 new items plus all 16 existing ones are available on a new save. The other 40 unlock through achievements, trials and the capstone path. Early unlocks deliberately add synergy-forming items such as the Stormglass Vial and Candle Ward, following the advice that first unlocks should expand the pool dramatically.

All existing relics also get tags so they join sets: Solar Core gets Fire, Viper Fang Poison, Frost Needle Frost, Death Scythe Pierce and Bone, Rubber Core Bounce, and the Bloodbound Dagger Blood.

### Ten named synergies and four transformations

*Design proposal.* Named synergies follow Gungeon's model: an arrow or sigil above the player, a name banner, and partner items marked in the pause Codex. Veilbound's existing pedestal badge and `ShowEscalationBanner` already cover two of those three. Each synergy changes behaviour rather than adding stats.

| Synergy | Requires | Effect |
|---|---|---|
| Arcing Ricochet | Rubber Core + Stormglass Vial | Every bounce releases a lightning arc |
| Pyre Harvest | Witchfire Wick + Ossuary Drum | Corpse explosions ignite everything they hit |
| Gargoyle's Gaze | Gargoyle Pup + Hollow Comet | The familiar's shots home and pierce |
| Usurer's Blade | Tithe Purse + Gilded Edge | Interest cap raised to 10; Gilded Edge cap raised to +3 |
| Frozen Hour | Orbiting Skull + Hourglass of Time | During the slow, orbitals spin twice as fast and freeze what they touch |
| Bloodletter | Thorned Rosary + Bloodlust Sigil | Each Bleed burst grants a Bloodlust stack and refills Rally HP |
| Glass Requiem | Splinterglass + Death Scythe | Split shards pierce |
| Tolling Dusk | Sermon Bell + Cracked Bell | Burst rings always stun |
| Comet Pyre | Swelling Ember + Solar Core | Shots that reach max range explode in fire |
| Veilwalker | Shadowstep Charm + Astral Boots | A kill within 1 s of blinking resets the blink |

Set transformations count **distinct** items with a tag. They trigger at 3, change the hero's look, and are **sticky** once earned. That combines Isaac's transformation model with the anti-exploit rule from the architecture notes.

| Set | Members (any 3) | Transformation |
|---|---|---|
| Mothkin | Hollow Comet, Carrion Moths, Candle Ward, Lantern Wisp, Grave Moth | Pale wing aura; attacks shed light motes (20% dmg); +60 range; secret walls glow |
| Bloodsworn | Thorned Rosary, Bloodlust Sigil, Vampiric Thorn, Last Vigil, Crimson Chalice, Bloodbound Dagger | Crimson trail; Rally window 2.5 s → 4 s; heal half a heart on any room cleared after being hit |
| Ossuary | Death Scythe, Gravebloom Seed, Ossuary Drum, Executioner's Brand, Bone Cage, Orbiting Skull | Bone-plated look; +1 Orbiting Skull; taking a hit releases 6 bone shards |
| Ashbound | Solar Core, Swelling Ember, Witchfire Wick, Shroud of Ash, Ember Censer | Ember particles; immune to fire contact; Burn ticks 30% faster |

## Forty-three achievements on a horizontal unlock spine

### The achievement list

*Design proposal.* The mix follows the sourced guidance. About a quarter of the achievements mark progress, a quarter are mastery (completion marks), and the rest are challenge, discovery, cumulative and a few gentle quirky goals. Every achievement pays out, and the names are encouraging rather than mocking, per Blair. **Five unlocks come within the first 2 to 3 runs, even on losses** (A1-A5). Heroes arrive over roughly runs 3 to 8. Cumulative counters are calibrated to 10 to 20 runs of normal play and show progress bars. Three achievements (A26, A28, A40) use the "hint" state, with the name visible and the condition shown as a riddle. Everything that grants a hero is fully visible.

| # | Achievement | Condition | Kind | Pace | Grants |
|---|---|---|---|---|---|
| A1 | First Descent | Reach floor 2 | Progress | Runs 1-2 | Candle Ward |
| A2 | Death Is a Door | Die for the first time | Quirky | Run 1 | Lingering Shade |
| A3 | Hidden Door | Find a secret room | Discovery | Runs 1-3 | Lantern Wisp |
| A4 | First Rite of Union | Activate any synergy | Discovery | Runs 1-3 | Stormglass Vial |
| A5 | Crypt Breaker | Defeat the floor-1 boss | Progress | Runs 1-3 | Orbiting Skull |
| A6 | Gatherer | Pick up 15 different relics (lifetime) | Cumulative | Runs 3-5 | **The Mummer** |
| A7 | Kindling | Kill 20 burning enemies (lifetime) | Teaching | Runs 2-6 | **Pyre Acolyte** |
| A8 | Unscarred | Clear every room on one floor without taking damage | Challenge | Mid | **Vow-Keeper** |
| A9 | Chain Reaction | Kill 4 enemies within 2 seconds | Teaching | Runs 2-5 | **Stormcantor** |
| A10 | Hoarder | Hold 30 coins at once | Teaching | Runs 3-6 | **Tithe Warden** |
| A11 | Into the Sanctum | Reach floor 3 | Progress | Runs 2-4 | Splinterglass |
| A12 | Veil Piercer | Win a run on any difficulty | Progress | Mid | Hard difficulty; 10 Soul Ash |
| A13 | Beyond the Veil | Take the trapdoor and reach floor 4 | Progress | Mid | Sermon Bell |
| A14 | Wanderer's Mark | Win as the Wanderer | Mastery | Mid | Hollow Comet |
| A15 | Bladesmith's Mark | Win as the Bladesmith | Mastery | Mid | Executioner's Brand |
| A16 | Pyre Acolyte's Mark | Win as the Pyre Acolyte | Mastery | Mid | Witchfire Wick |
| A17 | Vow-Keeper's Mark | Win as the Vow-Keeper | Mastery | Late | Bone Cage |
| A18 | Mummer's Mark | Win as the Mummer | Mastery | Mid | Rite Candle |
| A19 | Stormcantor's Mark | Win as the Stormcantor | Mastery | Mid | Cracked Bell |
| A20 | Tithe Warden's Mark | Win as the Tithe Warden | Mastery | Late | Gilded Edge |
| A21 | Sundered's Mark | Win as the Sundered | Mastery | Late | Spectral Blade |
| A22 | Two Souls, One Road | Win with both the Wanderer and the Bladesmith | Mastery | Mid-late | **The Sundered** |
| A23 | Hard Road | Win on Hard with any hero | Mastery | Late | Nightmare difficulty; Trials menu |
| A24 | Nightmare's End | Win on Nightmare | Mastery | Late | "Veilbound" title; gilded portrait frames |
| A25 | Swift Rite | Defeat the floor-1 boss within 4 minutes of the run start | Challenge | Mid | Shadowstep Charm |
| A26 | Abstinent | Reach floor 3 without picking up a heart | Challenge (hint) | Mid | Pact of Hunger |
| A27 | Deflector | Deflect 50 enemy projectiles with sword slashes (lifetime) | Teaching | Runs 2-6 | Mirror of Rebuke |
| A28 | Glass Vow | Win with max HP of 2 hearts or less | Challenge (hint) | Late | Ember Covenant |
| A29 | Last Breath | Clear a room while at half a heart | Challenge | Mid | Gallows Reprieve |
| A30 | Secret Keeper | Find 10 secret rooms (lifetime) | Cumulative | Mid | Gravedigger's Spade |
| A31 | Synergist | Discover 8 different synergies (lifetime) | Discovery | Late | Gargoyle Pup |
| A32 | Transfigured | Complete any set transformation | Discovery | Mid | Gravecall Horn |
| A33 | Patron of the Broker | Buy 10 shop items (lifetime) | Cumulative | Mid | Tithe Purse |
| A34 | Shrine-Touched | Accept a dark bargain | Discovery | Mid | Gambler's Eye; Bargain of Bones |
| A35 | Slayer | Kill 500 enemies (lifetime) | Cumulative | Runs 4-8 | Bloodlust Sigil |
| A36 | Reaper's Tally | Kill 2,500 enemies (lifetime) | Cumulative | Late | Ossuary Drum; Gravebloom Seed |
| A37 | Champion's Bane | Kill 25 champions (lifetime) | Cumulative | Mid | Corroded Spur |
| A38 | Wrecker | Destroy 100 obstacles (lifetime) | Cumulative | Mid | Coin-Eater Idol |
| A39 | Persistent | Finish 10 runs, any result | Cumulative | Mid | Omen consumables (5 cards); Wax Seal |
| A40 | Blood Price | Use the Bloodbound Dagger 10 times (lifetime) | Quirky (hint) | Mid | Crimson Chalice |
| A41 | Archivist | Discover 40 items in the Codex | Discovery | Late | Pilgrim's Token |
| A42 | Daily Devotion | Finish a daily seeded run | Mode | Post-showcase | Daily portrait frame; 5 Soul Ash |
| A43 | Veilbound | Earn the Normal mark with all 8 heroes | Capstone | Late | Golden title; alternate menu backdrop |

Each achievement also pays 1 to 10 Soul Ash, scaled by difficulty: the Risk of Rain 2 pattern of challenge plus currency, cited above. A40 relies on fixing the Dagger's self-kill bug first, so the achievement rewards using a risky item, not dying to a defect.

### The difficulty ladder, completion marks and trials

*Design proposal.* The plan turns Normal, Hard and Nightmare into a gated ladder in the Slay the Spire and Brotato style: Hard opens on the first win (A12) and Nightmare on the first Hard win (A23). Accounts that already have runs recorded should be grandfathered, and the jury profile gets a debug "unlock all" switch.

Each hero gets a **completion grid** on the character-select screen with three marks: a floor-3 win on Normal, Hard and Nightmare. Following Isaac's rule, a higher mark also awards the lower ones, and frames are coloured by difficulty: iron, crimson and violet. The Normal mark grants the hero's themed item (A14-A21). The Hard mark grants a palette skin, and the Nightmare mark a gilded frame.

After the showcase, six **Trials** reuse the `DifficultyProfile` pattern as fixed modifier runs, each with its own unlock:

- Glass Pilgrimage: 1 heart, ×2 damage. Grants the Returning Sickle.
- Pauper's Road: no shops.
- Lightless Descent: no map.
- Bloodtide: no heart drops; you heal only through Rally.
- Oath of Steel: Bladesmith only, no dash.
- Ember Rite: start with Solar Core and the Ember Covenant curse.

A Heat-style stacked-modifier layer above Nightmare is cheap endgame content later, because the same profile fields can stack: enemy HP, enemy damage, heart drops, shop prices and starting HP.

### Soul Ash buys sideways options, never stats

*Design proposal.* Soul Ash is earned per run in proportion to performance: floors reached, bosses killed and a victory bonus, multiplied by 1.0, 1.5 or 2.0 for difficulty. Achievements add to it. Per the sourced advice, it scales with performance and not only with wins. It is spent in a main-menu **Reliquary** window; no hub scene is needed. There are three sinks, all horizontal:

- **Vestments.** Two alternate starting loadouts per hero, chosen before the run. For example, the Wanderer can start with Lucky Knucklebone instead of the extra bomb. These are sidegrades, as with Hades' mutually exclusive Mirror perks.
- **Palette cosmetics.**
- **Pool curation.** Seal up to 5 unlocked items out of your pools, or pay to "consecrate" a specific unlocked item so it can appear. This is Gungeon's agency over the pool, and it answers the dilution complaint.

No sink raises damage, HP or speed. That keeps runs comparable, so wins stay readable as skill, which matters for a game with a ranked cloud leaderboard.

**Leaderboard fairness rules.** Every submitted run records hero, difficulty, mode, vestment ID, seed and item IDs. Boards are split by difficulty and mode; the Worker already filters by difficulty and hero (`backend/src/index.js:300-321`). The daily seeded run forces the default vestment and disables pool curation. The **daily run** gets the same seed for everyone on a UTC date, one ranked attempt, a fixed hero and one Trial-style modifier. Its board is partitioned as `daily:YYYY-MM-DD`. It gives players a reason to return without any new content, and it reuses the existing account and leaderboard backend.

### Presentation reuses widgets the game already has

*Design proposal, built from the sourced UI patterns.*

- **Unlock toasts during a run** use the existing `ShowEscalationBanner`, queued so they never block combat.
- **The GameOver screen** (`scripts/ui/GameOverScreen.cs`) gains a parchment card per unlock earned that run ("now appears in runs"), plus the 2 or 3 nearest in-progress goals with progress bars. That turns a loss into visible progress.
- **Character select** becomes a carousel. Locked heroes appear as dark silhouettes with their hint line, and unlocked heroes show their completion grid. Blurbs are generated from `CharacterDef`, so they can never drift from the code again.
- **The Achievements window** follows the `CreditsModal` pattern. It groups achievements by category with four states: unlocked (art plus date), visible-locked (greyed, with condition and progress), hint (name plus riddle) and secret (a counter).
- **The Codex window** shows undiscovered items as darkened silhouettes using the existing `ItemIcons`. Each entry shows "unlocked by", plus a synergy page with partner hints.

## The architecture changes that make all of it cheap

*Design proposal, grounded in the cited engineering sources and the repo audit.*

**Keep C# registries, but give everything a stable ID.** Godot 4.7 `[GlobalClass]` Resources give typed assets you can edit in the inspector ([Godot 4.7 docs](https://docs.godotengine.org/en/4.7/tutorials/scripting/c_sharp/c_sharp_global_classes.html)). However, a renamed `[Export]` silently drops stored values, and AI edits to `.tres` files can corrupt the `uid://` and `ExtResource` IDs. For a solo developer working with an AI assistant, typed C# records that `dotnet build` checks are safer. Following the Type Object pattern ([Game Programming Patterns](https://gameprogrammingpatterns.com/type-object.html)), each item becomes data that references reusable behaviours, with a small custom class as the escape hatch for unique effects. In practice:

- Every item, character, synergy and achievement gets a snake_case `Id` constant.
- Synergies, pools, saves and unlocks reference those IDs, never display names.
- A startup validation pass, also run as a unit test, asserts that IDs are unique, every reference resolves, no locked content is orphaned, and every icon exists.
- `SavedRunData` moves to version 3 with `RelicIds`, `RemovedFromPools` and RNG state. A name-to-ID map loads version-2 saves.

The core record shape:

```csharp
public sealed record ItemDef(string Id, string Name, string Description, ItemKind Kind,
    ItemQuality Quality, ItemTag Tags, string[] Pools, IReadOnlyList<IItemEffect> Effects,
    string UnlockId = null, ChargeRule Charge = null);
public sealed record CharacterDef(string Id, string Name, IReadOnlyDictionary<Stat,float> BaseStats,
    HealthKind Health, string AttackModeId, string[] StartingItemIds, string StartingActiveId,
    IReadOnlyList<IItemEffect> Passives, ItemTag BannedTags, string ActorId, string UnlockId);
```

The table maps each component to the code it replaces and gives a rough effort for one developer with an AI assistant.

| Component | What it does | Replaces / touches | Effort |
|---|---|---|---|
| `CharacterDef` + `IAttackMode` strategy (`tears`, `melee_arc`, `charge`, `chain`, `dual_form`) | Removes every `if (Bladesmith)`; heroes become data | `GameManager.cs:5-9`; `PlayerController.cs:103-128, 549-591`; `MainMenu.cs:260-416`; Worker `VALID_CLASSES` generated from a shared ID list | 3-4 d |
| `GameEvents` hub (plain C# events) with mutable contexts: `Shoot`, `PreHit`/`Hit`, `Kill`, `PlayerDamaged` (cancellable for Wards), `RoomEnter`/`RoomClear`, `Pickup`, `ItemAcquired`, `SynergyActivated`, `Purchase`, `SecretFound`, `ActiveUsed`, `RunEnded(summary)` | One place for item effects and achievements to listen; testable without the engine | New file; raise from `ItemPedestal.cs:296, 310-325`, `SynergyData.cs:84`, `RoomManager.cs:785-790`, `BaseEnemy` death | 2 d |
| `StatBlock` modifier stack (Flat → summed PercentAdd → PercentMult → clamp; dirty flags; `RemoveFrom(source)`) | Per-hero base stats, multiplicative items, temporary buffs | `PlayerStats.cs`; `ItemData.ApplyTo` (`ItemData.cs:156-180`); store fire rate as shots per second internally | 2-3 d |
| Shared hit pipeline + `IProjectileBehaviour` list (pierce, bounce, split, homing, boomerang; `OnSpawn`/`OnTick`/`OnHit`/`OnExpire`) + Blade Echo | Items work for melee; split children never re-split | `Projectile.cs`, `SwordSlashArc.cs`, `PlayerController.Shoot`; replaces `GrantsPiercing`/`GrantsBouncing` and synergy flags | 4-5 d |
| Proc guard on `HitContext` (`ProcCoefficient`, `ProcDepth`, `ProcMask`; max depth 2; DoT ticks at 0) | Prevents infinite chains, as RoR2's coefficient 0.0 does | Damage path in `BaseEnemy.TakeDamage` | 1 d |
| Status list instead of single slot | Status relics stack instead of replacing each other | `PlayerStats.cs:44`; `ItemData.cs:169`; `StatusEffectManager.cs` | 1 d |
| `ItemPool` + `RunRng` (weighted by tier × floor × Luck; remove on take or seen; filler fallback; one RNG stream per subsystem, seeded with FNV-1a, never `string.GetHashCode`) | Tiers, no duplicates, reproducible seeds | `ItemData.cs:184-188`; `ItemPedestal.cs:69-80`; `RoomManager` spawns; later floor generation and drops | 3 d |
| `SynergyTracker` with `SetSynergy` (N items) and `TagThreshold` (sticky transformations) | Generalises the pairs; one re-evaluation path replaces `Apply`/`RestoreFlags` | `SynergyData.cs:70-137` | 2 d |
| `ProgressionManager` autoload + `AchievementService` (lifetime and run counters; condition records `CounterAtLeast`/`EventMatch`/`AllOf`; key-to-achievement index; namespaced unlock IDs `item:`, `char:`, `mode:`; writes batched at room clear and run end) | Achievements, unlocks, codex; pools read unlocks at run start only, so mid-run unlocks never change a seed | `project.godot:18-23`; `GameOverScreen.cs`; `MainMenu.cs` | 4-5 d |
| SQLite migrations via `PRAGMA user_version`, WAL, `quick_check` at startup, rotating backups; guest profile row | Persistent, profile-scoped progress, guests included | `DatabaseManager.cs:142-215`; legacy tables become migration-0 baseline | 2 d |
| Cloud progress sync (`POST /api/progress/sync`, one D1 `batch()`) | Cross-device progress | `backend/src/index.js`, `backend/schema.sql`, `CloudApiClient.cs` | 3-4 d |
| `Veilbound.Core` code with no engine dependency + xUnit test project | Regression safety while content grows | New projects, or link `scripts/core/**` into the test project | 2 d setup, then ongoing |

**The persistence design follows documented SQLite and D1 behaviour.**

- SQLite reserves `user_version` for application use and warns never to write `schema_version` ([SQLite PRAGMA docs](https://www.sqlite.org/pragma.html)).
- Numbered migrations apply in order, each in a transaction, with the new version set as an integer formatted into the SQL. `PRAGMA user_version` does not accept bound parameters ([rusqlite_migration](https://docs.rs/crate/rusqlite_migration/latest); [Coddy](https://coddy.tech/docs/sqlite/migrations)).
- WAL with `synchronous=FULL` is fully ACID ([SQLite PRAGMA docs](https://www.sqlite.org/pragma.html)), and writes to the progression tables are rare enough that the cost is negligible.
- On the server, D1's `batch()` runs its statements in one transaction and rejects explicit `BEGIN` ([Cloudflare D1 docs](https://developers.cloudflare.com/d1/worker-api/d1-database/)).

The local schema adds six profile-scoped tables: `profile`, `unlock`, `achievement`, `stat_counter`, `codex_seen` and `completion_mark`, plus `sync_state`. `RunScores` gains `Mode`, `Seed`, `VestmentId` and `ItemIds` columns.

Merge rules keep sync conflict-free because every value only grows:

- Unlocks, achievements, codex entries and marks merge by **set union**, keeping the earliest timestamp.
- Lifetime counters merge by **max** per key, or as per-device G-counters if playing on several devices matters.
- Soul Ash is never synced as a balance. It syncs as two grow-only totals, *earned* and *spent*, and the balance is derived.

On first login, the game asks whether to merge guest progress into the account. Anti-tamper stays at student-project level: server-side plausibility checks (counter growth per sync, score bounded by duration) and seed plus item IDs on submissions so outliers can be flagged. No obfuscation. These merge rules are standard grow-only CRDT reasoning; the notes found no game-specific source for them.

**Testing targets the logic most likely to break silently as content grows,** per Crooks's warning. Engine-free xUnit tests should cover:

- Stat-stack ordering and clamps, table-driven.
- Data validation for references and orphans.
- Pool determinism: the same seed gives the same sequence, removed items never return, and an empty pool falls back to filler.
- The proc guard and split recursion.
- Achievements fired once from synthetic event replays.
- Merge commutativity, idempotence and associativity.
- Migrations run on `:memory:` and on a checked-in fixture of the old database.

A headless test scene that spawns the player with a list of item IDs and fires N shots covers integration. GdUnit4's current C# setup could not be verified because its docs returned 404, so check its README before adopting it.

Three risks are still open:

- `System.Random`'s cross-version determinism was not verified, so use Godot's `RandomNumberGenerator` with saved state for seeds.
- `VACUUM INTO` needs SQLite 3.27 or later, and the version bundled with Microsoft.Data.Sqlite 8.0.11 was not checked.
- The licensed art packs are git-ignored, so every build machine needs them, and their redistribution terms were not checked.

## Build the spine in three weeks, show it off in eight

*Design proposal.* The estimates assume about 5 focused days a week for one developer plus an AI assistant. The assistant compresses boilerplate and registry entries, but not balancing, play-testing or debugging feel, so the estimates carry roughly ±30% uncertainty. The developer's real weekly hours are unknown. The order puts **seeded RNG early on purpose**: besides enabling the daily run, it makes the showcase demo **reproducible**. A fixed seed with a prepared jury profile means the planned synergy, transformation and unlock moments happen on cue, live.

| Phase | Weeks | Deliverables | Effort | Why this order |
|---|---|---|---|---|
| 0. Foundations | 1 | Stable IDs and save v3; `CharacterDef` replacing enum checks; corrected menu blurbs; Worker hero list from data; `GameEvents` with the missing events; test project skeleton with validation tests | 5 d | Unblocks everything; fixes the leaderboard-corruption risk before any new hero ships |
| 1. Effect pipeline | 2-3 | `StatBlock`; status list; shared hit pipeline with projectile behaviours and Blade Echo; proc guard; `ItemPool` + `RunRng` with tiers and Luck; `SynergyTracker`; pedestal tier frames; active swap-drop | 9 d | Fixes the melee debt; makes each later item mostly a data entry |
| 2. Content wave 1 | 3-5 | Pyre Acolyte (charge mode, new art), Vow-Keeper (Wards), Mummer; about 30 items, prioritising visible "difference in kind" effects (Hollow Comet, Splinterglass, Stormglass Vial, Sermon Bell, Shroud of Ash, Gargoyle Pup, Orbiting Skull, Carrion Moths, Candle Ward, Swelling Ember, 4 actives across charge types, 2 curses as secret-room bargains); 6 synergies; Mothkin and Ashbound sets | 11 d | The most visible jump in variety for the showcase |
| 3. Progression | 5-7 | Migrations and guest profile; `ProgressionManager` + `AchievementService` with the 26 achievements whose rewards exist by then (A1-A8, A11-A18, A23-A25, A27, A30-A35); unlock gating; difficulty ladder; character carousel with silhouettes and completion grids; Achievements window; toasts; GameOver unlock cards and progress bars | 10 d | Turns content into a goal structure the jury can watch unlock |
| 4. Showcase polish | 8 | Balance pass; jury profile and "unlock all" debug switch; seeded demo route; bug bash; demo recording; architecture diagram | 5 d | Reliability on demo day |
| 5. Cloud and daily | 9-10 | D1 progress tables, `/api/progress/sync` with merge rules, guest-to-account merge; daily seeded run and partitioned boards; plausibility checks | 8 d | Shows the full-stack scope at the defense |
| 6. Content wave 2 | 10-13 | Stormcantor, Tithe Warden, Sundered; the remaining ~28 items including the trinket slot, Omen consumables and all curses; remaining synergies; Bloodsworn and Ossuary sets; remaining achievements | 14 d | Completes the roster and item list |
| 7. Meta and trials | 13-15 | Soul Ash, Reliquary (vestments, cosmetics, pool curation), 6 Trials, Codex window, palette mastery skins | 8 d | Endgame depth with no new art |
| 8. Defense prep | 15-16 | Test-coverage report, design document from this plan, final balance | 4 d | The examiners grade the reasoning as well as the game |

The plan totals about **40 days to the showcase** and about **74 days overall**. That fits roughly 15 weeks with a small buffer but no slack for illness or exams. If the schedule slips, cut in this order:

1. Trials.
2. Pool curation.
3. Trinkets.
4. Omens.
5. The Sundered.
6. Cloud sync. Local progress is enough for the showcase.

Never cut the foundation phase. Every hero and item added before it multiplies the hard-coded checks that the foundation removes.

## Conclusion

The research turns the question around. Veilbound's bottleneck is not ideas for content. It is that the current code turns each idea into another special case, and the melee hero already shows the cost, with most relics dead on him. The cheapest, most impressive expansion therefore puts the refactor first, because once heroes are attack-mode strategies and items are lists of reusable effects, a new hero or item is mostly a registry entry. The same event hub feeds item effects, achievements and run telemetry, so one investment pays three times. The best-regarded roguelites gate content behind feats that teach it and keep permanent progression horizontal, and both choices suit Veilbound's constraints: they cost less to build than stat trees, and they keep its ranked cloud leaderboard meaningful.

The plan also leaves the student with a defensible engineering story beyond the game itself. Typed data validated at build time, deterministic seeds, monotonic merge rules and tests replaying synthetic events are exactly the decisions a diploma panel can probe. The seed doubles as a demo-reliability tool on showcase day. One question this research cannot answer is balance: no source gives safe numbers for a 74-item, 8-hero pool. Phase 4 and the post-showcase content wave should treat every value in this plan as a first draft for play-testing.
