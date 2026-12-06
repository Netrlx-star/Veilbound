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
```

3. Deploy the Worker:

```powershell
npx.cmd wrangler deploy
```

4. Copy the printed `https://veilbound-api.<subdomain>.workers.dev` URL into `cloud_config.json` in the project root (`"apiBaseUrl"`), commit, and push!
