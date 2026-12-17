# HANDOFF-01 | One playable rushing down

**Proposed acceptance test. Not yet playtested or approved.** Goal: from the normal field camera a player can tell who has the ball, steer the runner, see the play end and start the next down. Do not judge the player from an enlarged portrait.

## Freeze the inputs

Use the existing Windows Unity project and DualSense. Record build or commit, matchup, uniform, play and camera. Keep these constant. Use the existing run play with a QB-to-RB exchange. Pick a non-scoring down away from the goal line. Do not require No. 24 if the runtime cannot select him. No artwork changes, new team assets or additional animations are prerequisites.

## Evidence from the inspected checkout

| Location under Assets/Scripts | What to check |
|---|---|
| Practice/PracticePlay.cs:397, 496-501 | Snap assigns the quarterback. HandOff clears QB.HasBall, sets RB.HasBall and switches holder and carrier. |
| Practice/PracticePlay.cs:506-510 | RunCarrier reads the stick; player control depends on the offense, selected agent and input state. |
| Players/PlayerActor.cs:168-175 | The sprite selection follows possession, pose, facing, uniform and number. |
| Players/PlayerSprites.cs:16-25, 91-94, 254 | The gameplay strip takes a possession flag. Automatic grip chooses a tuck by appearance or number parity. The preview having explicit grips does not prove live grip selection. |
| Practice/PracticePlay.cs:789-800 | Inspect the normal non-reset whistle path, ball placement and clearing of possession. |

These are reading notes, not proof of a defect. Use the fresh Unity-checks.csv if line numbers have moved.

## Test twice, not indefinitely

Record one uninterrupted left run and one right run, from before the snap through the next snap. Start at regular speed and inspect slow motion only if something looks wrong. Use the same play; change the stick direction after the exchange. Do not require a hand switch solely because travel direction changes.

| Check | Pass condition | Left | Right |
|---|---|---|---|
| Snap | Ball moves from the line to the QB without simultaneous owners. | Pending | Pending |
| Exchange | One transfer to RB. No duplicate ball, unexplained disappearance or possession left on QB. | Pending | Pending |
| Steering | After the exchange the RB responds to the intended stick direction. | Pending | Pending |
| Readability | At normal speed the carrier is identifiable. No floating ball or detached hand. A brief natural occlusion alone is not a defect. | Pending | Pending |
| End | A normal tackle or sideline ends the play once. Spot and down match the result. | Pending | Pending |
| Reset | Next snap works without stale possession, frozen actors or a second ball. | Pending | Pending |

If footage cannot resolve internal ownership, mark that check unverified and use a debugger watch on holder, carrier and HasBall. Do not infer a passing result from code alone.

## Decision rule

If both runs pass, record the clips and build, close this test, and move to the next exhibition behavior. Do not reopen it for cosmetic preference alone. If a check fails, log the first bad timestamp, expected result, observed result and repeatability. Fix only the responsible system: possession, input, sprite selection, contact or reset. Retest both runs. A new concept sheet is warranted only if an isolated visual failure cannot be fixed within the approved standard and the owner approves another art pass.
