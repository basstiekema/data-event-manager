# DataEventManager

SSMS add-on for managing and executing frequently used SQL queries as "events", with Object Explorer customization.

## Features

- **Event Manager** - Save, organize, and execute frequently used queries with 1-click
- **Execution History** - Track all executed queries with timing and results
- **Object Explorer** - Hide folders, color nodes, pattern-based name rules

## Requirements

- SSMS 19 (32-bit) and/or SSMS 22 (64-bit)
- .NET Framework 4.8

## Build

```powershell
# SSMS 19
dotnet build DataEventManager.sln --configuration Release

# SSMS 22
dotnet build DataEventManagerSSMS22.sln --configuration Release
```

### SSMS interop DLLs

Before building, copy these from your SSMS installation to `lib/ssms19/` or `lib/ssms22/`:
- `ObjectExplorer.dll`
- `SqlWorkbench.Interfaces.dll`

Found in `<SSMS install path>\Common7\IDE\`.

## Install

Use the deploy scripts (requires admin, SSMS must be closed):

```powershell
# SSMS 19
.\DataEventManagerSSMS19.ps1

# SSMS 22
.\DataEventManagerSSMS22.ps1

# Uninstall
.\DataEventManagerSSMS19.ps1 -Uninstall
.\DataEventManagerSSMS22.ps1 -Uninstall
```

## Install on another PC (binaries only, SSMS 22)

For installing on a PC without source code, .NET SDK, or development tools — only SSMS 22 needs to be installed.

1. On the build machine, run `.\DataEventManagerSSMS22.ps1` to build.
2. The build produces a ready-to-distribute `DataEventManager-SSMS22.zip` (~8 MB) containing:
   - `net48/` — all binaries (5 DataEventManager DLLs, SQLite native, dependencies, manifest)
   - `Install-OnRemotePC.ps1` — self-contained installer
   - `README.txt` — quick reference

3. Copy the ZIP to the target PC, extract anywhere.
4. Close SSMS 22 if open.
5. Right-click `Install-OnRemotePC.ps1` → **Run with PowerShell** (auto-elevates to admin).
6. Start SSMS 22 — menu **DataEventManager** appears.

Uninstall: `powershell -ExecutionPolicy Bypass -File Install-OnRemotePC.ps1 -Uninstall`

Per-user data:

- Database: `%LOCALAPPDATA%\DataEventManager\data.db`
- Debug log: `%LOCALAPPDATA%\DataEventManager\debug.log`

## Architecture

```text
src/
  DataEventManager/               # Main VSPackage (menu, tool windows)
  DataEventManager.Core/          # SQLite database + SSMS interop
  DataEventManager.Events/        # Event management (entity, repo, WPF UI)
  DataEventManager.History/       # Execution history (entity, repo, WPF UI)
  DataEventManager.ObjectExplorer/ # OE enhancements (hiding, coloring, name rules)
```

Shared source code across SSMS versions. Version-specific project files (`.Ssms22.csproj`), manifests, and deploy scripts.
