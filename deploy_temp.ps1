$ErrorActionPreference = 'Stop'
$ssmsExtDir = 'C:\Program Files\Microsoft SQL Server Management Studio 22\Release\Common7\IDE\Extensions\DataEventManager'
$buildOutput = 'c:\Users\basst\OneDrive\Documents\GitHub\basstiekema\data-event-manager\src\DataEventManager\bin\Ssms22\Release\net48'
$logFile = Join-Path $env:TEMP 'dem_deploy.log'

try {
    if (Test-Path $ssmsExtDir) {
        Remove-Item $ssmsExtDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $ssmsExtDir -Force | Out-Null
    Copy-Item "$buildOutput\*" -Destination $ssmsExtDir -Recurse -Force

    $dlls = @('DataEventManager.dll','DataEventManager.Events.dll','DataEventManager.History.dll','DataEventManager.Core.dll','DataEventManager.ObjectExplorer.dll')
    $results = @()
    foreach ($dll in $dlls) {
        $path = Join-Path $ssmsExtDir $dll
        if (Test-Path $path) {
            $info = Get-Item $path
            $results += "$dll = OK ($($info.LastWriteTime))"
        } else {
            $results += "$dll = MISSING"
        }
    }

    $cacheDir = Join-Path $env:LOCALAPPDATA 'Microsoft\SSMS'
    Get-ChildItem $cacheDir -Directory -Filter '22.0*' -ErrorAction SilentlyContinue | ForEach-Object {
        $cache = Join-Path $_.FullName 'ComponentModelCache'
        if (Test-Path $cache) {
            Remove-Item $cache -Recurse -Force -ErrorAction SilentlyContinue
            $results += "Cleared cache: $cache"
        }
    }

    $results -join "`n" | Out-File $logFile
    'DEPLOY OK' | Out-File $logFile -Append
} catch {
    "DEPLOY FAILED: $($_.Exception.Message)" | Out-File $logFile
}
