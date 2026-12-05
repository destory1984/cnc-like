# Plan 7: Deferred Fixes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fix the minor problems that earlier reviews deferred and that a player can see: fog leaks, input conflicts, end-screen rough edges, and two AI habits.

**Architecture:** No new systems. Each task changes the component that owns the behaviour and adds the test that pins it.

**Tech Stack:** Unity 6000.3, C#, URP, AI Navigation, Input System, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md`

## Global Constraints

- The AI must play under the same fog as the player (spec 5.6). Nothing the player cannot see may show on screen.
- After the match ends the battlefield, sidebar and minimap take no orders.
- Balance numbers stay in data assets (spec 5.9); AI caps go in `AiTuning`.
- Tests that load a scene unload it in `[UnityTearDown]` with `TestScenes.UnloadIfActive`.

## Review Focus

1. An enemy unit produced inside the fog never shows for even one frame.
2. The placement ghost never turns red because of something the player cannot see.
3. Right-clicking the minimap while placing a building or aiming a drone strike cancels that mode and gives no move order.
4. A camera drag that started on the minimap ends when the button is released, wherever it is released.
5. A scout sent to a point it cannot reach picks a different point on the next tick.

---

### Task 1: Fog leaks

**Files:**
- Modify: `Assets/Game/Runtime/UnitFactory.cs`, `Assets/Game/Runtime/Fog/FogPresenter.cs`, `Assets/Game/Runtime/Buildings/Builder.cs`, `Assets/Game/Runtime/UI/PlacementGhost.cs`
- Test: `Assets/Tests/PlayMode/FogLeakTests.cs`

**Interfaces:**
- `FogPresenter.HideIfUnseen(Unit u)`: puts a unit on `HiddenLayer` at once when it is an enemy of the local team and not in sight; no-op without fog.
- `Builder.CanPlace(int team, BuildingDef def, Vector3 pos, bool previewForLocal)`: the existing check; with `previewForLocal` true, buildings and colliders of units that `FogPresenter.ShownToLocal` says are hidden are ignored. `TryPlace` keeps the full check.

- [ ] **Step 1: Failing tests**
  - `Unit_spawned_in_fog_is_hidden_on_its_first_frame`: arena, fog + presenter, own rifle at (-20,0,-20); spawn an enemy tank at (20,0,-20); in the same frame its layer and its renderer's layer are `HiddenLayer`.
  - `Ghost_stays_green_over_hidden_enemy`: hidden enemy tank at (20,0,-20); the ghost's preview check for a power plant at that spot does not return `Blocked` or `Overlap` because of it.
  - `Placing_on_hidden_enemy_still_fails`: `Builder.TryPlace` at the same spot returns false.
- [ ] **Step 2: Run** `-Filter "FogLeak"`. Expected: FAIL.
- [ ] **Step 3: Implement**: `UnitFactory.Spawn` and `BuildingFactory.Spawn` call `FogPresenter.HideIfUnseen`; `PlacementGhost` uses the preview check.
- [ ] **Step 4: Run** `-Filter "FogLeak|Fog|Placement|Skirmish"`. Expected: PASS.
- [ ] **Step 5: Commit** `fix: no fog leaks from new enemy units or the placement ghost`

### Task 2: Input conflicts

**Files:**
- Modify: `Assets/Game/Runtime/UI/Minimap.cs`, `Assets/Game/Runtime/UI/PlacementGhost.cs`, `Assets/Game/Runtime/Control/CommandController.cs`
- Test: `Assets/Tests/PlayMode/InputConflictTests.cs`

**Interfaces:**
- `Minimap.HandleClick(gui, 1)`: while `InputGate.PlacementActive` it calls `PlacementGhost.Cancel()`; while `InputGate.TargetingActive` it calls `CommandController.CancelStrikeTargeting()`; in both cases it gives no move order.
- Starting placement cancels strike targeting, and starting strike targeting cancels placement: the two modes are never active together.
- `Minimap.Update` clears `dragging` when the left button is not held.

