# Crystalline Sparring

A Dalamud plugin for Crystalline Conflict **custom matches**. It walks your character onto the
Tactical Crystal with [vnavmesh](https://puni.sh/api/repository/veyn) and keeps you there. Combat is
left to Rotation Solver Reborn, which you switch into PvP mode yourself.

It does nothing outside a custom match. Casual and ranked Crystalline Conflict use a different
territory flag (28, against 37 for custom), so the plugin refuses to start there and switches itself
off the moment you leave the zone.

## Requirements

| What | Why |
|---|---|
| [vnavmesh](https://puni.sh/api/repository/veyn) | Does the actual walking. The plugin only asks it to path. |
| Rotation Solver Reborn | Does the fighting. Its PvP toggle has to be turned on by hand; it ignores other plugins asking. |
| Dalamud API 15 | Built against it. |

## Install

1. In game, `/xlsettings` → Experimental → **Custom Plugin Repositories**.
2. Add `https://raw.githubusercontent.com/DevilBike/CrystallineSparring/main/repo.json`.
3. `/xlplugins` → search **Crystalline Sparring** → Install.

## Use

1. Enter a Crystalline Conflict **custom match** (not the duty finder queue).
2. Turn on Rotation Solver Reborn's PvP mode. In RSR, turn off "auto off when dead" for PvP.
3. `/ccspar on` — or open the window with `/ccspar` and press **Start**.

The window shows the current territory, its intended-use flag, whether the crystal was found and how
far away it is, and what the loop is doing. **Nearby objects** lists object kind, base ID, name and
distance, which is how you find the exact crystal name on a non-English client.

Commands: `/ccspar` (window), `/ccspar on`, `/ccspar off`.

Settings: object name (default `Tactical Crystal`), stand-within distance (default 3 y), and how far
the crystal must move before the path is recalculated (default 2.5 y).

## Build

```powershell
dotnet build CrystallineSparring/CrystallineSparring/CrystallineSparring.csproj -c Release
```

The package lands in `CrystallineSparring/CrystallineSparring/bin/Release/CrystallineSparring/latest.zip`.
A local build needs Dalamud's assemblies in `%APPDATA%\XIVLauncher\addon\Hooks\dev` (installing
XIVLauncher once is enough) and the .NET 10 SDK.

## How it works

| File | What it does |
|---|---|
| `MatchGate.cs` | Reads the current territory and its `TerritoryIntendedUse`; 37 means custom match |
| `BotController.cs` | 250 ms loop: dead check, find the crystal, stand still, or ask for a path |
| `VNavmesh.cs` | Wraps the vnavmesh IPC: `Nav.IsReady`, `SimpleMove.PathfindAndMoveCloseTo`, `Path.IsRunning`, `Path.Stop` |
| `Windows/MainWindow.cs` | Status, start/stop, settings, nearby-object table |
| `Plugin.cs` | Entry point, services, `/ccspar` commands |

## Limits

Square Enix's terms forbid automation, even in custom matches. That is a real risk to your account
and this plugin does not remove it.
