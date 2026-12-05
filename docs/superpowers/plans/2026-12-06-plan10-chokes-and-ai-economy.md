# Plan 10: Real-Map Chokepoints and AI Economy Recovery Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Prove the spec's first failure condition ("유닛 여럿을 한꺼번에 움직이면 길목에서 엉켜 멈춘다") does not happen on the real map with real units, and stop the AI from losing its whole economy when its last harvester dies.

**Architecture:** PlayMode tests load the Skirmish scene with fog, AI and the referee switched off and push mixed groups of real unit definitions through the 8 m ridge gaps, one way and head-on. A pure rule in `AiPlanner` decides how much money the AI keeps back for a replacement harvester; `AiController` applies it to unit spending.

**Tech Stack:** Unity 6000.3, C#, Unity Test Framework, NavMesh.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (2 failure conditions; 5.2 economy; 5.3 "정제소 ... 지으면 수확 트럭 1대가 딸려 나온다").

## Global Constraints

- Movement tests use the real unit definitions from `Assets/Game/Data/Units` (rifle, tank, at_inf, harvester), not test stubs, because body radius decides jams.
- Time scale at most 4 in movement tests.
- The ridge gaps are 8 m wide, centred at x = 60 and x = 140, z = 100 (SandboxSceneBuilder).

## Review Focus

1. Two groups meeting head-on inside a gap must both get through, not push each other to a standstill.
2. Large bodies (tanks, harvesters) mixed with infantry must not wedge in the gap.
3. Arrival means stopped near the destination: a unit that stops halfway still counts as stuck.
4. The harvester reserve must not starve the AI army when it already has 2 or more harvesters.
5. The reserve must not block the harvester itself (harvesters stay exempt from every reserve).

---

### Task 1: Real-map chokepoint tests

**Files:**
- Create: `Assets/Tests/PlayMode/ChokepointTests.cs`

- [ ] **Step 1: Tests** (scene loaded per test, `TestArena.ClearLeftovers()` after load, unload in teardown):
  - `Mixed_army_passes_a_real_gap`: 10 rifle, 6 tank, 4 at_inf of team 0 in a block south of the x = 60 gap (z 70-85), ordered with `CommandController.IssueMove` to (60, 0, 125). Within 60 game seconds every unit has stopped (`!Mover.IsMoving`) and is within 8 m of the destination.
  - `Two_groups_cross_a_gap_head_on`: 12 mixed (rifle, tank) from the south to (60,0,125) and 12 mixed from the north to (60,0,75), all team 0 so they do not fight. Same assertions for each group at its own destination, within 75 game seconds.
  - `Harvester_and_tanks_share_a_gap`: 2 harvesters and 4 tanks through the gap at x = 140 to (140,0,125); same assertions.
- [ ] **Step 2: Run** `-Filter "Chokepoint"`. Record results; each failure becomes its own fix task (a reproducing test, then the movement fix) added below.
- [ ] **Step 3: Commit** `test: mixed armies pass the real map's chokepoints, also head-on`

### Task 2: AI keeps money for a replacement harvester

**Files:**
- Modify: `Assets/Game/Core/AI/AiPlanner.cs`, `Assets/Game/Core/AI/AiTuning.cs`, `Assets/Game/Runtime/AI/AiController.cs`, `Assets/Tests/EditMode/AiPlannerTests.cs`

**Interfaces:**
- Produces: `AiPlanner.HarvesterReserve(AiBaseView v, int harvesterCost) -> int`: `harvesterCost` when the AI has a refinery and at most `AiTuning.MinHarvesters` (= 1) harvesters alive or queued; else 0.

- [ ] **Step 1: Test** `Keeps_money_for_a_replacement_harvester`: refinery 1 + harvesters 1 → 800; harvesters 2 → 0; refinery 0 → 0.
- [ ] **Step 2: Run** `-Filter "AiPlanner"`. Expected: compile failure, then FAIL once the method exists returning 0.
- [ ] **Step 3: Implement**; `AiController` unit spending keeps `max(core-building reserve, HarvesterReserve)` for every unit except a harvester.
- [ ] **Step 4: Run** `-Filter "AiPlanner|AiVsAi|AiSkirmish"`. Expected: PASS.
- [ ] **Step 5: Commit** `feat: the AI keeps money to replace its last harvester`
