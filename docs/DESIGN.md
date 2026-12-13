# Design document

A living document. Fill in sections as decisions are made; mark open questions with **TBD**.

## Vision

A fun, semi-serious American football sim. It should feel like real football (formations, play-calling, ratings, a season that matters) without the weight of a full simulation. Inspirations: College Bowl and Legend Bowl.

All teams, players, schools and logos are original.

## Reference games: what we take, what we never take

**Legend Bowl** and **College Bowl** (Super Pixel Games) are the reference for how this game *behaves* — its situations, pacing, feel, menus and art direction. They are not a reference for what to copy file-for-file.

This section exists because the default assumption of any AI model that has not read it is **Madden**, and Madden is the wrong reference for this game. When a decision is not covered here, ask the owner; do not import NFL-video-game conventions.

### The boundary

| Copy freely | Never copy |
|---|---|
| Systems, rules, tuning and balance | Sprite art, animation frames, tile art |
| Play-calling logic, AI behaviour, difficulty | Audio, music, sound effects |
| Camera feel, field layout, on-screen information | Code, data files, playbooks |
| Menu *structure* (what screens exist, what they show) | Menu *look* (layout, fonts, colours, wording) |
| Season/franchise structure | Team, city, school, conference or player names |
| Genre conventions of 16-bit football | Logos, uniforms, mascots, trade dress |

Game mechanics and genre conventions are not copyrightable. Expression is. The test for every asset: **"this plays the football Legend Bowl plays, drawn by us"** — never "this looks like Legend Bowl's field."

### Rows marked **TBD**

A **TBD** in the *We will* column is an unanswered question, not a decision. Per the rule at the top of `docs/GAME_PLAN.md`, a model may not build a system on a TBD row. Ask the owner first.

### Game situations

| Reference does | We will | Confirmed |
|---|---|---|
| Down and distance, chains, first-down marker, turnover on downs | Same | Yes |
| 4th-down decisions by distance, score and clock (punt / field goal / go for it) | Same | TBD |
| Clock, quarter length, play clock, two-minute behaviour | Same | TBD |
| Penalties and flag presentation; coach challenges | Same set the owner picks | TBD |
| Turnovers, fumbles, interceptions, return logic | Same | Yes |
| Overtime rules | TBD | TBD |
| Two-point tries, onside kicks, safeties | TBD | TBD |

### Playstyle and feel

| Reference does | We will | Confirmed |
|---|---|---|
| Arcade-sim blend: real football logic, forgiving control | Same blend | Yes |
| Field runs **up** the screen; offense always attacks upward | Same | Yes |
| Close broadcast camera following the ball | Match [field composition](../Art/Field.md); exact zoom under review | Direction only |
| You control one player; direct control of running, passing and catching | Same | TBD |
| Play art shown before the snap, chosen from a playbook | Same | Yes |
| Audibles and hot routes at the line | TBD | TBD |
| Snap-to-whistle with a short, readable result beat | Same | Yes |
| Pause, look around, resume | Same, plus free camera | Yes |

### Playbooks and editing

The reference games let players **build their own plays and edit teams**. That is a defining feature, not a nice-to-have.

| Reference does | We will | Confirmed |
|---|---|---|
| Play editor: draw routes and assignments | Playbook editor | TBD |
| Team editor: name, city, colours, uniforms, stadium | Team editor | TBD |
| Player editor with appearance options | Player editor, driven by the paper-doll layers | TBD |
| Shared/exported rosters | JSON + CSV import/export | Yes |

### Assets and art

| Reference does | We will | Confirmed |
|---|---|---|
| Retro 2D sprites | [Approved No. 28 character standard](../Art/Character-Standard/README.md) | Yes |
| 3/4 top-down camera with upright figures | Same | Yes |
| Players recolored per team | Preserve No. 28 detail at game scale. See [renderer sheets](../Art/Sprites/README.md). | Yes |
| Field paint and stripes | Compare against the [post-play study](../Art/Field.md) | Needs review |
| Crowd, refs, chain gang, mascots, sideline | Same, original sprites | TBD |
| Chiptune or rock soundtrack, retro SFX | Original chiptune/rock | TBD |

### Structure and modes

