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

## Pillars

1. **Feels like football:** real field dimensions, real rules, plays that develop the way real ones do.
2. **Quick to pick up:** simple controls, readable camera, clear play art.
3. **Stories over spreadsheets:** seasons, rivalries and player progression that create memorable moments.

## Core loop

Pick a play → snap → play it out → see the result → next down.

## Open questions

- **Final title:** TBD (working title "Football Sim").
- **Level:** pro league, college, or both? TBD
- **Controls:** keyboard and controller from the start? TBD
- **Modes for version 1:** exhibition only, or season too? TBD

## Field reference

- 120 yards long including two 10-yard end zones; 53⅓ yards (160 ft) wide.
- Yard lines every 5 yards; numbers every 10.
- Hash marks: TBD (pro-style or college-style spacing).
- Goal posts at the back of each end zone.
