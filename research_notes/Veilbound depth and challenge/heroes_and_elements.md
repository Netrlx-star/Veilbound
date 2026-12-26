# Heroes and elements

Labels used below:
- **[fact]**: stated on the linked page, or read in this repo's code or docs.
- **[search result]**: seen only in a search extract; the page itself was not opened or could not be read. Weaker.
- **[opinion]**: a player or reviewer said it.
- **[guess]**: my own reasoning. All design numbers are guesses until they are measured.

Bot numbers and the user's single run are weak evidence throughout.

## What makes a character feel unique within the first room?

### Takeaway
A different attack rule, felt on the first press, does more than different numbers or a power that goes off by itself. Veilbound's heroes already look and sound different, but most of them ask the player for the same thing: hold attack and keep moving.

### Cited Findings
- [fact, developer] In the first Rogue Legacy, classes had different stats and talents but the same sword. For the sequel the team gave classes their own weapons from the start, and balancing them was a large challenge. [Nintendo interview with Teddy Lee](https://nintendo.com/whatsnew/indie-world-interview-rogue-legacy-2-game-designer-teddy-lee-talks-about-the-newly-available-heir)
- [fact] Second source for the result: every class is listed with its own weapon, talent and passive. [Digital Trends](https://www.digitaltrends.com/gaming/rogue-legacy-2-class-guide/)
- [fact, developer] The Dead Cells designers say weapons that only deal different damage add little. Each must be played differently, for example through its own critical condition (dagger from behind, a sword at low health). [Game Developer](https://www.gamedeveloper.com/design/designing-each-of-the-50-weapons-in-i-dead-cells-i-to-feel-distinctive)
- [fact] Most Hades aspects change one move or add one condition: Nemesis rewards attacking after the Special, Hestia the first shot after a manual reload, Achilles rushing to the thrown spear. The Zagreus aspects are plain stats. The source has typos. [RPG Site table](https://www.rpgsite.net/feature/10254-hades-infernal-arms-weapon-aspects-guide-every-weapon-aspect-and-upgrade-unlock)
- [fact] The Zeus shield turns a throw into a slow storm that is placed and recalled. [GameRant interview](https://gamerant.com/hades-interview-early-access-release-dlc-covid/)
- [opinion, search result] Two reviewers found the Astral Ascent characters different enough to be worth switching. [GameGrin](https://gamegrin.com/reviews/astral-ascent-review), [Push Square](https://pushsquare.com/reviews/ps5/astral-ascent)
- [fact, repo] Every hero power except the Sundered's Reckoning counts normal attacks and goes off by itself (`scripts/player/HeroPowers.cs`). Reckoning at least needs the right form.
- [fact, repo] Powers go off about every 0.9 s (Bladesmith), 1.3 (Vow-Keeper), 1.4 (Wanderer), 1.7 (Tithe Warden) and 0.28 (Stormcantor), so all of them are seen in the first room.
- [fact, repo] Ordinary foes have 8 to 22 base health (Fly 8, Shooter and Slime 12, Chaser 15, Charger 18, Turret 22). A 6.5-damage slash kills most of them in two or three hits, so a kit that needs a long build-up never shows itself on floor 1.

### Inferences
- [guess] First-room test for any hero or alternate, in this order:
  1. The first attack press does something no other hero does.
  2. The player makes one choice at least every 3 seconds (where to stand, when to release, which foe first).
  3. The payoff appears within 5 seconds and fits foes with 8 to 22 health.
  4. Playing it like the Bladesmith (hold attack, walk) works, but visibly worse.
- [guess] This confirms the earlier report's direction of relics that change the power, but goes further. An automatic power with a different count is still automatic. Changing the verb matters more than changing the number.

### Gaps
- No study was found that measures when players recognise a character as different. The first-room test is my own.
- The Dead Cells "two second combat" rule appeared only in a search extract and not on the page I read. Do not rely on it.
- Ravenswatch's developers publish "How to Make a Hero" posts, but [the one I read](https://passtechgames.com/?p=4463) has no detail on kits.

## How good is each of the eight heroes, and what is one alternate way to play each?

### Takeaway
The Sundered, Tithe Warden and Pyre Acolyte have the strongest own ideas. The Bladesmith is the most effective and the least demanding, and the Wanderer has nothing of his own to decide. By boss time, the Bladesmith, Vow-Keeper, Tithe Warden and blade Mummer are close to one fighter.

### Cited Findings
Kit numbers [fact, repo, `scripts/systems/CharacterDef.cs`] and bot medians in seconds on the three bosses, base kit, after the powers were added [fact that they were measured; weak evidence about people]:

| Hero | Attack | Health (half-hearts) | Damage / delay | Goliath / Weaver / Sovereign | Wave of 8: clear s / hearts lost |
|---|---|---|---|---|---|
| Wanderer | tears | 6 | 4.0 / 0.36 | 46.7 / 69.1 / 102.0 | 18.5 / 3.5 |
| Bladesmith | blade | 8 | 6.5 / 0.30 | 18.4 / 19.6 / 47.5 | 10.5 / 0.5 |
| Pyre Acolyte | charge | 6 | 3.0 / 0.45 | 24.4 / 26.0 / 50.8 | 12.2 / 2.0 |
| Vow-Keeper | blade | 2 + 2 Wards | 8.0 / 0.32 | 18.7 / 21.0 / 43.4 | 9.6 / 1.0 |
| Mummer (blade) | rolled | rolled | rolled ±20% | 17.4 / 20.3 / 44.3 | - |
| Mummer (ranged) | rolled | rolled | rolled ±20% | 37.7 / 56.2 / 90.8 | - |
| Stormcantor | tears | 5 | 2.4 / 0.28 | 51.1 / 85.4 / 120.1 | 16.7 / 1.5 |
| Tithe Warden | blade | 1 + coins | 5.5 / 0.34 | 20.3 / 23.5 / 50.1 | 11.0 / 0.5 |
| Sundered | both | 6 | 85% of each | 29.4 / 67.7 / 75.5 | 20.6 / 3.5 |

- [fact] An older table, `docs/boss-measurements.md`, has other medians for the same heroes (Stormcantor on Goliath 68.6 s, Wanderer 50.0 s). The order is the same: ranged heroes take about 2 to 4 times as long as blade heroes.
- [fact] In fight rooms the bot took 0.47 / 1.55 / 3.33 hits on floors 1 / 2 / 3 as the Wanderer and 0.12 / 0.41 / 0.63 as the Bladesmith (`docs/fight-rooms.md`).
- [fact] A Bladesmith slash deflects bullets just by swinging, at 4 times the bullet's damage. No timing is needed.
- [fact] The 16 vestments (two per hero) only change the starting item, bombs, keys or coins. None changes how a hero attacks.
- [fact] There is no free combat button by design. Attack, dash and active item exist; Q, E and the rest are taken.
- [fact] Precedent for swapping by room: Tainted Lazarus changes form at every room clear and each form keeps its own items. The wiki names the extra micromanagement as a drawback. [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Tainted_Lazarus)
- [fact] Precedent for mark, then pay off: Tainted Azazel marks foes with a short sneeze and then gets full beam damage; fast foes are his weak point. [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Tainted_Azazel)
- [fact] Precedent for a second body: The Forgotten fights in melee, throws, and swaps to a soul on a chain. [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/The_Forgotten)
- [opinion] Players in one Steam thread are split on hard tainted characters: infuriating for some, fun for others. That thread is mostly about Jacob and Esau. [Steam](https://steamcommunity.com/app/250900/discussions/0/3122660456799135700/)

### Inferences
Everything here is [guess]. "Path" is a working name for an alternate way to play. A Path swaps the verb, uses only attack hold/release and dash, and keeps base-kit boss medians within 15% of today's.

**Wanderer**
- Strongest: the clear baseline; every relic visibly shapes his tears.
- Weakest: Bright Star is about +6% damage and automatic. There is no decision that is his.
- Alternate, **Hanging Stars**: tears stop at 180 px or at a wall and hang for 2.5 s, at most 6. Releasing attack for 0.25 s, or dashing, calls all of them back to him. Each does 0.6x on the way out and 0.6x on the way back.
- Numbers: perfect play is 1.2x per tear, minus about 10% for the pauses, so about 1.08x. Hitting only on the way out gives 0.6x.
- Difference: he moves so that the way back crosses foes. Position becomes the skill.
- Risk: piercing, bouncing and multishot relics need a rule. Start with "the cap of 6 always holds, and each tear hits a foe once each way".

**Bladesmith**
- Strongest: direct, sturdy, with parry and deflect.
- Weakest: holding attack solves floors 1 and 2, and deflecting asks for nothing.
- Alternate, **Anvil**: a tap is a 0.7x slash. Holding 0.6 s and releasing is a 160 degree cut for 3x (19.5). If the foe already bleeds, it ruptures at once for 12. He walks at 75% while charging. Only the release deflects.
- Numbers: today 3 slashes plus Rupture are 31.5 damage per 0.9 s, about 35 DPS. Anvil on a bleeding foe is also 31.5 per 0.9 s; on a fresh foe 21.7 DPS; tapping only 15.2 before Rupture.
- Difference: he reads the foe and picks the moment instead of holding the button.
- Risk: 19.5 kills most floor 1 foes in one cut (Charger 18 before scaling). That feels good but may make early rooms easier. Measure room times too, not only bosses.

**Pyre Acolyte**
- Strongest: the only hero with a true tap-or-hold choice.
- Weakest: burn is passive and taps are weak.
- Alternate, **Backdraft**: embers do not burn. They add Kindling, at most 5, for 4 s. The fireball sets it off for 4 damage each and leaves no burn.
- Difference: build up on several foes, then cash in with one shot.
- Risk: weak foes die before 5 Kindling. The payoff must already feel good at 2.

**Vow-Keeper**
- Strongest: one heart and Wards give real tension.
- Weakest: she attacks and finishes fights like the Bladesmith, and the refill per room forgives mistakes for free.
- Alternate, **Oath of Return**: she starts with 3 Wards and gets no refill per room. An Icebreak or a parry gives one back, at most one per 6 s, never above 3.
- Difference: safety is earned by attacking when hurt.
- Risk: a downward spiral for weaker players. If it is too harsh, give 1 Ward on floor entry.

**Mummer**
- Strongest: another run every time.
- Weakest: he plays as someone else; only the wisp is his.
- Alternate, **Two Masks**: the seed rolls one blade mask and one ranged mask, and he changes mask at every room clear. He starts with 1 relic instead of 2. Relics are shared by both masks, to avoid the Tainted Lazarus bookkeeping.
- Difference: the player plans which door to take with which mask.
- Risk: the rolls need new `RunRng.Stream` names, so that the normal Mummer's rolls do not move.

**Stormcantor**
- Strongest: chaining and the stunning dash make crowds a target instead of a danger.
- Weakest: slowest on every boss, and against one foe there is little to decide.
- Alternate, **Lightning Rod**: the dash leaves a rod instead of stunning, at most 2, for 5 s. A hit within 140 px of a rod arcs to it and back for 40%.
- Difference: she prepares the ground, also against a lone boss.
- Risk: it loses the stun, her safety tool. Nothing may need the dash, so without rods the normal chain must stay.

**Tithe Warden**
- Strongest: coins as health changes shops, risk and greed for the whole run.
- Weakest: in the fight itself Toll is automatic and coins do nothing.
- Alternate, **Usury**: every 5th hit costs 1 coin and throws 5 coins for 6 each (Toll today is 3 for 6). A kill within 2 s returns that coin, never more. Without coins the normal Toll goes off.
- Difference: he bets health on finishing a foe.
- Risk: any net coin gain could be farmed. The rule "only the coin you paid" must be tested.

**Sundered**
- Strongest: the dash as a change of form; the most own rhythm of the eight.
- Weakest: the change uses up the escape and waits for a 1.2 s cooldown. Staying in the body is probably the best play.
- Alternate, **Left Behind**: changing form leaves the other form where the dash began, for 3 s. It repeats the next 3 attacks in the player's direction for 40% and then fades.
- Difference: the dash's start point matters, not only its end.
- Risk: it is a small companion. It must never trigger relics or hero powers (proc coefficient 0, no counted attack).

### Gaps
- Nobody except the user has played, and the only recorded recent run was with the Mummer. The judgements come from code, bot numbers and other games.
- That staying in the body is best for the Sundered was not tested.
- The bots cannot judge Hanging Stars, Left Behind or Lightning Rod without new bot behaviour, because the value lies in placement.

## Alternate skills or new characters: which gives more for the effort?

### Takeaway
Alternates first. Other studios used them to deepen characters they already had, and in this repo one alternate needs far fewer parts than a ninth hero. One good alternate per hero is enough, because few players work through every variant.

### Cited Findings
- [fact] Risk of Rain 2's Skills 2.0 added 15 skill variants and one new survivor in one update. Variants are chosen before the run and unlocked by challenges for that survivor. [RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Early_Access_%27Skills_2.0%27_Content_Update)
- [fact, developer] Risk of Rain Returns gave its survivors extra abilities and presented this as a main new feature for replaying. The examples trade something: a weaker shot whose moment you choose, a laser turret that breaks after one shot. [Dev Thoughts 29](https://devtrackers.gg/risk-of-rain/p/71a6488b-dev-thoughts-29-risk-of-rain-returns-new-survivor-abilities)
- [fact] Mercenary's alternates keep the hero and change the demand: three dashes against one dash with a single 700% hit. [RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Mercenary)
- [opinion, search result] In a 2019 thread one player argued that alternates may be harder or weaker than the default, as a challenge, and reactions were mixed. [Steam](https://steamcommunity.com/app/632360/discussions/0/1626286205687464428)
- [fact, Steam percentages read on 2026-12-26] How far players go with variants:

| Game | Common step | Deep step |
|---|---|---|
| [Risk of Rain 2](https://steamcommunity.com/stats/632360/achievements) | beat the game 52.1% | Commando's Godspeed 33.3%, Mercenary's Demon of the Skies 21.8%; hardest-mode win with one base survivor about 11 to 17% |
| [Hades](https://steamcommunity.com/stats/1145360/achievements) | all weapons 62.0% | one aspect at maximum 31.5%, a clear with a hidden aspect 18.8% |
| [Hades II](https://steamcommunity.com/stats/1145350/achievements) | all weapons 46.3% | all aspects 10.3%, clears with all aspects 6.0% |
| [Ravenswatch](https://steamcommunity.com/stats/2071280/achievements) | levelled one hero 78.7% | all memoirs of one given hero 2 to 5% |
| [Astral Ascent](https://steamcommunity.com/stats/1280930/achievements) | - | one given hero's ending 9.7 to 13.0% |

- [fact] What each of those RoR2 challenges asks and unlocks is listed here. [RoR2 wiki, Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)
- [search result] Hades II reworked several aspects after feedback in early access, so even an experienced studio needs a second pass. [Destructoid](https://www.destructoid.com/hades-2-early-access-patch-2-notes-reworks/)
- [fact, repo] A new hero needs: a `PlayerClass` value, a catalog entry, an own element, colour, shape and sounds, a figure of his own, two vestments by today's pattern, an unlock, and a name in `backend/src/heroes.js`. The Worker must be deployed before the build is released, and only the user can deploy.
- [fact, repo] The Daily Rite picks the hero by day number modulo the number of heroes (`scripts/systems/DailyRite.cs`, `backend/src/daily.js`). A ninth hero therefore changes the hero of nearly every day, and an old build would disagree with the new server.
- [fact, repo] "Hard Chorus" asks for the Hard mark with all heroes, and its text uses the catalog count. A ninth hero makes it harder for players who have not earned it yet.
- [fact, repo] The commit that added three heroes together with other content (`77fc94e`) touched 37 files with 1514 added lines. It also held trinkets, Omens and 16 items, so it is an upper bound and not the price of a hero.

### Inferences
- [guess] A Path needs one catalog entry (Id, hero, overrides, power), a branch in the attack and power code, one saved field, a menu row beside the vestments, tests and a bot measurement. It needs no `PlayerClass`, deploy, figure or achievement change.
- [guess] Save the Path's id with the run, and treat a missing id in an old save as the default. Ids are permanent.
- [guess] Daily Rite, Trials and Station runs should use the default Path, as they already ignore vestments. Whether Path runs belong on the normal ranked board is the user's decision.
- [guess] This disagrees with any plan that puts new heroes before depth: with eight heroes, four of them close to each other, a ninth adds less than making those four differ.

### Gaps
- No developer figure was found for the cost of a new character against an alternate skill.
- Steam percentages count owners, including people who barely played. Base-game and DLC achievements may count differently, so they are not compared here.
- No usage data was found for aspects or alternate skills.

## How is mastery learned rather than unlocked?

### Takeaway
Learned mastery needs a visible difference between good and perfect play, not a level bar. Add at most one timing or placement reward per hero, never needed to win, plus a few feats that teach it.

### Cited Findings
- [fact] Brawl Stars removed its Masteries. The team called the system poorly designed and confusing, and said it pushed grinding. [GamingOnPhone](https://gamingonphone.com/news/brawl-stars-developer-team-explains-why-masteries-were-removed)
- [fact] Only 5.0% of Rogue Legacy 2 owners have its high-mastery achievement, against 20.3% for the final boss. [Steam](https://steamcommunity.com/stats/1253920/achievements)
- [search result] Riot looks at a mastery curve: how much a player improves on a champion over many games. [Riot](https://www.leagueoflegends.com/en-us/news/dev/dev-balancing-new-champions/)
- [search result] Riot staff have described complexity as a cost that should buy as much depth as possible, and a low entry with a high ceiling as the usual goal. [SiliconANGLE on GDC 2015](https://siliconangle.com/2015/03/03/league-of-legends-dev-talks-balancing-depth-with-fun-gdc2015/), [Riot on depth and accessibility](https://nexus.leagueoflegends.com/en-us/2016/10/dev-on-depth-vs-accessibility/) (this page now redirects away)
- [fact] RoR2's unlock challenges often rehearse the skill: the Mercenary stays off the ground for 30 seconds and gets a rising attack; he uses 20 abilities in 10 seconds and gets a new dash. Others are unrelated to the reward, such as a Huntress carrying 12 Crowbars. [RoR2 wiki, Challenges](https://riskofrain2.wiki.gg/wiki/Challenges)
- [fact] Railgunner's active reload shows learned timing in numbers: a perfect press adds 500% base damage, a miss locks the reload for 2 s. [RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Railgunner)

### Inferences
- [guess] No hero levels and no stat rewards. The game is already too easy for the user, and permanent power would make that worse.
- [guess] One reward per hero for good play, small enough to ignore. Example for Anvil: releasing within 0.15 s of full charge is a "true cut", +15% damage, with its own sound and a white edge on the blade. Missing it costs nothing.
- [guess] Do not copy Railgunner's 2 s penalty on Normal. A punishment for a missed bonus would turn an option into a duty.
- [guess] Three feats per hero that rehearse the kit and reward a title or skin, for example: "rupture 3 foes with one Anvil cut", "hit 4 foes with one recall", "clear a floor without losing a Ward".
- [guess] Unlock each Path with a feat on the base hero that rehearses it. Open the first two Paths from the start, so that they get tested.

### Gaps
- No measured data was found on whether feats teach better than levels.
- Whether 0.15 s is a fair window at 60 ticks (9 ticks) must be felt by a person.

## Which charge, stance and resource kits work with keyboard and mouse?

### Takeaway
Hold-and-release on the attack button and stance change on the dash both fit the present controls. Resource kits work best when the bar forces a decision, not when it only fills.

### Cited Findings
- [fact] Void Fiend's corruption rises by 3% per second and falls by 6.67% per second while he is corrupted. At 100% his form and skills change, and one skill spends 25% to heal 25%. [RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Void_Fiend)
- [opinion, search result] Hades players describe a release on the flash that gives a power shot. In a Hades II thread one player relies on controller vibration to feel the moment and another finds the staff harder to time. [Wicked forum](https://forum.norestforthewicked.com/t/combat-mechanics-from-hades-that-would-fit-in-wicked/10936), [Steam](https://steamcommunity.com/app/1145350/discussions/0/4357872738332054877)
- [search result] Two small developers name the same trap: with tap and hold on one button, the normal shot may fire first every time the player wants to charge. [Kalia devlog](https://itch.io/devlog/525674/kalia-and-the-charged-attack-and-why-input-design-is-important.amp), [INVERSUS article](https://gamedeveloper.com/design/reducing-perceived-attack-delay-in-inversus)
- [search result] Brawl Stars kits stay small: one Super plus a chosen gadget and star power. [Medium](https://medium.com/game-design-fundamentals/brawl-stars-is-it-balanced-24624201d7b7)
- [fact, repo] `HandleChargeAttack` already holds for 0.8 s and releases a fireball for 3x with an 80 px burst. `SwapForm` already changes form on the dash.

### Inferences
- [guess] Rules for a charge kit:
  - Tap acts on release if held under 0.15 s, so there is no unwanted warning shot.
  - Full charge is shown at the hero, not on the HUD, and also by sound. Mouse players have no vibration.
  - Holding past full keeps the charge. It never fires by itself.
  - Dashing keeps the charge, or a hit during the hold feels unfair.
  - Offer a setting "press to charge, press to release" for tired fingers.
- [guess] Rules for a stance kit: a stance should never cost the only escape. That is the Sundered's weak point; Left Behind makes the cost worth something.
- [guess] Rules for a resource kit: no more than 5 points, shown at the hero, spent by a choice. Tithe Warden's coins and Vow-Keeper's Wards already are such resources. Use them before inventing a new bar.

### Gaps
- No good source was found on finger strain from holding a mouse button, or on toggle options for charge attacks.
- Whether dash and charge combine cleanly in the present input code was not tested.

## How are time powers (slow, rewind, echo) done well, and what are the traps?

### Takeaway
Good time powers are short, local and announced, and they rewind the hero only. Rewinding the world breaks items, randomness and balance. The echo fits this game best, because it needs no slowdown at all.

### Cited Findings
**Slow**
- [fact] Isaac's Stop Watch began as a constant slow for all foes, then worked only after a hit, and in Repentance slows everything to 80%, the player's tears included. [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Stop_Watch)
- [fact] Gungeon's Bullet Time slows the world by 70% for 6 s while the hero keeps his speed. [Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Bullet_Time). Its Aged Bell stops foes and bullets for 5 s, but bullets fired later are not affected and there are exceptions. [Gungeon wiki](https://enterthegungeon.wiki.gg/wiki/Aged_Bell)
- [fact] SUPERHOT made control of time the whole game instead of a timed device. [Game Developer](https://www.gamedeveloper.com/disciplines/the-origin-and-future-of-frozen-time-fps-hit-superhot-and-the-positive-crunching-behind-it)

**Rewind**
- [fact] Isaac's Glowing Hourglass takes back a whole room. Repentance limits it to 3 uses per floor, and the wiki lists duplication bugs, reroll-and-rewind exploits and a softlock. [Isaac wiki](https://bindingofisaacrebirth.wiki.gg/wiki/Glowing_Hourglass)
- [fact, developer] An early version of Ekko's ultimate rewound the whole game. A Riot developer remembers it as cool in tests but really bad for the game. [PC Gamer](https://pcgamer.com/what-does-it-take-to-build-a-league-of-legends-champion/4)
- [fact] The released version moves only him, 4 s back, to a place shown by an afterimage, and heals part of the health lost in those seconds. [LoL wiki](https://wiki.leagueoflegends.com/en-us/Ekko)
- [fact] Second source for hero-only rewind: Tracer's Recall returns her to an earlier place and health. [Blizzard](https://overwatch.blizzard.com/en-us/heroes/tracer). [search result] It goes back about 3 s and never lowers health. [Overwatch wiki](https://overwatch.fandom.com/wiki/Tracer)
- [search result] Braid kept 30 to 60 minutes of the whole world's state in about 40 MB; rewind was built into the engine. [GDC Vault](https://gdcvault.com/play/1012210)
- [search result] Sands of Time used rewind of up to about 10 s as a spent resource, to avoid constant restarts. [Ubisoft](https://news.ubisoft.com/en-us/article/3oAqiLg5k7GazIw5OWYTO2)

**Echo**
- [search result] The Hades II Momus aspect repeats Omega moves in place, up to 3 times. Sources disagree on the delay. [Maxroll](https://maxroll.gg/hades-2/builds/aspect-of-momus-build-guide)

**Technical traps**
- [fact] A Risk of Rain 2 build tied physics, attack speed and movement to the frame rate. [RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Seekers_of_the_Storm_-_First_Patch)
- [fact] `Engine.time_scale` is one global value and the documentation warns against setting it to 0. [Godot docs](https://docs.godotengine.org/en/stable/classes/class_engine.html). [search result] The tick rate stays and the delta shrinks. [Godot forum](https://forum.godotengine.org/t/slow-down-engine-time-scale-makes-physics-process-faster/123623)
- [fact, repo] Slow does not slow a foe's time. `StatusEffectManager` only multiplies `MoveSpeed` by 0.55, and does so in `_Process`. The Shooter's and Turret's fire timers, the Charger's rush and enemy bullets keep full speed.
- [fact, repo] The active item "Hourglass of Time" says that it freezes all enemies for 4 s, but `PlayerController.UseActiveItem` applies Slow for 4 s. Found by reading, not checked in play.
- [fact, repo] Bosses already do it right: `StatusTimeScale` feeds `AttackRunner.Scale`, so warning and strike stretch together. Slow is 85%; Freeze is 50% for at most 1.5 s, then 8 s immune.

### Inferences
- [guess] A slowed warning with a full-speed strike is the main fairness trap: the player learns a false rhythm. Slow both or neither.
- [guess] A global slow also slows the hero, music timing and effects, and would fight the hit-stop in `TimeScaleService`. It suits cinematics, not a hero power.
- [guess] Permanent slow is too strong for a dodging game; the three versions of the Stop Watch point the same way. Use short windows.
- [guess] Fix the Hourglass before any Time hero. It is the game's present time power and it does not do what it says.

### Gaps
- The Overwatch wiki and the Braid talk could not be opened; their numbers come from search extracts.
- No source was found on echo powers in a top-down twin-stick game.

## How are space powers (portals, gravity, blink) done well, and what are the traps?

### Takeaway
Blink is the safest and is half built already. Portals should carry only the hero's own shots. Gravity needs strict limits, because moving a foe during its warning makes the warning false.

### Cited Findings
- [fact, repo] The Shadowstep blink uses `MoveAndCollide(dir * 120)` with 0.35 s of safety, so it stops at walls. The normal dash covers about 137 px with 0.24 s of safety and a 1.2 s cooldown.
- [search result, weak because it is about VR] Showing the destination and keeping the view steady reduces confusion after a teleport. [Game Developer](https://www.gamedeveloper.com/design/the-design-of-the-portal-locomotion), [Bremen paper](https://cgvr.cs.uni-bremen.de/papers/SUI23/paper.pdf)
- [fact] Railgunner's Polar Field slows foes and bullets inside a placed zone, a clear and limited way to bend space. [RoR2 wiki](https://riskofrain2.wiki.gg/wiki/Railgunner)
- [search result] Rogue Legacy 2's Ronin has a teleport as class talent. [Prima Games](https://primagames.com/gaming/rogue-legacy-2-ronin-class-guide-weapon-ability-passive)
- [fact] Godot's physics is not deterministic, so pulled bodies will not end in exactly the same place twice. [Godot docs](https://docs.godotengine.org/en/stable/tutorials/physics/physics_introduction.html)

### Inferences
- [guess] Portal traps: foes or bullets coming out behind the player without a warning; endless shot loops; pickups or the hero entering a closed place; hit effects counted twice. All of them vanish if only the hero's shots pass, once each.
- [guess] Gravity traps: contact damage from a foe that the player pulled in; foes pushed into stones; bunching that makes every area attack too strong; a Charger pulled out of its announced line.
- [guess] Blink traps: skipping doors or hazards, and landing in something not seen. A shown landing point and collision-checked movement solve both.

### Gaps
- No solid design source was found for portals or gravity in top-down games, nor for gravity pulls being weakened after release. This part rests mostly on reasoning from the code.

## Which rules let Time and Space heroes keep the same seed giving the same run?

### Takeaway
"Same run" today means the same rooms, items, drops and boss patterns, not identical fights. A Time or Space hero is safe if his power draws no random numbers, never touches the world's state and never enters the item pools.

### Cited Findings
- [fact, repo] Rooms, items and boss patterns are seeded through `RunRng.Stream`, `RunRng.ForRoom` and `BossRng`.
- [fact, repo] Some fight details still use `GD.Rand*`: wandering and jitter of the Slime, Charger, Fly and Shooter, the bounce relic and several proc relics. Ordinary fights therefore already differ on one seed.
- [fact, repo] `RunRng.CaptureStates` stores the stream states in the save. Giving states back in a rewind would repeat drops, the exploit that Isaac's wiki documents for the [Glowing Hourglass](https://bindingofisaacrebirth.wiki.gg/wiki/Glowing_Hourglass).
- [fact, repo] `ContentValidator` rejects element colours with a hue below 70 or above 245 degrees when saturation is over 0.25, except for the Flame shape. Every hero needs an own element and figure.
- [fact, repo] Changing rooms, foes, items or drops needs a new `ContentVersion` (now 2).

### Inferences
All rules and numbers are [guess], to be written as tests before the power is built.

**Rules for both**
1. A power draws no random numbers. If one is ever needed, use a new `RunRng.Stream` name. Effects use their own generator.
2. Counters run on physics ticks, never on real time or frames.
3. Powers and their relics stay out of the shared item pools. Otherwise a new `ContentVersion` is needed.
4. The test: play one seed with and without the power. Room, item, drop and boss-attack lists must be equal.
5. Nothing on Normal may need the power.

**Time**
1. Never touch `Engine.TimeScale`. Give `BaseEnemy` one time factor that scales its timers and velocity together and exactly once. Give `EnemyProjectile` the same factor.
2. Ordinary foes: 55% for at most 3 s. Bosses only through `StatusTimeScale`, never under 85%, with the existing Freeze limits.
3. Rewind moves only the hero: the place he had up to 3 s ago, and at most 1 heart of what he lost in that time. Never below his present health, and never after death.
4. Never rewind coins, items, charges, kills, foes, bullets, room state or random streams.
5. Keep 180 entries (3 s at 60 ticks). Clear them at a door, room clear, pickup, purchase and floor change. If the old place is blocked, take the nearest free entry.
6. A pale ghost always shows where he would land. He is safe for 0.35 s on arrival. One use per room.
7. An echo repeats a stored attack from its stored place 60 ticks later at 40 to 45% damage, with proc coefficient 0. It never counts for hero powers. At most 3 attacks wait at once, and a door clears them.

**Space**
1. Blink replaces the dash: 120 px, the same 0.24 s safety and 1.2 s cooldown, `MoveAndCollide`, landing point shown, no camera jump.
2. One pair of rifts, 3 s, at least 40 px from walls. Only the hero's shots pass, once each. Never foes, bullets, pickups or the hero.
3. A blade slash into a rift comes out of the other for 60%, so that relics for both styles work.
4. A pull moves ordinary foes at most 90 px in 0.4 s through the knockback path. Champions move half as far; Turrets and bosses do not move.
5. Foes in a warning or a strike are not moved. A pulled foe deals no contact damage for 0.5 s (`HarmlessFor` already exists).

**Hero sketches**
- **Time hero**: ranged, 6 half-hearts, 3.4 damage every 0.36 s. Every 5th attack that hits is echoed after 1 s from where it was fired. The rewind is his starting active item, once per room. What the player does: attack, walk to the other side, and let the echo hit from behind.
- **Space hero**: ranged, 5 half-hearts, 3.6 damage every 0.40 s. The blink leaves a rift at its start, and its partner opens 60 px behind the nearest foe. Shots into the rift come out there. What the player does: blink, turn and shoot back into the own rift.
- Colour: Time a dull bone with saturation under 0.25, so that it cannot read as gold. Space a dark ink with a pale rim, away from violet and from poison green. Both need the grey-picture check, because pale white is already taken.

**What breaks seeds**: Paths, both heroes and the Slow fix do not, as long as pools and room generation stay untouched. The Slow fix changes how fights feel, so the bot measurements must be repeated.

### Gaps
- The hero numbers are untested. No free licensed figure was confirmed for either hero; several figures lie in `assets/licensed/craftpix`, but which are unused was not fully checked.
- Whether two more pale colours can be told apart in play is open.
- Whether the user wants identical fights on one seed, not only identical dungeons, was not asked.

## What should be built first?

### Takeaway
Build the Path frame with Anvil and Hanging Stars first, then the Sundered's Left Behind as a cheap trial of the echo. Decide on the Time hero only after that; Space comes later.

### Cited Findings
- [fact] The user won with the Mummer on Normal in 7:48 and called the run too easy because many relics stacked damage. One run is weak evidence.
- [fact, bot] With 2 relics per floor the Bladesmith's boss times went from 18.4 to 18.3, 22.1 to 20.6 and 48.1 to 34.7 s. The clear effect is on the third boss.
- [fact, repo] Charge, form change and blink already exist in `scripts/player/PlayerController.cs`, so Anvil, Left Behind and a Space blink do not start from nothing.
- [fact, repo] The planned release 4 (relics that change the power) and the Paths both change `HeroPowers`.

### Inferences
All [guess]:
1. **Bladesmith: Anvil**, with the Path frame. It reuses the charge code and answers the clearest weakness, that holding attack wins. Medium effort.
2. **Wanderer: Hanging Stars.** The first hero a new player sees gets a decision of his own. Medium effort.
3. **Sundered: Left Behind.** It proves or rejects the echo without a new hero, figure or deploy. Medium effort.
4. Before any Time work: make the Hourglass do what it says, and make Slow slow timers and bullets. Small effort.
5. Then ask the user. If Left Behind is fun, build the Time hero as number nine. Large effort.
6. Space afterwards, or first as a single active item. An item in the pool needs a new `ContentVersion`.

Do release 4 before the Paths, or in the same step, so that `HeroPowers` is changed once.

Conditions to stop or change a Path:
- Base-kit boss medians leave the 15% band and tuning does not bring them back.
- The user plays three runs and still holds the button down.
- Fight rooms on floor 1 get clearly faster than today.

Paths do not solve "too easy" alone. They change what the player does; relic count and foe strength are other topics.

### Gaps
- The hand-in date is unknown, so no schedule is given.
- Efforts are judged from the code read, not from a trial build.
- Whether Path runs may enter the ranked board, and whether Paths start unlocked, are the user's decisions.
