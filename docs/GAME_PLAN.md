# Game plan: decisions, systems, tools and assets

**Scope is open.** The owner has not finished describing gameplay. [Art references](../Art/README.md) record visual decisions, not a complete feature list or approval to implement every depicted interaction.

A checklist of what needs deciding. Answer in any order; when a question is decided, move it to **Decided** with the date.
AI agents: don't build a system whose questions are still open. Ask the owner first.

## Decided

- 2026-12-12: All 2D characters follow the [balanced No. 28 art standard](../Art/Character-Standard/README.md). Keep the 3/4 top-down field camera.
- 2026-12-05: Engine is Unity 6 (URP 2D). Repo is private on GitHub.
- 2026-12-05: **Title: Pro Pixel Football.**
- 2026-12-05: **Pro league only.** 32 fictional teams, ~53-man rosters, 2 conferences × 4 divisions × 4 teams, 17-game season, 7-team-per-conference playoffs.
- 2026-12-05: **Windows only** for now. **Controller support is a top priority** (owner uses PS5 controllers). Keyboard fully supported too.
- 2026-12-05: Button prompts: eggboycolor "Pixel Gamepad Buttons" (CC BY 4.0, credit required) for PlayStation/Xbox/Switch; Kenney "Input Prompts Pixel 16×" (CC0) for keyboard/mouse. Prompts switch automatically to whatever device was last used.
- 2026-12-05: Yes to all systems in sections 2–8 below.
- 2026-12-05: **Pause and take control anywhere:** any sim or mode (single play, drive, game, week, season) can be paused at any moment; the user can jump in to play, switch to coach mode or watch mode, and hand back to the sim, then continue.
- 2026-12-05: **Randomized people:** every player, coach, mascot (1 per team) and crowd member is generated once as a default; the user can re-randomize any of them (single person, a team, or the whole league) from the editors in menus. Not allowed during an active game.
- 2026-12-05: **Saves:** stored locally, auto-saved after every game, roster/editor change, sim step and franchise milestone, plus manual save slots. See "Save system" below.
- 2026-12-10: **Repo is public on GitHub.** Public so that AI assistants and collaborators can read the source; see `README.md` for the licence position. Nothing sensitive is committed (no keys, no secrets; `.gitignore` covers `Saves/`, `Library/`, `Logs/`).
- 2026-12-05: Rosters/teams/leagues also exportable/importable as CSV (opens in Excel or Google Sheets) and JSON.

## UI rules (non-negotiable)

The owner found the reference games' menus sluggish: delayed controller input, needing to press confirm twice or more, and not knowing whether a change was being made. This game must avoid all of that:

1. **Instant response.** Menu actions fire on the button *press* (not release), within the same frame. No menu animation ever blocks input.
2. **One press = one action.** Never require a double press. No dropped inputs; no accidental repeats (hold-to-repeat only for scrolling, with a clear initial delay).
3. **Always show the mode.** Viewing vs. editing is unmistakable: an "EDITING" banner, a highlighted field, and a different cursor color while a value is being changed.
4. **Show unsaved changes.** A marker (e.g. ● Unsaved) appears as soon as anything changes; leaving asks "Save / Discard / Keep editing".
5. **Confirm destructive actions** (re-randomize, delete, reset) with a single clear prompt showing exactly what will change.
6. **Button prompt bar** at the bottom of every screen shows what each button does right now, using icons for the active device.
7. **Same layout on controller and keyboard;** mouse works too.

## Save system

- Location: a `Saves/` folder next to the game's .exe (portable). If that folder can't be written (e.g. installed under Program Files), fall back to `Documents/My Games/Pro Pixel Football/`. The game shows the save location in Settings with an "Open folder" button.
- Format: readable JSON files (league, teams, players, schedule, stats), plus CSV export/import for spreadsheet editing.
- Auto-save triggers: after each game, after each sim step, after roster/editor changes are saved, at franchise milestones (week end, playoffs, draft, new season). Writes are atomic (write temp file, then swap) and keep the last 3 auto-save backups so a crash never corrupts a save.

## 1. Big picture (answer first; everything else depends on these)

- [ ] Sell it someday (Steam/itch.io), or personal project for now?
- [ ] Conference and division names, and the 32 team cities/names/colors (can be auto-generated, then edited).

## 2. Teams, players, coaches

- [ ] Fictional teams only (required for selling). Ship with built-in fictional teams, plus an editor so players can make their own.
- [ ] Player ratings: which ones? (e.g. speed, strength, agility, awareness, throw power, throw accuracy, catching, tackling, blocking, kicking.) Overall rating formula per position.
- [ ] Player traits/personality (clutch, injury-prone, leader)?
- [ ] Coaches: head coach + coordinators with play-calling styles (aggressive, balanced, conservative) and ratings?
- [ ] Player appearance options (skin tone, hair, face, visor, sleeves, gloves, shoes), as in the reference games.
- [ ] **Editors:** team editor (name, city, colors, logo, uniform, stadium), player editor, coach editor, playbook editor. In-game, plus import/export as files so rosters can be shared.

