# Our own game: the first hour, UI, controls, text

Read from the code on 2026-12-24 at `5cb4ce9` plus the uncommitted `HUD.cs` (its line numbers are from the working copy). Nothing was run or played.

- **[F]** fact: stands in the code at the named line.
- **[R]** reading: follows from facts, not seen in play.
- **[G]** guess: needs a player or a test.

Paths: `ui/`, `systems/`, `player/`, `items/`, `rooms/`, `enemies/`, `bosses/` mean `scripts/...`; `*.tscn` means `scenes/ui/...`.

## Short answer

The game explains its progress well (unlock hints, next goals, codex) and its controls almost not at all. One teaching hint exists: the parry hint. The default control scheme fires only where the hero last walked, so the game is not twin-stick until the player changes a setting. The setting sits behind a button called "SANCTUARY CODEX". Most fixes are text or small code; none needs new art.

## 1. Launch to first step

| Step | What the player meets | Where |
|---|---|---|
| 1 | Window 1280x720, not fullscreen, aspect kept (bars on other shapes) [F] | `project.godot:27-30`, `systems/SettingsManager.cs:173` |
| 2 | Dark screen while effects are prepared; input is swallowed. If building takes over 0.5 s, a bar says "Preparing effects (only the first time)" [F] | `ui/ScreenFader.cs:59-80` |
| 3 | Main menu fades in, and the account window opens on top for every guest [F] | `ui/MainMenu.cs:303-308` |
| 4 | "SOUL LEDGER": user name field has the focus; the way out is "Continue as Guest (Scores Not Saved)" or Esc [F] | `ui/AccountModal.cs:113-121, 213-217` |
| 5 | Menu: hero, difficulty, Play, leaderboard, settings, Daily, achievements, Reliquary, credits, quit [F] | `ui/MainMenu.cs:185-221`, `MainMenu.tscn` |
| 6 | "ENTER THE VEIL" fades 0.25 s out, 0.35 s in, into an empty, already cleared start room [F] | `ui/ScreenFader.cs:14`, `systems/RoomManager.cs:533-536` |
| 7 | A banner of about 3.2 s: "CHAPTER I · THE SUNKEN CRYPT / Ancient flagstones & restless shades" [F] | `Game.cs:107-121`, `ui/HUD.cs:1195-1200` |

- The account window comes back at **every launch** for a guest: `HasDismissedAuthPrompt` is a plain property with default false and is not saved [F] `systems/DatabaseManager.cs:31`.
- Its submit label contains the words of the Play button ("ENTER THE VEIL (SIGN IN)") [F] `ui/AccountModal.cs`. A newcomer may think an account is needed to play [G].
- There is no "how to play", controls or tutorial entry in the menu [F] (all button texts in `MainMenu.tscn` and `MainMenu.cs:185-221`).
- The empty start room is the best free teaching space in the game: no enemies, doors open, nothing in it [F for empty, R for the use].

### Labels that hide what they do

| Label | Real meaning | Where |
|---|---|---|
| SANCTUARY CODEX | Settings, in menu and pause | `MainMenu.tscn:332`, `PauseMenu.tscn:277` |
| SURRENDER TO VOID (menu) | Quit the program | `MainMenu.tscn:339` |
| SURRENDER TO VOID (pause) | Back to the menu, **the run is saved** | `PauseMenu.tscn:291`, `systems/GameManager.cs:265-273` |
| CRUCIBLE OF DREAD | Difficulty | `MainMenu.tscn:235` |
| CODEX & POOL (Reliquary tab) | The real codex | `ui/ReliquaryModal.cs:73` |

The same words mean "quit" in one place and "save and go to the menu" in the other [F]. The pause wording sounds like giving up a run that is in fact kept [R]. Two different things are called codex [F].

### Lost progress without a question

- Play wipes a saved run at once: `OnPlayPressed` calls `StartNewRun`, whose first line is `ClearSavedRun` [F] `ui/MainMenu.cs:598-611`, `systems/GameManager.cs:185-187`.
- The Daily button does the same [F] `ui/MainMenu.cs:220`.
- "ABANDON & RESTART" in the pause does the same, also without a question [F] `ui/PauseMenu.cs:636-641`.
- A softening fact: with a save, focus goes to Continue, so Enter alone does not wipe it [F] `ui/MainMenu.cs:755-766`.
- A confirmation dialog already exists in this menu for guest progress and can be copied [F] `ui/MainMenu.cs:224-228`.

