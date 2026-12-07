# CrystallineSparring — agent brief

Read `HANDOFF.md` first. It has the current state; this file has the rules.

## Layout

| Path | What |
|---|---|
| `CrystallineSparring/` | the Dalamud plugin project (C# / .NET 10, unsafe allowed) |
| `.github/workflows/` | `verify.yml` hygiene, `build.yml`, `release.yml` |
| `repo.json` | plugin repository manifest XIVLauncher reads |

## Commands

```powershell
# build (needs .NET 10 SDK and Dalamud in %APPDATA%\XIVLauncher\addon\Hooks\dev)
dotnet build CrystallineSparring/CrystallineSparring.csproj -c Release
# output package: CrystallineSparring/bin/Release/CrystallineSparring/latest.zip

# release: bump Version in CrystallineSparring.csproj, commit, then
git tag v0.2.0.0; git push origin main v0.2.0.0
```

## Constraints

- Scope is custom (37), casual and ranked (28) Crystalline Conflict. Do not add other duties.
- Combat logic stays out of this plugin; it only sends `/rotation` commands to RSR.
- Do not try to flip RSR over IPC in PvP — RSR blocks that on purpose. The chat command is the
  supported path and needs no fork.
- Auto-queue must never fire while bound by another duty, and must stop when the user turns it off.

## Gotchas

- In this Dalamud, `ContentsFinder.QueueDuties` does not exist: the queue calls live on
  `ContentsFinderQueueInfo`, reached with `ContentsFinder.Instance()->GetQueueInfo()`.
- `IGameGui.GetAddonByName` returns `AtkUnitBasePtr`; cast via `.Address` to `AtkUnitBase*`.
- `IClientState.TerritoryType` is `uint`, and `TerritoryType.TerritoryIntendedUse` is a link sheet, so
  compare `row.TerritoryIntendedUse.RowId`.
- vnavmesh IPC is `Nav.IsReady`, `SimpleMove.PathfindAndMoveCloseTo(Vector3, bool)`, `Path.IsRunning`,
  `Path.Stop`. Missing vnavmesh throws rather than returning null, so every call is wrapped.
- The build needs TLS for NuGet; the sandbox may block it, so a first restore may need full access.

## Done means

- `dotnet build ... -c Release` exits 0 with no errors, and its output is quoted.
- `latest.zip` exists and contains the `.dll` and `.json`.
- The in-game proof (a queued match: pop accepted, character walks to the crystal) is quoted, or the
  reply says "unverified" and what is missing.
- `HANDOFF.md` updated with what changed and what is still unverified.
