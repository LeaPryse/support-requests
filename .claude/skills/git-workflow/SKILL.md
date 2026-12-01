---
name: git-workflow
description: Git workflow for this project - repo init, .gitignore for .NET + Angular + SQLite, phase-based Conventional Commits, and pushing to a user-provided remote without gh CLI. Use when initializing the repo, committing or pushing.
---

# Git workflow

## Init (once)
```bash
git init -b main
```
`.gitignore` at repo root must cover:
```
# .NET
bin/
obj/
*.user
.vs/
# Angular / Node
node_modules/
client/dist/
client/.angular/
# SQLite
*.db
*.db-shm
*.db-wal
# Secrets / local
appsettings.*.local.json
.env
# IDE
.vscode/*
!.vscode/extensions.json
```
Keep `.claude/` (agents and skills are part of the deliverable's dev setup) but ignore `.claude/settings.local.json`.

## Commits
- Conventional Commits: `chore: scaffold solution`, `feat(db): ...`, `feat(server): ...`, `feat(client): ...`, `test(server): ...`, `docs: ...`.
- One commit per completed phase from `docs/PLAN.md`; the build must pass at each commit.
- Check `git status` and `git diff --cached --stat` before committing; nothing generated or secret may be staged.
- Use a heredoc (bash) or single-quoted here-string (PowerShell) for multi-line messages; end with the session's attribution line.

## Remote
- `gh` is not installed. The user creates the empty repo on GitHub and gives the URL; then:
  ```bash
  git remote add origin <url>
  git push -u origin main
  ```
- Only push when the user explicitly asks. Never `--force`.
