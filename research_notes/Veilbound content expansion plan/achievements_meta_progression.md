# Achievements, Unlock Trees and Meta-Progression in Roguelites (and how to present them in UI)

Scope: inform ~30-50 achievements mapped to unlocks plus a meta-progression layer for a small Isaac-like gothic twin-stick roguelite (3 floors, 2 heroes, Normal/Hard/Nightmare, local SQLite save + cloud accounts/leaderboard). Bosses are out of scope as content, but conditions may reference existing bosses. Mechanics and principles only; no names or art to be copied.

Research note: Fandom wikis (Isaac, RoR2, StS, Vampire Survivors) returned HTTP 402 to automated fetches, so wiki.gg / community-wiki mirrors were used instead. Several sources are older guides (2016-2024); flagged where relevant.

## Achievement-as-unlock design in reference games (with concrete examples)

### Takeaway
The strongest reference models tie almost every achievement to a concrete reward (item, character, mode, difficulty tier) and mix four condition families: per-character "beat boss X" completion grids (Isaac, Brotato, StS), cumulative counters (kills, deaths, gold), skill/constraint feats (no-damage floors), and quirky discovery/behaviour triggers. Difficulty ladders (StS Ascension, Dead Cells Boss Cells, Brotato Danger, Hades Heat) are themselves unlock chains: win at level N to open N+1.

