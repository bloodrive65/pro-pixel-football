# Design document

A living document. Fill in sections as decisions are made; mark open questions with **TBD**.

## Vision

A fun, semi-serious American football sim. It should feel like real football (formations, play-calling, ratings, a season that matters) without the weight of a full simulation. Inspirations: College Bowl and Legend Bowl.

All teams, players, schools and logos are original.

## Art style (decided 2026-12-05)

Match the general look of Legend Bowl and College Bowl (Super Pixel Games): **16-bit, SNES-era pixel art with a 3/4 top-down camera**. Both are 2D sprite games, made in GameMaker with 2D art drawn in Aseprite/Photoshop. Original art only; inspired by the style, never copied.

- **Unity setup:** 2D sprites on the URP 2D Renderer with the Pixel Perfect Camera.
- **Players:** small pixel sprites (target ~24–32 px tall) with animation frames for idle, run, throw, catch, tackle and celebrate. Team colors come from a palette swap so every team reuses the same sprites.
- **Field:** a pixel-art field drawn by code/tilemap at the correct 120 × 53⅓ yard proportions, with yard lines, numbers, hashes, end zones and midfield/end-zone art.
- **Camera:** follows the ball from a high 3/4 angle, broadcast-style.
- **Art tools:** Aseprite (paid) or a free option such as LibreSprite or Pixelorama for sprites. Blender is optional: only for stadium mock-ups or for rendering 3D poses into reference frames.
- **Pixel art settings:** Filter Mode = Point (no filter), Compression = None, a consistent Pixels Per Unit across all art.

## Screen and scale (technical)

- Matches the Legend Bowl / College Bowl idea: the field runs **up the screen**. The camera sits behind the offense, which always moves toward the top of the screen, and follows the ball.
- 10 px per yard in both directions. 10 px = 1 Unity unit, so **1 unit = 1 yard**.
- `FieldSpace.ToWorld(along, across)` converts field yards to world positions (along = 0 at the bottom end line, 120 at the top). Use it for every object placed on the field.
- The 3/4 look comes from the art, not the field: players, coaches, refs and posts are drawn standing upright, seen slightly from above. Things lower on the screen draw in front.
- Default game view is 480×270 (about 48 yards across, 27 yards deep, nearly sideline to sideline like Legend Bowl), scaled ×4 at 1080p so pixels stay square. Presets: 320×180, 480×270, 640×360, full field.
- Yard numbers are digits stacked upright with the yard line between them; mowing stripes run the length of the field.
- Broadcast camera: pre-snap it sits about 3 yards ahead of the line of scrimmage so the offense fills the lower half; during the play it glides after the ball carrier, looking 4 yards ahead.
- Pause (Options / P) stops the play and switches to a free camera; pause again to resume and the camera glides back.
- Planned: on change of possession the view flips so the user's offense always goes up (issue #4).
- All pixel art: Point filter, no compression, 10 pixels per unit.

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
