<#
.SYNOPSIS
    Exports the Windows build to build/windows/Veilbound.exe.

.DESCRIPTION
    Turns off dotnet's MSBuild node reuse and build server for this export only. With them on, the
    build-server processes started by `dotnet publish` stay alive after the export and Godot never
    exits, although the build itself is complete.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\export_windows.ps1 -Godot C:\Godot\Godot_v4.7.2-stable_mono_win64_console.exe
#>
param([string]$Godot = $env:GODOT)

$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $PSScriptRoot)
if (-not $Godot -or -not (Test-Path $Godot)) {
    Write-Host "Godot console executable not found. Pass -Godot <path> or set `$env:GODOT." -ForegroundColor Red
    exit 2
}

$env:MSBUILDDISABLENODEREUSE = "1"
$env:DOTNET_CLI_USE_MSBUILD_SERVER = "0"
try {
    New-Item -ItemType Directory -Force "build\windows" | Out-Null
    & $Godot --headless --path . --export-release "Windows Desktop" build/windows/Veilbound.exe
    if ($LASTEXITCODE -ne 0) { Write-Host "Export failed (exit code $LASTEXITCODE)." -ForegroundColor Red; exit $LASTEXITCODE }
    Write-Host "Exported to build\windows\Veilbound.exe" -ForegroundColor Green
}
finally {
    Remove-Item Env:MSBUILDDISABLENODEREUSE, Env:DOTNET_CLI_USE_MSBUILD_SERVER -ErrorAction SilentlyContinue
}
