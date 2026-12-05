# 계획 4: 헬기 탄약·드론 자폭·전투 다듬기 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 공격헬기가 탄약을 다 쓰면 비행장에 내려앉아 채우고 돌아오게 하고, 드론에 따로 명령하는 자폭 공격을 붙이고, 유닛이 쏘는 쪽을 바라보는 등 전투를 다듬는다.

**Architecture:** 탄약과 특수 무기 수치는 `UnitDef`의 새 필드(`ammo`, `rearmSecondsPerShot`, `special`)로 데이터에 둔다. 헬기의 행동 판단(싸움 → 돌아감 → 내려앉음 → 채움 → 복귀)은 순수 C# `RearmLogic` 상태표로 두고 EditMode로 고정한다. 런타임 `HeliAmmo`가 그 상태표를 돌린다. 자폭은 `DroneStrike` 컴포넌트가 맡고, 폭발은 포탄과 같은 `Projectile.Detonate`를 써서 피해와 연출을 공유한다. 계획 3의 안개 규칙("보이는 적만 쏜다")이 그대로 포병 규칙이 된다.

**Tech Stack:** Unity 6000.3.27f1, URP, AI Navigation, Input System, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (5.3 비행장, 5.4 병과와 상성, 5.8 연출)

**앞 계획:** `docs/superpowers/plans/2026-12-05-plan3-fog-minimap-ui.md` (master `f514691`)

## Global Constraints

- Unity 6000.3.27f1, URP. 테스트: `bash tools/test-all.sh`. 편집기 메서드: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-method.ps1 -Method Game.EditorTools.<Class>.<Method>`.
- 수치는 ScriptableObject 데이터에 둔다. `DefaultDataBuilder.Build()`는 이미 있는 자산을 덮어쓰지 않는다. 새 필드는 기본값일 때만 채운다(계획 2의 `buildSeconds`와 같은 방식).
- 진영 0 = 플레이어, 1 = AI. 같은 API를 쓴다(`CommandController.IssueStrike` 등은 정적이다).
- 연출은 사건 크기에 맞춘다. 자폭은 큰 폭발(Large)과 화면 흔들림, 탄약이 떨어진 헬기는 "Rearming" 글자를 띄운다.
- `git add`에는 경로를 꼭 적는다. `git add -A`를 쓰지 않는다(`My project/`가 있다). 커밋 작성자 주소는 noreply. push 하지 않는다. 사용자의 Unity 에디터를 띄우거나 닫지 않는다.

## Review Focus

1. 비행장이 없거나, 돌아가는 도중 부서짐: 헬기는 그 자리에 떠서 기다리고, 비행장이 생기면 간다. 예외가 나지 않는다. (Task 2 `No_airfield_heli_holds_and_waits`, `Airfield_destroyed_on_the_way_heli_waits`)
2. 헬기 여러 대가 한 비행장에 몰림: 서로 다른 자리에 내려앉아 모두 채운다. (Task 2 `Two_helis_rearm_on_one_airfield`)
3. 자폭 목표가 도착 전에 죽거나 안개 속으로 사라짐: 마지막으로 본 자리에서 터진다. 드론은 반드시 사라진다. (Task 3 `Strike_target_dies_first_explodes_at_last_spot`)
4. 자폭 명령에 드론이 아닌 유닛이 섞임: 드론만 자폭하고 나머지는 그대로 있다. (Task 3 `Strike_ignores_non_drones`)
5. 탄약이 비어 돌아가는 헬기에 플레이어가 이동·공격 명령을 줌: 탄약이 없으면 공격은 무시하고 재보급을 이어 간다. 이동 명령은 따르고, 다음 공격 때 다시 돌아간다. (Task 2 `Empty_heli_ignores_attack_order`)

---

### Task 1: 데이터 (탄약, 특수 무기)

**Files:**
- Modify: `Assets/Game/Core/UnitDef.cs`, `Assets/Editor/DefaultDataBuilder.cs`
- Test: `Assets/Tests/EditMode/AirDataTests.cs`

**Interfaces:**
- Produces: `UnitDef.ammo` (int, 0 = 끝없음), `UnitDef.rearmSecondsPerShot` (float, 기본 0.5), `UnitDef.special` (WeaponDef, 명령으로만 쓰는 무기). 새 무기 자산 `drone_charge`: 피해 220, `DamageType.AntiTank`, 사거리 0, 범위 3, ImpactSize.Large.
- 헬기: ammo 8, rearmSecondsPerShot 0.75. 드론: special = drone_charge.

- [ ] **Step 1: 실패하는 테스트** — `AirDataTests`(AssetDatabase로 실제 자산을 읽는다): `Heli_has_eight_missiles` (ammo 8, rearm 0.75), `Drone_carries_a_charge` (special.id "drone_charge", damage 220, splashRadius 3), `Others_have_unlimited_ammo` (tank.ammo 0, rifle.special null).
- [ ] **Step 2: 실패 확인** — 컴파일 오류.
- [ ] **Step 3: 구현** — 필드를 더하고, `BuildEconomy` 옆에 `BuildAir()`를 둔다. ammo가 0인 heli 자산에만 8을 넣는다. `tools/run-method.ps1 -Method Game.EditorTools.DefaultDataBuilder.Build`로 자산을 갱신한다.
- [ ] **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: ammo and special weapon data`

