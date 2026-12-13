# No. 24 | Gate 1

**Proposal, needs review.** One static right-hand carry. This is a Blender bake, not a Unity screenshot. No animation or other roles in this gate.

![Eight views at 1x and 4x with No. 28](No24-Contact.png)

## Review

Compare shoulder width, elbow length, wrist tape and the outside glove against the approved [No. 28](../../Character-Standard/No-28-Native.png) and the owner's circled one-hand study. Both arms use matching radii. The hand wraps the lower outside of the ball and the arm bends in towards the hip. The northwest view hides both hand and football behind the body. Check whether this reads clearly from the field. Color and pose are for review only.

## Reproduce

From the existing checkout's root, run in PowerShell with Blender 5.3 installed:

    & 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' --background --factory-startup --python-exit-code 1 --python Art/Proposals/Gate01/bake_gate.py -- "$PWD"

This rebuilds the scene from the script, not from edits to the saved .blend. It replaces generated outputs only under Art/LocalBakes/Gate01. To rebuild the review board, use Python with Pillow:

    python Art/Proposals/Gate01/contact.py Art/LocalBakes/Gate01

The .blend contains a 25-bone humanoid with rigidly attached parts and sockets for ball, camera, boom pole, clipboard and flag. Only the football is mounted. The camera orbits at 24 degrees above horizontal. The bake uses Blender's mesh BVH, one ray per pixel, hard alpha and flat per-face palette bands. No smoothing, outline pass, or per-view paint fixes. Face decals use a hand-authored pixel grid. Chest and back use the 3x5 digits read from bake.py. The sprite bake stamps them after projection; the editable scene has separate mesh digits. F12 alone does not run that bake.

## Checks

Read checks.json alongside strip.png (N, NE, E, SE, S, SW, W, NW). Pivot coordinates are from the top left. All eight views share one pose, so the mesh contact test is shared. For each facing check projected root, model bounds, an empty border, nonempty connected silhouette, palette membership and hand/ball pixel adjacency when both are visible. The atlas must split back into exactly the original eight images. Mesh contact indicates intersection, not realistic grip pressure. These tests do not certify the visual style or animation.

Contact-sheet typography: [BoldPixels by YukiPixels](https://yukipixels.itch.io/boldpixels), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), via the project's adapted bitmap table. The approved reference file is read only, cropped and shown on common turf for comparison.
