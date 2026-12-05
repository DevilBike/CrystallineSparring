# CrystallineSparring — agent brief

Read `HANDOFF.md` first. It has the current state; this file has the rules.

## Layout

| Path | What |
|---|---|
| `CrystallineSparring/` | the Dalamud plugin project (C# / .NET 10) |
| `.github/workflows/` | `verify.yml` hygiene, `build.yml`, `release.yml` |
| `repo.json` | plugin repository manifest XIVLauncher reads |

## Commands

```powershell
# build (needs .NET 10 SDK and Dalamud in %APPDATA%\XIVLauncher\addon\Hooks\dev)
dotnet build CrystallineSparring/CrystallineSparring/CrystallineSparring.csproj -c Release
# output package: CrystallineSparring/CrystallineSparring/bin/Release/CrystallineSparring/latest.zip

# release: tag, push, the workflow publishes latest.zip and rewrites repo.json
git tag v0.1.0.0; git push origin v0.1.0.0
```

## Constraints

- Custom matches only: the gate is `TerritoryIntendedUse == 37`. Never widen it to 28 (casual and
  ranked) — that was declined.
- Never try to flip Rotation Solver Reborn's state over IPC; it ignores it in PvP by design. The user
  turns RSR on by hand.
- Combat, targeting and rotation logic stay out of this plugin.

## Gotchas

- `IClientState.TerritoryType` is `uint` in API 15, and `TerritoryType.TerritoryIntendedUse` is a link
  sheet, so compare `row.TerritoryIntendedUse.RowId`.
- vnavmesh IPC is `Nav.IsReady`, `SimpleMove.PathfindAndMoveCloseTo(Vector3, bool)`, `Path.IsRunning`,
  `Path.Stop`. Missing vnavmesh throws rather than returning null, so every call is wrapped.
- The build needs TLS for NuGet; if a sandbox blocks it, run restore once with full access.

## Done means

- `dotnet build ... -c Release` exits 0 with no errors, and its output is quoted.
- `latest.zip` exists and contains the `.dll` and `.json`.
- The in-game proof (custom match, character walks to the crystal) is quoted, or the reply says
  "unverified" and what is missing.
- `HANDOFF.md` updated with what changed and what is still unverified.
