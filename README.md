# CrystallineSparring

One line: what this is, and who uses it.

## Status

- Last verified: 2026-12-05 on not yet verified — say what was actually exercised, not "builds".
- Known gaps: none recorded yet

## Build

```powershell
# TODO: add the build command
```

## Verify

```powershell
# TODO: add the verify command
```

The verify command must exit 0. State what that proves and what it does not.

## Layout

| Path | What lives there |
|---|---|
| `src/` | source |

## Notes

- Start with `tools\new-project.ps1 -Name <name>`. It copies this template, renames the brief to
  `AGENTS.md`, installs the handoff pre-commit hook, and makes the first commit. The brief keeps its
  `.template` name here because a file named `AGENTS.md` inside `templates/` would be loaded as live
  instructions by the agent.
- Read `HANDOFF.md` before changing anything; it has the current state and decisions.
- Never commit secrets. Keystores, tokens, and passwords stay outside the repo.
