# Character Studio

Open the existing project, wait for Unity to compile, then choose **Pro Pixel Football > Character Studio**. Dock the window beside Scene or Game. No scene rebuild, Play mode or separate installation is needed.

## First inspection

1. Start with Miami #28. Select **Run**, press **Play**, then try **Turnaround** at 1x or 2x to see all eight directions. Use the compass to return to one direction.
2. Switch **Home / Away** or choose another team. **Use sample player** copies a generated roster appearance, not a player from a saved league. **Randomize look** changes skin, build and Look ID without changing the jersey number. Save or load appearance JSON from the toolbar.
3. Click a filmstrip frame to pause. Step with < and >. Switch to 4x or higher for the grid, and enable **Previous frame** to see the preceding silhouette. Scroll the preview when zoomed in. Try **Celebrate**, frames 2 and 4, to check the upper boundary.
4. Choose **Compare** and select a PNG under Art/Character-Standard. The right side is a still reference, not a second animation. Use **Refresh art** after adding a reference. Coaches, mascots, spectators and crew are references only.

## Export

**Frame PNG** uses the selected direction, even in Turnaround. **Headshot PNG** uses the existing portrait artist with the same team, kit, number, skin and Look ID. Portraits are not crops of the field sprite and do not use field filters. Backgrounds, grid and previous-frame overlay never export.

**Pose sheet** and **Full sheet + CSV** create a new folder under the chosen parent. Prefer a folder outside Assets. Each contains sheet.png, headshot.png, frames.csv, appearance.json and settings.txt. The appearance preset does not store playback, ball or hidden materials. Check settings.txt to reproduce those export options.

The full sheet is 768 by 6528 pixels. Each row is one animation frame, with 96 by 96 cells clockwise from north through northwest. CSV coordinates start at the top left and frame numbers start at zero. Empty and edge flags ignore the shadow. A boundary hit warrants inspection, not an automatic artwork change.

## Current limits

The field renderer uses four source views with diagonal adjustments. Enable **Carry ball** and select **Grip** for a left or right tuck, a one-handed hold on either side, or both hands. Left and right are the player's, not the viewer's. Auto selects a consistent tuck from Look ID (number when ID is zero). The grip is saved in the appearance preset and recorded in frames.csv when carrying. This previews possession poses, not a moving catch or hand transfer.

**Hide pixels** isolates existing palette materials for inspection. Some details share colors or are baked into the artwork. Hiding a helmet does not draw a new head beneath it. Clear filters before normal export. Independent equipment, true diagonal drawings and animation sets for other roles remain future work.
