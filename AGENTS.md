# Instructions for AI agents

Read this file first, then `docs/STATUS.md`, `docs/DESIGN.md` (especially **Reference games**) and `docs/GAME_PLAN.md` (open decisions), before changing anything.

## Persistent art direction

Before changing or reviewing visuals, open [Art](Art/README.md), the relevant target images and [owner screenshot notes](Art/Review/README.md). “Keep this” means preserve a reference with its source, approved scope and exceptions in Art. Do not assume future agents have chat history. Never treat a complaint screenshot, renderer export or concept as a new approval. Update references and status in the same commit. Gameplay scope is open and separate from visual approval.

## The project

Work directly on `main` for routine development. The owner edits and playtests in the existing `football-sim` Unity project and syncs through GitHub Desktop. Check for local and remote changes first. Preserve the owner's edits. Do not create parallel project folders or switch branches unless requested. Standalone Windows builds are optional playtests.

- **Game:** a fun, semi-serious American football sim in the spirit of College Bowl and Legend Bowl. Official title: **Pro Pixel Football**. Pro league only (32 teams, ~53-man rosters), Windows, full controller support.
- **Engine:** Unity 6 (6000.x), Universal Render Pipeline (URP).
- **Character art:** Open [Character Lineup 02 and No. 28](Art/Character-Standard/README.md), then the [specific role and missing-art list](Art/Character-Standard/Roles/README.md). Lineup 02 controls role variety; No. 28 controls pixel finish, not everyone's body. Preserve original matte, outline-free art. Save each role separately. Do not mark an absent role covered by a general style rule or promote a study without owner approval.
- **Art tools:** a pixel editor (Aseprite or similar) for sprites; source files in `Art/`, exported PNGs in `Assets/Sprites/`. Blender 5.3 is optional, for reference renders only.
- **Owner:** bloodrive65 (Bloody Dragon). Company name in Unity: Bloody Dragon.

## How tasks arrive

The owner writes each task as a short, self-contained note. A well-formed one looks like this:

> **Task:** Add 4th-down decision logic to the play-calling AI.
> **Where:** new `Assets/Scripts/AI/`, called from `PracticePlay.cs`.
> **Done when:** on 4th down the AI punts, kicks or goes for it based on distance, score and clock, and logs the choice. Headless compile is clean.
> **Not in scope:** timeouts, two-point tries, clock management.
> **Reference:** `docs/DESIGN.md` → Reference games → Game situations.

If a task is missing **Where** or **Done when**, ask the owner before writing code. Guessing at scope is the most expensive mistake available to you here: it wastes the session, and it produces a change the owner has to review and reject.

Everything not listed under "Not in scope" is still in scope only if this repo's docs already decided it. **TBD** rows in `docs/DESIGN.md` are open questions, not decisions.

## Rules

1. **Keep it legally clean.** No real league, team, school, conference or player names, logos, uniforms or likenesses. No "NFL", "NCAA", "Super Bowl" or "Madden". Official names used in feedback are references only. Use original identities in all game assets, including filenames, metadata and visible text. Real city names may accompany fictional teams.
2. **Track status.** When you start, finish or block a feature or asset, update `docs/STATUS.md` in the same commit. Use the matching GitHub Issue for detail and discussion.
3. **Small, focused commits** with plain-language messages (for example "Add snap and handoff to play controller").
4. **Don't commit** `Library/`, `Temp/`, `Logs/`, `UserSettings/` or builds. `.gitignore` already covers these.
5. **Large files** (models, textures, audio, video, fonts) are stored with Git LFS through `.gitattributes`. Don't commit any file over 100 MB without LFS.
6. **Scripts** go in `Assets/Scripts/<Area>/` (for example `Gameplay/`, `AI/`, `UI/`, `Data/`). Editor-only tools go in `Assets/Editor/`.
7. **Plain language** in docs and UI text. The owner prefers clear, step-by-step explanations.
8. **Commit `.meta` files with the asset.** A `.cs` or folder committed without its `.meta` gets a fresh GUID on the next clone, and every scene or prefab that referenced it silently breaks. `git status` should never show a `.meta` next to a file you just added. `.gitignore` does not ignore `.meta` on purpose; do not add a rule that does.
9. **Verify before you claim done.** See [Build and verify](#build-and-verify). Code that looks right but does not compile is not done, and neither is a feature the owner still has to wire up in the Inspector without being told.
10. **Touch these only when the task is about them:** `ProjectSettings/*.asset`, `.meta` files, and `.unity` / `.prefab` YAML. Say so in the commit if you do. Never hand-edit GUIDs.

## Build and verify

Unity accepts a script that does not compile and only complains in the Console. Always get a clean compile before reporting success, and quote the result.

**Option A: headless compile (fastest, no GUI).**

```
"C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -quit -nographics -projectPath . -logFile Logs/batchcompile.log
```

Then search `Logs/batchcompile.log` for `error CS` and `Exception`. Zero `error CS` lines means it compiled. `Logs/` is git-ignored; delete the log afterwards.

**Option B: in the Editor.** After the domain reload, the Console must show no red errors, and `Logs/PPF_Console.txt` (written by `Assets/Editor/ConsoleLogToFile.cs`) must show no `error CS` or `Exception` lines. Read that file rather than assuming. Menu: **Pro Pixel Football > Open Console Log**.

**Version is pinned.** `ProjectSettings/ProjectVersion.txt` says `6000.6.12f1` (URP 17.6, Input System 1.20). Both are newer than most model training data. If you are not certain an API exists in this version, check the docs or copy the pattern already used in `Assets/Scripts/`, instead of guessing.

**Scenes and prefabs are not C#.** Serialized references live in `.unity` / `.prefab` YAML. If a change needs a new scene object or a field wired in the Inspector, do one of these and say which:

- write a deterministic editor script under `Assets/Editor/` (see `MainMenuBuilder.cs` and `PracticeFieldBuilder.cs` for the pattern), or
- add the field with a safe default so the game still runs unwired, and tell the owner exactly what to click.

## Folder layout

```
Assets/
  Scenes/        Unity scenes
  Scripts/       C# game code, by area
  Editor/        Editor tools and menu items (Football → ...)
  Sprites/       pixel-art PNGs (Point filter, no compression)
  Materials/
  Textures/
  Audio/
  Prefabs/
  Data/          ScriptableObjects: teams, players, playbooks
Art/             source art files (.aseprite, .psd, optional .blend)
docs/            DESIGN.md, STATUS.md, notes
```

## Status words

Use these in `docs/STATUS.md`: **Planned**, **In progress**, **Needs review**, **Done**, **Blocked** (say why).
