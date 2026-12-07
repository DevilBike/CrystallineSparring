# CrystallineSparring — handoff

Last updated: 2026-12-07 by agent

## State

- Working: builds clean against Dalamud API 15 (.NET 10). Real matches (28), auto-queue, RSR control,
  retire-to-inn via Lifestream, match limit and PvP series-rank milestone all written and compiling.
- Not working / unverified: nothing has been run in the game. The queue call, the accept callback, the
  `/rotation` handoff, `/li inn` and the series-rank read are all untested at runtime.
- Last real-surface test: none — no match run since 0.3.0.0.

## Run it

```powershell
dotnet build CrystallineSparring/CrystallineSparring.csproj -c Release
# package: CrystallineSparring/bin/Release/CrystallineSparring/latest.zip
```

In game: install from the custom repo, then `/ccspar queue` (or **Queue and play** in the window).

## Decisions (and why)

| Decision | Why | Date |
|---|---|---|
| start from the project template | state, rules and verification exist before code | 2026-12-05 |
| match the crystal by object name, not base ID | no compile-time dependency on a data id that moves between patches | 2026-12-05 |
| gate on TerritoryIntendedUse | 37 custom, 28 casual/ranked; the only reliable flags | 2026-12-05 |
| queue inside this plugin, not an AutoDuty fork | one plugin, no fork to rebuild on every AutoDuty release | 2026-12-07 |
| control RSR with `/rotation Off` + `/rotation PvP` | RSR blocks IPC state changes in PvP but its own command works | 2026-12-07 |
| retire to the inn through Lifestream, not AutoDuty | AutoDuty has no inn or retire code at all (`ExitDutyHelper` only leaves the duty); Lifestream's `/li inn` is the thing that actually goes there | 2026-12-07 |
| read the milestone from `PvPProfile.GetSeriesCurrentRank()` | it is the PvP Series Malmstone rank, which is what "milestone" means here | 2026-12-07 |

## Reversed, on the user's instruction (2026-12-07)

- "custom matches only" — now also casual and ranked (28).
- "unattended play in casual or ranked queues is out of scope" — auto-queue now does exactly that.
- "RSR is turned on by hand" — the plugin now switches RSR on and off itself.
- "AutoDuty integration is out of scope" — queueing lives here instead of in a fork.

## Declined — do not re-propose

- none yet

## Next

1. Run `/ccspar queue` in a city and confirm a match pops and is accepted.
2. Confirm the character walks to the crystal inside a real match, and that RSR turns itself on.
3. If the queue never starts, check `ContentsFinderQueueState` in the window status and try the duty
   dropdown (casual vs ranked share a name on some clients).
4. Try retire-to-inn once with a 1-match limit so it is cheap to observe.
5. Only after that: per-map routes and hazard avoidance.

## Verification log

| Date | What was run | Result |
|---|---|---|
| 2026-12-05 | `dotnet build ... -c Release` (SDK 10.0.403, Dalamud 15.0.4.2) | 0 errors, 0 warnings |
| 2026-12-05 | vnavmesh IPC names read from `vnavmesh.dll` 1.2.3.15 | all four calls present |
| 2026-12-05 | GitHub Actions build + release, v0.1.0.0 | success; asset downloaded and inspected |
| 2026-12-07 | `dotnet build ... -c Release` after queue + RSR work | 0 errors, 0 warnings |
| 2026-12-07 | `ContentsFinder` members decompiled from installed `FFXIVClientStructs.dll` 7.58.1.9524 | queue calls live on `ContentsFinderQueueInfo` |
| 2026-12-07 | `PvPProfile` decompiled | `GetSeriesCurrentRank()` returns the series rank |
| 2026-12-07 | Lifestream source checked | `Lifestream.ExecuteCommand` IPC runs `/li <args>`; "inn" is a supported destination |
| 2026-12-07 | `dotnet build ... -c Release` after inn/limit/milestone work | 0 errors, 0 warnings |
