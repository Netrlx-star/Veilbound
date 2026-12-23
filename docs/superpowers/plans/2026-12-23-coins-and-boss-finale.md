# Coins and shops, boss blows and the finale: plan

**Goal:** money that is worth something on every floor, bosses that can be told apart by ear, and a kill worth watching.
**Specs:** `docs/superpowers/specs/2026-12-23-coins-and-shops-design.md`, `docs/superpowers/specs/2026-12-23-boss-blows-and-finale-design.md`,
both approved by the user on 2026-12-23 ("Build both").
**How:** built in the session, tests first, one commit per change, one independent review at the end.

## Limits that hold for every task
- No draw from the shared random generator, no change to boss damage, reach, timing or decisions. The same seed gives the same run.
- Only `TimeScaleService` changes the speed. `HUD.cs` stays untouched. New `SfxType` entries go to the end.
- Warnings, the gold "ting" and the parry sound as before and are never covered by a new sound.

## Tasks, each with its test first
- [x] The way down: trapdoor and portal are there again after returning and continuing; they take nobody who stood there when they appeared
- [x] Shop prices after "Continue" are the ones from before
- [x] Rooms and bosses pay (`RoomManager`, `CoinFlight.cs`, "Hoarder" 40)
- [x] Bought wares stay sold on their floor
- [x] The tab (`ShopTab.cs`, `PlayerStats.Debt`, `DebtDisplay.cs`)
- [x] One ware at half price
- [x] Coins measured again, boss fights with one relic more
- [x] Sounds for each boss's blows, sounds for bullet patterns
- [x] Landing dust, wall crash, strikes that are at their target when they hurt
- [x] Phase change: darker floor, lasting damage on each body
- [x] The kill: `BossFinale.cs`
- [x] Review, full run, build, vault

## Most likely to bite
- Quitting in the middle of the finale, then "Continue": reward, way down and cleared room must be there, once.
- The hero dies in the frame the boss dies, or leaves the room by the Omen of the Gate during the finale.
- Pausing during the finale: neither speed nor picture may run on.
- A ware taken on credit in passing, or twice; a debt that survives into a new run.
- The Tithe Warden, whose coins are health: purse, debt, hearts in the shop.

Added on the user's wish while it was built: the banner of a found item is small (330 x 60 instead of 520 x 290) and closes at any key,
which the hero still obeys (`ItemBannerCloser.cs`).

## Measured at the end
- **Fights:** 48 boss fights (8 heroes, 3 bosses, 2 seeds) are identical before and after, line by line; repeated on the final code. Without the private
  art packs the Weaver's fights differ from those with them, in the old game just the same (in the roadmap).
- **Coins with the planned amounts** (12, 14, 16 and 6 from the boss), 100 runs each: the Wanderer 15.5, 18.4 and 21.4 per floor, the Tithe Warden
  14.4, 17.2 and 17.9.
- **Fights with one relic more, planned amounts:** Goliath 0.95, Weaver 0.87, Sovereign 0.94 of the time before. The Weaver was over the limit of
  10%, so rooms now pay 10, 10 and 16 and a boss 4. Calculated, not measured again: about 13.5, 14.4 and 21.4 coins, and at most about
  10% shorter for the Weaver. The rooms of floor 1 alone pay the 10 coins of the cheapest relic.
- **Sounds:** every warning stays clear of the music with a boss's blow on top; needles, wall and great blade were made quieter for that.

- **Full run:** it found two things. The wall crash rose at its end like a warning, so its metal ring is lower and shorter now. And "all parts in
  step" failed once: the sound thread moved on while ten positions were read (733 of about 415,000 reads). Read under the lock: none.

## Review
Two rounds, each with readers who did not write the code and one who tried to refute their findings. First round: five real findings, all in
the kill (veil, cut parts, state ring, camera, menus in slow motion), all fixed. Second round, coins and saves included: one, the settings window
faded in slow motion; fixed the same way as the other menus.
