<#
.SYNOPSIS
    Runs Veilbound's automated tests: every game suite headless in Godot, and optionally the cloud
    API against a LOCAL Cloudflare Worker (never the live server).

.DESCRIPTION
    Safety, for every run:
      - The game is pointed at a separate profile folder (%APPDATA%\VeilboundTest) through a temporary
        override.cfg, so the player's own saves, settings and database are never touched. Each suite
        starts from an empty folder, and the folder and override.cfg are removed afterwards.
      - Game suites see VEILBOUND_API_URL=http://127.0.0.1:1, so they contact no server at all.
      - Every test script also refuses to run unless it sees the isolated folder.
      - -Cloud starts `wrangler dev --local` with a throw-away database in %TEMP%; test accounts
        only ever exist there.

.PARAMETER Godot
    Path to the Godot 4.7 .NET *console* executable. Defaults to $env:GODOT.

.PARAMETER Filter
    Only run suites whose file name contains this text (e.g. "meta").

.PARAMETER Cloud
    Also run the cloud tests against a local Worker (needs Node.js and `npm install` in backend/).

.PARAMETER Report
    Write a Markdown results table to this path (e.g. docs/test-results.md).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tests\run_tests.ps1 -Godot C:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe
#>
param(
    [string]$Godot = $env:GODOT,
    [string]$Filter = "",
    [switch]$Cloud,
    [string]$Report = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not $Godot -or -not (Test-Path $Godot)) {
    Write-Host "Godot console executable not found. Pass -Godot <path> or set `$env:GODOT." -ForegroundColor Red
    exit 2
}
if (Test-Path "override.cfg") {
    Write-Host "override.cfg already exists in the project folder - refusing to overwrite it." -ForegroundColor Red
    exit 2
}

# The order is roughly the order the features were built in.
$suites = @(
    @{ File = "tests/game/test_content_foundation.gd"; Area = "Content data, hero catalog, item ids, save format v3 (and v2 loading)" },
    @{ File = "tests/game/test_combat_pipeline.gd";    Area = "Stat stack, statuses, hit pipeline, projectile behaviours, seeded item pools" },
    @{ File = "tests/game/test_heroes_wave1.gd";       Area = "Pyre Acolyte, Vow-Keeper, Mummer; Wards; charge types; wave 1 items and sets" },
    @{ File = "tests/game/test_progression.gd";        Area = "Database migration, locked content, achievements, unlocks, difficulty ladder" },
    @{ File = "tests/game/test_showcase_demo.gd";      Area = "Showcase demo profile (unlock-all, fixed seed, nothing recorded)" },
    @{ File = "tests/game/test_content_wave2.gd";      Area = "Stormcantor, Tithe Warden, Sundered; trinkets and Omens; wave 2 items, sets, achievements" },
    @{ File = "tests/game/test_meta_progression.gd";   Area = "Soul Ash, Reliquary (vestments, skins, seals, consecration), Trials" },
    @{ File = "tests/game/test_projectile_rules.gd";    Area = "Proc-depth guard, bouncing shots, boomerang shots" },
    @{ File = "tests/game/test_save_continue.gd";      Area = "Auto-save and continue restores the loadout and synergies" },
    @{ File = "tests/game/test_floor_layout.gd";       Area = "40 generated floors: boss, treasure, shop and secret room on every floor" },
    @{ File = "tests/game/test_secret_room.gd";        Area = "Secret room generation, bomb reveal, loot" },
    @{ File = "tests/game/test_enemies.gd";            Area = "Charger telegraph and charge, stationary Turret" },
    @{ File = "tests/game/test_sovereign_boss.gd";     Area = "Final boss: telegraphs, parry stagger, death slow motion" },
    @{ File = "tests/game/test_boss_patterns.gd";      Area = "Boss data audit (warnings, gaps, drift, openings) at every tier, pattern math, pinned attack order for a seed, deck shuffles independent of position" },
    @{ File = "tests/game/test_boss_spine.gd";         Area = "Boss spine live: blade deflects, parry, fragile and parryable bullets, Exposed, Freeze, Veil Break, phase lock and transition, bullet pool" },
    @{ File = "tests/game/test_goliath_boss.gd";       Area = "Veil Goliath on the spine: rig, Crater Leap (follow, lock, flight, landing, shockwave, Exposed), Ember Retch, Knuckle Sweep, phase 2 Cinder Rain, Retch+, Twin Leap" },
    @{ File = "tests/game/test_boss_rig.gd";           Area = "Rig toolkit (springs, IK, chain, gait, snapping, afterimages) and the Weaver's planted feet" },
    @{ File = "tests/game/test_boss_rules.gd";         Area = "Boss intro gate, no hit-stop on boss hits, knockback resistance, attack warnings, seeded boss decisions" },
    @{ File = "tests/game/test_boss_deaths.gd";        Area = "All 3 bosses: death dissolve, cleanup, time restored" },
    @{ File = "tests/game/test_smoke_tour.gd";         Area = "Smoke tour: all 8 heroes with every relic, active, trinket and Omen, floors 1-3" },
    @{ File = "tests/game/test_balance_benchmark.gd";  Area = "Balance benchmark: every hero vs the same fixed wave, 3 trials (clear time, damage taken)"; Timeout = 900 }
)
if ($Filter) { $suites = @($suites | Where-Object { $_.File -like "*$Filter*" }) }

