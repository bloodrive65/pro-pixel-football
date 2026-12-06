# Project status

Last updated: 2026-12-05 (art style set: 16-bit pixel art, 2D)

Status words: **Planned**, **In progress**, **Needs review**, **Done**, **Blocked** (say why).
Each row links to its GitHub Issue for detail.

## Milestone 1: One play, snap to whistle

| Feature | Status | Issue | Notes |
|---|---|---|---|
| Unity project set up (Unity 6, URP) | Done | — | Product name "Pro Pixel Football", company "Bloody Dragon" |
| GitHub repo with LFS and agent docs | Done | — | This repo |
| Regulation practice field | Planned | #1 | Pixel-art field, 120 × 53⅓ yards, yard lines, hash marks, end zones |
| Placeholder player sprites | Planned | #2 | 11 offense, 11 defense; simple colored pixel sprites |
| Snap to whistle: one run play | Planned | #3 | Snap, handoff, run, tackle, whistle |
| Broadcast-style game camera | Planned | #4 | Behind-the-offense view |

## Assets

| Asset | Status | Source file | In Unity | Notes |
|---|---|---|---|---|
| Field tiles / field art | Planned | `Art/Field.aseprite` | `Assets/Sprites/Field/` | |
| Player sprite sheet (base, palette-swappable) | Planned | `Art/Player.aseprite` | `Assets/Sprites/Players/` | idle, run, throw, catch, tackle |
| Football sprite | Planned | `Art/Football.aseprite` | `Assets/Sprites/Ball/` | spiral animation |
| Goal posts sprite | Planned | `Art/GoalPost.aseprite` | `Assets/Sprites/Field/` | |

## Later milestones (rough order)

1. Player ratings and play-calling
2. Passing game and pass coverage
3. Full game: quarters, clock, scoring, penalties
4. Teams, rosters and a season mode
5. Dynasty mode, recruiting and progression
6. Polished art: player customization (faces, hair, gear), stadium, crowd, refs, chain gang