### First choices

- 2 of 8 heroes are open (Wanderer, Bladesmith); the other six show a silhouette and how to unlock them [F] `systems/AchievementCatalog.cs:42-47, 94-99`, `ui/MainMenu.cs:637-666`.
- Heroes are changed with one button, forwards only, one at a time; a beginner clicks through six locked ones to come back [R] `ui/MainMenu.cs:436-444`.
- Hard opens after one win, Nightmare and Trials after a win on Hard [F] `systems/AchievementCatalog.cs:52, 70-71`.
- All five Omens open only after 10 finished runs, so the Omen slot and its key stay empty in the first hour [F for the lock, R for the result] `systems/AchievementCatalog.cs:120-121`.
- What the Daily Rite is stands only in a mouse tooltip [F] `ui/MainMenu.cs:628-629`.

## 2. Controls

### What is bound

15 actions, each with exactly one keyboard key: WASD move, F shoot, arrows shoot, Space item, E bomb, Shift dash, Q omen, Tab stats, M map. No mouse or gamepad event is bound [F] `project.godot`, section `[input]` from line 36. Esc pauses [F] `Game.cs:316-333`.

### The default is not twin-stick

- Default mode is `SingleButton` [F] `systems/SettingsManager.cs:54, 74, 168`.
- In it F fires in the **last walking direction** and the arrow keys are never read [F] `player/PlayerController.cs:1137-1156`.
- So the hero cannot step back and shoot forward in the default mode [R]. Backing away while firing is the basic move of this genre [R].
- `Hybrid` (F **and** arrows) already exists and loses nothing [F] same lines.
- Arrow fire has 4 directions; when two arrows are held the last test wins, in the order up, down, left, right, so horizontal beats vertical [F] `1150-1153`. F fire has 8, because walking has 8 [F] `702-710`.
- The repo's own README says arrows shoot and does not name F, Space, Q or Shift [F] `README.md:20, 52-61`. With the default mode that is wrong.

### Where controls are written down

1. The settings list, behind the "codex" label [F].
2. The stats drawer, which starts off-screen behind a tab "▶ STATS" [F] `ui/HUD.cs:875-896`. It lists move, shoot, item, dash, bomb, map (`898-925`). Omen and pause are missing [F]. The tab does not say that Tab opens it [F] `ui/HUD.cs:889`.
3. The pause menu names only the dash key [F] `ui/PauseMenu.cs:319-321`.
4. The HUD item slot shows "[Space]" once an active item is held [F] `ui/HUD.cs:327-378`.

**No screen shown by itself in the first minutes names the attack key** [F for the code paths read, R as a whole].

### Gamepad and mouse

- The only gamepad code in `scripts/` closes the item banner [F] `ui/ItemBannerCloser.cs:78-79`. No vibration, no `GetVector`, no mouse position is read [F] (search of all `scripts/*.cs`).
- Godot's built-in `ui_accept`/`ui_cancel`/d-pad actions probably let a pad walk through menus, start a run, and then do nothing [R, engine knowledge, untested]. That is worse than no reaction at all [G].
- Movement is digital, so analog speed does not exist [F] `player/PlayerController.cs:702-710`.
- Mouse aim is absent, though hover is needed to read relics (section 4) [F].

### Refusals

No bomb, no charge, no omen: one "not possible" sound, no text [F] `player/PlayerController.cs:399-419, 438-445`. A locked door without a key: the padlock flashes red and the sound plays once [F] `systems/Room.cs:135-144`. The door cue is good because it shows the reason [R].

## 3. The first hour in play

Times are my estimate, not measured.

| Minute | What happens | What is missing |
|---|---|---|
| 0-1 | Empty room, chapter banner | Any key |
| 1-6 | 6 to 10 rooms per floor (`RoomManager.cs:21-22, 267`), 2 to 4 slimes and flies per fight on floor 1 (`systems/DifficultyScaler.cs:233-258, 281-325`) | Dash, retreat fire |
| ~2 | First champion possible, 12% per enemy (`DifficultyScaler.cs:208-214`) | What the tint means |
| ~3 | Treasure room: icon and coloured frame, no name | Name before taking it |
| ~5 | A padlock door. It costs the only key (start: 0 coins, 1 bomb, 1 key, `ui/HUD.cs:248`) | That a shop is behind it |
| ~8 | Boss 1, Veil Goliath | Break meter, "IMMUNE" |
| ~10 | "▼ FLOOR 2" (`rooms/Trapdoor.cs:18`) | |
| 20-30 | Floor 3 names the goal for the first time (`DifficultyScaler.cs:353`) | A goal before that |

