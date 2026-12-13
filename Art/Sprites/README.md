# No. 28 | Renderer sprite sheets

[Full transparent sheet](No-28.png) · [Run only](Run.png) · [Frame coordinates CSV](frames.csv) · [Approved character target](../Character-Standard/README.md)

![Eight running frames in each of eight facing slots](Run.png)

**Build evidence, not approved finished animation.** This is a lossless export of the committed renderer at b9c01bf, not a concept or a Unity screenshot. Compare it to the approved figure. The existing fall and ground frames preserve the problem under review. Do not copy their flattening. Some directional slots share drawings; 544 cells does not mean 544 unique drawings.

## Reading the sheet

- **Full sheet:** 768 × 6528 RGBA. Eight columns, 68 rows, no gutters. Each cell is 96 × 96. Pivot is (0.5, 0.1) measured from bottom left in Unity. The CSV uses top-left pixel coordinates and zero-based frame numbers.
- **Left to right:** Up, UpRight, Right, DownRight, Down, DownLeft, Left, UpLeft. Read **down** a column to play a sequence. Run.png is rows 20 through 27 of the full sheet, starting at zero.
- **Sample:** Home palette, number 28, build 0, appearance 0. Ball enabled for Run and Handoff. One identity for comparisons, not a complete uniform, face or body catalog.

| Rows, zero-based | Pose |
|---|---|
| 0–3 / 4–11 / 12–19 | Idle / Walk / Jog |
| 20–27 / 28–33 | Run / Backpedal |
| 34–35 / 36–37 / 38–39 / 40–41 | Three-point / Center / Two-point / QB |
| 42–45 / 46–50 | Block / Dive |
| 51–55 / 56–57 / 58–62 | Fall / Ground / GetUp |
| 63–66 / 67 | Celebrate / Handoff |

## Refreshing the comparison

Use [PlayerSprites.Draw](../../Assets/Scripts/Players/PlayerSprites.cs) with [GameDayPlayers.bytes](../../Assets/Resources/GameDayPlayers.bytes), iterating [pose and facing enums](../../Assets/Scripts/Players/PlayerRig.cs) and PlayerArt.FrameCount. Export the raw RGBA pixels with rows flipped from Unity's bottom origin. For each frame check the cell is nonempty, the pivot does not wander and neighbors do not bleed. Keep this baseline when comparing a new revision.

The game generates strips at runtime. These files are for review outside Assets, not a second runtime texture. The [early running study](Run-spacing.png) preserves only the approved direction of movement. Throwing, catching and other unlisted actions are not represented here.
