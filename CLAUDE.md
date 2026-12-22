# Veilbound

Top-down twin-stick roguelite for Windows, a 2026 diploma project.
Godot 4.7.2 .NET, C#, Compatibility renderer. The repo root is the Godot project root.
The Obsidian vault in `vault/` is the project's memory: state, decisions, pitfalls, roadmap, thesis evidence.

## Session start
- Read `vault/00_Vault_Index.md` first, then run `git status -s` and `git log -5 --oneline`. Don't scan the whole vault or repo.
- If there are uncommitted changes that aren't mine, or commits that the index doesn't cover, say so and look at those files before acting.
- Open only the one or two notes that the index's routing table names for the task.

## What to trust
- Code and git beat the vault: check file names, symbols, scene paths and behaviour in the code before citing or editing them.
- For intent, rejected ideas, pitfalls and priorities, the vault beats what was said in older chats. What I say now beats both.
- Read `vault/03_Pitfalls_And_Invariants.md` before changing input actions, enemy `_Ready`, HUD tooltips, audio or shutdown, or cloud and SQLite errors.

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
- Update it when a task is finished, tested and committed. If a session ends in the middle, write the state under `WIP` in the index.
  - `00_Vault_Index.md`: active step, next step, and any note added or removed.
  - `04_Roadmap.md`: tick finished items with their short commit hash; add bugs that were found.
  - `02_Decisions_ADR.md`: three lines for each trade-off that isn't obvious, also when an idea is rejected.
  - `03_Pitfalls_And_Invariants.md`: each new Godot, .NET or D1 quirk as symptom, cause, rule.
  - `05_Diploma_Thesis.md`: one `[Thesis-Evidence]` line (code, diagram, test) when a change matters for the thesis.
- Index at most 60 lines, other core notes at most 150. Name files and commits; no code dumps. Old session logs go to `90_Archive/`.
- Never touch `vault/.obsidian/`. Game code never refers to vault files.
