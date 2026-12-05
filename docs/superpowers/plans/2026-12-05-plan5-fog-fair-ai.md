# Plan 5: Fog-Fair AI Opponent Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Team 1 plays by itself: it mines, builds a base, produces a mixed army, scouts, remembers what it saw, and attacks only what it has seen, under the same fog as the player.

**Architecture:** Decisions live in plain C# classes under `Assets/Game/Core/AI/` (EditMode-tested): what to build, what to produce, when to attack, where to scout, and a memory of seen enemy buildings. One `AiController` MonoBehaviour (`Assets/Game/Runtime/AI/`) ticks once per second, reads the world only through `FogOfWar` for its team, and acts only through the entry points the player uses (`Builder.TryPlace`, `Production.TryQueue`, `CommandController.IssueMove/IssueAttack/IssueStrike`).

**Tech Stack:** Unity 6000.3.27f1, C#, NUnit EditMode + PlayMode via `tools/run-tests.ps1`, `tools/test-all.sh`.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (sections 2, 5.1, 5.6, 6)

## Global Constraints

- "AI도 똑같이 안개 속에서 싸운다. AI는 정찰을 보내야 상대 기지를 알고, 본 것을 기억해 두었다가 공격 목표를 고른다. 드론 잠입이나 숨겨 둔 포병 같은 수가 AI에게도 통해야 한다." (5.6)
- "AI가 스스로 자원을 캐고, 기지를 짓고, 유닛을 뽑아 공격해 온다." (2)
- "AI 난이도 여러 단계. 이번엔 1단계만 둔다." / "사람이 처음 해 봐도 이길 수 있는 정도로 맞춘다." (2, 6)
- The AI never reads an enemy unit's position unless `FogOfWar.IsUnitVisibleTo(team, u)` is true, or (buildings only) `IsRemembered(team, u)`. Without an active FogOfWar (test arenas) it falls back to `Visibility.Current`.
- The AI spends money only through `Builder.TryPlace` and `Production.TryQueue`. No free money, no free units.
- Balance numbers live in an `AiProfile` ScriptableObject-free plain class with public constants in one file (`Core/AI/AiTuning.cs`), so tuning does not touch logic.
- Commit author must be the noreply address; `git add` explicit paths only (an untracked `My project/` exists).

## Review Focus

1. The player hides a building where team 1 never looked: the AI must not attack or path toward it. (Task 3 test `Hidden_building_is_not_targeted`.)
2. A remembered enemy building is destroyed while the AI is not looking: the AI keeps it as a target until it sees the empty spot, then forgets it and picks another. (Task 1 `Intel_forgets_building_when_spot_seen_empty`, Task 3 `Forgets_destroyed_building_after_seeing_spot`.)
3. The AI runs out of money or loses its HQ: it must not spam placement attempts or throw; it keeps producing from what it has. (Task 2 `No_hq_ai_keeps_producing_without_errors`.)
4. No buildable spot found near the base (crowded): the AI skips that building this tick, no exception, no infinite loop. (Task 1 `Spots_are_finite_and_ring_ordered`, Task 2 bounded search.)
5. Player units raid the AI base: idle AI army defends against what it can see in the base. (Task 3 `Defends_base_against_visible_raid`.)

---

### Task 1: AI decision core (EditMode)

**Files:**
- Create: `Assets/Game/Core/AI/AiTuning.cs`, `Assets/Game/Core/AI/AiPlanner.cs`, `Assets/Game/Core/AI/AiIntel.cs`, `Assets/Game/Core/AI/AiScouting.cs`
- Test: `Assets/Tests/EditMode/AiPlannerTests.cs`, `Assets/Tests/EditMode/AiIntelTests.cs`, `Assets/Tests/EditMode/AiScoutingTests.cs`

**Interfaces (Produces):**
- `public struct AiBaseView { public int Credits, PowerProduced, PowerConsumed, Harvesters; public Func<string,int> Count; }` — `Count(id)` = own buildings of that id, complete or rising.
- `public static string AiPlanner.NextBuilding(AiBaseView v)` → building id or null.
- `public static string AiPlanner.NextUnit(AiBaseView v, AiThreat seen, int armySize)` → unit id or null.
- `public struct AiThreat { public int Infantry, Armor, Air; }` — counts of enemy units the AI has seen recently.
- `public static bool AiPlanner.ShouldAttack(float time, int armySize, int wave)`.
- `public static IEnumerable<Vector3> AiPlanner.Spots(Vector3 basePos, Vector3 towardCenter)` — finite candidate spots, ring by ring.
- `public class AiIntel { void SawBuilding(int id, Vector3 pos, string defId, float time); void SpotSeenEmpty(int id); bool Knows(int id); int Count; bool TryTarget(Vector3 from, out int id, out Vector3 pos); IEnumerable<(int id, Vector3 pos)> Known; }`
- `public static bool AiScouting.NextPoint(FogGrid grid, Rect map, Vector2 from, out Vector2 point)` — nearest sample (step `AiTuning.ScoutStep`) whose cell is `Unseen`; false when everything sampled has been seen.

