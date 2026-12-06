# Instructions for AI agents

Read this file first, then `docs/STATUS.md` and `docs/DESIGN.md`, before changing anything.

## The project

- **Game:** a fun, semi-serious American football sim in the spirit of College Bowl and Legend Bowl. Working title: "Football Sim" (final title not chosen).
- **Engine:** Unity 6 (6000.x), Universal Render Pipeline (URP).
- **Art tool:** Blender 5.3. Source `.blend` files live in `Art/`; exported `.fbx` files go in `Assets/Models/`.
- **Owner:** bloodrive65 (Bloody Dragon). Company name in Unity: Bloody Dragon.

## Rules

1. **Keep it legally clean.** No real league, team, school, conference or player names, logos, uniforms or likenesses. No "NFL", "NCAA", "Super Bowl" or "Madden". All teams and players are original.
2. **Track status.** When you start, finish or block a feature or asset, update `docs/STATUS.md` in the same commit. Use the matching GitHub Issue for detail and discussion.
3. **Small, focused commits** with plain-language messages (for example "Add snap and handoff to play controller").
4. **Don't commit** `Library/`, `Temp/`, `Logs/`, `UserSettings/` or builds. `.gitignore` already covers these.
5. **Large files** (models, textures, audio, video, fonts) are stored with Git LFS through `.gitattributes`. Don't commit any file over 100 MB without LFS.
6. **Scripts** go in `Assets/Scripts/<Area>/` (for example `Gameplay/`, `AI/`, `UI/`, `Data/`). Editor-only tools go in `Assets/Editor/`.
7. **Plain language** in docs and UI text. The owner prefers clear, step-by-step explanations.

## Folder layout

```
Assets/
  Scenes/        Unity scenes
  Scripts/       C# game code, by area
  Editor/        Editor tools and menu items (Football → ...)
  Models/        .fbx exported from Blender
  Materials/
  Textures/
  Audio/
  Prefabs/
  Data/          ScriptableObjects: teams, players, playbooks
Art/             Blender source files (.blend)
docs/            DESIGN.md, STATUS.md, notes
```

## Status words

Use these in `docs/STATUS.md`: **Planned**, **In progress**, **Needs review**, **Done**, **Blocked** (say why).