$scratch = Join-Path $env:TEMP "veilbound-tests"
New-Item -ItemType Directory -Force $scratch | Out-Null
$testDir = Join-Path $env:APPDATA "VeilboundTest"
$results = New-Object System.Collections.Generic.List[object]
$bench = New-Object System.Collections.Generic.List[string]

function Invoke-Suite([string]$file, [string]$area, [int]$timeoutSec = 300) {
    if (Test-Path $testDir) { Remove-Item $testDir -Recurse -Force }
    $out = Join-Path $scratch "out.log"; $err = Join-Path $scratch "err.log"
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process -FilePath $Godot -ArgumentList @("--headless", "--path", ".", "-s", "res://$file") `
        -PassThru -NoNewWindow -RedirectStandardOutput $out -RedirectStandardError $err
    $null = $p.Handle   # keeps the exit code readable in Windows PowerShell 5
    $timedOut = -not $p.WaitForExit($timeoutSec * 1000)
    if ($timedOut) { Stop-Process -Id $p.Id -Force }
    $sw.Stop()
    $lines = @(Get-Content $out, $err -ErrorAction SilentlyContinue)
    $passes = @($lines | Where-Object { $_ -match '^TEST PASS' }).Count
    $fails = @($lines | Where-Object { $_ -match '^TEST FAIL' })
    $errors = @($lines | Where-Object { $_ -match 'SCRIPT ERROR|^ERROR: |Unhandled exception|NullReferenceException' })
    $aborted = @($lines | Where-Object { $_ -match '^TEST (ABORT|TIMEOUT)' })
    $ok = (-not $timedOut) -and $p.ExitCode -eq 0 -and $fails.Count -eq 0 -and $errors.Count -eq 0 -and $aborted.Count -eq 0
    $checks = if ($passes + $fails.Count -gt 0) { "$passes/$($passes + $fails.Count)" } else { "runs clean" }
    $name = [IO.Path]::GetFileNameWithoutExtension($file)
    Write-Host ("{0,-28} {1,-5} {2,-10} {3,5}s" -f $name, $(if ($ok) { "PASS" } else { "FAIL" }), $checks, [int]$sw.Elapsed.TotalSeconds) `
        -ForegroundColor $(if ($ok) { "Green" } else { "Red" })
    foreach ($l in ($fails + $errors + $aborted | Select-Object -First 6)) { Write-Host "    $l" -ForegroundColor DarkYellow }
    $results.Add([pscustomobject]@{ Suite = $name; Area = $area; Ok = $ok; Checks = $checks; Seconds = [int]$sw.Elapsed.TotalSeconds })
    return $lines
}

Write-Host "Building C#..." -ForegroundColor Cyan
dotnet build Veilbound.csproj -nologo -v q | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed." -ForegroundColor Red; exit 1 }

