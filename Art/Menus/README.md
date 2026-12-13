# Menus and UI | What to keep

[Art index](../README.md) · [December review](../Review/README.md) · [Asset credits](../../docs/CREDITS.md)

## Main menu | keep the composition

![Earlier main menu study](Main.png)

The owner liked this main menu. Keep the dim stadium and floodlights, bright upper-left wordmark, compact left-hand choices and large team helmet on the right. The lit row must be unambiguous without reading the footer. The stripe beside PRO PIXEL was questioned, not approved. This early study is not the typography master.

Use neutral charcoal and black for the structure. Let the team identity supply color instead of tinting the whole interface. Use white for active text, quieter gray for secondary labels and one clear highlight. Background football vignettes are a direction to explore, never a reason to delay input or hide a choice. Keep technical paths and setup details in Settings.

## Matchup through kickoff

- **Exhibition:** Mirror Away and Home around the same ratings scale. Keep emblems and uniformed players visible. City and nickname need equal legibility on both sides. Test Houston against Louisville before approving. Team browsing focus and the human controller assignment must look different. See [side selection and long names](../Review/README.md).
- **Roster and loading:** When identifying a player, show a headshot, not a tiny full-length figure. Keep face, hair, skin and number consistent. Pair ratings with positions and the relevant player's identity. Avoid a wall of help text or a blank progress screen.
- **Editor:** Reserve space for a full standing figure when editing appearance. Keep numbers aligned and the active rating easy to find. [Earlier ratings layout](../Review/Ratings-editor.png) is a layout study only, not the face or body standard.
- **Coin toss:** The owner liked the midfield group and call panel. Keep the referee central, captains facing inward and the coin legible. Replace the call with the result in the same space instead of stacking messages. The figures in this early preview are superseded by No. 28.

![Earlier coin toss study showing the call panel](Toss.png)

## Type and controls | resources in use

![Renderer sample of BoldPixels and input glyphs, not an in-game screen](Inputs.png)

This sample comes from the UI code at b9c01bf. Column labels are internal action names, not recommended player-facing copy.

| Resource | Direction and implementation |
|---|---|
| [BoldPixels, owner selection](https://www.1001fonts.com/boldpixels-font.html) · [Yūki / YukiPixels](https://yukipixels.itch.io/boldpixels) | Use for game text and words. [Bitmap data](../../Assets/Scripts/UI/Kit/PixFontData.Generated.cs) uses the native grid for Body and doubled capital rows 3 and 6 for Big. Adapted tables remain [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Small and Title are separate OFL-derived tables, not proof all typography has migrated. Do not revert to Press Start 2P as the default. |
| [Free Pixel Gamepad Buttons](https://eggboycolor.itch.io/free-pixel-gamepad-buttons) by Andrew G. Crowell / EggBoyColor | The selected controller pack, not just inspiration. Selected tiles converted to [indexed rows](../../Assets/Scripts/UI/ButtonGlyphs.Pack.Generated.cs), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Preserve credit and modification notes. |
| [ButtonGlyphs](../../Assets/Scripts/UI/ButtonGlyphs.cs) | Use the active device. Test DualSense first: Cross, Circle, Square, Triangle, shoulders and Options must be legible. Match keyboard keycaps to the pixel grid. Show only relevant actions at the bottom, each beside a short verb. No text-only substitutes for available icons. |

Keep glyphs crisp. Measure actual text widths before fitting; split a name at the city boundary rather than shrinking one team. Keep feedback immediate and focus visible. The [menu behavior rules](../../docs/GAME_PLAN.md) govern input, not these static previews.