| Reference does | We will | Confirmed |
|---|---|---|
| Exhibition quick game | Same | TBD |
| Season with schedule, standings and playoffs | Same | TBD |
| Franchise/dynasty across seasons, with progression | Pro version: draft, free agency, ageing, retirement | TBD |
| College variants (recruiting, bigger team pool) | **Not applicable** — this game is pro-only | Yes |
| Sim a play, a drive, a game or a week | Same, and pausable to take control | Yes |

### Where we deliberately differ

The reference games are the benchmark for football, **not** for menus. The owner found their menus sluggish, which is why the UI rules in `docs/GAME_PLAN.md` are non-negotiable. Do not "fix" these back toward the reference:

- Actions fire on button **press**, in the same frame. No press-and-release, no double confirms.
- Plain-language, readable UI text instead of retro cryptic labels.
- Portable saves next to the executable, with CSV/JSON export.
- Pause and take control at any point in any mode.

## Art style

Start with the [persistent visual guide](../Art/README.md). It supersedes older size estimates, generic font suggestions and early prototypes.

The [balanced No. 28 reference](../Art/Character-Standard/README.md) defines the look of **every character**, including players on the field, editor figures, portraits, coaches, officials, sideline staff, mascots and fans. Keep the expressive faces, matte colors and subtle shading. No dark silhouette outlines or glossy highlights. Use the reference games for presentation and pacing, not as replacement character art.

![Approved No. 28 with and without his helmet](../Art/Character-Standard/No-28-Balanced.png)

- **Unity setup:** 2D sprites on the URP 2D Renderer with the Pixel Perfect Camera.
- **Players:** Keep build, face, kit and number recognizable in motion. Check the actual game view, not a fixed miniature height.
- **Field:** a pixel-art field drawn by code/tilemap at the correct 120 × 53⅓ yard proportions, with yard lines, numbers, hashes, end zones and midfield/end-zone art.
- **Camera:** follows the ball from a high 3/4 angle, broadcast-style.
- **Art tools:** Aseprite (paid) or a free option such as LibreSprite or Pixelorama for sprites. Blender is optional: only for stadium mock-ups or for rendering 3D poses into reference frames.
- **Pixel art settings:** Point filtering and no compression. Preserve intended world scale with the appropriate pixel density per asset.

## Screen and scale (technical)

- Matches the Legend Bowl / College Bowl idea: the field runs **up the screen**. The camera sits behind the offense, which always moves toward the top of the screen, and follows the ball.
- 10 px per yard in both directions. 10 px = 1 Unity unit, so **1 unit = 1 yard**.
- `FieldSpace.ToWorld(along, across)` converts field yards to world positions (along = 0 at the bottom end line, 120 at the top). Use it for every object placed on the field.
- The 3/4 look comes from the art, not the field: players, coaches, refs and posts are drawn standing upright, seen slightly from above. Things lower on the screen draw in front.
- [PixelScreen](../Assets/Scripts/Camera/PixelScreen.cs) defines available presets. Review visual framing against the field guide.
- Yard number orientation and grass texture are under review. The existing build is not the visual master.
- Broadcast camera: pre-snap it sits about 3 yards ahead of the line of scrimmage so the offense fills the lower half; during the play it glides after the ball carrier, looking 4 yards ahead.
- Pause (Options / P) stops the play and switches to a free camera; pause again to resume and the camera glides back.
- Planned: on change of possession the view flips so the user's offense always goes up (issue #4).
- The 10 px per yard base grid is not a limit on player or UI detail.

## Pillars

1. **Feels like football:** real field dimensions, real rules, plays that develop the way real ones do.
2. **Quick to pick up:** simple controls, readable camera, clear play art.
3. **Stories over spreadsheets:** seasons, rivalries and player progression that create memorable moments.

## Core loop

Pick a play → snap → play it out → see the result → next down.

## Open questions

See docs/GAME_PLAN.md.


## Field reference

- 120 yards long including two 10-yard end zones; 53⅓ yards (160 ft) wide.
- Yard lines every 5 yards; numbers every 10.
- Hash marks: TBD (pro-style or college-style spacing).
- Goal posts at the back of each end zone.
