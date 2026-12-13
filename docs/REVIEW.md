# Review queue

Five systems in `docs/STATUS.md` are marked **Needs review**: they were generated in one long session and never checked against a running game. This file is the checklist for checking them.

**How to use it with an AI agent:** one system per session. Ask for findings only — no fixes — and have it cite file and line for every claim. Then you decide what to fix. A review that also rewrites code is unreviewable, and it burns the session's usage on work you might have rejected.

```text
Read AGENTS.md, then review Assets/Scripts/Save/SaveSystem.cs against
docs/REVIEW.md section 2. Findings only, with file:line. Do not edit anything.
```

---

## 1. League data and generator

`Assets/Scripts/League/LeagueData.cs`, `Assets/Scripts/League/LeagueGenerator.cs`

- [ ] 32 teams, in 2 conferences × 4 divisions × 4 teams. Check `Conference` is 0–1 and `Division` is 0–3 on every team, not just the first.
- [ ] Every roster totals exactly 53. `Positions.RosterCounts` sums to 53 on paper; confirm the generator produces that for all 32 teams, not just team 0.
- [ ] `League.UserTeamId` is set on a new league. If it can stay `""`, check what the hub screen does with that.
- [ ] No duplicate `Player.Id` across the whole league, and `NextPlayerId` stays above every existing id after re-randomizing. A duplicate id will corrupt roster screens later.
- [ ] Jersey numbers are unique within a team, and sensible per position (a QB with number 78 looks wrong).
- [ ] Ratings are consistent: every `Overall` in 0–99, and the attributes support it — no 99-speed, 300 lb offensive lineman. Check whether `Overall` is derived from the attribute block or rolled independently; if independent, it will drift and the sim will contradict the roster screen.
- [ ] Ages and heights are plausible and varied.
- [ ] Same seed produces the same league. Then check `RandomizeWholeLeague` with `new System.Random()` gives a different league each press (clock-seeded), not the same one.
- [ ] Legal rule from `AGENTS.md`: grep the city and nickname tables for anything resembling a real team, and for "NFL", "NCAA", "Super Bowl", "Madden".
- [ ] **JsonUtility limits.** It only serializes public fields — not properties, not `Dictionary`, and `null` strings come back as `""`. Confirm every model in `LeagueData.cs` obeys that, and open a real `Saves/league.json` to see what actually landed. Look specifically for `{}` where you expected a dictionary.

## 2. Save system

`Assets/Scripts/Save/SaveSystem.cs`

- [ ] **`File.Replace` is unguarded.** It throws if the file is locked — antivirus, OneDrive/Dropbox sync, or another process holding it — and the exception escapes into whatever menu action called `SaveLeague`. Reproduce by opening `league.json` in an editor with a lock and pressing save. This is the one that eats a player's league.
- [ ] Backup rotation: `bak1` should always be the *previous* save, `bak3` the oldest. Save five times with a known field changing, then diff the backups.
- [ ] Recovery: truncate `league.json` mid-object and load. It should fall through to `bak1` and log a warning, not throw.
- [ ] `Saves/` is git-ignored. In the Editor, `Application.dataPath` is `<project>/Assets`, so `Saves/` lands in the project root. Confirm `.gitignore` covers it — otherwise the first autosave makes the worktree dirty.
- [ ] In a build, `Saves/` sits next to the .exe. If that location is not writable (Program Files), it must fall back to Documents. Test by installing under `C:\Program Files`.
- [ ] Autosave runs on every change. Re-randomizing the whole league writes all 32 teams of JSON on the input thread — measure the hitch on a slow disk before shipping.
- [ ] `League.Version` exists but there is no migration. A save from a future version, or an older one missing new fields, deserializes silently into defaults. Note it now and decide the policy before Milestone 3.

## 3. Menu framework and screens

`Assets/Scripts/UI/MenuApp.cs` (~670 lines, the biggest file), `MenuInput.cs`

- [ ] **Known issue — allocation churn.** `TeamsScreen.Detail(i)` calls `t.TeamOverall()`, and `TeamOverall()` does `Roster.FindAll(...)` plus a `Sort` for all 11 starter slots. `Refresh()` runs on every input change and also every 20 frames (`Time.frameCount % 20 == 0`), so the Teams screen allocates roughly 350 lists per refresh. Same cost in `TeamsScreen.OnEnter()` (32 teams) and `RosterScreen.Subtitle`. Confirm with the Profiler, then decide: cache per team, or invalidate on roster change.
- [ ] Screen stack: `Replace()` pops then pushes. Check the stack-with-one-screen case, and that `Pop()` can never run `Top` on an empty stack.
- [ ] `Selected` is clamped when a list shrinks — re-randomizing while on a roster screen is the easy way to overrun the row array.
- [ ] "All changes saved" reflects the last *actual* save, not a stale timestamp. `Refresh()` rewrites that label from `league.LastSaved` every frame.
- [ ] Destructive confirmations (re-randomize league, delete) default to **No**, not Yes.
- [ ] Controller: a second controller must not steal the highlight. Check `MenuInput.Poll` filters by device and that keyboard and pad cannot fight each other.
- [ ] `TitleScreen.OnBack` is an empty override. Confirm it does not trap the user or throw.

## 4. Field and player art

`Assets/Scripts/Field/FieldPainter.cs`, `Assets/Scripts/Players/PlayerPainter.cs`, `Assets/Scripts/Core/PixelCanvas.cs`, `Assets/Scripts/Camera/PixelScreen.cs`

- [ ] 120 × 53⅓ yards at 10 px/yard is 1200 × 533⅓ px. Check the truncation does not drift the yard lines or the end zone by a pixel at the far end.
- [ ] Yard numbers run 10 → 50 → 10 in both directions, upright and readable at the default 480 × 270 camera.
- [ ] Hash mark width: this is a pro league, so pick the pro width and write it down in `docs/DESIGN.md`. Right now nothing says which.
- [ ] Palette swap reads correctly at 24–32 px tall: a bright trim colour must not eat the outline, and two teams must stay distinguishable at gameplay zoom.
- [ ] Every generated texture is `filterMode = Point`, no mipmaps, no compression. Anything else blurs on a 1440p display.

---

## Findings from the 2026-12-10 pass

Recorded before any fixes, so the review has a baseline.

1. ~~**The GitHub repo is missing real work.**~~ **Fixed 2026-12-10** in commits `2cb8c6e` and `5de9a7d`: scenes, sprites, font and all `.meta` files are committed and pushed. Kept below because it is the context this review was written in, and because the lesson still applies to every future asset — `git status` in the local clone showed 38 untracked files: `Assets/Scenes/MainMenu.unity`, `PracticeField.unity`, `SceneMain.unity`, `Assets/Resources/Fonts/`, and the `.meta` for every script, folder and asset added since the first commit. Only 22 `.meta` files are tracked. A fresh clone therefore has no main menu scene and no GUIDs binding the scripts to anything. `ProjectSettings/EditorBuildSettings.asset` is also modified but uncommitted, pointing at scenes the repo does not contain. That was the difference between "the project is on GitHub" and "the project is on GitHub".
2. `Team.TeamOverall()` allocation churn, described in section 3.
3. `SaveSystem.WriteSafely` can throw out of a menu action on a locked file, described in section 2.
4. ~~`README.md` still says "Private project. All rights reserved."~~ Fixed 2026-12-10: README now states the licence position, and the repo is public on purpose (decided in `docs/GAME_PLAN.md`). Recorded here because the review baseline said otherwise.