**Tuning values (AiTuning):** `TickSeconds 1`, `FirstAttackTime 360` (6 min), `FirstWave 8`, `WaveGrowth 3`, `MinPowerMargin 20`, `MaxHarvesters 4`, `ScoutStep 16`, `SpotRingStep 9`, `SpotRings 5`, `SpotsPerRing 12`, `QueueDepth 2`, `DefendRadius 30`, `ThreatMemorySeconds 60`.

**Build order rule (NextBuilding), first that applies:**
1. `PowerProduced - PowerConsumed < MinPowerMargin` and power count < 6 → `power`.
2. refinery count 0 → `refinery`.
3. barracks 0 → `barracks`.
4. factory 0 → `factory`.
5. refinery < 2 and Credits >= 1500 → `refinery`.
6. airfield 0 → `airfield`.
7. tower < 2 → `tower`.
8. barracks < 2 → `barracks`.
9. null.
The runtime only calls it when `Builder.CanStart` would accept something; prerequisites are the runtime's problem (it skips if `CanStart` != Ok).

**Unit rule (NextUnit):** harvesters < min(2 × refineries, MaxHarvesters) and factory > 0 → `harvester`. Else counter what was seen: `Air > 0` and army has fewer AA than `Air/2+1` (approximate with ratio: every 4th unit `aa` when Air > 0) → `aa`; `Armor >= Infantry` and Armor > 0 → alternate `at_inf`/`tank`; else cycle the default mix `rifle, rifle, tank, at_inf, arty, rifle, tank, heli, drone`, indexed by `armySize % 9`, skipping ids whose producer count is 0 (`Count("barracks")` for infantry, `factory` for vehicles, `airfield` for air).

- [ ] **Step 1: Write the failing tests**

```csharp
// AiPlannerTests
[Test] public void Low_power_builds_power_first()      // produced 20 consumed 10 → "power"
[Test] public void Order_is_refinery_barracks_factory() // power ok: 0 ref → "refinery"; ref1 → "barracks"; +bar → "factory"
[Test] public void Second_refinery_only_with_money()    // ref1 bar1 fac1, credits 1000 → "airfield"; credits 1600 → "refinery"
[Test] public void Nothing_left_returns_null()          // everything at cap → null
[Test] public void Harvesters_topped_up_first()         // ref 2, fac 1, harvesters 1 → "harvester"
[Test] public void Seen_air_brings_aa()                 // Air 3, army 3 → "aa" (army 3 → 4th unit)
[Test] public void Seen_armor_brings_at()               // Armor 4 Infantry 1, army 0 → "at_inf"
[Test] public void No_barracks_skips_infantry()         // only factory → never "rifle"/"at_inf" over armySize 0..8
[Test] public void Attack_waits_for_time_and_size()     // (300,20,0) false; (400,7,0) false; (400,8,0) true; (900,10,1) false; (900,11,1) true
[Test] public void Spots_are_finite_and_ring_ordered()  // count == SpotRings*SpotsPerRing; distances non-decreasing by ring
// AiIntelTests
[Test] public void Intel_remembers_seen_building()
[Test] public void Intel_forgets_building_when_spot_seen_empty()
[Test] public void Intel_target_is_nearest_known()
[Test] public void Intel_empty_has_no_target()
// AiScoutingTests
[Test] public void Scout_point_is_nearest_unseen()      // grid all Unseen except around 'from' → point is unseen and closest sample
[Test] public void Scout_none_when_all_explored()        // Reveal whole map → false
```

- [ ] **Step 2: Run** `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1 -Platform EditMode -Filter "Ai"` — Expected: compile failure (types missing).
- [ ] **Step 3: Implement** the four files per Interfaces and rules above.
- [ ] **Step 4: Run** same command — Expected: all Ai tests PASS.
- [ ] **Step 5: Commit** `feat: AI decision core (build order, unit mix, attack timing, intel, scouting)`

### Task 2: AiController economy (build and produce)

**Files:**
- Create: `Assets/Game/Runtime/AI/AiController.cs`
- Test: `Assets/Tests/PlayMode/AiEconomyTests.cs`

**Interfaces:**
- Consumes: Task 1 everything; `Builder.CanStart/TryPlace`, `Production.TryQueue/Available`, `TeamState`.
- Produces: `public class AiController : MonoBehaviour { public int team = 1; public Vector3 basePos; public BuildingDef[] buildings; public UnitDef[] units; public float timeOffset; public AiIntel Intel; public int Wave; public IReadOnlyList<Unit> Army; public void Tick(); }` — `Update` calls `Tick()` every `AiTuning.TickSeconds`; tests may call `Tick()` directly. `buildings`/`units` are looked up by `id`.

Economy step of `Tick()`: if `Builder.CanStart(team, any)` passes for the chosen def, try each spot from `AiPlanner.Spots` until `Builder.TryPlace` succeeds (stop after the finite list). Production step: for every complete own producer, top its queue up to `QueueDepth` with `NextUnit`, only if `Wallet.Credits >= def.cost` (no queuing into debt). The free harvester from a refinery counts toward `Harvesters`.

