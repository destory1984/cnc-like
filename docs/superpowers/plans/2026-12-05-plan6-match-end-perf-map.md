# Plan 6: Match End, Performance and Final Map Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A skirmish ends with a clear win or loss screen and can be replayed; 300 fighting units hold 60 fps on this PC; the map is mirrored so both sides start equal; nothing the player cannot see gives itself away through explosions.

**Architecture:** Match rules are a pure function in `Core/MatchRules.cs`. `Runtime/Match/MatchController` watches building counts and ends the match; `Runtime/Match/MatchEndScreen` (IMGUI, like the rest of the UI) shows the result, stats and buttons. A small generic `Runtime/Pooling/GameObjectPool` replaces per-shot `new GameObject`/`Destroy` in Projectile, MuzzleFlash and debris. The sandbox world builder places rocks in mirrored pairs.

**Tech Stack:** Unity 6000.3.27f1, URP, C#, NUnit EditMode + PlayMode via `tools/run-tests.ps1` and `tools/test-all.sh`.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (5.1 step 4, 3 constraints, 5.6, 5.8, 6)

## Global Constraints

- "적 건물을 모두 부수면 이긴다. 내 건물이 모두 부서지면 진다." (5.1) — construction sites count as buildings; units (an MCV included) do not.
- "유닛 수: 양쪽 합쳐 최대 300기에서 초당 60프레임을 지킨다. 기준은 개발하는 이 PC다." (3)
- "맵 크기와 광물 밭 배치. 양쪽이 공평해야 한다." (6)
- "지금 아군이 보는 곳만 적 유닛이 보인다." (5.6) — includes their explosions and wreckage.
- CLAUDE.md feedback rules: scene/state transitions must show where the player went; buttons show the press; effect strength matches event importance (match end is the biggest event).
- `git add` explicit paths only; commit author is the noreply address.

## Review Focus

1. Both sides lose their last building in the same check (e.g. splash): the result is a draw, not a victory for whoever is checked first. (Task 1 `Both_wiped_is_draw`.)
2. The last building is a construction site that gets cancelled by its owner: that team loses like any other wipe. (Task 1 `Cancelled_last_site_loses`.)
3. "Play again" after a slowed-down ending: time scale back to 1, input unblocked, AI running, fresh wallets. (Task 2 `Play_again_restores_a_fresh_match`.)
4. A pooled projectile reused after its target died or was hidden: it must not keep the old target or the hidden layer. (Task 3 `Reused_projectile_starts_clean`.)
5. An enemy unit dies inside the fog: no explosion, no debris drawn for the player; one dying in sight still explodes. (Task 4 `Hidden_death_shows_no_effects`.)

---

### Task 1: Match rules and controller

**Files:**
- Create: `Assets/Game/Core/MatchRules.cs`, `Assets/Game/Runtime/Match/MatchController.cs`
- Test: `Assets/Tests/EditMode/MatchRulesTests.cs`, `Assets/Tests/PlayMode/MatchTests.cs`

**Interfaces (Produces):**
- `public enum MatchOutcome { Ongoing, Victory, Defeat, Draw }`
- `public static MatchOutcome MatchRules.Evaluate(int localTeam, int localBuildings, int enemyBuildings)` — Draw when both 0, Defeat when local 0, Victory when enemy 0.
- `public class MatchController : MonoBehaviour { public int localTeam = 0; public int enemyTeam = 1; public const float CheckSeconds = 0.5f; public const float GraceSeconds = 2f; public const float SlowSeconds = 1.5f; public MatchOutcome Outcome; public float Elapsed; public static event Action<MatchOutcome> Ended; public static MatchController Active; public MatchStats Stats; public void Check(); }`
- `public class MatchStats { public int[] Built = new int[2], Lost = new int[2], BuildingsLost = new int[2]; }` — Built counts units spawned by producers (`Producer` raises `public static event Action<Unit> Produced`), Lost/BuildingsLost from `Unit.AnyDied`.
- `InputGate.MatchOver` (static bool) — part of `BlocksWorld`; Sidebar ignores clicks while set.

Building count = `TeamState.Get(t).Buildings` entries that are non-null and not dead (sites included). No checks during the first `GraceSeconds`. On end: `Outcome` set once, `Ended` raised once, every `AiController` disabled, `InputGate.MatchOver = true`, time scale eased from 1 to 0 over `SlowSeconds` of unscaled time.

