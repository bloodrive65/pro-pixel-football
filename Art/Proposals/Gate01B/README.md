# Pro Pixel Football | Gate 1B

Proposal, needs review. Start with Four-facings.png, then compare No24-Contact.png. Both use the same static right-hand carry. Screen directions, not anatomical sides. No decision on movement or engine is implied.

The approved helmeted No. 28 front cutout defines the paint and front silhouette of a segmented 3D model. Only Rig28.png in the front rest pose is pixel-identical to that cutout. Depth, profiles and back are interpretations. The side silhouettes are narrow, the right-facing ball is hard to read, and NW hides the grip entirely. Check those visually before considering animation.

Open No28.blend or No24.blend in Blender 5.3. Use material preview for inspection and Pose Mode for the shared 25-bone hierarchy including five sockets. Parts are rigidly attached, not smooth-skinned. A temporary hand rotation after reopening moved the football with the wrist. No animation saved. The pixel output uses a custom orthographic ray sampler and surface colors, not the standard F12 renderer.

To rebuild from the project root, use a fresh output directory or back up any local edits under Art/LocalBakes/Gate01B first. The builder regenerates the models from source, not edits to saved scenes. Requires the repository's native No. 28, bake.py and generated BoldPixels table.

    blender -b --factory-startup --python-exit-code 1 --python Art/Proposals/Gate01B/portrait_rig.py -- .
    python Art/Proposals/Gate01B/contact.py Art/LocalBakes/Gate01B

The second command uses Pillow. checks.json covers the eight 96 x 96 cells in N, NE, E, SE, S, SW, W, NW order. The fixed grip is checked in 3D once because only the view changes. Screen contact is checked where both parts are visible. Contact does not establish a natural grip. Pivot in top-left coordinates: (48,83). No edits to approved artwork or runtime required.
