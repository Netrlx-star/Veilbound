# Hero elements: design

Status: approved by the user on 2026-12-22 and built the same day; the numbers below are the tuned ones. Checked against the code by three reviewers (build, balance, clarity).

## Why

The heroes have their own figures now, but most still fight alike: four can fire the same blue tear, five can swing the
same cyan slash, and they share one shot, one slash and one dash sound (only the Pyre Acolyte's fireball differs). The
user wants every hero to have a unique element, colour, attack effect and sound, and a power that goes with it.

**Goal:** with the name hidden, a player can tell from one second of fighting, by eye or by ear, who the hero is.

**Not goals:** new weapons or buttons, new figures, player-chosen colours, changes to how bosses or enemies behave.

**It fails if** a boss warning is harder to see or hear, if a hero's boss fights change length without us meaning it,
or if two heroes still feel the same.

## The eight elements

| Hero | Element, colour | Attack looks like | Sounds like |
|---|---|---|---|
| Wanderer | Starlight, deep blue (0.30, 0.45, 1.0) | Star-shaped tears with a near-white core and a dust trail | One soft, low bell note |
| Bladesmith | Steel, silver-white | Heavy slash with thin white-hot sparks inside it | Low anvil thud with a scrape |
| Pyre Acolyte | Fire, orange | Flame-shaped embers with a yellow-white core and smoke; fuller fireball burst (same 80 px) | Crackle, whoosh |
| Vow-Keeper | Frost, ice blue (0.62, 0.84, 1.0) | Slash that leaves ice shards (shards are only for show) | Ice crack |
| Mummer | Foxfire, turquoise (0.20, 0.85, 0.75) | Ghost-flame darts, or a flame-tongued slash in blade runs | Breathy flame puff |
| Stormcantor | Lightning, bright cyan (0.30, 0.90, 1.0), white core | Jagged bolts with small forks | Electric crackle |
| Tithe Warden | Coin, dark jade (0.10, 0.70, 0.42) | Slash that sheds thin jade slivers | Dull purse rattle |
| Sundered | Spirit and shadow | Soul: pale misty tears. Body: black slash inside a solid pale edge at least 3 px wide | Breath / low cut |

Each hero also gets a hit effect (it replaces the shared red and gold sparks), a dash trail and a dash sound. The Blade
Echo and split shards use the hero's element too. The title colour and figure outline change to the element colour.

## The powers

| Hero | Power | Today | Change in damage on one foe |
|---|---|---|---|
| Wanderer | **Bright Star:** every 4th attack is a brighter star that hits for 1.25x and pierces one foe | nothing | +6% |
| Bladesmith | **Rupture:** the 3rd hit on a foe bursts for 12 | the same, shared by every blade hero | none |
| Pyre Acolyte | **Burn:** every hit burns | the same | none |
| Vow-Keeper | **Icebreak:** the 4th hit on a foe breaks ice for 13 and chills other foes within 60 px for 1 s | Rupture | about the same |
| Mummer | **Wisp:** every 3rd attack that hits releases a large wisp that hunts the nearest foe: 10 damage in blade runs, 30% of the hero's damage in ranged runs | Rupture in blade runs | slightly less in blade runs, +10% in ranged runs |
| Stormcantor | **Grounding:** shots still arc to a second foe; with none within 160 px, a spark strikes the same foe for 25% | arc only | +25%, meant |
| Tithe Warden | **Toll:** every 5th hit throws 3 jade coins at the nearest foes for 6 each; a lone foe takes all three. No real coins are gained or spent | Rupture | about the same |
| Sundered | **Reckoning:** hits from both forms mark a foe, up to 3; a body hit that finds or makes the 3rd mark spends them all for 12 | Rupture in body form | none in body form, plus 12 for each swap that arrives with 3 marks |

The percentages are arithmetic. Measured, base kit on Normal (median boss fight in seconds before > after, 15 seeds; the Mummer's
split by the weapon it rolled; its ranged row is 21 ranged runs without > with the wisp, because 6 were too few to judge):

| Hero | Goliath | Weaver | Sovereign |
|---|---|---|---|
| Wanderer | 49.5 > 46.7 | 74.9 > 69.1 | 106.5 > 102.0 |
| Bladesmith | 18.4 > 18.4 | 19.4 > 19.6 | 47.5 > 47.5 |
| Pyre Acolyte | 24.4 > 24.4 | 25.9 > 26.0 | 50.8 > 50.8 |
| Vow-Keeper | 18.2 > 18.7 | 19.7 > 21.0 | 41.6 > 43.4 |
| Mummer, blade | 17.1 > 17.4 | 19.8 > 20.3 | 39.6 > 44.3 |
| Mummer, ranged | 44.5 > 37.7 | 62.3 > 56.2 | 101.2 > 90.8 |
| Stormcantor | 70.4 > 51.1 | 98.9 > 85.4 | 150.2 > 120.1 |
| Tithe Warden | 21.0 > 20.3 | 21.4 > 23.5 | 49.1 > 50.1 |
| Sundered | 28.6 > 29.4 | 67.7 > 67.7 | 71.6 > 75.5 |

With item builds (2 random relics per floor, 5 seeds) every hero stays within 15% except the Stormcantor (up to 38% faster) and the
Wanderer against the Goliath (40.2 > 32.8 s).

## Rules for powers

- **Strength stays put.** Judged on the base kit, Normal, the dodging bot and each boss, with the same 15 seeds before
  and after: median fight times stay within 15% of today's. The Mummer is measured separately for blade and ranged runs. The
  Stormcantor is the exception and is meant to get faster (69 / 103 / 145 s today, the slowest on every boss). Item builds are
  measured and reported, not held to the 15%. If the Sundered misses it, their body form's 85% damage share is raised.
- **What counts as a hit.** Only the hero's own attack: the sword arc, or the tears of that attack. Blade Echo, split
  shards, bell shots and familiars never count, and one attack counts once per foe. Counts on a foe fade after 4 s. For
  the Sundered, the form that fired the attack decides.
- **A status relic never switches a power off.** That is new for the Bladesmith, whose Rupture stops today when a status
  relic is held. Thorned Rosary can still cause bleed for anyone.
- **Bosses are never chilled.** The Vow-Keeper's chill does not count for Winter's Hymn, or one relic would freeze everything.
- **No chains.** Power damage has proc coefficient 0: it sets off no power and no on-hit relic. A kill still counts as a kill.
- **Counts can be seen.** Counts and marks on a foe use the small badge that bleed uses; a ready Bright Star, Wisp or Toll
  shows as a glow on the hero.
- **Same seed, same run.** Powers count; they use no random numbers. Particles and bolts use their own generator.

## Rules for looks and sounds

- **Reserved colours.** Hero effects never use gold (can be parried), violet (can be popped), or red and pink (danger). Orange
  is also an enemy colour, so only the Pyre Acolyte has it and never as a plain round dot. Damage numbers, the bleed
  tint and the Rupture text keep their colours. Power damage shows a name ("ICEBREAK! 13"), never a green or orange
  plain number, which would read as poison or burn. Grounding is the exception: it strikes with every shot, so its bolt
  from above is the sign and its number stays plain.
- **Shape separates the heroes, colour helps.** The eight must be told apart in a greyscale picture.
- **They hold up in the dark.** Attack effects are drawn unlit, so black, pale and deep blue keep their look.
- **Bullets on top.** Enemy bullets are raised to draw above all hero effects and below warnings. Only the drawing changes.
- **Nothing pretends to be real.** Slivers vanish in the air within 0.3 s, dash trails within 0.3 s; neither lies on the floor
  like coins or fire patches.
- **Relics show.** A status relic colours a shot's trail or a slash's outer glow; shape and core stay the hero's.
- **Fair hits.** Reach, speed, timing and hit area of normal attacks do not change. The Bright Star only looks bigger.
- **Sounds.** Attack sounds are no louder than today's shot, last at most 0.12 s, never rise or step like a warning, and hold
  no clear tone above 1 kHz. None resembles a warning, the gold cue, the parry, the coin, the pickup or the room-clear sound.
- **Low graphics** halves particles and drops extra lights.

## Approaches

1. **One element entry per hero in a C# catalog, effects drawn in code, sounds from the existing synthesiser (my call).**
   Fits how the game already makes tears, slashes and sounds. No downloads, no licences, exact colours. More drawing code.
2. **Effect sprite packs.** Richer frames, but eight matching packs are hard to find, and each needs a licence and a fallback.
3. **Only recolour today's effects.** Quick, but shapes and sounds would still be the same.

## Checks

- Each power has a test: right hit, right damage, no chain, still works with a status relic.
- A test compares length, loudness and main pitch of every hero sound with each other and with the protected sounds.
- Every hero is photographed attacking in a crypt and in a boss room, in colour and in greyscale.
- Boss fights are measured before and after as described above, and the numbers are tuned to meet the rule.
- The main menu gets a Power line under Special; the pause menu shows it too, and stops claiming Bleed for other heroes. The
  Mummer's line becomes "Fox Trickster · New Weapon and Relics Every Run". `docs/design.md`, the vault and the generated
  balance sheet (through `BalanceSheet.cs`) describe the powers.

## Left to the builder

Exact shapes, particle counts, sound recipes, file layout, and the final damage numbers within the 15% rule.
