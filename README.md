# Crystalline Sparring

A Dalamud plugin for Crystalline Conflict. It walks your character onto the Tactical Crystal with
[vnavmesh](https://puni.sh/api/repository/veyn) and keeps you there. Combat is left to Rotation Solver
Reborn, which this plugin switches on when a match starts and off when it ends.

With **auto-queue** on it queues through the game's own contents finder, accepts the pop, plays the
match, and queues again when the match is over.

Works in all three versions of the mode: custom matches, casual, and ranked.

## Requirements

| What | Why |
|---|---|
| [vnavmesh](https://puni.sh/api/repository/veyn) | Does the walking. The plugin only asks it to path. |
| Rotation Solver Reborn | Does the fighting. The plugin drives it with `/rotation` commands. |
| Dalamud API 15 | Built against it. |

## Install

1. In game, `/xlsettings` → Experimental → **Custom Plugin Repositories**.
2. Add `https://raw.githubusercontent.com/DevilBike/CrystallineSparring/main/repo.json`.
3. `/xlplugins` → search **Crystalline Sparring** → Install.

## Use

- `/ccspar` opens the window.
- `/ccspar queue` starts queueing and playing; `/ccspar unqueue` stops.
- `/ccspar on` / `/ccspar off` control the walking only.

Or press **Queue and play** in the window. The window shows what the queue is doing, which duty it is
queueing for, the current territory and its intended-use flag, whether the crystal was found, and the
state of the walking loop.

### Limits and between-match behaviour

| Setting | Default | Meaning |
|---|---|---|
| Stop after N matches | 0 (no limit) | Stops the queue after N matches. The count survives a plugin reload; **Reset count** clears it. |
| Retire to the inn between matches | off | After each match, sends Lifestream `/li inn` and waits for it to finish before queueing again. Needs Lifestream installed. |
| Stop at PvP series rank | off | Stops once the PvP Series Malmstone rank reaches the target, read from the game's PvP profile. |

### How the automation fits together

1. **Queue** — the plugin calls the contents finder directly (`QueueDuties` on the queue info), no UI
   clicking. When a match pops it fires the confirmation addon's accept callback.
2. **Walking** — once the territory reports intended use 28 (casual/ranked) or 37 (custom), vnavmesh
   paths to the object named in settings, re-pathing whenever the crystal moves.
3. **Combat** — the plugin sends `/rotation Off` then `/rotation PvP` when the match starts, and
   `/rotation Off` when it ends. RSR ignores *plugin IPC* state changes in PvP, but its own chat command
   still works, so no fork or patch of RSR is needed.
4. **Repeat** — when the territory leaves the match, the bot stops, RSR stops, and (if enabled) Lifestream
   takes the character to the inn before the queue starts again.

### Settings

| Setting | Default | Meaning |
|---|---|---|
| Object name | `Tactical Crystal` | Object to walk onto. The **Nearby objects** table shows names and base IDs. |
| Stand within | 3 y | Distance that counts as standing on the crystal. |
| Re-path after | 2.5 y | How far the crystal must move before the path is recalculated. |
| Act in casual and ranked | on | Allow acting outside custom matches. |
| Keep queueing after each match | off | Stay in the queue-play-queue loop. |
| Start walking automatically | on | Start the walking loop when a match begins. |
| Switch RSR on/off | on | Send the `/rotation` commands at match start and end. |
| Duty | first Crystalline Conflict row | Which contents-finder entry to queue for. Pick another in the dropdown if you want casual instead of ranked. |

## Build

```powershell
dotnet build CrystallineSparring/CrystallineSparring.csproj -c Release
```

The package lands in `CrystallineSparring/bin/Release/CrystallineSparring/latest.zip`. A local build
needs the .NET 10 SDK and Dalamud's assemblies in `%APPDATA%\XIVLauncher\addon\Hooks\dev`.

## How it works

| File | What it does |
|---|---|
| `MatchGate.cs` | Reads the territory's `TerritoryIntendedUse`: 37 custom, 28 casual/ranked |
| `QueueRunner.cs` | Queues, accepts the pop, starts and stops the match loop, retires, requeues, enforces the limits |
| `RotationControl.cs` | Sends `/rotation Off` / `/rotation PvP` so RSR follows the match |
| `LifestreamBridge.cs` | Sends `/li inn` through Lifestream IPC and waits for it |
| `BotController.cs` | 250 ms loop: dead check, find the crystal, stand still, or ask for a path |
| `VNavmesh.cs` | Wraps the vnavmesh IPC |
| `Windows/MainWindow.cs` | Status, queue controls, settings, nearby-object table |
| `Plugin.cs` | Entry point, services, `/ccspar` commands |

## Limits

Square Enix's terms forbid automation, including automation in PvP, and unattended ranked play is the
kind of thing that gets accounts actioned. That risk is yours and the plugin does not remove it.
