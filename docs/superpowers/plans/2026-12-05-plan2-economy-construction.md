# 계획 2: 경제·건설·생산 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 광물을 캐서 돈을 벌고, 전력을 관리하며, 건물을 땅에 놓아 솟아오르게 짓고, 건물에서 유닛을 뽑을 수 있게 한다.

**Architecture:** 건물은 `UnitDef`를 물려받은 `BuildingDef`로 정의하고, 런타임에는 `Unit` 컴포넌트를 그대로 써서 체력·목표·연출을 계획 1의 코드와 공유한다. 돈·전력·건설 진행·생산 대기열·수확 판단은 순수 C# 클래스(`Wallet`, `PowerGrid`, `BuildProgress`, `ProductionQueue`, `HarvesterLogic`, `PlacementRules`)로 두고 EditMode 테스트로 고정한다. 진영별 상태는 `TeamState`가 모은다. 건물은 `NavMeshObstacle`(carve)로 길을 막는다. UI는 이번에 기능만 되는 IMGUI 사이드바로 만들고, 모양은 계획 3에서 다듬는다.

**Tech Stack:** Unity 6000.3.27f1, URP, AI Navigation, Input System, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (5.1 흐름, 5.2 경제, 5.3 건물, 5.7 화면, 5.8 연출)

**앞 계획:** `docs/superpowers/plans/2026-12-05-plan1-combat-foundation.md` (master `5ccfa82`)

## Global Constraints

- Unity 6000.3.27f1, URP. 테스트: `bash tools/test-all.sh` (EditMode 다음 PlayMode, 실패 시 종료 코드 1). 편집기 메서드: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-method.ps1 -Method Game.EditorTools.<Class>.<Method>`.
- 수치는 ScriptableObject 데이터에 둔다. `DefaultDataBuilder.Build()`는 이미 있는 자산을 덮어쓰지 않는다. 새 자산만 더한다.
- 그림은 단순 도형에 진영 색. 건물은 상자.
- 진영 번호 0 = 플레이어, 1 = AI. 두 진영은 같은 규칙과 같은 코드 경로를 쓴다(계획 5의 AI가 같은 API를 부른다).
- 연출은 사건 크기에 맞춘다. 버튼은 누른 것이 바로 보이게 하고, 돈이 오를 때는 숫자가 떠올라 위 돈 칸으로 반영되는 것이 보이게 한다.
- `git add`에는 경로를 꼭 적는다(`Assets docs tools Packages ProjectSettings .gitignore`). 저장소 루트에 사용자가 만든 `My project/` 폴더가 있으므로 `git add -A`를 쓰지 않는다.
- 커밋 작성자 주소는 `13573570+destory1984@users.noreply.github.com`. push 하지 않는다.
- 사용자가 열어 둔 Unity 에디터를 띄우거나 닫지 않는다.

## Review Focus

1. 돈이 건설 도중에 떨어짐: 공사는 멈추고, 돈이 들어오면 이어진다. 돈이 음수가 되면 안 된다. (Task 5 `Construction_pauses_when_broke_and_resumes`)
2. 공사 중 건물이 부서짐: 공사판이 사라지고 본부의 공사 슬롯이 다시 비어야 한다. 쓴 돈은 돌려받지 않는다. (Task 5 `Destroyed_site_frees_hq_slot`)
3. 생산 중인 건물이 부서짐: 대기열이 사라지고 예외가 나지 않는다. 대기열 취소 시에는 낸 돈을 돌려준다. (Task 6 `Cancel_refunds_paid_amount`, `Producer_destroyed_mid_build_no_exception`)
4. 정제소가 부서져 돌아갈 곳이 없는 수확 트럭: 다른 정제소로 가거나, 없으면 짐을 든 채 멈춰 기다린다. 길 위에서 떨지 않는다. (Task 7 `Harvester_waits_when_no_refinery`)
5. 놓을 수 없는 자리(유닛·바위·다른 건물과 겹침, 기지에서 너무 멂, 맵 밖): 놓기가 거부되고 돈이 빠지지 않는다. (Task 4 `Rejects_overlap_and_far_placement`, Task 9 `Invalid_placement_spends_nothing`)

---

## 파일 짜임

```
Assets/Game/Core/
  BuildingDef.cs        UnitDef 상속: power, buildSeconds, produces[], requires[], kind, exitOffset
  HarvesterDef.cs       UnitDef 상속: capacity, mineRate, unloadSeconds
  DeployableDef.cs      UnitDef 상속: deploysTo (BuildingDef)
  Wallet.cs             진영 돈
  PowerGrid.cs          전력 합계, 저전력 판정, 생산 속도 배율
  BuildProgress.cs      시간에 따라 돈을 조금씩 내며 진행 (건설·생산 공용)
  ProductionQueue.cs    생산 대기열 (최대 5)
  PlacementRules.cs     놓기 규칙 (기지 반경, 겹침, 맵 경계)
  HarvesterLogic.cs     수확 트럭 상태 판단
  Health.cs             (수정) 시작 체력, Restore()
