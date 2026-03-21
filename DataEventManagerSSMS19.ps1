# DataEventManager - Build & Deploy to SSMS 19
# Usage:
#   .\DataEventManagerSSMS19.ps1          # Build + Deploy
#   .\DataEventManagerSSMS19.ps1 -Uninstall  # Verwijder extensie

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

# --- SSMS 19 detecteren ---
$ssmsLocations = @(
    "C:\Program Files (x86)\Microsoft SQL Server Management Studio 19\Common7\IDE",
    "C:\Program Files\Microsoft SQL Server Management Studio 19\Common7\IDE",
    "${env:ProgramFiles(x86)}\Microsoft SQL Server Management Studio 19\Common7\IDE"
)

$ssmsIdeDir = $null
foreach ($loc in $ssmsLocations) {
    if (Test-Path (Join-Path $loc "Ssms.exe")) {
        $ssmsIdeDir = $loc
        break
    }
}

if (-not $ssmsIdeDir) {
    Write-Host "SSMS 19 niet gevonden op deze PC." -ForegroundColor Red
    Write-Host "Gecontroleerde locaties:" -ForegroundColor Yellow
    $ssmsLocations | ForEach-Object { Write-Host "  $_" }
    exit 1
}

$SsmsExtDir = Join-Path $ssmsIdeDir "Extensions\DataEventManager"
$BuildOutput = Join-Path $PSScriptRoot "src\DataEventManager\bin\Release\net48"

Write-Host "SSMS 19 gevonden: $ssmsIdeDir" -ForegroundColor Gray
Write-Host ""

# --- Uninstall ---
if ($Uninstall) {
    if (Test-Path $SsmsExtDir) {
        Remove-Item $SsmsExtDir -Recurse -Force
        Write-Host "DataEventManager verwijderd uit SSMS." -ForegroundColor Green
    } else {
        Write-Host "DataEventManager is niet geinstalleerd." -ForegroundColor Yellow
    }
    exit 0
}

# --- Check of SSMS draait ---
$ssmsProcess = Get-Process "Ssms" -ErrorAction SilentlyContinue
if ($ssmsProcess) {
    Write-Host "SSMS is nog open. Sluit SSMS eerst af en run dit script opnieuw." -ForegroundColor Red
    exit 1
}

# --- Build ---
if (-not $NoBuild) {
    Write-Host "Building solution..." -ForegroundColor Cyan
    Push-Location $PSScriptRoot
    dotnet build --configuration Release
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

# --- Verify ---
$mainDll = Join-Path $SsmsExtDir "DataEventManager.dll"
$oeDll = Join-Path $SsmsExtDir "DataEventManager.ObjectExplorer.dll"
if ((Test-Path $mainDll) -and (Test-Path $oeDll)) {
    Write-Host ""
    Write-Host "Deploy geslaagd!" -ForegroundColor Green
    Write-Host "Start SSMS opnieuw op om DataEventManager te laden."
    Write-Host ""
    Write-Host "Menu: DataEventManager > Event Manager / Execution History / Object Explorer Settings"
} else {
    Write-Host "Deploy gefaald - DLL niet gevonden na kopieren." -ForegroundColor Red
    if (-not (Test-Path $mainDll)) { Write-Host "  Ontbreekt: DataEventManager.dll" -ForegroundColor Yellow }
    if (-not (Test-Path $oeDll)) { Write-Host "  Ontbreekt: DataEventManager.ObjectExplorer.dll" -ForegroundColor Yellow }
    exit 1
}
