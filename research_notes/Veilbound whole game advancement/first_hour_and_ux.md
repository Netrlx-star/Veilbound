# First hour and UX: what other games and the research show

Research date 2026-12-24. This file holds outside evidence. The state of our own game, with code lines, is in `own_first_hour_and_ui.md`.

How to read the claims:

- A claim with a link was read on that page, partly through a tool that summarises the page.
- **[snippet]** means that only a search result was seen, because the page was not opened or refused access.
- **[ours]** is a fact from our code, checked today. **[calc]** is my own arithmetic. **[inference]** is my conclusion.
- Achievement figures are the share of Steam owners on 2026-12-24. They include people who never started the game, so compare steps inside one game first, and games with each other only loosely.

## Short answer

1. **Our largest gap is input.** We call the game twin-stick, but it reads no mouse and no gamepad, and by default the hero shoots only where he last walked [ours]. Almost no other finding here matters as much.
2. **The second gap is that nothing on screen names the attack key** [ours]. Research supports a few short hints at the right moment, not a long tutorial.
3. **Item text should be readable before the item is taken.** The best-known "mystery items" game added descriptions [after 14 years of requests](https://www.gamesradar.com/games/roguelike/after-14-years-of-requests-legendary-roguelike-the-binding-of-isaac-finally-adds-item-descriptions-in-new-update-you-can-finally-read-stuff-while-playing-a-video-game-like-some-kinda-nerd), and its author said he should have done it earlier (section 4).
4. **Our text is small.** 10 and 11 px text on our canvas is under Microsoft's PC minimum at 1080p.
5. **An optional assist is well supported,** if it is chosen by the player and described without shame.
6. **None of this replaces watching five new people play.** No source gives numbers on why players quit games like ours.

---

## 1. Controls: mouse, gamepad, keyboard

### Takeaway
Games of this kind offer mouse and gamepad, and the accessible ones also keep a keyboard-only way. We have only the last one, so we should add to it, not replace it.

### Cited findings

**How much input device matters**
- In a pointing test with 15 people, the mouse reached 3.78 bits/s and an analog stick 1.48. The participants were frequent mouse users and mostly new to the controllers, so the gap is probably overstated. — [MacKenzie group 2009](https://www.yorku.ca/mack/gi2009.html)
- A second paper cites 4.5 for the mouse and 2.0 for the stick. In its own simple shooting task (16 experienced players), misses per minute were 6.6 with the mouse and 6.2 with the pad: no significant difference. **Hits** per minute did differ clearly: 28.1 with the mouse, 21.7 with the pad. In a real shooter, accuracy was clearly better with the mouse too (2.6 against 1.1 of 3 points), and the course was finished faster (26.8 against 35.5 seconds). — [trackball controller study](https://www.yorku.ca/mack/FuturePlay2.html)
- Daily average controller use on Steam was 15% in June 2024, up from 5% in 2018. The press reports differ on whether that means users or sessions. Of the controller sessions, 59% used an Xbox pad and 26% a PlayStation pad. — [Game Developer](https://gamedeveloper.com/business/steam-s-average-controller-use-triples-to-15-percent-with-majority-usage-from-xbox-controllers)
- The share depends on the genre: under 1% for strategy games, over 70% for many sports and fighting games. No figure for roguelites was found. **[snippet]** — [Tom's Hardware](https://www.tomshardware.com/news/valve-pc-controller-usage-statistics,37853.html), [NME](https://www.nme.com/news/gaming-news/valve-advises-developers-on-controller-usage-after-surprising-stats-revealed-2894862)

**What other games do**
- The Binding of Isaac: Rebirth is built around four shooting directions. Its mouse control exists, but only as `MouseControl=1` in a settings file. — [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Controls). A player calls it odd that the option is not in the menu. **[snippet]** — [Steam forum](https://steamcommunity.com/app/250900/discussions/0/620700960332707090)
- Halls of Torment has mouse aim plus two separate switches: auto-aim (R, or right stick click) and auto-attack (right mouse button, or Y). Manual aim still works while auto-aim is on. **[snippet]** — [GameRevolution](https://www.gamerevolution.com/guides/942423-halls-of-torment-controls-how-to-use-keyboard-mouse-and-controller)
- Brotato aims by itself by default and offers manual aim in the menu. **[snippet, weak source]** — [Ludo guide](https://www.ludo.guide/guide/brotato/getting-started/controls-keybindings/accessibility-options)
- Hades II has an auto-fire option, a brighter cursor and a reticle speed. **[snippet]** — [Kotaku](https://kotaku.com/hades-2-early-access-god-mode-autofire-timer-1851461987)
- Slay the Spire 2 added a keyboard-only mode in a 2026 patch. **[snippet]** — [GamesRadar](https://www.gamesradar.com/games/roguelike/new-slay-the-spire-2-patch-adds-keyboard-only-mode-lots-of-balance-changes-and-one-major-buff-finally-i-wont-be-humiliated-by-turn-1-bowlbugs/)

**How to build stick aim**
- One developer of a dual-stick shooter recommends a round dead zone over both axes, not one per axis. His example threshold is 0.3. — [Game Developer](https://gamedeveloper.com/design/everything-i-learned-about-dual-stick-shooter-controls)
- The same author uses a narrow auto-aim angle of about 30 degrees and slows the aim slightly over enemies. He turns the aim smoothly (12 degrees per frame at 60 fps) and lets players switch the help off. — same link
- He puts actions used while aiming on triggers and shoulder buttons, because the right thumb is busy. — same link
- Another developer searches in a cone with 5 rays, ignores targets that are too close and gives a 0–100% strength slider. — [Rogue Star Rescue devlog](https://chuteapps.itch.io/rogue-star-rescue/devlog/68507/effective-aim-assist-in-2d-shooters)
- Godot: `Input.get_vector()` gives a round dead zone. The default dead zone is 0.5 per action. Held pad buttons send no repeats, and pad input reaches the window even without focus unless that is switched off. — [Godot 4.7 docs](https://docs.godotengine.org/en/4.7/tutorials/inputs/controllers_gamepads_joysticks.html)

**What the guidelines ask**
- Every control can be remapped, hints show the new key, menus work with keys or d-pad alone, and no action needs two sticks or a long hold without another way. — [Xbox guideline 107](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/107)
- The whole interface should work with the same input as the game itself. — [Game Accessibility Guidelines, basic](https://gameaccessibilityguidelines.com/basic/)

**Keyboard limits**
- A "2-key rollover" keyboard is only sure to report any two keys at once. Cheap keyboards may then drop a third. **[snippet]** — [Deskthority](https://deskthority.net/wiki/Rollover)

**Defaults**
- In an old study of several hundred Word users, under 5% had changed any setting. The sample chose itself and the program was office software, so this is only a hint for games. — [UIE](https://archive.uie.com/brainsparks/2011/09/14/do-users-change-their-settings/)

### Inferences
- **Fixed directions waste shots.** Take a target 300 px away that counts as hit within 20 px of the bullet's line. A shot connects only within 3.8 degrees. With 4 directions about 8% of all positions around the hero can be hit without moving, with 8 directions about 17%, and with free aim 100% [calc, still target]. Ranged heroes must line up first; blade heroes with a wide arc suffer less.
- Walking diagonally, shooting and dashing needs four keys at once. On a school laptop one may get lost [inference]. Mouse buttons are not part of the keyboard's limit.
- Because defaults stick, the default mode is more important than the number of modes.
- Free aim makes hits easier, so it changes balance. Isaac's enemies and rooms are designed for four directions; ours were measured without free aim too.

### Gaps
- No controlled study compares 4-way, 8-way and mouse aim in this kind of game.
- Nothing reliable was found on the auto-aim of Enter the Gungeon or Nuclear Throne.

---

## 2. Onboarding: how much to teach

### Takeaway
Teach by doing, in the first room, with a few words. A long or blocking tutorial has weak support for games that are easy to try out.

### Cited findings
- The best study tested eight tutorial designs on more than 45,000 players in three games. — [Andersen and others, CHI 2012](https://grail.cs.washington.edu/projects/game-abtesting/chi2012/chi2012.pdf). Its results:
  - In the most complex game, help in context raised play time by 29% and levels finished by 75% against no tutorial.
  - A manual shown up front raised them by only 12% and 25%.
  - In the two simpler games, tutorials brought no significant gain. In one of them 3.5% fewer players came back.
  - Forcing the player to follow steps brought no clear benefit in any game.
  - A help button cut progress by 12% and play time by 15% in one game, and only 31% of its players ever used it. In the most complex game, a help button without any tutorial did the opposite: about 12% more play time.
  - The authors warn that free web games of 2012 may not stand for games people buy.
- George Fan's rules from Plants vs. Zombies: at most eight words on screen, do instead of read, spread lessons out, and show a tip only to a player who makes the mistake. — [Game Developer on the GDC 2012 talk](https://gamedeveloper.com/design/gdc-2012-10-tutorial-tips-from-i-plants-vs-zombies-i-creator-george-fan)
- Enter the Gungeon has a separate tutorial, finished by 84.3% of owners. — [Steam](https://steamcommunity.com/stats/311690/achievements)
- The basic guidelines ask for interactive tutorials, simple language, text at the player's own pace, and a start without many menu levels. — [Game Accessibility Guidelines](https://gameaccessibilityguidelines.com/basic/)
- Opinion: a random first run is hard to teach in, because the designer cannot know what the player will meet. **[snippet]** — [Game Wisdom](https://game-wisdom.com/critical/onboarding)
- Opinion: many roguelikes start slow because the hero is weak. Hades is named as the opposite, agile and strong from the start. — [Game Room](https://gameroom.substack.com/p/bad-beginnings-solving-roguelikes)

### Inferences
- We sit between the study's cases. Move, shoot and dodge are easy to discover. The recovery of lost hearts, the boss Break meter, cracked walls and debt in the shop are not.
- So: no tutorial level. Put keys in the first empty room and give each hidden rule one hint, at the first moment it matters.
- Our parry hint already follows this pattern: right moment, few repeats, ends once learned [ours]. Its text is 10 words, a little over Fan's limit.
- Do not count on a "How to play" page to teach. It may still exist as a reference.

### Gaps
- No study of this quality on action roguelites was found. Several blog "postmortems" with exact retention numbers had no checkable source, so I left them out.

---

## 3. Where players stop

### Takeaway
Most owners who start get past the first few minutes, and the big losses come over the first runs. Nobody publishes good reasons for quitting.

### Cited findings

| Game | Early step | Middle step | Win or late step | Source |
|---|---|---|---|---|
| Hades | first region 81.7% | second 72.0%, third 58.6% | a cleared run 46.5% | [Steam](https://steamcommunity.com/stats/1145360/achievements) |
| Hades II | first region 69.2% | second 62.1%, third 58.0% | fourth region 46.9% | [Steam](https://steamcommunity.com/stats/1145350/achievements) |
| Dead Cells | second area 92.0% | first boss 72.2%, second 55.7% | Hand of the King 40.4% | [Steam](https://steamcommunity.com/stats/588650/achievements) |
| Enter the Gungeon | tutorial 84.3% | first shortcut 20.9% | fifth chamber boss 20.8% | [Steam](https://steamcommunity.com/stats/311690/achievements) |
| Nuclear Throne | died once 85.2% | first boss 79.6%, area 3-1 73.4% | not named on the page | [Steam](https://steamcommunity.com/stats/242680/achievements) |
| Risk of Rain 2 | first teleporter 87.0% | three stages 77.7% | not compared | [Steam API](https://api.steampowered.com/ISteamUserStats/GetGlobalAchievementPercentagesForApp/v0002/?gameid=632360&format=json) |
| Slay the Spire | not shown | not shown | win with first hero 55.9% | [Steam](https://steamcommunity.com/stats/646570/achievements) |
| Brotato | died once 92.7% | level 20 71.5% | win on lowest level 72.8% | [Steam](https://steamcommunity.com/stats/1942280/achievements) |
| Vampire Survivors | 1 minute 97.8% | 10 minutes 93.5% | 20 minutes 83.9% | [Steam](https://steamcommunity.com/stats/1794680/achievements) |
| Halls of Torment | started 99.1% | early boss 96.9% | 10 bosses killed 78.3% | [Steam](https://steamcommunity.com/stats/2218750/achievements) |

- Among 130 Steam demos, the median play time was 14 minutes, and 18.5 for replayable games. The numbers were sent in by developers. — [How To Market A Game](https://howtomarketagame.com/2022/10/26/what-is-a-good-median-play-time-for-a-demo-benchmark/)
- About 150 developers reported a median refund rate of 9.5%. **[snippet]** — [GameDiscoverCo](https://newsletter.gamediscover.co/p/steam-refunds-how-many-should-you)
- In a Japanese survey, the top reasons for ending a stretch of continuous play were absence and a change in lifestyle, not the game. The abstract gives no sample size and does not say which games. The authors still advise letting players set the difficulty. — [Digital Games Research](https://www.jstage.jst.go.jp/article/digraj/13/2/13_13/_article/-char/en)
- Player opinion on Enter the Gungeon, from a site that sorts Steam reviews by theme: too hard early (32 mentions), most guns useless (10), vague item text (10), dropped controller input (6). The size of the sample is not given. — [Vaporlens](https://vaporlens.app/app/311690/enter_the_gungeon)

### Inferences
- The games where the hero attacks by himself lose the fewest owners early. That this is the cause is (not proven). It is only a pattern: price, audience and how easy the achievement is also differ.
- A new player may give us about 15 minutes. By our own estimate that covers the first floor and its boss, so everything important must show up there.
- In Hades, Dead Cells and Hades II, 18%, 28% and 31% of owners never pass the first region or boss. A lost first boss is normal, but the player should know why he lost.

### Gaps
- I tried to count themes in recent negative Steam reviews of ten games. Steam stopped answering with data, so there is no result.

---

## 4. Items: what to say, and when

### Takeaway
Show name and effect before the choice, one line, with numbers where they help. Mystery works for some players, but the wish for information is very large.

### Cited findings
- Isaac's fan mod for item descriptions had about 4.52 million current subscribers today. — [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=836319872), count read through Steam's public API
- Edmund McMillen disliked that players kept a wiki open on their phone. On adding descriptions he said "I should have done this years ago." — [Cubed3 interview](https://www.cubed3.com/features/interviews/edmund-mcmillen-discusses-the-binding-of-isaac-repentance)
- He also defended the old way: mystery made players experiment. **[snippet]** — [GamesRadar](https://www.gamesradar.com/the-creator-of-one-of-the-most-popular-roguelikes-of-all-time-is-using-his-new-project-to-right-11-year-old-wrongs)
- The official version is a compromise. Text appears near an item, but only after Mom was beaten once and that item was collected before. — [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Item_description)
- Risk of Rain 2 has a mod for more detailed item texts with 1.3 million downloads. — [Thunderstore](https://thunderstore.io/package/Moffein/ItemStats/)
- Dead Cells later added effect icons inside item descriptions and symbols next to its stat colours. — [Dead Cells wiki, 2.9](https://deadcells.wiki.gg/wiki/2.9)
- Slay the Spire shows what each enemy will do next. This came out of long play testing, not the first design. **[snippet, second hand]** — [summary of the Ars Technica interview](https://nintygamer.com/slay-the-spire-war-stories/)

### Inferences
- We have the worst of both: free items show no name before pickup, and the text afterwards closes at the next key press after 0.6 s [ours]. That is neither mystery by design nor information.
- A good card has four parts: name, one line of effect, one line for a synergy it completes, and what it replaces.
- Curses must be marked before pickup. Today "DARK BARGAIN" appears only after taking [ours].
- For players who like surprise, a "Mystery items" switch is cheap. The default should inform.

### Gaps
- No experiment was found that compares hidden with shown item text.

---

## 5. Readability on the screen

### Takeaway
Text size and contrast have clear numbers we can test. For bullets there are principles but no agreed figures.

### Cited findings
- Minimum default text height on PC: 18 px at 1080p. The height counts from the top of tall letters to the bottom of letters like g. For consoles, so for play from a sofa, it is 26 px. Players should be able to enlarge it to 200%. Also: a plain font as an option, at most 80 characters a line, no long text in capitals. — [Xbox guideline 101](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101)
- Contrast: 4.5:1 for normal text and important signs, 3:1 for large ones, 7:1 in a high-contrast mode. Outlines around text or figures are a listed way to get there. — [Xbox guideline 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102)
- Colour must never be the only sign. Sound must never be the only sign either. — [Xbox guideline 103](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/103)
- About 8–10% of men have trouble with red or green. The guide prefers symbols and shapes, and warns that full-screen colour filters are often poorly received. — [Game Accessibility Guidelines](https://gameaccessibilityguidelines.com/ensure-no-essential-information-is-conveyed-by-a-fixed-colour-alone/)
- Flashing: avoid more than about three flashes a second over about 20% of the screen or more. Saturated red is riskier. — [Xbox guideline 118](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/118)
- Dead Cells lets players outline the hero, enemies, skills, projectiles and secrets, put a coloured filter over the background, and reduce particles. — [Dead Cells wiki, 2.9](https://deadcells.wiki.gg/wiki/2.9)
- Supergiant's art director says of the art style that the picture stays crisp, without blur or focus shifts. **[snippet]** — [Cartoon Brew](https://www.cartoonbrew.com/shorts/hades-ii-the-line-supergiant-trailer-254839.html)
- Cuphead keeps backgrounds low in saturation and detail so that figures stand out (an outside analysis). **[snippet]** — [Medium](https://medium.com/super-jump/creating-clarity-in-cuphead-b938eabb89f3)

### Inferences
- Our canvas is 1280x720, so at 1080p everything grows by 1.5 [ours]. 10 px becomes 15, 11 becomes 16.5 and 12 becomes 18 [calc]. **The rule for us is: nothing below 12 px at "Normal".** Font size is close to, but not the same as, the height the guideline measures.
- On a 1366x768 laptop the factor is only 1.07, so 11 px text stays about 12 real pixels high [calc].
- "Large" is 125% [ours]. The guideline's 200% of the minimum is 24 px on our canvas; our 11 px text reaches 14.
- Item cards at the shop use 10 px and the pickup banner 11 px [ours]. The most important text is among the smallest.

### Gaps
- No official contrast figure exists for bullets. 4.5:1 can be borrowed as a target, but that is our choice.

---

## 6. Difficulty help and settings

### Takeaway
Players accept help they choose themselves. The words around it matter.

### Cited findings
- Hades' God Mode cuts damage by 20%, plus 2% for each death, up to 80%. It can be switched at any time. Supergiant rejected weaker enemies, because players should still learn their patterns. — [Inverse interview](https://inverse.com/gaming/hades-god-mode-interview)
- Dead Cells added an assist mode in 2022: continue from the start of the area, auto-hit, trap damage, enemy damage and health in percent, slower traps and a slower parry window. — [Dead Cells wiki](https://deadcells.wiki.gg/wiki/2.9)
- Its lead designer says the game hides about 30 to 40 small helps, such as a jump that still works just after the ledge. — [80.lv](https://80.lv/articles/dead-cells-hidden-tricks-that-make-the-game-feel-fair)
- Celeste first called its difficulty essential in the assist text. After criticism it now says the mode lets you change the rules "to fit your specific needs." A mark on save files that had used it was removed too. — [Vice](https://www.vice.com/en/article/celeste-assist-mode-change-and-accessibility)
- In a study with 121 college students and one casual tower defense game, an easier mode raised the feeling of competence, which raised enjoyment. **[snippet]** — [Penn State](https://pure.psu.edu/en/publications/no-one-likes-to-lose-the-effect-of-game-difficulty-on-competency-/)
- In another study (40 people in its first part, a casual game) most players preferred to set difficulty themselves. Automatic adjustment did not change the experience much. **[snippet]** — [Smeddinck and others, CHI 2016](https://research.tue.nl/en/publications/how-to-present-game-difficulty-choices-exploring-the-impact-on-pl/)
- The guidelines ask for an adjustable game speed, if possible. — [Game Accessibility Guidelines](https://gameaccessibilityguidelines.com/basic/)

### Inferences
- For us: a damage cut for the player, as in Hades. It keeps boss patterns, timing and seeds unchanged, so bosses stay the same fight.
- Runs with help should not enter the ranked board, but should earn unlocks. Say that plainly and without a mark of shame.
- Do not lower difficulty in secret. The evidence for it is weak, and it would break "same seed, same run".

### Gaps
- No number was found for how many players use God Mode or an assist mode.

---

## 7. Comparison

"—" means not found, not "missing in the game".

| Game | Aiming | Item text | Help offered |
|---|---|---|---|
| Isaac: Rebirth | four keys; [mouse only in a file](https://bindingofisaacrebirth.wiki.gg/wiki/Controls) | [added late, after first pickup](https://bindingofisaacrebirth.wiki.gg/wiki/Item_description) | — |
| Enter the Gungeon | mouse or pad; aim help option [snippet](https://axebps-redlib.hf.space/r/EnterTheGungeon/comments/4dmid9/tips_and_tricks_thread/d1t95fo) | [criticised as vague](https://vaporlens.app/app/311690/enter_the_gungeon) | [separate tutorial](https://steamcommunity.com/stats/311690/achievements) |
| Hades I and II | mouse or pad; II with [auto-fire, snippet](https://kotaku.com/hades-2-early-access-god-mode-autofire-timer-1851461987) | — | [God Mode 20% to 80%](https://inverse.com/gaming/hades-god-mode-interview) |
| Dead Cells | pad or keys; [auto-hit](https://deadcells.wiki.gg/wiki/2.9) | [icons in text, text size](https://deadcells.wiki.gg/wiki/2.9) | [full assist mode](https://deadcells.wiki.gg/wiki/2.9) |
| Risk of Rain 2 | — | short; [mod with 1.3M downloads](https://thunderstore.io/package/Moffein/ItemStats/) | — |
| Halls of Torment | [mouse, pad, auto-aim switch, snippet](https://www.gamerevolution.com/guides/942423-halls-of-torment-controls-how-to-use-keyboard-mouse-and-controller) | — | auto-attack, auto-aim |
| Brotato | [auto by default, manual option, snippet](https://www.ludo.guide/guide/brotato/getting-started/controls-keybindings/accessibility-options) | — | difficulty options [snippet] |
| Slay the Spire 1 and 2 | no aiming; II with [keyboard-only mode, snippet](https://www.gamesradar.com/games/roguelike/new-slay-the-spire-2-patch-adds-keyboard-only-mode-lots-of-balance-changes-and-one-major-buff-finally-i-wont-be-humiliated-by-turn-1-bowlbugs/) | — | [enemy plans are shown, snippet](https://nintygamer.com/slay-the-spire-war-stories/) |
| **Ours** [ours] | walking direction by default, four arrow keys as option; no mouse, no pad | shop only before taking; 10–11 px | strong comfort settings; no easier mode |

---

## 8. Evidence against popular opinions

| Popular opinion | What speaks against it |
|---|---|
| "Every game needs a tutorial." | No gain in the two simpler games of the largest study, and a help button did harm in one, though it helped in the most complex one ([CHI 2012](https://grail.cs.washington.edu/projects/game-abtesting/chi2012/chi2012.pdf)). |
| "Good games explain nothing." | The author of Isaac changed his mind, and 4.5 million people subscribe to the mod (section 4). |
| "Players quit because it is too hard." | Only about a fifth of Gungeon's owners beat its fifth chamber, yet Steam rates it "Overwhelmingly Positive" ([snippet](https://discord.com/game/enter-the-gungeon-363413202090065920)). A Japanese survey found life outside the game as the top reason, but it was not about games like ours (not proven for them). Still, "too hard early" is the most common complaint in the one review summary we have (section 3). |
| "Mouse is simply better." | For aiming the evidence is on the mouse's side: more hits, better accuracy and faster in the one study with shooting games; only the number of misses was equal. What speaks against *mouse only* is that keyboard-only play is still requested and added in 2026 (section 1). |
| "Add a colour-blind filter." | The guide advises shapes and symbols first (section 5). |
| "Hidden automatic difficulty is best." | Most players in one study preferred their own choice (section 6). |
| "Five testers are enough." | Nielsen recommends 5 for finding problems, but 20 or more for numbers ([NN/g](https://www.nngroup.com/articles/how-many-test-users)). A study of 2003 argues for more than five ([PubMed, snippet](https://pubmed.ncbi.nlm.nih.gov/14587545/)). |

---

## What this means for a game like ours

Effort is for one student with an AI agent: **XS** a few lines, **S** one small piece, **M** several files with tests, **L** more than that. Value and effort are my judgement. Sorted by value against effort.

### Do first: high value, little work

| # | Idea | Why | Effort |
|---|---|---|---|
| 1 | Make `Hybrid` the default (F and arrows both shoot) for new players; keep a saved choice | Defaults stick; today the arrow keys do nothing | XS |
| 2 | Write the real key names on the floor of the first empty room: move, shoot, dash. Each fades once used | Help in context, few words, nothing blocks | S |
| 3 | Show name and one line of effect when the hero stands near a free item. Mark curses there too | Section 4 | S |
| 4 | No text under 12 px at "Normal". Start with the item card (10) and the pickup banner (11) | Section 5 | S |
| 5 | The pickup banner should not close on movement or shooting keys in the first two seconds or so | A moving player loses the text today. You asked for "closes at any key", so this is your decision | XS |
| 6 | Plain labels for Settings, Quit and Difficulty; no account window before the first game | Few menu steps, simple language | S |

### Do next: high value, real work

| # | Idea | Why | Effort |
|---|---|---|---|
| 7 | **Mouse aim** as a fourth mode: cursor aims, left button shoots, right button dashes. Keep all keyboard modes | Largest gap against the genre | M |
| 8 | **Gamepad**: left stick moves, right stick aims and shoots, triggers and shoulders for dash, item, bomb. Round dead zone, aim help of about 30 degrees with a strength slider, menus fully usable, button names in hints | About 15% controller use on Steam; hard to call a game twin-stick without it | M to L |
| 9 | Turn the parry hint into a small hint system: one hint each for recovering hearts, the Break meter, cracked walls, champions and debt. At most eight words, shown at most three times, gone once done | Section 2 | M |
| 10 | Name what killed the hero on the death screen, with one fitting tip | A lost first boss should teach | M |
| 11 | "Veil's Mercy" or similar: 20% less damage taken, 2% more per death, up to a limit. Neutral words, not ranked, unlocks still count | Section 6 | M |

### Later, or only if time is left

| # | Idea | Why | Effort |
|---|---|---|---|
| 12 | Shapes besides colours for item rarity and champions | Around 8–10% of men | S to M |
| 13 | Optional outlines for hero, enemies and bullets; background dimmer | Dead Cells offers both | M |
| 14 | Text size step of 200%, warning when one key has two jobs, reset to defaults | Guidelines 101 and 107 | M |
| 15 | Toggle instead of holding the attack key | Less strain, one key fewer at once | XS to S |
| 16 | Game speed option for solo, unranked runs | Asked for by the guidelines; must go through `TimeScaleService` | M |

### What I would not do
- A separate tutorial level, or steps that stop the player.
- A help button as the answer to unclear rules.
- Secret difficulty changes.
- A full-screen colour filter.
- Mouse aim **instead of** keyboard aim. On a laptop without a mouse the keyboard is the better way.

### Things to decide or watch
- **Balance.** Boss fights and waves were measured with the present aiming. After idea 7 or 8, measure ranged heroes again with free aim. Attack timing and rooms can stay.
- **Leaderboard and daily run.** Free aim is probably an advantage. Simplest rule: all modes count in one board, because everybody can pick any mode. Storing the mode with a run would need a change on the server, which only you deploy.
- **Same seed, same run.** Aim help must pick its target by a fixed rule (smallest angle, then nearest). Hints must not use the run's random numbers.
- **No dash needed on Normal.** A hint may suggest the dash, never require it.
- **New input actions** also need the saved-settings steps from `vault/03_Pitfalls_And_Invariants.md`.

### Test it with people
This is the cheapest way to replace guesses. It fits before 4 January if you find a few people.

1. Five people who have never seen the game, one at a time, 20 minutes each. Hand over the build and say nothing.
2. Note the time until: first shot, first dash, first item, first death, first opening of the settings.
3. Afterwards ask the same five questions each time, for example: How do you attack? What did your last item do? What killed you? How do you get hearts back? What would you do next?
4. Fix the two worst problems, then test with **new** people. Someone who has played before cannot test the first minutes. — [Game Developer on indie usability tests](https://www.gamedeveloper.com/design/game-usability-testing-for-indies-it-s-easier-than-you-might-think-part-2-)
5. Write down counts ("4 of 5 found the attack key"), not percentages. Five people find problems, they don't prove rates.

A useful goal, chosen by me and not from a source: 5 of 5 shoot within 30 seconds, and 4 of 5 can say what their last item did.

## Fact check

Done 2026-12-24 by a second reader. The note is complete; it does not break off.

| # | Claim | Result |
|---|---|---|
| 1 | Tutorial study: over 45,000 players, +29% time and +75% levels in the most complex game, 12% and 25% with a manual, 3.5% fewer returned in one simple game | **Holds**, read in the paper itself |
| 2 | Same study: a help button does harm | **Incomplete, corrected.** It did harm in one game and helped in the most complex one |
| 3 | Mouse against pad: "no significant difference" in a shooting task | **Misleading, corrected.** That was true only for misses; hits, accuracy and time were clearly better with the mouse. This makes mouse aim (idea 7) stronger |
| 4 | 15% controller use on Steam | **Holds** in press reports; users or sessions is unclear, Valve's own post was not seen |
| 5 | 18 px at 1080p on PC, up to 200%, 80 characters a line | **Holds.** Microsoft now keeps the page as an archive and has moved the guideline to docs.xbox.com. "Nothing below 12 px on our canvas" follows from it for 1080p; on a 768 px laptop even 12 px stays below 18 |
| 6 | Hades' God Mode: 20%, plus 2% per death, up to 80%, switchable | **Holds** |
| 7 | Isaac's descriptions: late, conditional, and the author's regret; 4.5 million mod subscribers | **Holds** |
| 8 | Demos: median 14 minutes, 18.5 for replayable ones, 130 demos | **Holds**; its author calls the gap small |
| 9 | Funnel table in section 3 | **Holds** for the figures compared again; some move by 0.1 between reads |
| 10 | Stick aim: 0.3 dead zone, 30 degrees, 12 degrees per frame | **Holds**, but it is one developer's advice |
| 11 | Dead Cells' assist mode and Celeste's changed text | **Holds** |
| 12 | Two studies on difficulty | **Hold** as far as the abstracts go (search results only); small samples and casual games, so weak support for us |