### Cited Findings
**The Binding of Isaac (Rebirth/Repentance/Repentance+)**
- Isaac has 641 unlockable "secrets" with Repentance+ (637 in Repentance, 4 more in Repentance+); on PC each Steam achievement maps 1:1 to an in-game secret, and a stats-screen keybind can sync in-game unlocks to Steam. — [Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Achievements are earned by completing challenges, reaching milestones, hidden goals, or unlocking items; rewards are items, characters, challenges (e.g. "Unlocked Challenge #4"), bosses or co-op babies. — [Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Early/easy examples: beat Chapter 1 → item; beat Chapter 1 without taking damage → achievement only; destroy 10 Tinted Rocks → item; complete 2 floors in a row without damage → unlocks a character (Samson); don't pick up hearts for 2 floors in a row → unlocks a character (Eve). — [Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Cumulative examples: defeat Mom's Heart 8 times → item; 11 times → unlocks a new boss variant; die 100 times → item; destroy 100 poops → item; defeat the Chapter-5 boss 10 times → new womb boss. — [Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Quirky examples: hold 55 coins at once → unlocks a character (Cain); donate 10 coins to the donation machine → item; take 10 angel-room items → unlocks a boss; achieve a transformation (Beelzebub) → achievement; die in a Sacrifice Room while holding a specific item → unlocks a character (The Lost). — [Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Completion Marks: each character has a grid of marks shown on a post-it note on the character-select screen; one mark per major end boss/mode (Mom's Heart, Isaac, ???, Satan, The Lamb, Mega Satan, Boss Rush, Hush, Ultra Greed/Greedier, Delirium, Mother, The Beast, plus "all Hard marks"). Count grew from 12 (Rebirth) → 17 → 20 → 24 (Repentance). — [Isaac wiki.gg: Completion Marks](https://bindingofisaacrebirth.wiki.gg/wiki/Completion_Marks)
- Normal-mode marks render solid black; Hard-mode marks are outlined in red; earning a Hard mark also awards the Normal mark. — [Isaac wiki.gg: Completion Marks](https://bindingofisaacrebirth.wiki.gg/wiki/Completion_Marks)
- Each mark unlocks a character-themed item, e.g. Isaac: Heart → a co-op baby, Isaac boss → a tears item, ??? → The D20, Satan → Mom's Knife, Lamb → Missing Poster, Boss Rush → Isaac's Head; Magdalene has a parallel set (Guardian Angel, Celtic Cross, Maggy's Bow, etc.). — [Isaac wiki.gg: Completion Marks](https://bindingofisaacrebirth.wiki.gg/wiki/Completion_Marks)
- Capstone: the "all Hard marks with The Lost" unlocks Godhead; Tainted characters use a reduced, different mark table (one secret for timed bosses, one for main-path bosses). — [Isaac wiki.gg: Completion Marks](https://bindingofisaacrebirth.wiki.gg/wiki/Completion_Marks)
- Item pool mechanics: nearly all items weight 1; seeing an item removes it from (most) pools; touching an item removes it from all pools; exhausted pools fall back to the Treasure Room pool. — [Isaac wiki.gg: Item pool](https://bindingofisaacrebirth.wiki.gg/wiki/item_pool)
- Players note that "a lot of good items are locked behind achievements," so a new save's pool is "relatively small and weak." — [Steam discussion (Isaac)](https://steamcommunity.com/app/250900/discussions/0/1741140686416098205)

**Risk of Rain 2**
- ~205 Challenges (by tally of the wiki page): Survivors 14, Items 30, Equipment 14, Skills 65, Skins 62, Artifacts 20. Every challenge permanently unlocks content (survivor, alternate skill, skin, item/equipment added to drop pools) and also pays 1-10 Lunar Coins (a meta-currency). — [RoR2 wiki.gg: Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)
- Example conditions → rewards: complete a Teleporter event → item (Armor-Piercing Rounds); complete the first Teleporter 5 times → survivor (MUL-T); complete 30 stages (cumulative) → survivor (Engineer); beat the game → survivor (Captain); defeat 3000 enemies → item; defeat 500 elites → item; deal 5000 damage in one shot → item; complete 20 stages in one run → item; fail a Shrine of Chance 3 times in a row → item ("Is This Bugged?"); die 20 times → equipment ("I Love Dying!"); collect $30,480 total gold → equipment; repair 30 drones → equipment; beat the game on Monsoon (hardest) → item, 10 coins. — [RoR2 wiki.gg: Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)
- Skill unlocks are character-specific feats (e.g. Huntress: carry 12 Crowbars at once; Commando: fully charge first teleporter in under 5 minutes); skins are "Mastery" unlocks for beating the game on the hardest difficulty as that character. — [RoR2 wiki.gg: Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)
- Some per-character challenges can't be completed if the run swaps characters (edge case to handle in tracking logic). — [RoR2 wiki.gg: Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)

**Dead Cells (Boss Stem Cells ladder)**
- 5-level ladder; first Boss Cell from beating a final boss with 0 active, then each subsequent cell by beating it with N active; levels named Hard → Very Hard → Expert → Nightmare → Hell. — [Dead Cells wiki.gg: Boss Stem Cells](https://deadcells.wiki.gg/wiki/Boss_Stem_Cells)
- Each level primarily squeezes healing (fountains → flask refills → none), raises enemy tier/density, adds enemy behaviours (wider detection, teleporting), and at max adds a time-pressure mechanic (Malaise) and extra stage. Rewards scale: enemy cell drops double/triple, item levels +1/+3, new blueprints and bonus doors exclusive to higher levels. — [Dead Cells wiki.gg: Boss Stem Cells](https://deadcells.wiki.gg/wiki/Boss_Stem_Cells)

**Slay the Spire (Ascension)**
- 20 cumulative Ascension levels, unlocked per character: beat the Act 3 boss to unlock Ascension, then each win unlocks the next level; any unlocked level can be selected. — [StS wiki.gg: Ascension](https://slaythespire.wiki.gg/wiki/Ascension)
- Modifier pattern is a reusable template: more elites; enemy/elite/boss damage up; less post-boss healing; start with less HP; enemy/elite/boss HP up; start with a curse card; fewer potion slots; fewer upgraded drops; less gold; lower max HP; harsher events; pricier shops; harder movesets (normal → elite → boss); final: double boss. — [StS wiki.gg: Ascension](https://slaythespire.wiki.gg/wiki/Ascension)

**Brotato (Danger levels + character wins)**
- Only Danger 0 at start; winning at each level unlocks the next, up to Danger 5; one win per level with any character suffices. — [TrueAchievements walkthrough](https://www.trueachievements.com/game/Brotato/walkthrough); [Steam discussion](https://steamcommunity.com/app/1942280/discussions/0/6975585154581530066)
- Several characters unlock by winning at a given Danger (Danger 0 → One Armed … Danger 5 → Demon); one unlocks by winning with another specific character. — [commonsensegamer](https://commonsensegamer.com/brotato-how-to-unlock-all-characters/); [mejoress](https://www.mejoress.com/brotato-unlock-guide/)
- Each character's first win unlocks a character-specific item/weapon (e.g. a weapon requires a win with a particular character). — [Google Doc guide](https://docs.google.com/document/d/1EfW2UVO55TejfiSRUObuuZ5FmA2lmgD2lQrJBnQW6hY/mobilebasic); [steamah](https://steamah.com/?p=96661)
- Other characters unlock from stat/kill milestones: kill 50 trees total, heal 200 HP in one wave, 300 total kills (sources disagree on some numbers). — [gamenguides](https://www.gamenguides.com/ar/how-to-unlock-all-characters-in-brotato); [touchtapplay](https://www.touchtapplay.com/?p=164859)

**Vampire Survivors**
- In-game "Unlocks" = achievements; unlock items, characters, stages, features or gold. 501 achievements needed for 100% as of v1.17 across base + DLC (base game 203 on Steam). — [Vampire Survivors wiki: Achievements](https://vampire.survivors.wiki/w/Achievements)
- Very low early thresholds: reach Level 5 → item; survive 1 minute with any character → item; survive 5 minutes with a specific character → weapon; reach Level 20 on stage 1 → new stage. — [Vampire Survivors wiki: Achievements](https://vampire.survivors.wiki/w/Achievements)
- Build-based: level a specific weapon to 4 → item; level a specific item to 9 → character; evolve a weapon → 500 gold; discover every evolution → a capstone unlock. Cumulative: defeat 100,000 enemies total → character; 3,000 of one enemy type → character. Discovery: find a hidden pickup → unlocks a whole feature (Arcanas; finding it also reveals related achievements) or a mode (Inverse). Constraint: finish a 20+ min run with Curse above base → character. — [Vampire Survivors wiki: Achievements](https://vampire.survivors.wiki/w/Achievements)

**Enter the Gungeon (Hegemony Credits)**
- Bosses drop 1-5 credits scaling by floor; clearing a boss without taking damage doubles the drop; also from hunting quests and rare drops. — [Gungeon wiki.gg: Hegemony Credit](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit)
- Credits are spent in the hub (the Breach) to add items to future run pools, repair floor shortcuts, unlock Boss Rush, Challenge Mode, a skin, and two playable characters. — [Gungeon wiki.gg: Hegemony Credit](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit)

**Hades**
- Mirror of Night: permanent upgrades bought with Darkness; each slot has a mutually exclusive alternative perk (unlocked with keys), and the whole mirror can be reset and fully refunded for one key. — [Prima Games: Mirror of Night](https://primagames.com/gaming/hades-guide-mirror-of-night-upgrades-fated-list-of-prophecies); [SegmentNext](https://segmentnext.com/2020/09/23/hades-mirror-of-night-upgrades-guide/)
- Pact of Punishment: unlocked after first beating the final boss; player chooses conditions (each adds 1-2 Heat) to reset boss "Bounties" (one-time rewards per weapon/heat); max 63 Heat with no reward at the top. Also functions as a resource faucet for endgame materials. — [Kotaku: Hades endgame](https://kotaku.com/everything-you-need-to-know-about-hades-endgame-1845239105); [RPG Site](https://rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards)
- Supergiant aimed to "take the pain out of dying"; the game checks mid-run conditions (e.g. low HP) to fire reactive story events, so each death yields narrative progress. — [Game Developer](https://www.gamedeveloper.com/design/how-supergiant-weaves-narrative-rewards-into-i-hades-i-cycle-of-perpetual-death)

### Inferences
- For a 3-floor game with 2 heroes, the Isaac completion-mark model scales down neatly: per hero, one mark per (end-boss x difficulty) — e.g. Floor-3 boss on Normal/Hard/Nightmare plus 1-2 special marks (no-hit floor, speed clear) — giving ~4-6 marks per hero, each mapped to a hero-themed item. Using Isaac's "Hard mark implies Normal mark" rule avoids forcing players to replay easier difficulties.
- Brotato's "first win with each character unlocks one item tied to that character" is the cheapest-to-build high-value pattern for a small cast.
- StS/Dead Cells show the existing Normal/Hard/Nightmare can become a gated ladder (Hard unlocks on first Normal win, Nightmare on first Hard win) and optionally extend into stacked modifiers later.
- RoR2 and Vampire Survivors demonstrate that a large share of achievements can be cheap counters (kills, deaths, gold, stages cleared) as long as each pays out something.

### Gaps
- Spelunky 2 journal, Rogue Legacy 2 (manor/heirlooms/House Rules), Hades II (Fear/Oath of the Unseen, Arcana cards) and StS character card-unlock bundles were not verified this session (fetch budget; Fandom blocked). From general knowledge (unverified): StS unlocks card/relic bundles per character via score points; Rogue Legacy 2 has permanent gold-funded manor upgrades plus accessibility "House Rules"; Hades II replaced Heat with Fear via the Oath of the Unseen.
- Exact Isaac unlock popup behaviour (paper-note graphic) not documented on fetched pages; known from play but not cited.
- Number of items available at a fresh Isaac save vs locked was not found.

## Types of achievement conditions; motivating vs grindy; pacing; pool dilution

### Takeaway
Research-informed guidance: favour attainable-but-challenging goals at every skill level, use reward-bearing achievements to push "boring" tasks and attentional/hint achievements to teach strategies, word them encouragingly, and avoid "negative" achievements. Front-load unlocks so early runs almost always pay out; reserve niche/cosmetic rewards for later. Locking items at start keeps the early pool small and learnable, but unlocks can dilute strong synergies later.

### Cited Findings
- Taxonomy (Google Play Games): standard, incremental (progress-tracked over time; "a powerful tool... to guide player behavior"), and hidden (for spoilers). — [Android Developers: Achievements](https://developer.android.com/games/pgs/achievements?hl=en)
- Lucas Blair (Game Developer series, 2016): prefer measurement achievements (graded feedback, e.g. star ratings) over pure completion achievements for intrinsic motivation; performance-contingent completion rewards can create a performance ceiling and discourage risk-taking. — [Blair, Part 1](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-1)
- Blair: reward boring tasks extrinsically; for interesting tasks give feedback and make achievements "attentional" (they hint at key strategies). — [Blair, Part 1](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-1)
- Blair: achievements should be attainable but challenging; offer them at all skill levels to build self-efficacy; leaderboards/peer success help most when peers are of similar ability. — [Blair, Part 1](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-1)
- Blair: wording matters — encouraging names ("So Close...") support mastery orientation; mocking names ("Blowing It") may discourage. Use mastery orientation for new players/complex tasks. — [Blair, Part 1](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-1)
- Blair series also advises mostly "expected" (visible) achievements so players can set goals, and avoiding negative achievements (players blame the game if they die repeatedly to a mechanic). — [Game Developer search summary of Blair series](https://www.gamedeveloper.com/design/the-cake-is-not-a-lie-how-to-design-effective-achievements); [Part 3](https://icewyrmgames.github.io/research/how-to-design-effective-achievements-part-3) (summary from search snippet, not fully fetched)
- Note that reference games do use "negative" achievements successfully as jokes with rewards: Isaac "die 100 times" → item, RoR2 "die 20 times" → equipment, "fail Shrine of Chance 3 times in a row" → item. — [Isaac wiki.gg](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements); [RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Challenges)
- Pacing rule (indie design blog): "First unlocks should expand the item/character pool dramatically," "later unlocks are more niche or cosmetic"; "currency earned scales with run performance, not just victories." — [StraySpark blog](https://www.strayspark.studio/blog/building-roguelike-ue5-procedural-progression)
- Front-loading in practice: Vampire Survivors' first unlocks trigger at Level 5 and 1 minute survived; Isaac's at beating Chapter 1; RoR2's at completing one Teleporter event. — [VS wiki](https://vampire.survivors.wiki/w/Achievements); [Isaac wiki.gg](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements); [RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Challenges)
- Dilution: a player argues unlocking things "just dilutes the pool of already working items and strategies" (different game, opinion). Isaac players say locked good items make a fresh pool "small and weak." — [Search summary citing Steam threads](https://steamcommunity.com/app/250900/discussions/0/1741140686416098205)
- Gungeon lets players buy (choose) which items enter the pool, which gives agency over dilution. — [Gungeon wiki.gg](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit)

### Inferences
- Recommended mix for 30-50 achievements: ~25% progress (first floor clear, first boss, first win), ~25% mastery (win with hero X on difficulty Y = completion marks), ~15% challenge/constraint (no-hit floor, no healing pickups, speed clear), ~15% discovery (secret room, find every item type, codex completion), ~15% cumulative (kills, deaths, gold, runs), ~5-10% quirky/funny with rewards. Each tied to a reward except a few pure-bragging capstones.
- Pacing target: first 5-8 unlocks achievable in the first 2-3 runs even on losses (reach floor 2, kill 50 enemies, find first secret room, die once); then roughly one unlock per 1-2 runs through the mid game; long cumulative counters and Nightmare marks for the tail.
- Mitigate dilution by: having early unlocks add good, synergy-forming items rather than filler; adding junk/joke items late or as optional toggles; or Gungeon-style letting players choose which unlocked items to "activate".
- Cumulative counters should be calibrated to normal play (e.g. totals reached over ~10-20 runs), not grind-only; show progress bars so they read as measurement, not chores.

### Gaps
- No primary player-survey data on which condition types players find grindy; evidence is anecdotal.
- No quantitative data on optimal unlock cadence found.

## Meta-progression philosophies: power vs horizontal, difficulty ladders, dailies, currencies

### Takeaway
Community and design-blog consensus favours horizontal (variety) progression with at most small vertical bonuses; players criticise vertical power because it hides whether failure was skill or missing upgrades and makes wins feel unearned, though a substantial audience with limited time likes games that get easier. Difficulty ladders (Ascension, Heat, Danger, Boss Cells) are the standard endgame; Hades-style refundable/alternative perks soften vertical systems.

### Cited Findings
- "Unlock variety (new items, new characters), not power"; "The skill improvement IS the progression"; small permanent stat bonuses allowed as a minor vertical element. — [StraySpark blog](https://www.strayspark.studio/blog/building-roguelike-ue5-procedural-progression)
- Hybrid taxonomy: Slay the Spire = variety only; Hades = variety + persistent power; others in between. — [Moonlighter 2 progression analysis](https://saschb2b.github.io/game-mechanics/games/moonlighter-2/progression)
- Calibration: "too weak and it feels meaningless; too strong and it trivialises the run-level challenge." — [GameBrief glossary](https://www.gamebrief.net/glossary/meta-progression)
- Player critique (2025-26 thread): meta power "hides your skill level"—you can't tell whether to learn or just unlock more; wins feel hollow; constantly shifting stats (Ball x Pit) discouraged learning; sideways unlocks (Megabonk) liked. Counter-view (top-voted reply): players with limited time prefer meta progression and Hades-style weapon sidegrades; another reply says roguelites stretch content via required meta grind. — [Lemmy/disroot thread](https://scribe.disroot.org/comment/9255518)
- Hades Mirror mitigates vertical issues with mutually exclusive alternatives and full refunds. — [Prima Games](https://primagames.com/gaming/hades-guide-mirror-of-night-upgrades-fated-list-of-prophecies)
- Hades Heat: opt-in modifiers, 1-2 Heat each, reset one-time bounty rewards, cap 63 with no reward at top; also replenishes endgame materials. — [Kotaku](https://kotaku.com/everything-you-need-to-know-about-hades-endgame-1845239105); [RPG Site](https://rpgsite.net/feature/10287-hades-pact-of-punishment-heat-modifiers-and-how-to-maximize-your-rewards)
- Ladders: StS 20 Ascensions per character; Dead Cells 5 Boss Cells with rising rewards; Brotato Danger 0-5 with unlocks per level. — [StS wiki.gg](https://slaythespire.wiki.gg/wiki/Ascension); [Dead Cells wiki.gg](https://deadcells.wiki.gg/wiki/Boss_Stem_Cells); [TrueAchievements](https://www.trueachievements.com/game/Brotato/walkthrough)
- Higher-difficulty reward scaling: Dead Cells doubles/triples currency drops and adds exclusive blueprints at higher Boss Cells; Gungeon doubles credits for no-damage boss kills. — [Dead Cells wiki.gg](https://deadcells.wiki.gg/wiki/Boss_Stem_Cells); [Gungeon wiki.gg](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit)
- Seeded/daily runs: seeds make runs reproducible and shareable; everyone can play the same seed for a daily challenge; a hub challenge board can host daily modifiers. — [StraySpark blog](https://www.strayspark.studio/blog/building-roguelike-ue5-procedural-progression)
- Currencies: RoR2 pays a meta-currency (1-10 Lunar Coins) per challenge; Gungeon's per-boss credits are a persistent currency with sinks (pool items, shortcuts, modes, characters); meta currency should scale with performance, not only wins. — [RoR2 wiki.gg](https://riskofrain2.wiki.gg/wiki/Challenges); [Gungeon wiki.gg](https://enterthegungeon.wiki.gg/wiki/Hegemony_Credit); [StraySpark](https://www.strayspark.studio/blog/building-roguelike-ue5-procedural-progression)

### Inferences
- For Veilbound: keep progression mostly horizontal (achievements unlock items, heroes, starting-loadout options, modes), with an optional small persistent-currency sink (e.g. a hub vendor that adds chosen items to the pool, cosmetics, or a few refundable sidegrade perks) rather than raw stat ranks, to protect leaderboard fairness.
- Leaderboard integrity: if any vertical meta power exists, either disable it on ranked/daily seeded runs or segment leaderboards by difficulty/modifier level.
- Nightmare can sit at the top of a gated ladder; a later "stacked modifiers" layer (Heat/Ascension style) is cheap extra endgame using existing systems (enemy HP/damage, fewer heal drops, pricier shop, start with less HP, harder elite variants).
- A daily seeded run with a cloud leaderboard fits the existing account/leaderboard backend and gives a recurring reason to return without new content.

### Gaps
- No GDC talk transcripts (Motion Twin, Cellar Door, Supergiant) were retrieved this session; developer-voice rationale on meta-progression is limited to the Supergiant narrative article.
- Isaac daily runs / Spelunky 2 daily challenge specifics not verified.

## UI/UX presentation of achievements and unlocks

### Takeaway
Proven patterns: per-character completion grid on the select screen (Isaac post-it, black vs red-outlined marks for difficulty), visible-by-default achievements with progress bars for incremental goals, a "hint" middle state (name/silhouette shown, details hidden) for secrets, and discovery that reveals related hidden entries (Vampire Survivors Arcanas). Hidden achievements should be few and clearly explained, since players are confused when they never surface.

### Cited Findings
- Isaac shows a per-character completion grid on a post-it note in character select; Normal marks solid black, Hard marks red-outlined. — [Isaac wiki.gg: Completion Marks](https://bindingofisaacrebirth.wiki.gg/wiki/Completion_Marks)
- Isaac's stats screen has a Secrets menu listing unlocks. — [Isaac wiki.gg: Achievements](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Vampire Survivors: finding a hidden pickup unlocks the feature and makes other related achievements visible (progressive reveal). — [VS wiki](https://vampire.survivors.wiki/w/Achievements)
- Dead Cells bonus doors display the cells needed and glow when the requirement is met (in-world progress signage). — [Dead Cells wiki.gg](https://deadcells.wiki.gg/wiki/Boss_Stem_Cells)
- Hidden achievements conceal details until unlocked; Steamworks advises not showing locked hidden achievements' info when it would spoil. — [AccelByte docs](https://docs.accelbyte.io/gaming-services/modules/online/achievements/hidden-achievements/); [Giant Bomb](https://giantbomb.com/wiki/Concepts/Secret_Achievements)
- Middle option: a "hint" flag hides only the description, keeping the name visible as a clue (use either hidden or hint). — [achievements-manager docs](https://mintlify.com/ntatoud/achievements-manager/concepts/achievements)
- Players value visible goals for direction ("Visible major achievements can give me guidance"). — [Choice of Games forum](https://forum.choiceofgames.com/t/what-makes-a-good-achievement/117489)
- Usability complaint: players expected hidden achievements to reveal with progress; they only reveal once earned. — [Steam discussion](https://steamcommunity.com/discussions/forum/0/3183487594852508694)
- Incremental achievements (progress tracked) are explicitly supported by platforms for guiding behaviour. — [Android Developers](https://developer.android.com/games/pgs/achievements?hl=en)

### Inferences
- Recommended UI set for Veilbound:
  1. Unlock toast/popup: queue unlocks during a run as a small corner toast (non-blocking in combat), then show a larger "paper/parchment" card per unlock on the death/victory screen with the reward icon and a "now appears in runs" line.
  2. End-of-run summary: list achievements earned this run plus 2-3 nearest in-progress goals with progress bars (e.g. "Enemies slain 742/1000"), turning losses into visible progress.
  3. Character select: locked heroes as dark silhouettes with the unlock hint; unlocked heroes show a completion grid (one icon per boss x difficulty; distinct frame color per difficulty; Nightmare implies Hard implies Normal).
  4. Achievements screen: grid grouped by category with filters; states = unlocked (full art + date), visible-locked (greyed + condition + progress bar), hint (name visible, condition "???" or a riddle), hidden (single "N secrets remain" counter).
  5. Codex/collection: silhouettes for undiscovered items, "?" for locked-and-unseen; reveal name/description on first pickup; show "unlocked by: <achievement>" for locked items.
- Keep secrets to ~10-20% of the list; make all reward-bearing unlocks for heroes visible with hints so players can aim for them.
- Since saves are local SQLite + cloud accounts: store unlock timestamps and counters locally, sync to cloud for cross-device, and consider showing global unlock % (Steam-like rarity) from the leaderboard backend.

### Gaps
- No primary UX-research source specific to roguelite codex/silhouette design was found; recommendations are inferred from patterns.
- Isaac's in-run unlock popup and achievement-sheet visuals not documented in fetched sources.

## Platform / Steam considerations

### Takeaway
There is no standard achievement count; Steam achievement counts follow a log-normal distribution (most games modest, a few huge). Small polished indies commonly ship ~30-40 (Celeste: 32), while content-dense roguelites reach hundreds (Isaac 641, VS 501, RoR2 ~205). 30-50 is a normal size for a small roguelite.

### Cited Findings
- Steam achievement counts per game are log-normally distributed (2004-2021 data). — [arXiv 2404.15295](https://arxiv.org/html/2404.15295v1)
- Example counts: Celeste 32 total achievements. — [Steam global stats 504230](https://steamcommunity.com/stats/504230/achievements)
- Isaac 641 secrets mapped 1:1 to Steam achievements, with a manual sync from in-game unlocks to Steam. — [Isaac wiki.gg](https://bindingofisaacrebirth.wiki.gg/wiki/Achievements)
- Vampire Survivors 501 achievements for 100%; base game 203 on Steam. — [VS wiki](https://vampire.survivors.wiki/w/Achievements)
- Steam 2022 Year in Review: average user unlocked 21 achievements across ~5 titles that year. — [DualShockers](https://www.dualshockers.com/steam-replay-2022-page-insight-gamers-tendencies-past-year/)
- Steamworks achievement docs (stats + achievements API, hidden flag). — [Steamworks: Achievements](https://partner.steamgames.com/doc/features/achievements) (not fetched in detail)

### Inferences
- Design the local achievement system as the source of truth (as Isaac does) and treat Steam (if ever added) as a mirror; keep stable string IDs per achievement so a later Steam/console mapping is trivial.
- Cumulative counters should live in persistent stats tables (kills, deaths, runs, gold, floors cleared, per-hero wins per difficulty) so new achievements can be added later and retroactively awarded from existing stats.

### Gaps
- No authoritative platform-wide average/median achievement count found.
- Steamworks limits (max achievements, icon sizes) not verified this session.
