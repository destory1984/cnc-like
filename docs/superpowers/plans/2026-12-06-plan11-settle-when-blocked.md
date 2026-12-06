# Plan 11: Units Settle When Blocked Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remove the rare chokepoint-test failure from plan 10: a unit kept a few metres from its formation slot by a crowd stays "moving" forever, jittering at about 0.3 m/s.

**Architecture:** The "close enough" decision moves out of `GroundMover` into a pure rule, `MoveRules.ShouldSettle(float distToGoal, int failedShoves)`. A stuck unit settles within 2.5 m as before; each shove that did not free it widens that radius by 1 m, up to 6 m. GroundMover counts failed shoves per order.

**Tech Stack:** Unity 6000.3, C#, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (2 failure condition: "유닛 여럿을 한꺼번에 움직이면 길목에서 엉켜 멈춘다").

## Evidence (before)

- Plan 10 merge run: `Two_groups_cross_a_gap_head_on` failed once in the full suite.
- Head-on test alone: 21/21 pass. Chokepoint class: 1 failure in 23 runs (`Mixed_army_passes_a_real_gap`).
- Dump of that failure: 19 of 20 units settled; one rifle 3.6 m from its slot, speed 0.31, "moving" after 60 s. Its neighbours were idle.
- Attempts to build the jam on purpose (enemy ring around the goal, dead-end pocket, rock over the goal, two tanks or columns head-on in 6 m and 8 m gaps) all pass: moving agents shoulder idle ones aside, and partial paths already stop.

## Global Constraints

- The close-enough radius starts at 2.5 m (unchanged) and never exceeds 6 m, so a unit never settles far from where it was sent.
- A unit making progress or driving freely is never settled early (plan 10 rules stay).

## Review Focus

1. A unit far from its goal in a real jam (inside a gap, 20 m away) must not settle: the cap keeps it trying.
2. The failed-shove count resets on every new order.
3. Units still settle at 2.5 m without any shove, as before.
4. The chokepoint class no longer fails in 20 repeated runs.
5. No other movement test changes outcome.

---

### Task 1: Settle rule

**Files:**
- Create: `Assets/Game/Core/MoveRules.cs`, `Assets/Tests/EditMode/MoveRulesTests.cs`
- Modify: `Assets/Game/Runtime/Movement/GroundMover.cs`, `Assets/Tests/PlayMode/ChokepointTests.cs` (keep the jam dump)

- [ ] **Step 1: Test** `MoveRulesTests.Settle_radius_grows_with_failed_shoves`: ShouldSettle(2.4, 0) true; (3.6, 0) false; (3.6, 1) false (3.5 m); (3.6, 2) true; (6.5, 10) false; (5.9, 10) true.
- [ ] **Step 2: Run** `-Platform EditMode -Filter MoveRules`. Expected: FAIL.
- [ ] **Step 3: Implement** the rule; GroundMover uses it in place of `dist <= CrowdArriveRadius`, counting a failed shove each time it shoves and is still stuck.
- [ ] **Step 4: Run** `-Filter "MovementTests|Chokepoint"` and the chokepoint class 20 times. Expected: all pass.
- [ ] **Step 5: Commit** `fix: a unit blocked near its slot settles instead of jittering forever`