- [ ] **Step 1: Failing tests**
  - EditMode: `Ongoing_while_both_stand` (1,1 → Ongoing), `Enemy_wiped_is_victory`, `Own_wiped_is_defeat`, `Both_wiped_is_draw`.
  - PlayMode (arena): `Destroying_last_enemy_building_wins` — HQ team 0 and HQ team 1; after grace, kill team 1 HQ; within 1 s Outcome == Victory, `Ended` raised exactly once, `InputGate.MatchOver`, after 2 s unscaled `Time.timeScale == 0`.
  - `Losing_own_buildings_loses` — kill team 0 HQ → Defeat.
  - `Cancelled_last_site_loses` — team 1 only owns a construction site (HQ killed first is not needed: spawn site only, plus team 0 HQ); after grace `Builder.CancelSite(1)` → Victory.
  - `Mcv_alone_does_not_keep_team_alive` — team 1 has only an MCV → Victory.
  - `Stats_count_production_and_losses` — produce one rifle at a team 0 barracks, kill one team 1 tank → `Built[0] == 1`, `Lost[1] == 1`.
- [ ] **Step 2: Run** `-Platform EditMode -Filter MatchRules` and `-Platform PlayMode -Filter MatchTests` — Expected: compile failure.
- [ ] **Step 3: Implement.** TearDown/statics: `MatchController` resets `InputGate.MatchOver` and `Time.timeScale` in `OnDestroy`; `Active`/`Ended` reset on `SubsystemRegistration`.
- [ ] **Step 4: Run** — Expected: PASS.
- [ ] **Step 5: Commit** `feat: match ends when a side loses all its buildings`

### Task 2: End screen and replay

**Files:**
- Create: `Assets/Game/Runtime/Match/MatchEndScreen.cs`
- Modify: `Assets/Game/Runtime/UI/UiSound.cs` (add `UiCue.Victory`, `UiCue.Defeat`: Victory = rising 3-note 0.5 s, Defeat = falling 2-note 0.6 s), `Assets/Editor/SkirmishSceneBuilder.cs` (add MatchController + MatchEndScreen), rebuild Skirmish scene.
- Test: `Assets/Tests/PlayMode/MatchEndScreenTests.cs`

**Behaviour:** Hidden while Ongoing. On `Ended`: plays the cue, overlay fades to 70% black over 0.6 s unscaled, a banner ("VICTORY" green / "DEFEAT" red / "DRAW" grey) scales 1.6 → 1.0 over 0.4 s unscaled, then stats lines `Time mm:ss`, `Units built  You n · Enemy n`, `Units lost  You n · Enemy n`, `Buildings destroyed  You n · Enemy n`. Two buttons 180x44: "Play again" (reloads the active scene after resetting time scale, `InputGate.MatchOver`, `TeamState.ResetAll`) and "Quit" (`Application.Quit`; in the editor `EditorApplication.isPlaying = false` behind `#if UNITY_EDITOR`). A pressed button darkens and plays Click for 0.12 s before acting.
- `public string MatchEndScreen.Describe()` — banner + stat lines, empty while Ongoing.
- `public void MatchEndScreen.PressPlayAgain()` / `PressQuit()` — what the buttons call (tests call these).

- [ ] **Step 1: Failing tests**
  - `End_screen_shows_result_and_stats` — arena match, kill team 1 HQ; `Describe()` contains "VICTORY", "Time", "Units lost"; `UiSound.Played` saw `Victory`.
  - `Play_again_restores_a_fresh_match` — load Skirmish, force Victory via `MatchController.Active.Check()` after destroying team 1's buildings; `PressPlayAgain()`; wait for reload; `Time.timeScale == 1`, `!InputGate.MatchOver`, team 1 HQ exists, an enabled `AiController` exists, `TeamState.Get(0).Wallet.Credits == SkirmishSetup.StartingCredits`, `MatchController.Active.Outcome == Ongoing`.
  - `Skirmish_scene_has_match_end` — Skirmish has `MatchController` (localTeam 0) and `MatchEndScreen`.
- [ ] **Step 2: Run** `-Filter MatchEndScreen` — Expected: FAIL.
- [ ] **Step 3: Implement**, rebuild scene with `tools/run-method.ps1 -Method Game.EditorTools.SkirmishSceneBuilder.Build`.
- [ ] **Step 4: Run** — Expected: PASS.
- [ ] **Step 5: Commit** `feat: victory and defeat screen with stats and replay`

### Task 3: Pooling and the 300-unit budget

**Files:**
- Create: `Assets/Game/Runtime/Pooling/GameObjectPool.cs`
- Modify: `Assets/Game/Runtime/Combat/Projectile.cs`, `Assets/Game/Runtime/Feedback/MuzzleFlash.cs`, `Assets/Game/Runtime/Feedback/ImpactEffects.cs` (debris)
- Test: `Assets/Tests/PlayMode/PoolingTests.cs`, `Assets/Tests/PlayMode/PerformanceTests.cs`

