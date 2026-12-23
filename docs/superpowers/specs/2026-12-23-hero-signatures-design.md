# Hero signatures: design of phase 4

Status: approved by the user on 2026-12-23 ("Build it") and built the same day. The guessing test with the user is still open.
Background: `reports/Veilbound effects and game feel.md` (phase 4), `2026-12-22-hero-elements-design.md` (the powers and their rules).
The numbers are starting points, to be tuned by eye and ear.

## Why

Every hero has a power, but it is easy to miss. Pictures of all eight, frame by frame (`build/powers-today.png`, not in git), show:

- **Rupture and Reckoning look like a plain heavy hit with a word on it.** Icebreak adds only the common ring.
- **No power has a sound of its own.** The fireball is heard when it is thrown, but its explosion isn't.
- **The word covers the effect.** "RUPTURE! 12" lies across the foe, and the three "TOLL 6" print over each other.
- **The Stormcantor's strike** is a 46-unit thin line, gone after 0.18 s.
- **The Sundered changes form without any sign** except the new figure and the other dash sound.
- **"The next hit is the big one"** is shown only for three heroes, and never heard.

**Goal:** with the words hidden, a player knows by eye or by ear that a power went off, and whose.

**Not in this part:** damage, counts, reach, timing, new buttons or ultimates, full-screen effects, camera moves, music (phase 5),
bosses (6), downloads. **It fails if** a boss warning gets harder to see or hear, or if a power is tiring after ten minutes.

## The limit that shapes everything

Powers are not rare. Against one foe, without relics, they go off about every 0.9 s (Bladesmith), 1.3 s (Vow-Keeper), 1.4 s (Wanderer),
1.7 s (Tithe Warden) and 0.28 s (Stormcantor); one swing can set off several at once. So a signature is **small, sharp and short**,
not a show. At most one full signature every 0.5 s; powers in between get a small version without a sound.

## Approaches

| | Trade-off |
|---|---|
| **A. One drawn shape and one made sound per power (recommended)** | Fits colours, tests and old PCs; most drawing code |
| B. Bought effect sheets | Richer frames; eight matching packs, licences and fallbacks |
| C. Big shows with slow motion and name strips | Best in a trailer; tiring every second, and bullets keep flying |

C's best ideas stay for rare moments in phase 6.

## Step 1: eight signatures

| Hero, power | Picture (on the foe, unless stated) | Sound |
|---|---|---|
| Wanderer, Bright Star | a four-pointed star flares, its long rays reach 34 units | low bell, then a softer one below it |
| Bladesmith, Rupture | a straight steel cut, 80 units, along the blow; its two halves slide apart | anvil and a dull tear |
| Pyre Acolyte, fireball | flames swell out to the ring that burns and curl up into smoke | deep burst with crackle |
| Vow-Keeper, Icebreak | ice spikes shoot up around the foe, then shatter outwards | 3 cracks within 40 ms |
| Mummer, Wisp | foxfire curls in a spiral: small where it leaves the Mummer, full where it lands | a breath that swells, then a soft puff |
| Stormcantor, Grounding | a forked bolt falls from 110 units above, with a scorch flash at the feet | snap and short crackle |
| Tithe Warden, Toll | the coins of the ready sign fly off; a square coin mark opens where each lands | dull iron toll, each coin a little lower |
| Sundered, Reckoning | a pale and a dark half-moon close on the foe and cross | breath that turns into a low cut |

- **Time:** peak within 2 frames, gone within 0.3 s. No hit is delayed, and coins and wisps fly and land as today.
- **Seen past the white hit flash:** each shape reaches beyond the foe's outline, so the flash can't hide it. On wide foes and bosses it grows, up to 1.6 times.
- **Burn has no signature.** It comes with every hit, so the Pyre Acolyte's is the fireball.
- **The Stormcantor in a crowd:** shots arc to a second foe instead of grounding. That arc gets the same forked bolt and sound; without this
  the signature would only be seen on lone foes. The arc of the relic Stormglass Vial keeps today's look.
- **Rupture from a relic** (Thorned Rosary) on another hero keeps today's look too: the steel cut belongs to the Bladesmith.
- **The words** move above the foe's head. The three tolls stand one above the other. Text and colours stay.

## Step 2: "the next one counts"

- **On the hero** (Wanderer, Mummer, Tithe Warden): today's four circling pieces stay and gather inwards once, in 0.15 s, when the power gets ready.
- **On the foe** (Bladesmith, Vow-Keeper, Sundered), new: two pieces circle the feet of a foe whose next hit sets off the power. Shown on at
  most four foes, the nearest. For the Sundered only in body form, because only a body hit cuts.
- **Heard:** one very quiet tick in the hero's own tone, at most once a second. The Pyre Acolyte gets it when the fireball is fully charged. The
  Stormcantor has nothing to wait for.

## Step 3: the Sundered changes form

Into the body: pale mist is sucked in and leaves a dark edge. Into the soul: the dark shell breaks away as mist. 0.25 s, on the
hero, each way with its own short sound mixed into the dash sound's place. The dash and its safety stay as they are.

## Rules kept

- No gold, violet, red or pink; only the Pyre Acolyte has orange. Signatures lie under enemy bullets and warnings.
- Flashes follow the setting "Screen flashes". Low graphics halves the pieces.
- Sounds: at most 0.35 s (attacks stay at 0.12 s), about 3 dB louder than the hero's attack and quieter than a kill, but still
  recognisable with a heavy hit in the same frame (measured in the mix), never rising in pitch, no clear tone
  above 1 kHz, unlike every warning, the parry and the coin pickup. This drops the report's "rising breath" for the Pyre Acolyte: rising means danger here.
- They give way to warnings, like all hero sounds. Pictures use a random generator of their own.
- At most 0.3 ms more per frame in a full room and 10 more draw calls.

## How it is built

`HeroPowers`, the Rupture and the fireball's burst announce one event, `GameEvents.PowerStruck(element, place, direction)`. One new class,
`PowerSigns`, listens, applies the 0.5 s limit, draws and plays. Each element gets `PowerSfx`; recipes go into `HeroSounds.cs`, new names at
the end of `SfxType`. First the shared part with the Bladesmith, then one commit per hero, then steps 2 and 3.

## How it is checked

Tests first, in a new suite `test_hero_signatures`:

- Each power shows its own shape and plays its own sound once, in the frame of the hit; no other hero's.
- Four Ruptures in one swing give one full signature and three small ones. Twice the attack rate stays within the limit.
- Damage, counts, landing time of the coins and random draws are the same with and without signatures.
- All is gone after 0.3 s, also when the foe or the hero dies, or the room changes. A pause freezes it.
- Relic Ruptures and relic arcs show no signature.
- Ready signs come and go with the count, also after its 4 s, a change of form and a loaded run.
- The eight sounds keep the limits above and differ from each other in measured length, pitch and centre.

Then pictures before and after in colour and grey; boss fights and the wave of eight before and after; one independent review; the full
run. **For the user:** a page with buttons, like the last one: hear the eight sounds, then guess the hero from the sound or the
grey picture. Goal: 6 of 8 right.