- [ ] **Step 1: Failing tests**
  - `Ai_builds_power_then_refinery` — arena, MapBounds (-30,-30,60,60), team 1 HQ at (10,0,10), 6000 credits, AiController basePos same, timeScale 4; within 90 s game time team 1 has a complete power plant and a refinery (complete or rising).
  - `Ai_produces_units_from_barracks` — HQ + complete power + barracks spawned complete, 3000 credits; after 3 ticks barracks queue non-empty; after 40 s at least one team-1 infantry exists.
  - `No_hq_ai_keeps_producing_without_errors` — no HQ, complete power + barracks, 1000 credits; 5 ticks, no exception (`LogAssert.NoUnexpectedReceived`), no construction site, a rifle queued.
  - `Ai_does_not_queue_without_money` — barracks, 50 credits; 3 ticks; queue empty.
- [ ] **Step 2: Run** `-Platform PlayMode -Filter "AiEconomy"` — Expected: compile failure.
- [ ] **Step 3: Implement** AiController economy part.
- [ ] **Step 4: Run** — Expected: PASS.
- [ ] **Step 5: Commit** `feat: AI builds its base and produces units`

### Task 3: Intel, scouting, defense and attack under fog

**Files:**
- Modify: `Assets/Game/Runtime/AI/AiController.cs`
- Test: `Assets/Tests/PlayMode/AiFogTests.cs`

**Behaviour per tick:**
1. Intel: for every enemy building, if `IsUnitVisibleTo` → `SawBuilding`. For every known entry whose position is currently visible to the team and no live visible enemy building with that id exists → `SpotSeenEmpty`. Seen enemy mobile units (visible only) feed an `AiThreat` decayed after `ThreatMemorySeconds`.
2. Army = own mobile units with a weapon, excluding harvesters, MCVs, drones and the current scout.
3. Scout: one drone if any, else one rifle. While it is idle (not moving), send it to `AiScouting.NextPoint` from its position. A scout that dies is replaced next tick.
4. Defense: visible enemy within `DefendRadius` of `basePos` → idle army units `IssueAttack` the nearest such enemy.
5. Attack: if `ShouldAttack(time, Army.Count, Wave)` and `Intel.TryTarget(basePos, ...)` → `IssueAttack` the known building (the live `Unit` with that instance id, only if it still exists; else drop it from intel) for the whole army; `Wave++`. Without a known target the army waits at the rally point (`basePos + towardCenter * 14`); idle army is moved there each tick it is far (>10).
6. Drones: a drone that sees an enemy artillery within 25 → `IssueStrike` on it (not the scout if it is the only drone).

- [ ] **Step 1: Failing tests** (arena with an enabled `FogOfWar` on a fresh GameObject, Map (-30,-30,60,60); AI base at (20,0,20) team 1; player team 0)
  - `Hidden_building_is_not_targeted` — player barracks at (-20,0,-20) never seen; AI with 10 tanks, `timeOffset` large so ShouldAttack is true; 5 ticks; no tank has `CommandedTarget`; `Intel.Count == 0`.
  - `Seen_building_is_remembered_and_attacked` — same, but a team-1 rifle placed next to the barracks for 1 s then removed; tick; `Intel.Count == 1`; after the next ticks tanks' `CommandedTarget` is the barracks.
  - `Forgets_destroyed_building_after_seeing_spot` — remembered barracks destroyed while unseen: still known; then a team-1 unit at the spot; tick → `Intel.Count == 0`.
  - `Scout_heads_for_unseen_ground` — AI with one drone and nothing known; after 2 ticks the drone is moving and its destination cell was Unseen for team 1.
  - `Defends_base_against_visible_raid` — 3 AI rifles idle at base, a player tank drives to (18,0,18); within 3 ticks rifles have it as `CommandedTarget`.
- [ ] **Step 2: Run** `-Filter "AiFog"` — Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** — Expected: PASS.
- [ ] **Step 5: Commit** `feat: AI scouts, remembers what it saw and attacks only known targets`

### Task 4: Skirmish wiring and smoke test

**Files:**
- Modify: `Assets/Editor/SkirmishSceneBuilder.cs` (add `AiController` for team 1: basePos = `team1Base`, building and unit def arrays), rebuild `Assets/Scenes/Skirmish.unity` with `tools/run-method.ps1 -Method Game.EditorTools.SkirmishSceneBuilder.Build`.
- Test: `Assets/Tests/PlayMode/AiSkirmishTests.cs`

- [ ] **Step 1: Failing test** `Ai_develops_in_skirmish` — load Skirmish scene, timeScale 8, run 150 s game time; team 1 has ≥ 3 buildings besides the HQ, ≥ 1 army unit, and no errors were logged. Also `Ai_present_in_skirmish_scene` — an `AiController` with team 1 exists.
- [ ] **Step 2: Run** — Expected: FAIL (no AiController in scene).
- [ ] **Step 3:** wire the builder, rebuild the scene.
- [ ] **Step 4: Run** full `bash tools/test-all.sh` — Expected: all PASS.
- [ ] **Step 5: Commit** `feat: skirmish opponent runs the AI`