- A locked shop door shows the padlock **instead of** the shop sign: the sigil is in the `else` branch [F] `systems/Room.cs:619-663`. The player spends the only key blind [R]. The map does show the shop, if it is opened [F] `ui/TacticalMapOverlay.cs:152-158`.
- Boss, treasure, shop and secret doors otherwise carry a skull, crown, scales or "?" [F] `systems/Room.cs:633-640`. Good, wordless teaching [R].
- After the third boss, "CLAIM VICTORY" and "▼ FLOOR 4" stand near each other. Neither says that one ends the run and the other goes on endlessly [F] `rooms/VictoryPortal.cs:54`, `rooms/Trapdoor.cs:18`. The +2,000 bonus is only in a code comment [F] `VictoryPortal.cs:8`.
- Mid-fight boss banners do teach: "Cinders fall · Pop the fragile embers", "Gold needles can be parried", "Stand in the white lane" [F] `bosses/BossEnemy.cs:169`, `bosses/ShadowWeaverBoss.cs:202-204`, `bosses/VeilSovereignBoss.cs:203-207`. This is the best teaching text in the game [R].

## 4. Rules that are never explained

"Never" means: no text in the run that the player gets without searching. The last column says where a trace exists.

| # | Rule | In code | Only trace |
|---|---|---|---|
| 1 | F fires where you last walked; arrows need another mode | `PlayerController.cs:1137-1156` | drawer: "F (Walk Dir)" |
| 2 | Dash makes untouchable for 0.24 s, cooldown 1.2 s | `PlayerController.cs:31-34` | pause shows key and cooldown, not the safety |
| 3 | 1.0 s of safety after a hit | `PlayerController.cs:24` | blinking |
| 4 | Rally: hit back in 2.5 s and each hit returns half a heart and renews the window | `PlayerController.cs:1287-1331` | amber hearts, "+RALLY", pause row "HP Window (2.5s)" (`PauseMenu.cs:278`) |
| 5 | Wards take a hit before health | `PlayerController.cs:1248-1262` | shield icons; item text of Candle Ward |
| 6 | Blades deflect bullets | `PlayerController.cs:1082-1129` | one menu line |
| 7 | Parry: strike at the gold flash | `SpineBoss.cs:387-402` | the hint, blade heroes only, 3 fights at most (`ParryHint.cs`) |
| 8 | Break meter: parry +35, fragile bullet +10, damage while exposed; full means 2.5 s broken, then 12 s locked | `SpineBoss.cs:28-34, 293, 341-365` | an unlabelled 6 px cyan bar (`BossBarOverlay.cs:39, 102-117`) |
| 9 | When a boss takes more, less or no damage | `SpineBoss.cs:278, 291`, `BossBase.cs:99` | "IMMUNE", a coloured ring |
| 10 | Champions: Crimson +60% health and double damage, Zephyr fast, Plague leaves poison, Volatile bursts into 6 shots; each drops a fixed reward | `BaseEnemy.cs:5-12, 899-906` | tint only |
| 11 | Bombs open cracked walls | `rooms/SecretWallCrack.cs:5-8` | pause: "seek a cracked wall" (`PauseMenu.cs:558`), no word about bombs |
| 12 | Bombs break rocks, keys open doors | `items/ConsumablePickup.cs:238-252` | shop cards, behind the door that needs the key |
| 13 | A key opens the shop only; dead-end shops only; stays open | `RoomManager.cs:1222-1238` | padlock |
| 14 | Colour of the door glow | `rooms/DoorArch.cs:35-38, 75-86` | none |
| 15 | Minimap symbols | `ui/Minimap.cs:115-140` | legend only on the M map |
| 16 | Active items charge by cleared room; some by time, coins or health | `RoomManager.cs:543-547`, `PlayerController.cs:425-436` | codex tab |
| 17 | Taking a second active, trinket or omen leaves the old one on the floor | `RoomManager.cs:570-574` | seen by doing it |
| 18 | Walking onto a free item takes it; no way to look first | `items/ItemPedestal.cs:123-124` | none |
| 19 | Frame colour = rarity, one colour = curse | `ItemPedestal.cs:274-310` | none; "DARK BARGAIN" appears after taking |
| 20 | Luck makes better items likelier | `items/ItemData.cs:349` | one relic; the pause calls it "Fortune" |
| 21 | Synergies and sets exist | `items/SynergyData.cs` | badge at a completing item, Reliquary |
| 22 | Buying on the tab: every second coin goes to the Broker, one debt at a time | `items/ShopTab.cs:5-8`, `PlayerController.cs:351-361` | "[Stay: on the tab, n¢]" |
| 23 | Coins come from a limited purse per floor | `DifficultyScaler.cs:267-268` | none |
| 24 | Bullets vanish when you leave the room | `RoomManager.cs:483` | none |
| 25 | Trapdoor goes on, portal ends the run | see section 3 | none |
| 26 | How the score is made | not read here | none seen in the UI |
| 27 | Boss finale can be skipped with the dash | `bosses/BossFinale.cs:85` | none |
| 28 | Statuses: poison, burn, slow, bleed stacks, freeze, shatter, rupture | `enemies/StatusEffectManager.cs:265-281` | icons and words |
| 29 | "Threat", "Tier", "Dual-Trait Elites" in banners | `DifficultyScaler.cs:336-344` | the words alone |
| 30 | A run is saved on every room change and when leaving | `RoomManager.cs:587`, `GameManager.cs:265-273` | none; the button says "surrender" |
| 31 | Pyre Acolyte: tap or hold 0.8 s | `PlayerController.cs:936-960` | hero power text |
| 32 | Seals: up to 5 items can be kept out of runs | `systems/MetaCatalog.cs:111` | Reliquary, well explained there |