"[application]`n`nconfig/use_custom_user_dir=true`nconfig/custom_user_dir_name=`"VeilboundTest`"`n" | Set-Content "override.cfg" -Encoding ascii
$oldApi = $env:VEILBOUND_API_URL
$wrangler = $null
try {
    $env:VEILBOUND_API_URL = "http://127.0.0.1:1"   # game suites: no server at all

    # Import first: a fresh clone has no .godot cache, and new scripts need their ids
    Write-Host "Importing the project..." -ForegroundColor Cyan
    $ip = Start-Process -FilePath $Godot -ArgumentList @("--headless", "--path", ".", "--import") -PassThru -NoNewWindow `
        -RedirectStandardOutput (Join-Path $scratch "import.log") -RedirectStandardError (Join-Path $scratch "import.err")
    $null = $ip.Handle
    if (-not $ip.WaitForExit(600000)) { Stop-Process -Id $ip.Id -Force; throw "The Godot import did not finish." }

    # The balance sheet is generated from the game's data, so it is refreshed on every run
    if (Test-Path $testDir) { Remove-Item $testDir -Recurse -Force }
    $bp = Start-Process -FilePath $Godot -ArgumentList @("--headless", "--path", ".", "-s", "res://tests/write_balance_sheet.gd") -PassThru -NoNewWindow `
        -RedirectStandardOutput (Join-Path $scratch "balance.log") -RedirectStandardError (Join-Path $scratch "balance.err")
    $null = $bp.Handle
    if ($bp.WaitForExit(120000) -and $bp.ExitCode -eq 0) { Write-Host "Balance sheet regenerated (docs/balance.md)." -ForegroundColor Cyan }
    else { Write-Host "Balance sheet could not be regenerated." -ForegroundColor DarkYellow }
    foreach ($s in $suites) {
        $lines = Invoke-Suite $s.File $s.Area $(if ($s.Timeout) { $s.Timeout } else { 300 })
        foreach ($l in $lines) { if ($l -match "^BENCH ") { $bench.Add($l) } }
    }

    if ($Cloud) {
        Write-Host "Starting a local Worker with a throw-away database..." -ForegroundColor Cyan
        if (Get-NetTCPConnection -LocalPort 8787 -State Listen -ErrorAction SilentlyContinue) { throw "Port 8787 is already in use." }
        $d1 = Join-Path $scratch ("d1-" + [guid]::NewGuid().ToString("N").Substring(0, 8))
        Push-Location backend
        $ErrorActionPreference = "Continue"   # wrangler prints warnings on stderr; they are not failures
        try {
            npx.cmd wrangler d1 execute veilbound-db --local --persist-to $d1 --file=./schema.sql 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Creating the local database failed." }
            Get-ChildItem migrations\*.sql | Sort-Object Name | ForEach-Object {
                npx.cmd wrangler d1 execute veilbound-db --local --persist-to $d1 --file="./migrations/$($_.Name)" 2>&1 | Out-Null
                if ($LASTEXITCODE -ne 0) { throw "Migration $($_.Name) failed on the local database." }
            }
            $wrangler = Start-Process -FilePath "npx.cmd" -ArgumentList @("wrangler", "dev", "--local", "--persist-to", $d1, "--port", "8787") `
                -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $scratch "wrangler.log") -RedirectStandardError (Join-Path $scratch "wrangler.err")
        } finally { Pop-Location }
        $up = $false
        for ($i = 0; $i -lt 60 -and -not $up; $i++) {
            Start-Sleep -Seconds 1
            try { $up = (Invoke-RestMethod "http://127.0.0.1:8787/api/health" -TimeoutSec 2).ok -eq $true } catch { }
        }
        if (-not $up) { throw "The local Worker did not start (see $scratch\wrangler.err)." }

        # API tests (accounts, scores, progress sync, Daily Rite validation)
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $api = @(node tests/cloud/api_test.mjs 2>&1 | ForEach-Object { "$_" })
        $apiPass = @($api | Where-Object { $_ -cmatch '^TEST PASS' }).Count; $apiFail = @($api | Where-Object { $_ -cmatch '^TEST FAIL' })
        $apiOk = $LASTEXITCODE -eq 0 -and $apiFail.Count -eq 0 -and $apiPass -gt 0
        Write-Host ("{0,-28} {1,-5} {2,-10} {3,5}s" -f "api_test (Worker)", $(if ($apiOk) { "PASS" } else { "FAIL" }), "$apiPass/$($apiPass + $apiFail.Count)", [int]$sw.Elapsed.TotalSeconds) -ForegroundColor $(if ($apiOk) { "Green" } else { "Red" })
        foreach ($l in ($apiFail | Select-Object -First 6)) { Write-Host "    $l" -ForegroundColor DarkYellow }
        $results.Add([pscustomobject]@{ Suite = "api_test"; Area = "Worker API: accounts, scores, validation, progress merge, Daily Rite"; Ok = $apiOk; Checks = "$apiPass/$($apiPass + $apiFail.Count)"; Seconds = [int]$sw.Elapsed.TotalSeconds })

        # The game itself against the local Worker: guest merge, sync, a Daily Rite run, then a server-side check
        $daily = Invoke-RestMethod "http://127.0.0.1:8787/api/daily"
        $env:P5_DAILY = "$($daily.date)|$($daily.seed)|$($daily.heroClass)"
        $env:VEILBOUND_API_URL = "http://127.0.0.1:8787"
        $lines = Invoke-Suite "tests/cloud/test_cloud_sync_game.gd" "Game against the local Worker: account, guest merge, sync, Daily Rite run"
        $user = (($lines | Where-Object { $_ -match '^USER ' } | Select-Object -First 1) -replace '^USER ', '').Trim()
        if ($user) {
            $v = @(node tests/cloud/verify_game_sync.mjs $user 2>&1 | ForEach-Object { "$_" })
            $vFail = @($v | Where-Object { $_ -cmatch ' FAIL' }); $vPass = @($v | Where-Object { $_ -cmatch ' PASS' }).Count
            $vOk = $vFail.Count -eq 0 -and $vPass -gt 0
            Write-Host ("{0,-28} {1,-5} {2,-10}" -f "server-side check", $(if ($vOk) { "PASS" } else { "FAIL" }), "$vPass/$($vPass + $vFail.Count)") -ForegroundColor $(if ($vOk) { "Green" } else { "Red" })
            $results.Add([pscustomobject]@{ Suite = "verify_game_sync"; Area = "Server holds the game's progress and Daily Rite run (not on the standard board)"; Ok = $vOk; Checks = "$vPass/$($vPass + $vFail.Count)"; Seconds = 0 })
        }
    }
}
finally {
    if ($wrangler) { & taskkill.exe /PID $wrangler.Id /T /F 2>&1 | Out-Null }
    Remove-Item "override.cfg" -Force -ErrorAction SilentlyContinue
    if (Test-Path $testDir) { Remove-Item $testDir -Recurse -Force }
    $env:VEILBOUND_API_URL = $oldApi
    Remove-Item Env:P5_DAILY -ErrorAction SilentlyContinue
}

$failed = @($results | Where-Object { -not $_.Ok }).Count
Write-Host ""
Write-Host ("{0} of {1} suites passed." -f ($results.Count - $failed), $results.Count) -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })

if ($Report) {
    $md = New-Object System.Text.StringBuilder
    [void]$md.AppendLine("# Veilbound test results")
    [void]$md.AppendLine("")
    [void]$md.AppendLine("Generated by ``tests/run_tests.ps1`` on $(Get-Date -Format 'yyyy-MM-dd HH:mm') (Godot $((& $Godot --version) | Select-Object -First 1)).")
    [void]$md.AppendLine("")
    [void]$md.AppendLine("**$($results.Count - $failed) of $($results.Count) suites passed.** Checks are the individual assertions in each suite; ""runs clean"" means the suite has no assertions and passes when it finishes without any script or engine error.")
    [void]$md.AppendLine("")
    [void]$md.AppendLine("| Suite | What it covers | Result | Checks | Time |")
    [void]$md.AppendLine("|---|---|---|---|---|")
    foreach ($r in $results) {
        [void]$md.AppendLine("| ``$($r.Suite)`` | $($r.Area) | $(if ($r.Ok) { 'pass' } else { '**FAIL**' }) | $($r.Checks) | $($r.Seconds) s |")
    }
    if ($bench.Count -gt 0) {
        [void]$md.AppendLine("")
        [void]$md.AppendLine("## Balance benchmark")
        [void]$md.AppendLine("")
        [void]$md.AppendLine("Each hero with its base kit on floor 1 against the same wave of 8 enemies (3 Chasers, 2 Shooters, 2 Flies, 1 Charger), same seed, 3 trials with the wave rotated. A bot plays with the real controls. Median of the 3 trials; damage in hearts (a hit absorbed by a Ward, or 3 of the Tithe Warden's coins, counts as half a heart, like an ordinary hit).")
        [void]$md.AppendLine("")
        [void]$md.AppendLine("| Hero | Clear time (s) | Damage taken (hearts) | Trials (s) |")
        [void]$md.AppendLine("|---|---|---|---|")
        foreach ($b in $bench) {
            if ($b -match '^BENCH (\S+) clear_s=([\d.]+) damage_hearts=([\d.]+) trials=(.*)$') {
                [void]$md.AppendLine("| $($Matches[1]) | $($Matches[2]) | $($Matches[3]) | $($Matches[4]) |")
            }
        }
    }
    [IO.File]::WriteAllText((Join-Path $root $Report), $md.ToString().Replace("`r`n", "`n"))
    Write-Host "Report written to $Report"
}
exit $(if ($failed -eq 0) { 0 } else { 1 })