### Task 2: 헬기 탄약과 비행장 재보급

**Files:**
- Create: `Assets/Game/Core/RearmLogic.cs`, `Assets/Game/Runtime/Units/HeliAmmo.cs`
- Modify: `Assets/Game/Runtime/UnitFactory.cs` (ammo > 0이면 HeliAmmo를 붙임), `Assets/Game/Runtime/Combat/WeaponController.cs` (탄약 없으면 쏘지 않음), `Assets/Game/Runtime/Movement/AirMover.cs` (`SetAltitude(float)`, `ResetAltitude()`), `Assets/Game/Runtime/UI/InfoPanel.cs` ("Ammo n/8"), `Assets/Game/Runtime/Control/CommandController.cs` (IssueAttack/IssueMove가 HeliAmmo에 알림)
- Test: `Assets/Tests/EditMode/RearmLogicTests.cs`, `Assets/Tests/PlayMode/RearmTests.cs`

**Interfaces:**
- Produces: `enum RearmState { Ready, Returning, Landing, Rearming, TakingOff, Waiting }`; `static RearmState RearmLogic.Next(RearmState s, int ammo, int max, bool hasPad, bool atPad, bool landed, bool airborne)`.
  - Ready: ammo == 0 → (hasPad ? Returning : Waiting).
  - Waiting: hasPad → Returning.
  - Returning: !hasPad → Waiting; atPad → Landing.
  - Landing: !hasPad → TakingOff; landed → Rearming.
  - Rearming: !hasPad → TakingOff; ammo == max → TakingOff.
  - TakingOff: airborne → Ready.
- `class HeliAmmo : MonoBehaviour` with `int Ammo`, `int Max`, `RearmState State`, `bool HasAmmo => Ammo > 0`, `void Spend()`, `void OrderedMove(Vector3)` (Ready일 때 돌아올 자리를 바꾼다), `static event Action<Unit> RanDry`.
  - 내려앉는 자리: 가장 가까운 완성된 우리 편 비행장 가운데에서 `slot` 번째 자리(0: 가운데, 1→4: 2.2 떨어진 네 귀퉁이). slot은 그 비행장에 착륙 중이거나 채우는 헬기 수로 정한다.
  - 착륙 높이 1.2, 이륙은 원래 비행 높이. 다 채우면 떠나기 전 자리로 돌아간다.
  - 탄약이 0이 되는 순간 `FloatingText.Spawn("Rearming", …)`.

- [ ] **Step 1: 실패하는 테스트**
  - EditMode `RearmLogicTests`: 위 전이마다 한 줄씩 `Assert.AreEqual` (Ready→Returning, Ready→Waiting, Waiting→Returning, Returning→Waiting, Returning→Landing, Landing→Rearming, Landing→TakingOff, Rearming→TakingOff(가득), Rearming 유지(덜 참), TakingOff→Ready).
  - PlayMode `RearmTests` (TestArena, Builder.MapBounds, 우리 비행장 (−20,0,−20), 적 tank 여러 대):
    - `Heli_fires_eight_then_returns_and_rearms`: heli를 적 tank 무리 옆에 둔다. 8발을 쏜 뒤 더 쏘지 않고, 40초 안에 Rearming을 거쳐 Ammo 8로 Ready가 되며, 떠났던 자리 3 이내로 돌아온다.
    - `No_airfield_heli_holds_and_waits`: 비행장 없이 Ammo를 0으로 만들면 Waiting. 3초 동안 1 이상 움직이지 않는다. 비행장을 지으면 Returning.
    - `Airfield_destroyed_on_the_way_heli_waits`: Returning 중 비행장을 부수면 Waiting, 오류 로그 없음.
    - `Two_helis_rearm_on_one_airfield`: 둘 다 Ammo 0 → 40초 안에 둘 다 Ammo 8. 착륙 중 두 헬기 거리는 1.5 이상.
    - `Empty_heli_ignores_attack_order`: Returning 중 `IssueAttack` → State가 Returning 그대로, CommandedTarget null.
    - `Info_panel_shows_ammo`: heli 하나를 고르면 `Describe()`에 "Ammo 8/8".
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — WeaponController는 `HeliAmmo` 캐시가 있으면 `HasAmmo`일 때만 쏘고, Fired 직후 `Spend()`. `SetCommandedTarget`은 탄약이 없으면 무시. HeliAmmo는 Update에서 상태를 돌리고, Returning/Landing/TakingOff 동안 `AirMover.MoveTo`와 `SetAltitude`를 쓴다.
- [ ] **Step 4: 통과 확인** — 전부 통과.
- [ ] **Step 5: 커밋** — `feat: helicopter ammo and airfield rearming`

