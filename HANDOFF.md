# CrystallineSparring — handoff

Last updated: 2026-12-07 by agent

## State

- Working: builds clean against Dalamud API 15 (.NET 10). Real-match support (intended use 28),
  auto-queue through the contents finder, auto start/stop of the walking loop, and RSR control via
  `/rotation` commands are all written and compile.
- Not working / unverified: nothing has been run in the game. The queue call, the accept callback and
  the `/rotation` handoff are all untested at runtime. Queueing for a PvP duty through `QueueDuties`
  in particular is unproven — 0.2.0.1 reports "the queue did not start" instead of claiming success,
  so that status line is the first thing to read.
- Last real-surface test: none — no match run since 0.2.0.0.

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
| control RSR with `/rotation Off` + `/rotation PvP` | RSR blocks IPC state changes in PvP but its own command works, so no RSR fork is needed | 2026-12-07 |
| send `Off` before `PvP` | RSR toggles PvP *off* if it is already in the PvP state, so a blind `PvP` can invert it | 2026-12-07 |
| queue calls on `ContentsFinderQueueInfo` | this Dalamud's `ContentsFinder` only exposes `GetQueueInfo()` | 2026-12-07 |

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
4. Only after that: per-map routes and hazard avoidance.

## Verification log

| Date | What was run | Result |
|---|---|---|
| 2026-12-05 | `dotnet build ... -c Release` (SDK 10.0.403, Dalamud 15.0.4.2) | 0 errors, 0 warnings |
| 2026-12-05 | vnavmesh IPC names read from `vnavmesh.dll` 1.2.3.15 | all four calls present |
| 2026-12-05 | GitHub Actions build + release, v0.1.0.0 | success; asset downloaded and inspected |
| 2026-12-07 | `dotnet build ... -c Release` after queue + RSR work | 0 errors, 0 warnings |
| 2026-12-07 | `ContentsFinder` members decompiled from installed `FFXIVClientStructs.dll` 7.58.1.9524 | `QueueDuties`/`CancelQueue` are on `ContentsFinderQueueInfo` |
