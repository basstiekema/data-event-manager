# DataEventManager

SSMS extensie (VSPackage) voor het beheren en uitvoeren van veelgebruikte SQL queries als "events", met Object Explorer customization.

## Architectuur

```text
DataEventManager.sln                    # SSMS 19 solution
DataEventManagerSSMS22.sln              # SSMS 22 solution
src/
  DataEventManager/                     # Main VSPackage (menu, tool windows)
  DataEventManager.Core/               # SQLite database + SSMS interop (Dapper)
  DataEventManager.Events/             # Event management (entity, repo, WPF UI)
  DataEventManager.History/            # Execution history (entity, repo, WPF UI)
  DataEventManager.ObjectExplorer/     # OE enhancements (node hiding, coloring, name rules)
lib/
  ssms19/                              # SSMS 19 interop DLLs (niet in git)
  ssms22/                              # SSMS 22 interop DLLs (niet in git)
```

## SSMS 19 vs SSMS 22

Gedeelde broncode (.cs/.xaml), aparte project files per SSMS versie:

| | SSMS 19 | SSMS 22 |
|--|---------|---------|
| Architectuur | 32-bit (x86) | 64-bit (x64) |
| VS Shell | 15.0 | 17.0 |
| Solution | `DataEventManager.sln` | `DataEventManagerSSMS22.sln` |
| Deploy | `DataEventManagerSSMS19.ps1` | `DataEventManagerSSMS22.ps1` |
| Project suffix | `.csproj` | `.Ssms22.csproj` |
| Output | `bin/Release/` | `bin/Ssms22/Release/` |
| Manifest | `extension.vsixmanifest` | `extension.ssms22.vsixmanifest` |
| CommandBars | COM interop (v8) | Managed _Marshaler (v18, IL emit voor events) |

SSMS 22 specifieke workarounds staan in `DataEventManagerPackage.cs`:
- Native SQLite: auto-detect x86/x64 via `IntPtr.Size`
- Menu events: IL emit (`DynamicMethod`) om runtime delegate types te matchen (v8 vs v18 mismatch)

## Tech Stack

- .NET Framework 4.8, C#, WPF
- SQLite (via Dapper + Microsoft.Data.Sqlite)
- VS Shell SDK 15.0 (forward-compatible met SSMS 22)
- Win32 NM_CUSTOMDRAW voor TreeView kleuring

## Build & Deploy

```powershell
# SSMS 19
dotnet build DataEventManager.sln --configuration Release
.\DataEventManagerSSMS19.ps1

# SSMS 22
dotnet build DataEventManagerSSMS22.sln --configuration Release
.\DataEventManagerSSMS22.ps1
```

Deploy scripts vereisen admin rechten en dat SSMS gesloten is.

## Database

SQLite in `%LOCALAPPDATA%\DataEventManager\DataEventManager.db`:
- `Events` -- saved queries (naam, query, categorie, connectie-filter)
- `History` -- execution history (duur, rijen, status, error)
- `OeSettings` -- Object Explorer hidden folders
- `OeColorRules` -- naam-gebaseerde kleurregels

## Conventies

- Namespace = folder structuur
- Entities in `Entities/`, repositories in `Repositories/`, WPF UI in `UI/`
- Repository pattern met Dapper (geen EF)
- Logging naar `%LOCALAPPDATA%\DataEventManager\debug.log`
- lib/ DLLs niet in git (handmatig kopieren uit SSMS installatie)