## 3. On-field gameplay

- [ ] Quarter length options and play clock.
- [ ] Which rules in version 1: penalties (which ones), challenges, two-point tries, onside kicks, overtime rules?
- [ ] Controls: which player you control; switching on defense; passing (icon passing vs. lead passing).
- [ ] Difficulty levels and sliders (AI aggression, injury rate, fatigue, penalties).
- [ ] Weather (rain, snow, wind) and day/night games.
- [ ] Stamina/fatigue and substitutions.

## 4. AI

- [ ] **On-field AI:** blocking, routes, coverage (man/zone), pursuit, ball carrier vision.
- [ ] **Play-calling AI:** coach picks plays by down, distance, score, time and coach style.
- [ ] **Front-office AI:** trades, signings, drafts, depth charts for computer-run teams.

## 5. Modes

- [ ] Exhibition (quick game).
- [ ] Season: schedule, standings, stats, playoffs, championship.
- [ ] Franchise/dynasty: multiple seasons, aging, retirement, draft, free agency, salary cap (pro) or recruiting (college).
- [ ] Simulation: sim one play, a drive, a quarter, a game, a week or the whole season, with full stat tracking.
- [ ] Watch mode (AI vs. AI) and coach mode (call plays only).
- [ ] Local multiplayer (couch co-op/versus).

## 6. Schedule and calendar

- [ ] Weekly slots: Thursday night, Sunday early/late/night, Monday night, holiday games, international games?
- [ ] Bye weeks, preseason, playoff format (how many teams, byes), championship game location (neutral site?).
- [ ] Broadcast presentation per slot (intro graphics, music), using original names only.
- **Legal note:** don't use "Super Bowl", "Monday Night Football", "Thursday Night Football", "Sunday Night Football" or network names. Use generic names such as "Monday Night Game" and "Championship Bowl".

## 7. Presentation

- [ ] Menus and UI style (pixel fonts, team colors).
- [ ] Scoreboard bug, stat overlays, replays, highlight reel.
- [ ] Crowd, refs, chain gang, mascots, cheerleaders, sideline.
- [ ] Commentary: text only, or none?
- [ ] Music: chiptune/rock, original or royalty-free.

## 8. Save data and mods

- [ ] Multiple save slots for franchises.
- [ ] Rosters and teams stored as editable files (JSON/CSV), so they can also be edited in a spreadsheet.
- [ ] Mod support: custom uniforms, logos and roster packs.

## Tools

| Need | Tool | Cost |
|---|---|---|
| Game engine | Unity 6 | Free (Personal) |
| Code editor | Visual Studio 2022 (already installed) | Free |
| Pixel art + animation | Aseprite (paid), or LibreSprite / Pixelorama (free) | $ / free |
| Retro sound effects | ChipTone, jsfxr, Bfxr | Free |
| Chiptune music | BeepBox, FamiStudio | Free |
| Audio editing | Audacity (already installed) | Free |
| Rosters/ratings editing | Google Sheets or Excel → CSV import | Free |
| Version control | GitHub + GitHub Desktop | Free |
| Optional reference renders | Blender 5.3 | Free |

## Asset sources (check the license on every asset)

- **Kenney** (kenney.nl): CC0, free for commercial use with no credit required. Good for UI, input prompts and placeholders.
- **OpenGameArt.org**: licenses vary per asset. CC0 is easiest; CC-BY/OGA-BY require credit; avoid GPL art for a closed-source game.
- **itch.io asset packs**: read each pack's license; many paid packs are cheap and allow commercial use.
- **Unity Asset Store**: tools and art under the Asset Store license.
- **Freesound.org**: sounds under per-file licenses (prefer CC0).
- **Pixel fonts**: Google Fonts and itch.io (check the license).
- Log every third-party asset in `docs/CREDITS.md` with its source URL and license.

## Recommended art approach (original, free, versatile)

- **People (players, coaches, refs, crowd, mascots):** our own modular "paper doll" pixel sprites. One base body per role, with separate layers for skin tone, face, hair, helmet, jersey, pants, socks, gloves, visor and so on. Team colors come from a palette swap. This one system powers randomization, the editors and all 32 teams, with no licensing risk.
- **Mascots:** a set of original mascot templates (animals and characters) recolored per team; one assigned per team, re-randomizable.
- **Crowd:** tiny 8–12 px fan sprites built from the same layers, tiled across the stands with random colors and simple cheer animations.
- **Field, stadium, UI:** drawn and generated in-house; Kenney CC0 packs for placeholder UI.
- **Button prompts:** [EggBoyColor](../Art/Menus/README.md) is the selected controller reference and resource. Match keyboard prompts to its pixel grid.
- **Sound effects:** made in ChipTone/jsfxr (we own them); crowd ambience from Freesound CC0 only.
- **Music:** original chiptune/rock made in BeepBox or FamiStudio.
- **Fonts:** [BoldPixels](../Art/Menus/README.md) is the selected text reference and resource. Keep its attribution and license with the adaptations.
