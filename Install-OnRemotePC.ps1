# DataEventManager - Install op andere PC met SSMS 22
# Plaats dit script in dezelfde directory als de uitgepakte 'net48' folder, dan run als admin.
#
# Verwachte structuur:
#   <somewhere>\DataEventManager-SSMS22\
#     Install-OnRemotePC.ps1   <-- dit script
#     net48\                    <-- uitgepakte build output
#       DataEventManager.dll
#       ...

param(
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"

# --- Admin check ---
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "Herstart als Administrator..." -ForegroundColor Yellow
    $argList = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", $MyInvocation.MyCommand.Path)
    if ($Uninstall) { $argList += "-Uninstall" }
    Start-Process powershell -Verb RunAs -ArgumentList $argList -Wait
    exit $LASTEXITCODE
}

# --- SSMS 22 detecteren ---
$ssmsLocations = @(
    "C:\Program Files\Microsoft SQL Server Management Studio 22\Release\Common7\IDE",
    "C:\Program Files\Microsoft SQL Server Management Studio 22\Common7\IDE",
    "${env:ProgramFiles}\Microsoft SQL Server Management Studio 22\Release\Common7\IDE"
)
$ssmsIdeDir = $null
foreach ($loc in $ssmsLocations) {
    if (Test-Path (Join-Path $loc "SSMS.exe")) { $ssmsIdeDir = $loc; break }
}
if (-not $ssmsIdeDir) {
    Write-Host "SSMS 22 niet gevonden." -ForegroundColor Red
    Write-Host "Gecontroleerde locaties:" -ForegroundColor Yellow
    $ssmsLocations | ForEach-Object { Write-Host "  $_" }
    Read-Host "Druk Enter om te sluiten"
    exit 1
}

$SsmsExtDir = Join-Path $ssmsIdeDir "Extensions\DataEventManager"
Write-Host "SSMS 22 gevonden: $ssmsIdeDir" -ForegroundColor Gray

# --- Uninstall ---
if ($Uninstall) {
    if (Test-Path $SsmsExtDir) {
        Remove-Item $SsmsExtDir -Recurse -Force
        Write-Host "DataEventManager verwijderd." -ForegroundColor Green
    } else {
        Write-Host "DataEventManager is niet geinstalleerd." -ForegroundColor Yellow
    }
    Read-Host "Druk Enter om te sluiten"
    exit 0
}

# --- Check SSMS niet draait ---
$ssmsProcess = Get-Process "SSMS" -ErrorAction SilentlyContinue
if ($ssmsProcess) {
    Write-Host "SSMS draait nog. Sluit SSMS eerst af." -ForegroundColor Red
    Read-Host "Druk Enter om te sluiten"
    exit 1
}

# --- Source directory bepalen ---
$source = Join-Path $PSScriptRoot "net48"
if (-not (Test-Path $source)) {
    Write-Host "Source directory niet gevonden: $source" -ForegroundColor Red
    Write-Host "Plaats dit script in dezelfde folder als de 'net48' subdirectory." -ForegroundColor Yellow
    Read-Host "Druk Enter om te sluiten"
    exit 1
}

$mainDll = Join-Path $source "DataEventManager.dll"
if (-not (Test-Path $mainDll)) {
    Write-Host "DataEventManager.dll niet gevonden in $source" -ForegroundColor Red
    Read-Host "Druk Enter om te sluiten"
    exit 1
}

# --- Deploy ---
Write-Host "Deployen naar: $SsmsExtDir" -ForegroundColor Cyan
if (Test-Path $SsmsExtDir) { Remove-Item $SsmsExtDir -Recurse -Force }
New-Item -ItemType Directory -Path $SsmsExtDir -Force | Out-Null
Copy-Item "$source\*" -Destination $SsmsExtDir -Recurse -Force

# --- Trigger rescan + clear cache ---
$configChanged = Join-Path $ssmsIdeDir "Extensions\extensions.configurationchanged"
if (Test-Path $configChanged) {
    [System.IO.File]::SetLastWriteTimeUtc($configChanged, [DateTime]::UtcNow)
}
Get-ChildItem (Join-Path $env:LOCALAPPDATA "Microsoft\SSMS") -Directory -Filter "22.0*" -ErrorAction SilentlyContinue | ForEach-Object {
    $cache = Join-Path $_.FullName "ComponentModelCache"
    if (Test-Path $cache) {
        Remove-Item $cache -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Cache gewist: $cache" -ForegroundColor Gray
    }
}

# --- Verify ---
$expectedDlls = @(
    "DataEventManager.dll",
    "DataEventManager.Core.dll",
    "DataEventManager.Events.dll",
    "DataEventManager.History.dll",
    "DataEventManager.ObjectExplorer.dll"
)
$allOk = $true
foreach ($dll in $expectedDlls) {
    if (-not (Test-Path (Join-Path $SsmsExtDir $dll))) {
        Write-Host "  ONTBREEKT: $dll" -ForegroundColor Red
        $allOk = $false
    }
}

if ($allOk) {
    Write-Host ""
    Write-Host "Deploy geslaagd!" -ForegroundColor Green
    Write-Host "Start SSMS 22 op om DataEventManager te laden." -ForegroundColor White
    Write-Host "Menu: DataEventManager > Event Manager / Execution History / Object Explorer Settings" -ForegroundColor Gray
} else {
    Write-Host "Deploy gefaald." -ForegroundColor Red
}
Write-Host ""
Read-Host "Druk Enter om te sluiten"