Most costly for a beginner: 1, 2, 4, 11, 18, 22 and 25 [G].

Wording: items speak of "Tears" ("Tears Up!", "Poison Tears") [F] `items/ItemData.cs:91, 128, 168`, also for the Bladesmith, who has a sword [R]. The word is strongly tied to another well-known game of the genre [R].

## 5. Item text

- Free pedestals: the name label is built and then set invisible [F] `items/ItemPedestal.cs:123-124`. Only shop wares show a card, within 52 px [F] `268-269`.
- After taking: banner 330 px wide, title 16, text **11 px** [F] `ui/ItemBannerCloser.cs:46-49`.
- Any new key press closes it after 0.6 s, and a press made earlier than that is remembered [F] `66-81`. A moving player presses a key almost at once, so the text is often gone in 0.6 s [R]. The user asked for a small banner that closes at any key (roadmap, `790f75f`), so change what counts, not the wish: movement keys could be ignored [R].
- Relic details in the HUD tray appear only on mouse hover [F] `ui/HUD.cs:566-626`; in the pause on hover or press, not on focus [F] `ui/PauseMenu.cs:430-431`. A keyboard player has to press through [R].
- Trinket and omen slots show a name, never the effect [F] `ui/SlotDisplay.cs`.
- "Triple Shot!" style texts are short and clear; relics with triggers give numbers ("Every 6th attack rings out 8 shots") [F] `items/ItemData.cs:138, 236`. The texts are good; their time on screen is not [R].

## 6. HUD, pause, death

- HUD: hearts, coin/bomb/key icons without words, item slot, relic tray, minimap, wards, trinket and omen slot, boss bar [F] `ui/HUD.cs`, `ui/HudSkin.cs`.
- HUD corners fade when the hero stands under them, by default [F] `systems/SettingsManager.cs:177`.
- Pause is rich: hero stats, power text, relic grid with inspection, floor record, secret room status [F] `ui/PauseMenu.cs:268-560`. It uses "Curse Afflicted" for the status that the hero's **own attacks** cause [F] `312`; it reads like a debuff on the hero [R].
- Opening the M map stops the game; it has the only legend [F] `ui/TacticalMapOverlay.cs:152-158`. "Chambers Explored x/total" counts the hidden secret room, so the total gives it away [F for the count, R for the hint] `259-269`.
- Death screen: score, stats, Soul Ash, up to 3 achievements, 1 or 2 next goals with bars, focus on Restart [F] `ui/GameOverScreen.cs:149-256`. That is a strong "one more run" screen [R].
- It does not say **what killed the hero** and gives no advice [F]. `RaisePlayerDamaged(lostHp, died)` carries no source, and a comment says the origin of a hit is not known [F] `player/PlayerController.cs:1296, 1317`. Cause of death therefore needs a small change in every damage call [R].

## 7. Settings and accessibility

