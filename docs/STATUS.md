# Project status

**Needs review.** 2026-12-17: [PPF-001: One playable rushing down](Development-Milestones/HANDOFF-01.md) is the next exhibition acceptance test. Both runs are unverified. Record results in the [milestone tracker](Development-Milestones/README.md); the feature issue tables below remain separate.

**Proposal, needs review.** 2026-12-14: [Gate 1B](../Art/Proposals/Gate01B/README.md) supersedes the rejected first concept for review only. Compare four visual directions with eight, independently of movement. No engine change, runtime integration, or animation approval.

**Proposal, needs review.** 2026-12-13: [Blender Gate 1](../Art/Proposals/Gate01/README.md), static right-hand carry, No. 24. Separate offline study, not a replacement for approved art or Unity rendering. Await approval before Gate 2 (six running frames), then separate approval before Gate 3 (camera operator on this rig). Mascots, fans and the down marker remain hand-drawn.

**Character Studio follow-up (2026-12-13):** Windows screenshots confirmed the window opens. Field eyes now use portrait colors instead of helmet trim. Carry ball supports left/right tucks, left/right single-hand holds, both hands and a stable Auto choice. Review #24, Look ID 1386492225, skin 2, heavy build in Miami and Memphis. Pass-dependent catches and transfers are not implemented.

**Needs review: [Character Studio](Character-Studio.md)** (2026-12-13). Open from the Pro Pixel Football menu in Unity, outside Play mode. Player previews, material inspection, references and exports are ready for Windows editor review. Offline No. 28 test: 544 nonempty cells; Celebrate frames 2 and 4 touch the boundary in all directions. Gameplay work is paused. No new non-player animations or independent clothing underlayers yet.

Last updated: 2026-12-13. See [Game Day](Game-Day.md) for Windows build instructions. First Windows build confirmed by its Unity build log and owner screenshots. Update 2 revises art, framing, scoreboard, home emblem, randomization and audio. Its Windows player and DualSense behavior still need a playtest.

Status words: **Planned**, **In progress**, **Needs review**, **Done**, **Blocked** (say why).
Each row links to its GitHub Issue for detail.

## Milestone 1: One play, snap to whistle

| Feature | Status | Issue | Notes |
|---|---|---|---|
| Unity project set up (Unity 6, URP) | Done | — | Product name "Pro Pixel Football", company "Bloody Dragon" |
| GitHub repo with LFS and agent docs | Done | — | This repo |
| Console log to file (Logs/PPF_Console.txt) | Done | — | Menu: Pro Pixel Football > Open Console Log |
| Regulation practice field | Needs review | #1 | Pixel-art field, 120 × 53⅓ yards, yard lines, hash marks, end zones |
| [Persistent art guide](../Art/README.md) | Done | #2, #5 | December 13: menu, field, resource and review references indexed. Gameplay scope is still open. |
| [Sprite comparison](../Art/Sprites/README.md) | Needs review | #2 | b9c01bf: 16 poses, eight facing slots and 544 mapped cells. Not animation approval. See [known differences](../Art/Review/README.md). |
| [Character art standard](../Art/Character-Standard/README.md) | In progress | #2, #5 | Lineup 02: 12 individually saved references. No. 28 defines finish, not all roles. |
| [Character variation references](../Art/Character-Standard/README.md#variety-within-each-role--december-13-2026) | Done | #2, #5 | December 13: keep the mascots, revised coaches and [both broadcast boards](../Art/Character-Standard/Broadcast/README.md), including the side-facing shoulder operator. Reference art only. |
| [Sidelines and stands](../Art/Character-Standard/Roles/README.md) | Needs review | #2, #5 | Seven new studies. Missing roles and views tracked separately. No animation or Unity integration claimed. |
| [Uniform Lineup 01](../Art/Character-Standard/Uniforms/README.md) | Done | #2 | Approved December 13 as a visual reference for 12 helmeted players. Original names only. Buffalo remains a proposal. |
| Field players | Needs review | #2 | PlayerSprites now uses connected, palette-swapped artwork. Legacy PlayerPainter is not baked into the new scene. |
| Snap to whistle: one run play | In progress | #3 | Practice demo: snap, run, chase, tackle, whistle, re-spot, first-down line |
| Broadcast-style game camera | In progress | #4 | Follows the ball, 480×270 default, pause = free camera. Possession flip still to do |

## Milestone 2: League foundation

| Feature | Status | Issue | Notes |
|---|---|---|---|
| League data: 32 teams, 53-man rosters, 3 coaches + mascot per team | Needs review | — | `Assets/Scripts/League/`. Original team names, real cities |
| Save system (Saves/ folder, safe writes, 3 backups, autosave on every change) | Needs review | — | `Assets/Scripts/Save/SaveSystem.cs`. Saves/ is git-ignored |
| Main menu + league hub + teams + roster + coaches screens | Needs review | — | `Assets/Scripts/UI/`. Instant input, one highlight, Yes/No confirms, "All changes saved" |
| Re-randomize player / coach / mascot / team / whole league | Needs review | — | From the menus only, never in a game |
| Player animations | Needs review | #5 | Stances, gait, falls, returns, handoff and celebration. Check timing in Unity. |
| Broadcast game UI | Needs review | #6 | Pregame, toss, score strip, ticker, possession and pause. |
| Living stadium | Planned | #7 | |
| Weather and ball effects | Planned | #8 | |
| Penalty flags and coach challenges | Planned | #9 | |

## Assets

| Asset | Status | Source file | In Unity | Notes |
|---|---|---|---|---|
| Field art (generated by code) | Needs review | `Assets/Scripts/Field/FieldPainter.cs` | `Assets/Sprites/Field/PracticeField.png` | Preview: docs/practice-field-preview.png |
| Indexed player masks | Needs review | `Art/Character-Standard/bake.py` | `Assets/Resources/GameDayPlayers.bytes` | Runtime kit, skin and number variations |
| Football sprite | Planned | `Art/Football.aseprite` | `Assets/Sprites/Ball/` | spiral animation |
| Goal posts sprite (generated by code) | Needs review | `FieldPainter.PaintGoalPost` | `Assets/Sprites/Field/GoalPostNear.png`, `GoalPostFar.png` | |
| [Type and input glyphs](../Art/Menus/README.md) | Done | BoldPixels and EggBoyColor | `Assets/Scripts/UI/` | Body and Big plus selected controller icons. See [credits](CREDITS.md). |

## Later milestones (rough order)

1. Player ratings and play-calling
2. Passing game and pass coverage
3. Full game: quarters, clock, scoring, penalties
4. Teams, rosters and a season mode
5. Dynasty mode, recruiting and progression
6. Polished art: player customization (faces, hair, gear), stadium, crowd, refs, chain gang
