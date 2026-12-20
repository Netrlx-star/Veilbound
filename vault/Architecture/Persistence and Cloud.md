---
title: Persistence and Cloud
tags:
  - architecture
---

# Persistence and Cloud

| Data | Where | Code |
|---|---|---|
| Settings, key bindings | `user://settings.cfg` | `SettingsManager` |
| Run in progress | `user://veilbound_run_*.json` (save v3; v1/v2 still load) | `SaveManager` |
| Accounts, run scores | SQLite `veilbound.db` | `DatabaseManager`, `DatabaseModels` |
| Progression (unlocks, achievements, counters, codex, marks) | SQLite, per profile (`guest`, `user:<id>`, `demo`), migrations via `PRAGMA user_version` with backup | `ProgressionStore`, `ProgressionManager` |
| Leaderboards, cloud progress | Cloudflare Worker + D1 | `CloudApiClient`, `backend/` |

## Cloud backend (`backend/`)
Worker (`src/index.js`) with accounts, score submission and validation, standard and per-day Daily
Rite boards, plausibility checks, `/api/progress/sync`. Hero whitelist in `src/heroes.js`, daily
seed/hero in `src/daily.js` (must match the game's `DailyRite.cs`). Migrations in
`backend/migrations/`; deployed by the developer with `npx.cmd wrangler deploy`.

## Merge rules
Progress only grows: unlocks/achievements are unions, counters keep the maximum, so syncing is
order-independent. Soul Ash is two growing counters (earned, spent). Guest progress can be merged
into an account once. Local preferences (`pref_*`: vestment, skin, seals) are never synced.

> [!warning] Safety
> Tests never touch the real save folder or the live server — see [[Testing and Tools]].

Related: [[Runs and Rooms]] · [[Progression and Meta]]
