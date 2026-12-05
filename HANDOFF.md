# CrystallineSparring — handoff

Last updated: 2026-12-05 by agent

## State

- Working: builds clean against Dalamud API 15 (.NET 10), in CI and locally. `v0.1.0.0` is tagged and
  released with `latest.zip`; `repo.json` on `main` points at that asset, so the custom-repository URL
  is live.
- Not working / unverified: nothing has been run inside the game. The vnavmesh IPC names were read out
  of the installed `vnavmesh.dll` (1.2.3.15) and the build accepts the signatures, but no call has
  been made at runtime.
- Last real-surface test: none — no in-game custom match run.

## Run it

```powershell
dotnet build CrystallineSparring/CrystallineSparring.csproj -c Release
# package: CrystallineSparring/bin/Release/CrystallineSparring/latest.zip
```

In game: add `https://raw.githubusercontent.com/DevilBike/CrystallineSparring/main/repo.json` under
`/xlsettings` → Experimental → Custom Plugin Repositories, install from `/xlplugins`, then
`/ccspar on` inside a custom match.

## Decisions (and why)

| Decision | Why | Date |
|---|---|---|
| start from the project template | state, rules and verification exist before code | 2026-12-05 |
| match the crystal by object name, not base ID | no compile-time dependency on a data id that moves between patches; the object table shows the name | 2026-12-05 |
| gate on TerritoryIntendedUse 37 | the only reliable custom-match flag; casual/ranked use 28 | 2026-12-05 |
| rebuild `repo.json` in the release workflow | AssemblyVersion and download link have to follow the tag | 2026-12-05 |

## Declined — do not re-propose

- none yet

## Next

1. Install the release, run a custom match, and confirm the character walks onto the crystal.
2. If the crystal is not found, open **Nearby objects** in the window and widen/replace the name.
3. Only after that: per-map routes and hazard avoidance.

## Verification log

| Date | What was run | Result |
|---|---|---|
| 2026-12-05 | `dotnet build CrystallineSparring/CrystallineSparring.csproj -c Release` (SDK 10.0.403, Dalamud 15.0.4.2) | 0 errors, 0 warnings |
| 2026-12-05 | vnavmesh IPC names read from `vnavmesh.dll` 1.2.3.15 | all four calls present |
| 2026-12-05 | GitHub Actions `build` run 47577818926 | success, 44 s |
| 2026-12-05 | GitHub Actions `release` run 47577824416 on `v0.1.0.0` | success, 44 s; asset `latest.zip` |
| 2026-12-05 | downloaded the release asset | 23,091 bytes; `CrystallineSparring.dll` + `.json` (AssemblyVersion 0.1.0.0, ApiLevel 15) |
| 2026-12-05 | fetched `https://raw.githubusercontent.com/DevilBike/CrystallineSparring/main/repo.json` | HTTP 200; DownloadLinkInstall matches the release asset |