**Present** [F] `ui/SettingsMenu.cs`, `systems/SettingsManager.cs:77-91, 204-344`: three volumes; fullscreen, VSync, Low Graphics; text size x0.85/x1/x1.25; pixel or clear font; HUD corners; Calm Picture (shake 30%, fewer flashes and effects); shake, flashes and hit effects one by one; boss damage numbers; low-health heartbeat; shooting mode; rebinding of all 15 keys. For a student project the comfort part is unusually complete [R].

**Missing** (by absence in the code) [F]:

| Gap | Note |
|---|---|
| Gamepad and mouse bindings | rebinding reads only `InputEventKey` (`SettingsMenu.cs:240`) |
| Warning for a key used twice | `252` applies it directly |
| "Reset to defaults" button | a defaults block exists in code (`SettingsManager.cs:168-177`) |
| Resolution or window size | only fullscreen on or off |
| Colour-blind choice | rarity, door glow, champion and parry cue rely on colour |
| Easier option below Normal, game speed, aim help | difficulties: Normal, Hard, Nightmare |
| Toggle instead of hold for firing | |
| Visual sign for sound-only cues | |
| Language | section 8 |

- **Small text.** In `scripts/ui` and `scenes/ui` I counted 177 literal font sizes: 31 are 10 or 11 px and 71 (40%) are 12 px or less, on a 1280x720 canvas [F, measured by search; other folders not counted]. "Large" makes 11 px into 14 [F] `ui/UiFonts.cs`, `FactorFor`.
- Volume, video and comfort setters change the values only in memory; the file is written on closing the settings window (`SettingsMenu.cs:289`) or by the setters for shooting mode, keys, user name and hints [F] `SettingsManager.cs:145-160, 356, 408`. Closing the program with the window open can lose changes [R].
- Settings explanations are mouse tooltips [F] `SettingsMenu.cs:76, 132-133, 168-169`.

## 8. Languages, story, text

- **English only.** No `Tr(`, no `TranslationServer`, no `.po` or `.csv` [F, search]. Texts are literals in C# and `.tscn`; many are built with `$"..."`, which makes translation harder [R]. The README is Bulgarian [F].
- The letters are ready: the UI font covers Cyrillic; the gothic title font does not and falls back [F] `ui/UiFonts.cs` (comment in `InstallIcons`). Mixed titles would look uneven [G].
- **Story today** [F]: a tagline (`MainMenu.tscn:222`), four chapter lines (`DifficultyScaler.cs:351-354`), boss names and subtitles, hero subtitles, 12 Broker lines (`rooms/VeilBrokerNPC.cs:26-45`), item names, and one line each for death and victory (`GameOverScreen.cs:174-176`).
- What the Veil is, why the hero goes down and who the Broker is are never said [F by absence]. No intro, no ending, no lore page. The pause promises "lore" when a relic is inspected (`PauseMenu.tscn:193`) but shows effect text [F for the text, R for the gap].
- The names hold together: vows, ash, rites, tithe, bells, moths [R]. The world is implied but not told [R].

## 9. What already works and should stay

- Unlock hints on locked heroes and modes; next goals after a loss.
- Icons on doors, legend on the map, boss phase banners that say what to do.
- Vestments are declared as sidegrades (`ReliquaryModal.cs:214`), Consecrate and Seal are explained in one sentence (`256`).
- The hint pattern of `ParryHint.cs`: shown at the right moment, counted, stopped for good once done, stored in the settings. This is the model for all other hints.

## 10. The ten weakest points a player would feel

Order is my judgement [R].

1. **Nobody says how to attack.** The keys sit in an off-screen drawer called STATS (`HUD.cs:889`).
2. **The default firing mode is not twin-stick**, and the arrow keys look broken (`SettingsManager.cs:168`, `PlayerController.cs:1146`).
3. **No gamepad and no mouse aim** (`project.godot`, `[input]`).
4. **An account window stands before the first game**, at each start (`MainMenu.cs:303-308`).
5. **Settings and Quit are disguised**, and one label has two meanings (`MainMenu.tscn:332, 339`, `PauseMenu.tscn:277, 291`).
6. **Play, Daily and Restart delete a run without asking** (`GameManager.cs:187`).
7. **Items are taken blind and their text flies by**: no name before, 11 px and 0.6 s after (`ItemPedestal.cs:124`, `ItemBannerCloser.cs:49, 70`).
8. **The best systems are secret**: Rally, Break meter, champions, cracked walls, tab, key door (section 4).
9. **Death teaches nothing**: no cause, no tip (`GameOverScreen.cs:149-256`).
10. **No goal, no story, one language**: the aim is named only on floor 3 (`DifficultyScaler.cs:353`).

