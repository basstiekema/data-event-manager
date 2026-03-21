# DataEventManager - Build & Deploy to SSMS 22
# Usage:
#   .\DataEventManagerSSMS22.ps1          # Build + Deploy
#   .\DataEventManagerSSMS22.ps1 -Uninstall  # Verwijder extensie

param(
    [switch]$Uninstall,
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"

# --- Admin check ---
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "Herstart als Administrator..." -ForegroundColor Yellow
    $args = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", $MyInvocation.MyCommand.Path)
    if ($Uninstall) { $args += "-Uninstall" }
    if ($NoBuild) { $args += "-NoBuild" }
    Start-Process powershell -Verb RunAs -ArgumentList $args -Wait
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
    if (Test-Path (Join-Path $loc "SSMS.exe")) {
        $ssmsIdeDir = $loc
        break
    }
}

if (-not $ssmsIdeDir) {
    Write-Host "SSMS 22 niet gevonden op deze PC." -ForegroundColor Red
    Write-Host "Gecontroleerde locaties:" -ForegroundColor Yellow
    $ssmsLocations | ForEach-Object { Write-Host "  $_" }
    exit 1
}

$SsmsExtDir = Join-Path $ssmsIdeDir "Extensions\DataEventManager"
$BuildOutput = Join-Path $PSScriptRoot "src\DataEventManager\bin\Ssms22\Release\net48"

Write-Host "SSMS 22 gevonden: $ssmsIdeDir" -ForegroundColor Gray
Write-Host ""

# --- Uninstall ---
if ($Uninstall) {
    if (Test-Path $SsmsExtDir) {
        Remove-Item $SsmsExtDir -Recurse -Force
        Write-Host "DataEventManager verwijderd uit SSMS 22." -ForegroundColor Green
    } else {
        Write-Host "DataEventManager is niet geinstalleerd in SSMS 22." -ForegroundColor Yellow
    }
    exit 0
}

# --- Check of SSMS draait ---
$ssmsProcess = Get-Process "SSMS" -ErrorAction SilentlyContinue
if ($ssmsProcess) {
    Write-Host "SSMS is nog open. Sluit SSMS eerst af en run dit script opnieuw." -ForegroundColor Red
    exit 1
}

# --- Build ---
if (-not $NoBuild) {
    Write-Host "Building SSMS 22 solution..." -ForegroundColor Cyan
    Push-Location $PSScriptRoot
    dotnet build DataEventManagerSSMS22.sln --configuration Release
    $buildResult = $LASTEXITCODE
    Pop-Location
    if ($buildResult -ne 0) {
        Write-Host "Build failed!" -ForegroundColor Red
        exit 1
    }
    Write-Host ""
}

# --- Check build output ---
if (-not (Test-Path $BuildOutput)) {
    Write-Host "Build output niet gevonden: $BuildOutput" -ForegroundColor Red
    Write-Host "Run zonder -NoBuild flag." -ForegroundColor Yellow
    exit 1
}

# --- Deploy ---
if (Test-Path $SsmsExtDir) {
    Remove-Item $SsmsExtDir -Recurse -Force
}
New-Item -ItemType Directory -Path $SsmsExtDir -Force | Out-Null

Write-Host "Deploying naar: $SsmsExtDir" -ForegroundColor Cyan
Copy-Item "$BuildOutput\*" -Destination $SsmsExtDir -Recurse -Force

# --- Trigger extension rescan + clear cache ---
$configChanged = Join-Path $ssmsIdeDir "Extensions\extensions.configurationchanged"
if (Test-Path $configChanged) {
    [System.IO.File]::SetLastWriteTimeUtc($configChanged, [DateTime]::UtcNow)
}
$cacheDir = Join-Path $env:LOCALAPPDATA "Microsoft\SSMS"
Get-ChildItem $cacheDir -Directory -Filter "22.0*" -ErrorAction SilentlyContinue | ForEach-Object {
    $cache = Join-Path $_.FullName "ComponentModelCache"
    if (Test-Path $cache) {
        Remove-Item $cache -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Cleared ComponentModelCache: $cache" -ForegroundColor Gray
    }
}

# --- Verify ---
$mainDll = Join-Path $SsmsExtDir "DataEventManager.dll"
$oeDll = Join-Path $SsmsExtDir "DataEventManager.ObjectExplorer.dll"
if ((Test-Path $mainDll) -and (Test-Path $oeDll)) {
    Write-Host ""
    Write-Host "Deploy geslaagd!" -ForegroundColor Green
    Write-Host "Start SSMS 22 opnieuw op om DataEventManager te laden."
    Write-Host ""
    Write-Host "Menu: DataEventManager > Event Manager / Execution History / Object Explorer Settings"
} else {
    Write-Host "Deploy gefaald - DLL niet gevonden na kopieren." -ForegroundColor Red
    if (-not (Test-Path $mainDll)) { Write-Host "  Ontbreekt: DataEventManager.dll" -ForegroundColor Yellow }
    if (-not (Test-Path $oeDll)) { Write-Host "  Ontbreekt: DataEventManager.ObjectExplorer.dll" -ForegroundColor Yellow }
    exit 1
}
