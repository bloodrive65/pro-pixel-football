# Pro Pixel Football: Game Day development slice

## Working in Unity

Stay on `main` in GitHub Desktop. Fetch and pull updates with Unity closed. Open the existing `football-sim` project in Unity Hub using Unity 6000.6.12f1. For the first Game Day import, wait for compilation and choose **Pro Pixel Football > Build Everything**. This regenerates MainMenu and PracticeField and opens MainMenu. It replaces scene contents, so commit or back up any custom scene work first. Press **Play** and choose **Exhibition**.

For regular editing, open Assets/Scenes/MainMenu.unity and press Play. There is no need to regenerate scenes every session. Save your changes in Unity, then review, commit and push them in GitHub Desktop. Include the corresponding .meta files.

## Optional standalone Windows playtest

Close Unity first. **Build and Play.cmd** creates Builds/GameDay/Pro Pixel Football.exe on first launch and reuses it thereafter. Running `"Build and Play.cmd" rebuild` regenerates both scenes and rebuilds the executable. Protect custom scene edits first. See Logs/WindowsDev.log for build errors.

## Playtest

Update 2: Press R or Square in Exhibition, or click the random footer prompt. Both columns should change and the title should name the new matchup. Roster changes still require confirmation. Check that the selected replacement follows the jersey number after sorting. Settings > Volume: Left/Right changes level and Confirm toggles mute. Listen for the original menu loop, crowd, snap, contact and whistle. Check the home badge at midfield before and after a possession change, helmet-free pregame headshots and uncropped score strip.

Choose Exhibition, select teams, and follow the prompts into the coin toss. Confirm that the regular formation stays hidden until the opening drive. Cross or Enter snaps. Let the AI run or steer with the left stick, D-pad, WASD or arrows. The circle follows the running back on offense or middle linebacker on defense. R2 or Left Shift sprints. Options or Esc opens pause, free camera and return to menu.

Test a tackle, the walk back to the line, a first down and a possession change. Verify that the team with the ball, selected player and score strip agree. This is a rushing prototype, not a complete football game: no full playbook, passing, special teams, franchise loop or complete rules yet. Verify controller prompts and timing on physical hardware.

## Art and attribution

The approved [field study](../Art/Character-Standard/Post-play-players.png) and [detail study](../Art/Character-Standard/Post-play-character-detail.png) are visual targets, not in-engine screenshots. Keep matte shading, connected necks, square pixels, varied body builds, horizontal turf bands and circular markers. UI placement can change. See [the character standard](../Art/Character-Standard/README.md).

The approved No. 28 study feeds the 144 indexed views in Assets/Resources/GameDayPlayers.bytes. Rebuild with Python and Pillow: `python Art/Character-Standard/bake.py | base64 -d > Assets/Resources/GameDayPlayers.bytes` in Git Bash. PlayerSprites maps team colors, equipment, roster numbers and poses at runtime.

- BoldPixels Font by Yūki (@YukiPixels), https://yukipixels.itch.io/boldpixels. The adapted bitmap glyph tables for Body and Big are licensed under CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/.
- Free Pixel Gamepad Buttons by Andrew G. Crowell (EggBoyColor), https://eggboycolor.itch.io/free-pixel-gamepad-buttons. Selected controller icons converted to pixel tables, CC BY 4.0, https://creativecommons.org/licenses/by/4.0/.
- Other font licenses are included in docs/licenses.
