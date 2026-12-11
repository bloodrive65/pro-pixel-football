# Claude Code

`AGENTS.md` is the source of truth. Read it first, then `docs/STATUS.md`, `docs/DESIGN.md` and `docs/GAME_PLAN.md`, before changing anything. Nothing here overrides `AGENTS.md`.

Specific to working in this repo:

- **Unity is the compiler.** After any change under `Assets/`, run the headless compile from `AGENTS.md` → "Build and verify" and quote the result. Do not call a change working because the C# reads correctly.
- **One area per session.** The code is small on purpose (~3,000 lines in `Assets/Scripts/`). Pick one area — `Core`, `Field`, `Players`, `League`, `Save`, `UI`, `Camera`, `Practice` — say which files you expect to touch, and stay inside them.
- **Ask for screenshots.** You can read images. When a change is visual (field, numbers, sprites, menu layout), ask for a Game view screenshot instead of guessing at pixel alignment.
- **Reviewing means reporting.** When asked to review, report findings only. Don't fix while reviewing; the owner decides what gets fixed.
- **Don't commit or push.** The owner commits from GitHub Desktop. Leave the worktree in a state where `git status` reads clearly.