## 11. Cheapest places to extend

Effort is a rough size [G]: XS = a few lines, S = one small class or method, M = several files plus tests.

| # | Change | Where | Size | Solves |
|---|---|---|---|---|
| 1 | Default mode `Hybrid` for new settings files; keep a stored choice | `SettingsManager.cs:54, 74, 168` | XS | 2 |
| 2 | Plain labels: SETTINGS, QUIT, SAVE & EXIT TO MENU, DIFFICULTY. The gothic tone can stay in the headings | `MainMenu.tscn`, `PauseMenu.tscn` | XS | 5 |
| 3 | Ask before wiping a saved run; copy the existing dialog | `MainMenu.cs:224, 598`, `PauseMenu.cs:636` | S | 6 |
| 4 | Save "guest is fine"; open the account window only from its button | `DatabaseManager.cs:31`, `SettingsManager.cs` section Account | S | 4 |
| 5 | Keys written on the floor of the first room, taken from the real bindings, only until each was used once | start room in `RoomManager.EnterRoom` (533), label style as the shop sign (1207-1219) | S | 1 |
| 6 | Turn `ParryHint` into a general hint: first lost heart (Rally), first cracked wall, first champion, first Break, first tab, first padlock | `ui/ParryHint.cs`, `[Hints]` in settings, attach in `ui/HudSkin.cs` | M | 8 |
| 7 | Show the finished name label of a free pedestal within about 52 px | `ItemPedestal.cs:124, 268` | XS-S | 7 |
| 8 | Movement keys do not close the item banner, or a longer minimum time | `ItemBannerCloser.cs:70, 78` | XS | 7 |
| 9 | Shop sign next to the padlock | `Room.cs:619-663` | XS | 8 |
| 10 | "ends the run" / "endless" under portal and trapdoor on floor 3 and later | `VictoryPortal.cs:54`, `Trapdoor.cs:18` | XS | 25 in the rule table |
| 11 | Controls block in the pause, same source as the drawer; add Omen and Esc | `PauseMenu.cs:319`, `HUD.cs:898-925` (HUD.cs is off limits, so through `HudSkin.cs`) | S | 1 |
| 12 | One tip on the death screen, chosen by what the run showed (never dashed, never bombed) | `GameOverScreen.ShowProgress` 215 | S | 9 |
| 13 | Gamepad: joypad events, stick aim, rebinding, focus everywhere | `project.godot`, `PlayerController.cs:702, 1131`, `SettingsMenu.cs:236` | M | 3 |
| 14 | Mouse aim as a fourth mode | `PlayerController.cs:1131` | S-M | 3 |
| 15 | Name the goal on floor 1: change one subtitle | `DifficultyScaler.cs:351` | XS | 10 |
| 16 | A lore line per item, boss and hero, shown in the existing codex tab once found | `ReliquaryModal.cs:242-300`, seen-state exists (`ProgressionManager.cs:76-83, 498-504`) | M, mostly writing | 10 |
| 17 | More Broker lines, also about the last run | `rooms/VeilBrokerNPC.cs:26-45` | S | 10 |
| 18 | Bulgarian: menu and HUD first, items later | all literals | L | 10 |

If only one day is free: 1, 2, 3, 4, 5, 7, 8, 9, 10, 15 [G on the time].

**Watch out**

- New input actions: read `vault/03_Pitfalls_And_Invariants.md` first (project rule).
- Free aim (13, 14) changes balance: hits get easier than with 4 or 8 directions [R]. The benchmarks and the daily leaderboard compare runs, so decide whether all modes count alike.
- Hints must not use the seeded run random numbers and must not change rooms, or the same seed gives another run.
- A hint about dodging may recommend the dash, never require it on Normal.
- Existing tests may look for button texts or the default mode; not checked.

## 12. Not certain

- Nothing was played. How long banners feel, whether 11 px is readable on the user's screen and how far a beginner gets in an hour are guesses.
- What a gamepad does in the menus comes from knowledge of Godot, not from a test.
- The score formula, the leaderboard, credits and achievements windows were not read in full.
- Whether the champion tint is easy to tell from a status tint was not checked.
- The best evidence is cheap: let two or three people who never saw the game play for 20 minutes, say nothing, and note when they first shoot, dash, bomb and open the settings.
