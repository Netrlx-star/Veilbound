# Veilbound Cloud Backend (Cloudflare Worker + D1)

Zero-maintenance edge API using **Cloudflare Workers** + **Cloudflare D1 (SQLite)**.
Never sleeps or pauses due to inactivity — designed to pair cleanly with Veilbound's local SQLite offline fallback.

## One-Time Setup & Deploy (PowerShell)

Run inside the `backend/` folder (`npm.cmd` / `npx.cmd` work even when PowerShell restricts `.ps1` wrappers):

```powershell
cd C:\Users\nsarh\source\repos\CrashOut\Netrlx-star\Veilbound\backend
npm.cmd install
npx.cmd wrangler login
npx.cmd wrangler d1 create veilbound-db
```

1. Copy the `database_id` printed by `wrangler d1 create veilbound-db` into `backend/wrangler.toml`.
2. Initialize the remote D1 schema:

```powershell
npx.cmd wrangler d1 execute veilbound-db --remote --file=./schema.sql
npx.cmd wrangler d1 execute veilbound-db --remote --file=./migrations/0002_progress_and_daily.sql
```

3. Deploy the Worker:

```powershell
npx.cmd wrangler deploy
```

4. Copy the printed `https://veilbound-api.<subdomain>.workers.dev` URL into `cloud_config.json` in the project root (`"apiBaseUrl"`), commit, and push!

## Updating an existing deployment (December 2026: new heroes, progress sync, Daily Rite)

Run these once, in order, from the `backend` folder:

```powershell
npx.cmd wrangler d1 execute veilbound-db --remote --file=./migrations/0002_progress_and_daily.sql
npx.cmd wrangler deploy
```

The migration adds the progress tables and the `Mode`/`Seed`/`DailyDate` columns on `RunScores`
(existing runs become `standard`). Run it only once: a second run fails on the duplicate columns,
which is harmless. Deploy after the migration, because the new Worker writes those columns.

What the update adds:

- `POST /api/progress/sync` (signed in): two-way merge of unlocks, achievements, counters, codex and
  completion marks. Sets are combined and counters keep the larger value, so syncs from several
  devices never lose progress.
- `GET /api/daily`: today's Daily Rite (UTC date, seed, hero). Daily runs are submitted with
  `mode: "daily"`, checked against the day's seed and hero (Normal only, today or yesterday), and
  have their own board: `GET /api/leaderboard?mode=daily&dailyDate=YYYY-MM-DD` (best run per player).
  Standard boards no longer include daily runs.
- Light plausibility checks on submitted runs (floors need time; kills are capped by run time).
- The hero list now lives in `src/heroes.js` (the game checks it matches its own roster and order).

## Updating again (a run sent twice counts once, 30 December 2026)

Only the Worker changed, the database didn't, so there is no migration to run:

```powershell
npx.cmd wrangler deploy
```

If the answer to `POST /api/runs` takes longer than the game waits (3 s), the game sends the run again later with
the same `playedAt`. The Worker now counts a player's run with a known `playedAt` once. Until it is deployed
nothing breaks: a run with a late answer can still be stored twice, as before.

## Testing locally (never touches the live database)

```powershell
npx.cmd wrangler d1 execute veilbound-db --local --persist-to C:\Temp\vb-d1 --file=./schema.sql
npx.cmd wrangler d1 execute veilbound-db --local --persist-to C:\Temp\vb-d1 --file=./migrations/0002_progress_and_daily.sql
npx.cmd wrangler dev --local --persist-to C:\Temp\vb-d1 --port 8787
```

Point the game at it with the environment variable `VEILBOUND_API_URL=http://127.0.0.1:8787`.
