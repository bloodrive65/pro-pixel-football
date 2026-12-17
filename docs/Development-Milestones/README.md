# Exhibition milestone tracker

**Current test: [PPF-001 | One playable rushing down](HANDOFF-01.md).** In [Game Day](../Game-Day.md), use the existing Unity main menu and Exhibition. Run the same handoff twice, steering left and right after the exchange. Record through the next snap. No new concept sheet or engine change is needed.

These are end-to-end playtests, not a second feature backlog. “Planned” means the acceptance test is pending, not that the underlying feature is absent. See [STATUS](../STATUS.md) for individual features. The later tests are proposals; open [game plan](../GAME_PLAN.md) and [design](../DESIGN.md) decisions still need owner approval.

| ID | Test | Status | Acceptance evidence |
|---|---|---|---|
| PPF-001 | [Rushing down](HANDOFF-01.md) | Needs review | Left and right runs show one exchange, control, correct spot and next snap. |
| PPF-002 | Player control | Planned | Demonstrate start, turn, sprint, release and switch with the DualSense. The indicator follows the controlled player. |
| PPF-003 | Passing | Planned | Complete one pass and miss another. Possession, spot and down reflect each outcome. |
| PPF-004 | Blocking | Planned | On a repeated run, inspect engagement and release. No players remain locked after the whistle. |
| PPF-005 | Tackling | Planned | Show a tackle, recovery and reset with one whistle and no stale possession. |
| PPF-006 | Downs and distance | Planned | Demonstrate a first down and a failed fourth down. Confirm spot, offense and next distance. |
| PPF-007 | Scoring | Planned | Verify touchdown, conversion, field goal and safety against approved rules. Each changes the score once. |
| PPF-008 | Special teams | Planned | Check kickoff, punt, return and field goal outcomes through the following possession. |
| PPF-009 | Game management | Planned | Exercise a timeout, quarter change and halftime. Clock and possession follow the agreed rules. |
| PPF-010 | Complete exhibition | Planned | Play from team selection through the final whistle without editor intervention. |
| PPF-011 | Postgame | Planned | Reconcile final score and stats. Check proposed MVP viewer, helmet toggle, rotation and rematch. |
| PPF-012 | Presentation | Planned | Review a recorded drive at native scale for readable action, camera framing, sideline behavior and synchronized cues. |

## Recording results

Record a row per attempt. Use **Pass**, **Fail** or **Unverified**. For a failure, identify the first bad moment and the smallest repeatable case. Do not publish private recordings or machine paths here.

| ID | Build or commit | Scenario | Result | Evidence or first failure | Owner review |
|---|---|---|---|---|---|
| PPF-001 | Pending | Left | Unverified | Not recorded | Pending |
| PPF-001 | Pending | Right | Unverified | Not recorded | Pending |

Mark a milestone **Done** only when every required check passes and the owner accepts the result. Reopen only for a reproducible regression, a changed dependency or an owner-requested change. Record the reason and retest the affected scenarios.