### Task 3: 드론 자폭

**Files:**
- Create: `Assets/Game/Runtime/Units/DroneStrike.cs`
- Modify: `Assets/Game/Runtime/Combat/Projectile.cs` (`public static void Detonate(WeaponDef w, int team, Vector3 at, Unit target)`; 기존 Hit를 이 이름으로 공개), `Assets/Game/Runtime/UnitFactory.cs` (special이 있으면 DroneStrike), `Assets/Game/Runtime/Control/CommandController.cs` (`StrikeKey = Key.X`, 자폭 겨냥 모드, `static int IssueStrike(IReadOnlyList<Unit> units, Unit target, Vector3 point)` → 자폭을 시작한 드론 수), `Assets/Game/Runtime/UI/InputGate.cs` (`TargetingActive`가 BlocksWorld에 들어감), `Assets/Game/Runtime/UI/InfoPanel.cs` (드론을 고르면 "X: strike")
- Test: `Assets/Tests/PlayMode/DroneStrikeTests.cs`

**Interfaces:**
- Produces: `class DroneStrike : MonoBehaviour` with `bool Active`, `void Begin(Unit target, Vector3 point)`, `const float SpeedFactor = 1.6f`, `const float TriggerDistance = 1.5f`. 목표가 있으면 그 유닛을 따라가고(안 보이거나 죽으면 마지막 자리로), 닿으면 `Projectile.Detonate(special, team, 땅 위 자리, target)` 뒤 드론을 죽인다. 비행 중에는 고도를 2까지 낮춘다.
- 겨냥 모드: 드론이 골라진 상태에서 X → `InputGate.TargetingActive = true`, 왼쪽 클릭 → 맞은 적(보이는 것만) 또는 땅 자리로 `IssueStrike`, 오른쪽 클릭/Esc → 취소. 누를 때 `UiSound` Click, 실패(드론 없음)는 Deny.

- [ ] **Step 1: 실패하는 테스트**
  - `Strike_kills_artillery_and_drone_is_gone`: 우리 drone, 적 arty 15 떨어짐. `IssueStrike([drone], arty, arty 자리)` → 1. 10초 안에 arty 죽음, drone 없어짐.
  - `Strike_target_dies_first_explodes_at_last_spot`: 목표 tank를 출발 직후 `Health.TakeDamage(9999)` → 드론은 그 자리에서 터진다(`Projectile.Impact` 지점이 tank가 있던 자리 2 이내), 드론 없어짐.
  - `Strike_on_ground_point`: 목표 없이 땅 자리 → 그 자리 2 이내에서 Impact.
  - `Strike_ignores_non_drones`: [drone, tank] → 반환 1, tank의 위치와 상태 그대로.
  - `Drone_does_not_shoot_on_its_own`: 적 옆에 둔 drone이 5초 동안 Impact를 내지 않는다.
  - `Strike_mode_blocks_world_clicks`: `CommandController.BeginStrikeTargeting()`(키 처리에서 뺀 공개 메서드) 뒤 `InputGate.TargetingActive` 참, `CancelStrikeTargeting()` 뒤 거짓.
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현**
- [ ] **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: drone strike order`

### Task 4: 전투 다듬기 (바라보기, 포병 최소 사거리, 공격 표시)

**Files:**
- Modify: `Assets/Game/Runtime/Combat/WeaponController.cs`, `Assets/Game/Runtime/Control/CommandController.cs`
- Test: `Assets/Tests/PlayMode/CombatPolishTests.cs`

**Interfaces:**
- WeaponController: 서 있을 때 현재 목표 쪽으로 몸을 돌린다(초당 360도, 수평만). 지상 유닛이 움직이는 동안에는 NavMeshAgent에 맡긴다.
- ChaseCommanded: 명령받은 목표가 최소 사거리 안이면 사거리 0.8 자리로 물러난다.
- `CommandController.IssueAttack`은 그 목표를 칠 수 있는 유닛이 하나도 없으면 공격 표시(빨강)를 띄우지 않고 이동 명령으로 바꾼다. 판단 함수 `static bool AnyCanHit(IReadOnlyList<Unit> units, Unit target)`.

- [ ] **Step 1: 실패하는 테스트**
  - `Idle_tank_turns_to_face_target`: 서 있는 tank 옆(90도)에 적 rifle → 2초 뒤 tank.forward와 목표 방향의 각도 15도 이하.
  - `Artillery_backs_off_from_close_target`: arty에서 5 떨어진 적에 공격 명령 → 10초 안에 거리가 최소 사거리 8 이상, 그 뒤 한 발 이상 쏜다(목표가 보이도록 우리 rifle 하나를 곁에 둔다).
  - `Attack_with_no_capable_unit_becomes_move`: tank만 고르고 적 heli를 목표로 `AnyCanHit` → 거짓, rifle을 더하면 참.
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현**
- [ ] **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: face targets, artillery backs off, no attack marker without a capable unit`