Assets/Game/Runtime/
  Economy/TeamState.cs        진영별 Wallet, PowerGrid, 건물 목록, 본부 수
  Economy/MineralField.cs     광물 덩이 (양, 다시 자람)
  Economy/Harvester.cs        HarvesterLogic 실행
  Buildings/Building.cs       건물 껍데기 (전력 등록, 공사 상태, 저전력 시 무기 끔)
  Buildings/BuildingFactory.cs
  Buildings/ConstructionSite.cs  솟아오르는 공사
  Buildings/Producer.cs       ProductionQueue 실행, 나오는 곳, 집결지
  Buildings/Builder.cs        진영의 건설 진입점 (CanPlace, Place) — UI와 AI가 함께 쓴다
  Units/Deployer.cs           이동 본부 차량 펼치기
  UI/Sidebar.cs               IMGUI 사이드바 (돈, 전력, 건물·유닛 버튼, 대기열)
  UI/PlacementGhost.cs        놓을 자리 미리보기 (초록/빨강)
  UI/FloatingText.cs          떠오르는 숫자
Assets/Editor/
  DefaultDataBuilder.cs (수정), SkirmishSceneBuilder.cs (새 씬)
Assets/Game/Scenes/Skirmish.unity
```

## 초기 수치 (DefaultDataBuilder가 더하는 값)

건물 (방어 종류는 모두 Building, 모양은 Box)

| id | 이름 | 값 | 체력 | 전력 | 짓는 초 | 크기 (x,y,z) | 시야 | 선행 건물 | 뽑는 것 |
|---|---|---|---|---|---|---|---|---|---|
| hq | 본부 | 3000 | 2000 | +20 | 0 (차량으로만) | 6,3,6 | 12 | 없음 | 없음 |
| power | 발전소 | 300 | 600 | +100 | 8 | 4,3,4 | 6 | hq | 없음 |
| refinery | 정제소 | 1500 | 1000 | -30 | 15 | 6,2.5,5 | 6 | power | 없음 (지으면 수확 트럭 1대) |
| barracks | 병영 | 400 | 700 | -20 | 10 | 4,2.5,4 | 6 | power | rifle, at_inf |
| factory | 군수공장 | 1500 | 1200 | -40 | 18 | 7,3,6 | 6 | refinery | tank, aa, arty, harvester, mcv |
| airfield | 비행장 | 1200 | 800 | -40 | 15 | 6,1,6 | 6 | factory | heli, drone |
| tower | 방어탑 | 600 | 900 | -25 | 10 | 2,4,2 | 11 | barracks | 없음 (무기 tower_gun) |

- tower_gun: 피해 40, Cannon, 사거리 11, 재장전 1.2, 땅만, 탄속 40, Medium.
- 새 유닛: harvester(값 800, 체력 500, LightVehicle, 속도 4, 시야 7, Box 2,1.2,3, 짐 200, 캐는 속도 25/초, 부리는 시간 1초), mcv(값 2500, 체력 800, HeavyVehicle, 속도 3, 시야 8, Box 2.4,1.6,3.6, 펼치면 hq).
- 유닛 생산 시간(초): rifle 4, at_inf 6, tank 12, aa 10, arty 15, heli 15, drone 8, harvester 12, mcv 20. `UnitDef`에 `buildSeconds` 필드를 더한다.
- 광물 덩이 1개: 최대 600, 다시 자람 0.5/초. 밭 하나 = 덩이 8개.
- 시작 돈 2500. 기지 반경(새 건물을 놓을 수 있는 거리): 내 건물 테두리에서 10.
- 저전력(쓰는 전력 > 내는 전력)일 때 생산·건설 속도 0.5배, 방어탑 꺼짐.

---

### Task 1: 건물·수확·차량 데이터

**Files:**
- Create: `Assets/Game/Core/BuildingDef.cs`, `HarvesterDef.cs`, `DeployableDef.cs`
- Modify: `Assets/Game/Core/UnitDef.cs` (`public float buildSeconds = 5f;`), `Assets/Editor/DefaultDataBuilder.cs`
- Test: `Assets/Tests/EditMode/BuildingDataTests.cs`

**Interfaces:**
- Produces:
  - `enum BuildingKind { Generic, HQ, Refinery, Producer, Defense }` (Enums.cs에 더함)
  - `class BuildingDef : UnitDef { int power; BuildingKind kind; UnitDef[] produces; BuildingDef[] requires; Vector3 exitOffset; HarvesterDef freeUnit /*정제소의 트럭*/; }` — 생성 시 `armor = Building`, `shape = Box`.
  - `class HarvesterDef : UnitDef { int capacity = 200; float mineRate = 25f; float unloadSeconds = 1f; }`
  - `class DeployableDef : UnitDef { BuildingDef deploysTo; }`
  - 자산 경로: `Assets/Game/Data/Buildings/<id>.asset`, 유닛은 기존 `Units/` 폴더. `DefaultDataBuilder.BuildingsDir` 상수.
  - 기존 유닛 자산에 `buildSeconds`를 채우는 것은 덮어쓰기 금지 규칙의 예외로, `buildSeconds`가 기본값(5)일 때만 표의 값으로 바꾼다.

- [ ] **Step 1: 테스트 쓰기** (실제 자산을 읽는다)
```csharp
[Test] public void Every_building_except_hq_requires_something()
[Test] public void Requirement_chain_has_no_cycles()          // 깊이 우선 탐색, 방문 중 재방문 없음
[Test] public void Starting_base_has_power_for_first_three()  // hq + power 의 전력 >= refinery + barracks + tower 소비 (120 >= 75)
[Test] public void Each_combat_unit_is_produced_somewhere()   // rifle, at_inf, tank, aa, arty, heli, drone, harvester, mcv 모두 어떤 produces[]에 있음
[Test] public void Refinery_grants_a_harvester()               // refinery.freeUnit.id == "harvester"
[Test] public void Mcv_deploys_to_hq()
[Test] public void Unit_build_times_match_table()              // rifle 4, tank 12, mcv 20
```
- [ ] **Step 2: 실패 확인** — `bash tools/test-all.sh` → 컴파일 오류
- [ ] **Step 3: 데이터 클래스와 DefaultDataBuilder 구현, `run-method ... DefaultDataBuilder.Build` 실행**
- [ ] **Step 4: 통과 확인** — `bash tools/test-all.sh`
- [ ] **Step 5: 커밋** — `feat: building, harvester and mcv data`

---

### Task 2: 진영 돈과 전력, 체력 보강

**Files:**
- Create: `Assets/Game/Core/Wallet.cs`, `PowerGrid.cs`, `Assets/Game/Runtime/Economy/TeamState.cs`
- Modify: `Assets/Game/Core/Health.cs`
- Test: `Assets/Tests/EditMode/EconomyTests.cs`

**Interfaces:**
- Produces:
  - `class Wallet { int Credits; event Action<int> Changed /*증감량*/; void Add(int amount); bool TrySpend(int amount); int SpendUpTo(int amount) /*있는 만큼만 내고 낸 양을 돌려줌*/; }` — 음수 입력은 무시, Credits는 0 미만이 되지 않는다.
  - `class PowerGrid { int Produced; int Consumed; bool IsLow => Consumed > Produced; float SpeedFactor => IsLow ? 0.5f : 1f; void Add(int power) /*양수 생산, 음수 소비*/; void Remove(int power); event Action Changed; }`
  - `class TeamState { static TeamState Get(int team); static void ResetAll(); Wallet Wallet; PowerGrid Power; IReadOnlyList<Building> Buildings; int HqCount; bool Has(BuildingDef def); }` — `SubsystemRegistration`에서 ResetAll. 시작 돈은 씬이 넣는다.
  - `Health(float max, float start)`, `void Restore(float amount)` — 죽은 뒤에는 무시, Max를 넘지 않음, `Restored` 이벤트 없음(체력 막대는 매 프레임 Fraction을 읽는다).

- [ ] **Step 1: 테스트 쓰기**
```csharp
[Test] public void Spend_fails_without_enough_credits_and_keeps_balance()
[Test] public void SpendUpTo_pays_only_what_exists()      // 30 있음, SpendUpTo(50) → 30, Credits 0
[Test] public void Negative_amounts_ignored()
[Test] public void Power_low_when_consumption_exceeds()   // +100, -120 → IsLow, SpeedFactor 0.5
[Test] public void Removing_plant_drops_power()
[Test] public void Health_starts_partial_and_restores_to_max() // (100, 10), Restore(200) → 100
[Test] public void Restore_ignored_after_death()
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: team wallet, power grid, partial health`

---

### Task 3: 건물 껍데기

**Files:**
- Create: `Assets/Game/Runtime/Buildings/Building.cs`, `BuildingFactory.cs`
- Modify: `Assets/Game/Runtime/Unit.cs` (`public bool IsBuilding => Def is BuildingDef;`, `Init(def, team, startHp)` 오버로드)
- Test: `Assets/Tests/PlayMode/BuildingTests.cs`

**Interfaces:**
- Consumes: `TeamState`, `PowerGrid`, `Health(max,start)` (Task 2), `UnitFactory` 연출 부착 방식 (계획 1)
- Produces:
  - `static class BuildingFactory { Building Spawn(BuildingDef def, int team, Vector3 pos, bool underConstruction); }` — Unit + Building + `NavMeshObstacle`(Box, carve, 크기 = def.size) + HitFlash + HealthBar. 방어탑이면 WeaponController + MuzzleFlash. 공사 중이면 체력 `max * 0.05`로 시작.
  - `class Building : MonoBehaviour { Unit Unit; BuildingDef Def; bool IsComplete; event Action<Building> Completed; void Complete(); }` — `Complete()` 때 TeamState에 전력 등록(+/-), 정제소면 `freeUnit`을 `exitOffset` 자리에 스폰. 죽거나 파괴되면 등록한 전력을 빼고 TeamState 목록에서 뺀다. 저전력이면 방어탑의 `WeaponController.enabled = false`.
  - `TeamState.Buildings`에는 공사 중인 건물도 들어간다(기지 반경 계산용). `Has(def)`는 완성된 것만 센다.

- [ ] **Step 1: 테스트 쓰기**
```csharp
[UnityTest] public IEnumerator Complete_building_adds_power()            // power 완성 → Produced +100
[UnityTest] public IEnumerator Destroyed_plant_removes_power()
[UnityTest] public IEnumerator Building_is_targetable_and_takes_damage()  // 적 전차가 쏘아 체력 감소
[UnityTest] public IEnumerator Building_blocks_ground_path()               // 통로를 막은 건물: 유닛이 돌아감 (건물 상자 안으로 들어가지 않음)
[UnityTest] public IEnumerator Tower_goes_dark_on_low_power()               // 소비만 있는 상태에서 tower: WeaponController.enabled == false
[UnityTest] public IEnumerator Refinery_spawns_harvester_on_complete()
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: building entities with power and path blocking`

---

### Task 4: 놓기 규칙

**Files:**
- Create: `Assets/Game/Core/PlacementRules.cs`
- Test: `Assets/Tests/EditMode/PlacementRulesTests.cs`

**Interfaces:**
- Produces:
  - `struct Footprint { Vector2 Center; Vector2 Size; Rect ToRect(); }` (x,z 평면)
  - `enum PlacementResult { Ok, OutOfMap, TooFar, Overlap, Blocked, NoHq, Busy, MissingRequirement, NoMoney }`
  - `static class PlacementRules { const float BuildRadius = 10f; PlacementResult Check(Footprint f, Rect map, IReadOnlyList<Footprint> ownBuildings, IReadOnlyList<Footprint> allBuildings); }` — 맵 밖 → OutOfMap, 모든 건물과 0.5 이상 떨어지지 않으면 Overlap, 내 건물 테두리 중 하나와의 거리 ≤ BuildRadius가 아니면 TooFar. 유닛·바위 같은 물리 장애물 판정(Blocked)과 본부·슬롯·선행·돈 판정은 Task 5의 `Builder`가 한다.

- [ ] **Step 1: 테스트 쓰기**
```csharp
[Test] public void Ok_next_to_own_building()
[Test] public void Rejects_overlap_and_far_placement()   // 겹침 → Overlap, 30 떨어짐 → TooFar
[Test] public void Rejects_outside_map()
[Test] public void Gap_under_half_unit_counts_as_overlap()
[Test] public void Distance_measured_from_edges_not_centers() // 큰 본부(6x6) 테두리에서 9 떨어진 곳 → Ok
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: building placement rules`

---

### Task 5: 땅에 놓아 솟아오르는 건설

**Files:**
- Create: `Assets/Game/Core/BuildProgress.cs`, `Assets/Game/Runtime/Buildings/ConstructionSite.cs`, `Builder.cs`
- Test: `Assets/Tests/EditMode/BuildProgressTests.cs`, `Assets/Tests/PlayMode/ConstructionTests.cs`

**Interfaces:**
- Consumes: `Wallet`, `PowerGrid.SpeedFactor`, `TeamState` (Task 2), `BuildingFactory`, `Building.Complete` (Task 3), `PlacementRules` (Task 4)
- Produces:
  - `class BuildProgress { BuildProgress(int cost, float seconds); float Fraction; int Paid; bool Done; void Tick(float dt, float speedFactor, Wallet wallet); }` — 한 틱에 `cost * dt * speed / seconds`만큼 낼 몫을 계산하고, 정수 단위로 `SpendUpTo`로 내며, 낸 만큼만 진행한다. 소수점 몫은 다음 틱으로 넘긴다. `seconds <= 0`이면 첫 틱에 끝난다(돈 0일 때).
  - `class ConstructionSite : MonoBehaviour { BuildProgress Progress; }` — 매 프레임 Tick. 진행률만큼 `Health.Restore`하여 체력이 지어진 만큼 차오른다. 모습은 땅 밑에서 올라온다: Visual의 y 위치를 `-(1 - Fraction) * size.y`로. 끝나면 `Building.Complete()` 후 자신을 지운다.
  - `static class Builder { PlacementResult CanPlace(int team, BuildingDef def, Vector3 pos); bool TryPlace(int team, BuildingDef def, Vector3 pos, out Building site); bool HasActiveSite(int team); }` — 검사 순서: 본부 없음(NoHq), 공사판이 이미 본부 수만큼 있음(Busy), 선행 건물 없음(MissingRequirement), PlacementRules, `Physics.OverlapBox`로 유닛·바위와 겹침(Blocked, 땅 바닥은 제외). 놓을 때는 돈을 바로 빼지 않는다(짓는 동안 조금씩 낸다).

- [ ] **Step 1: 테스트 쓰기**
```csharp
// BuildProgressTests
[Test] public void Pays_gradually_and_finishes()            // cost 300, 8초, 지갑 1000: 4초 뒤 Paid 150 ±1, 8초 뒤 Done, Paid 300
[Test] public void Construction_pauses_when_broke_and_resumes() // 지갑 50: 진행 멈춤(Fraction ≈ 50/300), Credits 0, Add(1000) 후 끝남
[Test] public void Low_power_halves_speed()                  // speed 0.5: 8초 뒤 Fraction ≈ 0.5
[Test] public void Never_pays_more_than_cost()               // 큰 dt 여러 번 → Paid == cost
// ConstructionTests (PlayMode, TestArena + 본부 하나)
[UnityTest] public IEnumerator Placed_building_rises_and_completes()   // power: Visual y가 처음 < 0, 끝나면 ≈ 0, Building.IsComplete
[UnityTest] public IEnumerator Second_site_rejected_while_first_builds() // Busy
[UnityTest] public IEnumerator No_hq_means_no_building()               // NoHq
[UnityTest] public IEnumerator Destroyed_site_frees_hq_slot()          // 공사판 파괴 → HasActiveSite false, 다시 놓기 Ok
[UnityTest] public IEnumerator Site_health_grows_with_progress()
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: place-then-rise construction paid over time`

---

### Task 6: 생산 대기열

**Files:**
- Create: `Assets/Game/Core/ProductionQueue.cs`, `Assets/Game/Runtime/Buildings/Producer.cs`
- Test: `Assets/Tests/EditMode/ProductionQueueTests.cs`, `Assets/Tests/PlayMode/ProducerTests.cs`

**Interfaces:**
- Consumes: `BuildProgress` (Task 5), `Wallet`, `PowerGrid` (Task 2), `Building` (Task 3), `UnitFactory`, `CommandController.IssueMove` (계획 1)
- Produces:
  - `class ProductionQueue { const int MaxItems = 5; IReadOnlyList<UnitDef> Items; float CurrentFraction; bool Enqueue(UnitDef u); bool CancelLast(Wallet refundTo); void Tick(float dt, float speed, Wallet wallet); event Action<UnitDef> Completed; }` — 맨 앞 것만 BuildProgress로 진행. 취소하면 그 항목에 낸 돈을 돌려준다.
  - `class Producer : MonoBehaviour { ProductionQueue Queue; Vector3 RallyPoint; bool CanProduce(UnitDef u); bool Enqueue(UnitDef u); }` — 건물이 완성된 뒤에만 Tick. 완성되면 `exitOffset` 자리에 스폰하고 집결지로 이동시킨다(집결지 기본값 = 나오는 자리 앞 4). 하늘 유닛도 같은 자리에서 뜬다.
  - `Builder`와 짝을 이루는 정적 진입점: `static class Production { bool TryQueue(int team, UnitDef u); }` — 그 유닛을 뽑을 수 있는 완성된 내 건물 중 대기열이 가장 짧은 곳에 넣는다.

- [ ] **Step 1: 테스트 쓰기**
```csharp
[Test] public void Builds_front_item_then_next()             // rifle 2개, 지갑 충분: 4초 뒤 Completed 1번, 8초 뒤 2번
[Test] public void Queue_caps_at_five()
[Test] public void Cancel_refunds_paid_amount()              // rifle(100) 2초 진행 후 취소 → 지갑 원래대로
[Test] public void Broke_queue_waits()
[UnityTest] public IEnumerator Barracks_produces_rifle_at_exit_and_moves_to_rally()
[UnityTest] public IEnumerator Production_TryQueue_picks_shortest_queue()
[UnityTest] public IEnumerator Producer_destroyed_mid_build_no_exception()
[UnityTest] public IEnumerator Incomplete_building_does_not_produce()
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: production queues with gradual payment`

---

### Task 7: 광물과 수확 트럭

**Files:**
- Create: `Assets/Game/Core/HarvesterLogic.cs`, `Assets/Game/Runtime/Economy/MineralField.cs`, `Harvester.cs`
- Modify: `Assets/Game/Runtime/UnitFactory.cs` (HarvesterDef면 Harvester 부착), `CommandController` (우클릭 대상이 광물이면 수확 명령)
- Test: `Assets/Tests/EditMode/HarvesterLogicTests.cs`, `Assets/Tests/PlayMode/HarvestTests.cs`

**Interfaces:**
- Consumes: `TeamState`, `Wallet` (Task 2), `Building` (Task 3), `HarvesterDef` (Task 1), `IMover` (계획 1)
- Produces:
  - `class MineralField : MonoBehaviour { static IReadOnlyList<MineralField> All; float Amount; float Max = 600; float RegrowPerSecond = 0.5f; float Take(float want); }` — 덩이 하나. 모습은 낮은 청록 원기둥, 양에 따라 높이가 줄어든다. 0이면 콜라이더는 남기되 `Amount == 0`으로 수확 대상에서 빠진다.
  - `enum HarvestState { Idle, ToField, Mining, ToRefinery, Unloading, Waiting }`
  - `static class HarvesterLogic { HarvestState Next(HarvestState s, float load, int capacity, bool hasField, bool atField, bool hasRefinery, bool atRefinery, bool unloadDone); }` — 짐이 다 차면 정제소로, 정제소가 없으면 Waiting, 밭이 없고 짐이 있으면 정제소로, 밭도 짐도 없으면 Idle.
  - `class Harvester : MonoBehaviour { HarvestState State; float Load; void OrderHarvest(MineralField f); }` — 가장 가까운 남은 덩이, 가장 가까운 완성된 내 정제소. 부릴 때 `Wallet.Add(Load)`와 `Delivered(int)` 정적 이벤트(떠오르는 숫자용). 우클릭 이동 명령을 받으면 수확을 멈추고(Idle), 광물 우클릭이면 다시 수확.

- [ ] **Step 1: 테스트 쓰기**
```csharp
[Test] public void Full_load_goes_to_refinery()
[Test] public void No_refinery_waits_with_load()
[Test] public void Empty_fields_with_load_returns_to_refinery()
[Test] public void Nothing_to_do_is_idle()
[UnityTest] public IEnumerator Harvester_delivers_credits()              // 정제소 + 밭 15 떨어짐: 40초(timeScale 3) 안에 Credits 200 이상 증가
[UnityTest] public IEnumerator Depleted_patch_moves_to_next()
[UnityTest] public IEnumerator Field_regrows_slowly()                    // Amount 0 → 10초 뒤 ≈ 5
[UnityTest] public IEnumerator Harvester_waits_when_no_refinery()        // 정제소 파괴 → State Waiting, IsMoving false
[UnityTest] public IEnumerator Move_order_stops_harvesting()
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: mineral fields and harvester loop`

---

### Task 8: 이동 본부 차량 펼치기

**Files:**
- Create: `Assets/Game/Runtime/Units/Deployer.cs`
- Modify: `UnitFactory.cs` (DeployableDef면 Deployer 부착), `SelectionController` 또는 새 키 처리 (고른 차량에 `D` 키 = 펼치기)
- Test: `Assets/Tests/PlayMode/DeployTests.cs`

**Interfaces:**
- Consumes: `Builder`/`PlacementRules` (Task 4, 5), `BuildingFactory` (Task 3)
- Produces: `class Deployer : MonoBehaviour { PlacementResult TryDeploy(); }` — 차량 자리에 `deploysTo` 본부를 **완성 상태로** 세우고 차량을 지운다. 검사는 맵 경계, 다른 건물과 겹침, 물리 장애물(자기 자신 제외)만 한다. 기지 반경 검사는 하지 않는다(새 기지를 세우는 차량이므로). 실패하면 차량이 남고 결과를 돌려준다.

- [ ] **Step 1: 테스트 쓰기**
```csharp
[UnityTest] public IEnumerator Mcv_deploys_into_complete_hq()     // HqCount +1, 차량 사라짐, 본부 IsComplete
[UnityTest] public IEnumerator Deploy_refused_on_top_of_building() // Overlap, 차량 남음
[UnityTest] public IEnumerator Hq_lost_then_mcv_restores_building() // 본부 파괴 → CanPlace NoHq → 펼치기 → CanPlace Ok
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: mcv deploys into hq`

---

### Task 9: 사이드바, 놓기 미리보기, 한 판 씬

**Files:**
- Create: `Assets/Game/Runtime/UI/Sidebar.cs`, `PlacementGhost.cs`, `FloatingText.cs`, `Assets/Editor/SkirmishSceneBuilder.cs`, `Assets/Game/Runtime/Sandbox/SkirmishSetup.cs`
- Create: `Assets/Game/Scenes/Skirmish.unity`
- Test: `Assets/Tests/PlayMode/SkirmishTests.cs`

**Interfaces:**
- Consumes: 위 모든 Task
- Produces:
  - `class Sidebar : MonoBehaviour` — IMGUI, 화면 오른쪽 220px. 위: 돈(바뀔 때 0.4초에 걸쳐 숫자가 굴러 오름), 전력 막대(초록, 저전력이면 빨강). 탭 4개(건물/보병/차량/항공). 건물 버튼: 놓을 수 없으면 흐리게, 누르면 눌린 색 0.1초 + 놓기 모드. 유닛 버튼: 누르면 `Production.TryQueue`, 버튼에 대기 수와 진행 막대. 오른쪽 클릭은 마지막 항목 취소(돈 돌려받음). 공사 중이면 진행률을 건물 탭에 표시.
  - `class PlacementGhost : MonoBehaviour` — 놓기 모드에서 마우스 아래 반투명 상자, `Builder.CanPlace`가 Ok면 초록, 아니면 빨강과 까닭 글자. 왼쪽 클릭 = TryPlace, 오른쪽 클릭·Esc = 취소. 놓기 모드 중에는 SelectionController와 CommandController의 클릭을 막는다(`InputGate.PlacementActive` 정적 플래그).
  - `class FloatingText` — `Harvester.Delivered`마다 정제소 위에 `+200` 노란 글자가 떠올라 1초 뒤 사라진다. 같은 순간 사이드바 돈 칸이 노랗게 0.3초 번쩍인다.
  - `SkirmishSceneBuilder.Build()` → `Skirmish.unity`: 200×200 맵, 가운데 능선(계획 1 시험 전장과 같은 모양), 양쪽 기지 근처 광물 밭 2개씩과 가운데 밭 1개. `SkirmishSetup`: 두 진영 각각 본부(완성) + 수확 트럭 1대 + 돈 2500. 카메라는 플레이어 본부. Build Settings 첫 씬을 Skirmish로, Sandbox는 둘째로.

- [ ] **Step 1: 테스트 쓰기**
```csharp
[UnityTest] public IEnumerator Skirmish_starts_with_hq_truck_and_money()  // 진영마다 HqCount 1, 트럭 1, Credits 2500
[UnityTest] public IEnumerator Scripted_opening_produces_a_rifle()
    // timeScale 4: Builder로 power → refinery → barracks 차례로 놓고(본부 옆 자리 찾기 도우미), Production.TryQueue(rifle)
    // 240 게임초 안에 진영 0 rifle 1기 이상 존재, 수확으로 돈이 한 번 이상 늘어남
[UnityTest] public IEnumerator Invalid_placement_spends_nothing()         // 바위 위에 TryPlace → false, Credits 그대로
[UnityTest] public IEnumerator Captures_base_screenshot()                 // 위 오프닝 뒤 TestResults/skirmish-base.png
```
- [ ] **Step 2: 실패 확인** → **Step 3: 구현, `run-method ... SkirmishSceneBuilder.Build`** → **Step 4: 통과 확인**
- [ ] **Step 5: 그림 확인** — `TestResults/skirmish-base.png`에 본부·발전소·정제소·병영, 광물 밭, 트럭이 보여야 한다. 사이드바는 IMGUI라 카메라 렌더에 안 찍히므로 사용자 확인 항목으로 둔다.
- [ ] **Step 6: 커밋** — `feat: sidebar, placement ghost and skirmish scene`
