# Veilbound

Top-down twin-stick roguelite for Windows, a 2026 diploma project.
Godot 4.7.2 .NET, C#, Compatibility renderer. The repo root is the Godot project root.
For current state, open bugs and the next task, read `vault/HANDOFF.md`.

## Code
- Game code is C#. GDScript is only for tests: use static typing there, and prefer signals to hardcoded `get_node()`.
- Content (heroes, items, bosses) is C# catalogs, not `.tres` files. Ids are permanent because saves and the server use them.
- The same seed must give the same run. Boss code uses `BossRng` and run generation uses `RunRng`, never `GD.Rand*`.
- Only `TimeScaleService` changes `Engine.TimeScale`.
- Bosses run on `SpineBoss`, and every attack must pass `BossAudit`. Attack timing lives in the attack data, not in rigs or effects.
- Bosses must be fair to blade and ranged heroes. Nothing on Normal may need the dash.
- Boss designs are original.

## Build and test
- Build: `dotnet build Veilbound.csproj -nologo -v q`. Not while tests run, because the DLL is locked.
- Test: `powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot <godot> [-Filter name] [-Jobs 4] [-Heavy] [-Cloud]`
- Tests never use the real save in `%APPDATA%\Godot\app_userdata\Veilbound`. Never commit `override.cfg`.

## Git
- Commit and push finished, building work to `main` without asking.
- No Claude attribution or Co-Authored-By lines.
- Stage files by name. Leave my uncommitted changes alone, including `scripts/ui/HUD.cs`; HUD additions go in `scripts/ui/HudSkin.cs`.
- Never touch the branch `before-ui-update`.

## Limits
- The live backend is read-only: no accounts, writes, remote D1 commands or deploys. Cloud tests use a local Worker.
- `assets/licensed/` is never pushed. Anything using it needs a procedural fallback. I download the art packs.
- Don't work on the thesis text until I name a day for it.

## Vault (`vault/`)
- Read `vault/index.md` before searching the vault, and update it when adding or deleting notes.
- Never touch `vault/.obsidian/`. Game code never refers to vault files.