**Interfaces:**
- `public class GameObjectPool { public GameObjectPool(string name, Func<GameObject> create); public GameObject Get(); public void Release(GameObject go); public void ReleaseAfter(GameObject go, float seconds); public int Created { get; } public int Free { get; } }` — `Get` reactivates a free object or creates one; `Release` deactivates and parks it under a pool root; `ReleaseAfter` uses an internal timer list ticked by a hidden `PoolTicker` MonoBehaviour (no coroutine per object). Pools live in static fields and are cleared on `SubsystemRegistration` and when their root is destroyed (scene change).
- Projectile: `Launch` takes from the pool and fully re-initialises weapon, team, target, point, scale and layer; arrival calls `Release`.
- MuzzleFlash: flash sphere and tracer from pools with `ReleaseAfter`. The point light is kept only for Medium and Large weapons (rifle fire is the most frequent event and the cheapest to show).
- Debris cubes from a pool; Rigidbody velocity reset on reuse.

- [ ] **Step 1: Failing tests**
  - `Projectiles_are_reused` — two tanks firing at a high-HP dummy for 20 shots: `Projectile` pool `Created <= 4`.
  - `Reused_projectile_starts_clean` — launch at target A (hidden position layer), let it land, launch at B in sight: the reused object is on layer 0, aims at B.
  - `Muzzle_effects_are_reused` — 30 rifle shots: flash pool `Created <= 3`, no `Light` on rifle flashes.
  - `Three_hundred_units_hold_sixty_fps` — flat 200x200 arena, 150 vs 150 (rifle, at_inf, tank, aa, arty mix) sent at each other, fog active; after 3 s warm-up measure 10 s of `Time.unscaledDeltaTime` at time scale 1; average ≤ 1/60 s. Writes `TestResults/perf-300.json` with average, 95th percentile and GC alloc per frame. In batch mode the measurement covers simulation and effects, not GPU drawing: say so in the report.
- [ ] **Step 2: Run** `-Filter "Pooling|Performance"` — Expected: pool tests fail; record the perf number before the change in the ledger.
- [ ] **Step 3: Implement**, then profile if the perf test still fails (likely suspects: per-frame `GetComponent`, `UnitRegistry.EnemiesInRange` linear scans every 0.2 s per unit, Fog Reveal per unit every 0.2 s).
- [ ] **Step 4: Run** — Expected: PASS.
- [ ] **Step 5: Commit** `perf: pool shells and effects; 300 units within the frame budget`

### Task 4: Mirrored map and fog-safe effects

**Files:**
- Modify: `Assets/Editor/SandboxSceneBuilder.cs` (rocks in point-mirrored pairs around (100,100): generate 6 with the seeded RNG and add each one's mirror `(200-x, 200-z)`), `Assets/Game/Runtime/Feedback/ImpactEffects.cs` (skip impact and death effects and debris when `!FogPresenter.PositionShownToLocal(pos)`; deaths check `ShownToLocal(unit)` before the unit is gone), rebuild Sandbox and Skirmish scenes.
- Test: `Assets/Tests/PlayMode/MapFairnessTests.cs`, `Assets/Tests/PlayMode/FogEffectsTests.cs`

- [ ] **Step 1: Failing tests**
  - `Map_is_point_mirrored` — load Skirmish; every collider named `Rock*` or `Ridge*` has a partner whose centre is within 0.1 of `(200-x, y, 200-z)` with equal size; mineral cluster centres mirror too (`SkirmishSetup.ClusterCenters`).
  - `Bases_reach_each_other_and_their_minerals` — NavMesh `CalculatePath` complete from each base to the other and to its two clusters; the two path lengths base→enemy differ by under 5%.
  - `Hidden_death_shows_no_effects` — arena with fog + FogPresenter for local team 0; team 1 tank far from team 0 sight dies: no `ImpactEffects.Played` event; one dying in sight: event fires.
  - `Hidden_impact_shows_no_effects` — a shell landing in the fog fires no `Played`.
- [ ] **Step 2: Run** `-Filter "MapFairness|FogEffects"` — Expected: FAIL.
- [ ] **Step 3: Implement**, rebuild both scenes (`SandboxSceneBuilder.Build`, `SkirmishSceneBuilder.Build`).
- [ ] **Step 4: Run** full `bash tools/test-all.sh` — Expected: all PASS.
- [ ] **Step 5: Commit** `feat: mirrored map and no effects from inside the fog`
