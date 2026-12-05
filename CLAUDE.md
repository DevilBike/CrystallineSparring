# CrystallineSparring — Claude entry point

Read `AGENTS.md` (rules) and `HANDOFF.md` (state) before changing anything.

- Start new projects with `tools\new-project.ps1`; do not hand-create a folder.
- End every session by updating `HANDOFF.md`; the repo's pre-commit hook refuses a source commit
  without it.
- If `git status` is dirty, another agent may be mid-change: stop and ask before editing.