- [ ] **Step 1: Failing tests** (Skirmish scene)
  - `Minimap_right_click_cancels_placement`: begin placing a power plant, right-click the minimap: `PlacementActive` false, no `CommandMarker`.
  - `Minimap_right_click_cancels_strike_targeting`: select the AI-free team 0 drone (spawned by the test), begin targeting, right-click the minimap: `TargetingActive` false, no `CommandMarker`.
  - `Placement_and_targeting_never_both_active`: begin targeting then placement: `TargetingActive` false; begin placement then targeting: `PlacementActive` false.
  - `Minimap_drag_ends_without_mouse_up`: set the private drag state through a left-click on the minimap, then one `Update` with the button released (`InputTestFixture` mouse): `Minimap.Dragging` false.
- [ ] **Step 2: Run** `-Filter "InputConflict"`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `-Filter "InputConflict|Minimap|Skirmish|DroneStrike"`. Expected: PASS.
- [ ] **Step 5: Commit** `fix: minimap, placement and strike targeting no longer fight over clicks`

### Task 3: End-of-match polish

**Files:**
- Modify: `Assets/Game/Runtime/Match/MatchEndScreen.cs`, `Assets/Game/Runtime/Match/MatchController.cs`, `Assets/Game/Runtime/UI/UiSound.cs`, `Assets/Tests/PlayMode/TestArena.cs`
- Test: `Assets/Tests/PlayMode/MatchEndScreenTests.cs`, `Assets/Tests/PlayMode/MatchTests.cs`

**Interfaces:**
- `UiCue.Draw`: a flat two-note cue (same length rules as the other cues).
- `MatchEndScreen` draws with `GUI.depth = -100`.
- `MatchController.OnDisable` restores `Time.timeScale = 1` and `InputGate.MatchOver = false` when the match had ended.
- `TestArena.ClearLeftovers` also sets `InputGate.MatchOver = false`.

- [ ] **Step 1: Failing tests**
  - `Draw_plays_its_own_cue`: both sides lose their last building in one check: cue list contains `Draw`, not `Defeat`.
  - `Disabled_referee_unfreezes_the_game`: end a match, disable the controller: time scale 1, `MatchOver` false.
- [ ] **Step 2: Run** `-Filter "Match"`. Expected: FAIL.
- [ ] **Step 3: Implement.** The depth line has no test (IMGUI order is not observable in batch mode): ledger it.
- [ ] **Step 4: Run** `-Filter "Match|UiFeedback"`. Expected: PASS.
- [ ] **Step 5: Commit** `fix: end screen on top, draw cue, referee restores time when disabled`

### Task 4: AI habits

**Files:**
- Modify: `Assets/Game/Core/AI/AiTuning.cs`, `Assets/Game/Core/AI/AiPlanner.cs`, `Assets/Game/Core/AI/AiScouting.cs`, `Assets/Game/Runtime/AI/AiController.cs`, `Assets/Game/Runtime/AI/AiController.Military.cs`
- Test: `Assets/Tests/EditMode/AiPlannerTests.cs`, `Assets/Tests/EditMode/AiScoutingTests.cs`, `Assets/Tests/PlayMode/AiFogTests.cs`

**Interfaces:**
- `AiTuning.MaxDrones = 2`.
- `AiBaseView.Drones` (alive + queued). `AiPlanner.NextUnit` skips `"drone"` when `Drones >= MaxDrones`.
- `AiScouting.NextPoint(grid, map, from, ICollection<Vector2> skip, out point)`: ignores samples in `skip`.
- `AiController` adds the last scout destination to its skip set when the scout has stopped more than 6 m from it.

- [ ] **Step 1: Failing tests**
  - EditMode `NextUnit_caps_drones`: with an airfield and `Drones = 2`, no index in 0..17 returns `"drone"`.
  - EditMode `NextPoint_skips_unreachable_samples`: the nearest unseen sample in `skip` is passed over for the next nearest.
  - PlayMode `Scout_gives_up_on_unreachable_point`: an AI rifle scout whose first destination is inside a rock picks a different destination within 3 ticks.
- [ ] **Step 2: Run** `-Platform EditMode -Filter "AiPlanner|AiScouting"` and PlayMode `-Filter "AiFog"`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `bash tools/test-all.sh`. Expected: all PASS.
- [ ] **Step 5: Commit** `fix: AI caps drones and stops re-sending scouts to unreachable points`
