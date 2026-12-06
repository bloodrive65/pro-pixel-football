# Game plan: decisions, systems, tools and assets

A checklist of what needs deciding. Answer in any order; when a question is decided, move it to **Decided** with the date.
AI agents: don't build a system whose questions are still open. Ask the owner first.

## Decided

- 2026-12-05: Art style is 16-bit pixel art, 2D sprites, 3/4 top-down camera (see DESIGN.md).
- 2026-12-05: Engine is Unity 6 (URP 2D). Repo is private on GitHub.

## 1. Big picture (answer first; everything else depends on these)

- [ ] Pro league, college, or both (like Legend Bowl and College Bowl being separate games)?
- [ ] How many teams? (Legend Bowl has 32.) Conferences/divisions?
- [ ] How many players per roster (e.g. 53 pro / 85 college)?
- [ ] Which platforms first: Windows only, or controller-friendly for Steam Deck too?
- [ ] Sell it someday (Steam/itch.io), or personal project for now?
- [ ] Final title (working title "Football Sim").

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
