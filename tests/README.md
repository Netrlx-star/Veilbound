# Tests

- `game/` — end-to-end suites that run the real game headless (one GDScript per area).
- `cloud/` — the Worker API test and the game-against-server test; they only ever talk to a local
  Worker on `127.0.0.1`.
- `run_tests.ps1` — runs everything safely (separate test profile, no live server) and can write a
  results report.

```powershell
powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot <Godot console exe> [-Filter name] [-Cloud] [-Report docs/test-results.md]
```

What each suite covers, how isolation works, and what is not tested: [docs/testing.md](../docs/testing.md).

`write_balance_sheet.gd` regenerates [docs/balance.md](../docs/balance.md) from the game's data; the
runner calls it before the suites.
