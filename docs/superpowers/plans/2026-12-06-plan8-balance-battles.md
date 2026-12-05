# Plan 8: Balance by Battle Tests Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Prove with real battles that the unit counters in spec 5.4 hold and that an army of one unit type loses to a mixed army of the same cost; tune the data where they do not.

**Architecture:** A test helper runs a battle between two armies of equal cost in an open arena at high time scale and reports the surviving value per side. Counter tests and the mixed-army test use it. Tuning changes only the data assets (`Assets/Game/Data/**`) and the matching values in `DefaultDataBuilder`, never combat code.

**Tech Stack:** Unity 6000.3, C#, Unity Test Framework, NavMesh.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (2 Goals: "병과 7종이 상성대로 싸워, 한 병과만 뽑아서는 이기기 어렵다"; 5.4 counter table; 5.9 numbers live in data).

## Global Constraints

- Balance numbers live in ScriptableObject assets (spec 5.9). `DefaultDataBuilder` only creates missing assets, so every tuned value is changed in both the asset and the builder, keeping a fresh build identical.
- Equal cost per side: 4200 credits (divisible by every unit cost used: 100, 200, 600, 700, 1000; arty 900 is matched as 4 vs the other side's 3600).
- Each battle runs at time scale 8 for at most 90 s of game time; the side with more surviving cost wins.

## Review Focus

1. A battle that times out with both sides alive must not count as a win for the side that merely survived longer: compare surviving cost, and fail the test when both sides keep over 80 %.
2. Armies start out of range of each other and are ordered to attack-move, so the range advantage (artillery) is part of the result.
3. Air units are included only against units that can or cannot shoot air, as the table says.
4. Tuning must not break an earlier test that relies on a stat (tank kill times in CombatTests, rearm timing, AI economy timing).
5. Drones have no weapon; their counter (artillery) is covered by the strike, not by a gunfight.

---

### Task 1: Battle helper and counter tests

**Files:**
- Create: `Assets/Tests/PlayMode/BattleSim.cs`, `Assets/Tests/PlayMode/BalanceTests.cs`

**Interfaces:**
- `BattleSim.Run(string[] sideA, string[] sideB) -> IEnumerator` and `BattleSim.Result { float SurvivingA, SurvivingB; float CostA, CostB; float Seconds }`: open 80x80 arena with NavMesh, side A in a block around (0,0,-25), side B around (0,0,25), both ordered to move to the other's start (units fire at whatever comes into range); ends when one side has no units or after 90 s.
- `BattleSim.Army(string id, int credits) -> string[]`: as many of `id` as the credits buy.

- [ ] **Step 1: Tests** in `BalanceTests`, one per spec row, strong side first, each asserting `SurvivingA > SurvivingB` and that the loser kept under 80 % of its cost:
  - `Rifles_beat_at_infantry`, `At_infantry_beat_tanks`, `Tanks_beat_rifles`, `Tanks_beat_aa`, `Helis_beat_tanks`, `Aa_beat_helis`, `Rifles_beat_drones_in_the_air` (drones hover over the rifles and are shot), `Artillery_beats_massed_rifles` (rifles start 35 m away, beyond their own range).
- [ ] **Step 2: Run** `-Filter "Balance"` and record each result (surviving cost both sides) in the ledger. Expected: some fail; that is the input for Task 2.
- [ ] **Step 3: Commit** the helper and the tests that pass; failing ones are committed in Task 2 together with the data change that makes them pass.

### Task 2: Tune the data

**Files:**
- Modify: `Assets/Game/Data/DamageTable.asset`, `Assets/Game/Data/Units/*.asset`, `Assets/Game/Data/Weapons/*.asset`, `Assets/Editor/DefaultDataBuilder.cs`

- [ ] **Step 1:** For each failing counter, change the smallest data value that fixes it (damage multiplier first, then cost, then weapon damage). Ledger each change with its before → after.
- [ ] **Step 2: Run** `-Filter "Balance"`. Expected: PASS.
- [ ] **Step 3: Run** `bash tools/test-all.sh`. Expected: all PASS (tests that depend on a changed stat are updated only if they asserted the old number, not the behaviour).
- [ ] **Step 4: Commit** `balance: counters from the spec hold in real battles`

### Task 3: One type alone loses

**Files:**
- Modify: `Assets/Tests/PlayMode/BalanceTests.cs`

- [ ] **Step 1: Test** `Single_type_loses_to_a_mixed_army`: for each of rifle, at_inf, tank: a 4200 army of that type against 4200 of a mix chosen as its counter plus support (vs rifles: 4 tank + 1 at_inf... computed with `BattleSim.Army` per part). The mixed side wins every time.
- [ ] **Step 2: Run** `-Filter "Balance"`. Expected: PASS (tune per Task 2 if not).
- [ ] **Step 3: Commit** `test: a one-type army loses to a mixed army of the same cost`
