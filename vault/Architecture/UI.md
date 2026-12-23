---
title: UI
tags:
  - architecture
  - ui
---

# UI (`scripts/ui/`)

- **Main menu** (`MainMenu`): hero altar with pack art, difficulty ladder, Daily Rite button,
  Achievements, Reliquary (which holds the item codex), Leaderboard, Settings (the button labelled
  "Sanctuary Codex"), Credits, account status (with earned title).
- **Windows:** `AccountModal`, `LeaderboardModal`, `SettingsMenu`, `PauseMenu` (`.tscn` scenes in
  `scenes/ui/`); `AchievementsModal`, `ReliquaryModal` (vestments, skins, codex & pool, Trials) and
  `CreditsModal` (built in code).
- **Comfort settings** (`SettingsMenu`, `SettingsManager`): Screen Shake 0-100%, Screen Flashes
  off/reduced/full, Hit Effects fewer/full, Boss Damage Numbers on/off, and Calm Picture, which turns three down at once. Never dim cues the player must read (gold parry flash).
- **In run:** `HUD` (hearts, coins/bombs/keys, active item, minimap, boss bar, banners),
  `TacticalMapOverlay` (full map), `GameOverScreen` (score, achievements earned, Soul Ash, next goals),
  `FloatingCombatText`.
- **Look:** `UiTheme`, `GothicStyleBox`, `GothicBarFill`, `UiFonts`, `UiGlyphs` (pixel glyphs),
  `UiIcons`, `MenuBackdrop`, `ScreenFader`, `UiAnim`.

> [!danger] HUD.cs rule
> The working copy of `scripts/ui/HUD.cs` differs from the repo only by the developer's own
> re-indent: keep it out of commits and don't revert it. New HUD parts are attached through
> `HudSkin.cs` (e.g. `WardDisplay`, `SlotDisplay`, `BossBarOverlay`).

Related: [[Project Overview]] · [[Bosses]]
