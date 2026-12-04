# 계획 1: 전투 기반 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 시험용 맵에서 두 진영의 단순 도형 유닛 7종을 고르고, 움직이고, 상성대로 싸우게 하며, 맞고 터지는 연출까지 보이게 한다.

**Architecture:** 유닛 하나 = GameObject 하나. 수치는 ScriptableObject(`UnitDef`, `WeaponDef`, `DamageTable`)에 두고, 판단 로직(피해 계산, 목표 고르기, 대형 자리, 선택 집합, 카메라 범위)은 UnityEngine 의존이 적은 순수 C# 클래스로 빼서 EditMode 테스트로 고정한다. MonoBehaviour는 이 클래스들을 부르는 얇은 껍데기로 둔다. 땅 유닛은 NavMeshAgent, 하늘 유닛은 직선 비행으로 움직이며, 둘 다 `IMover` 하나로 다룬다.

**Tech Stack:** Unity 6000.3.27f1, URP, AI Navigation 패키지(NavMeshSurface), Input System 패키지, Unity Test Framework(NUnit).

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md`

### 전체 계획의 짜임 (이 문서는 1번만 다룬다)

| 순서 | 계획 | 끝났을 때 되는 것 |
|---|---|---|
| 1 | 전투 기반 (이 문서) | 유닛을 골라 움직이고 싸운다 |
| 2 | 경제·건설·생산 | 광물 수확, 전력, 땅에 놓아 솟는 건설, 생산 대기열, 이동 본부 차량 |
| 3 | 안개·작은 지도·UI 마감 | 안개 3단계, 작은 지도, 오른쪽 메뉴, 돈 오르는 연출 |
| 4 | 하늘·포병 규칙 | 헬기 탄약·재무장, 드론 정찰·자폭, 포병은 보이는 곳만 쏨 |
| 5 | AI | 안개를 지키는 AI 1단계 |
| 6 | 한 판 완성 | 승패, 공평한 맵 1장, 연출 다듬기, 300기 60프레임 |

## Global Constraints

- Unity 6000.3.27f1, URP. 실행 파일: `C:\Program Files\Unity\Hub\Editor\6000.3.27f1\Editor\Unity.exe`
- Windows PC 전용, 마우스와 키보드.
- 시점: 3D 고정 각도 쿼터뷰. 카메라는 이동과 확대만 된다. 각도는 돌릴 수 없다.
- 그림은 단순 도형(상자, 원기둥, 캡슐, 구)에 진영 색. 모습과 로직을 나눠서 나중에 모델만 갈아 끼울 수 있게 한다.
- 유닛, 건물, 배율 수치는 ScriptableObject 데이터에 둔다. 코드에 수치를 박지 않는다.
- 돈 드는 에셋은 쓰지 않는다. 비밀값, 개인 경로, 이메일을 저장소에 넣지 않는다.
- 커밋 작성자 주소는 `13573570+destory1984@users.noreply.github.com`. push 하지 않는다.
- 연출은 사건 크기에 맞춘다. 소총 한 발은 작게, 전차 파괴는 크게, 화면 흔들림은 큰 사건에만.
- 사용자가 열어 둔 Unity 에디터를 띄우거나 닫지 않는다. 테스트는 batchmode로만 돌린다.

## Review Focus

1. 같은 지점으로 유닛 20기 이동 명령: 모두 자리를 나눠 서야 하고, 한 점에 몰려 서로 밀며 떨면 안 된다. (Task 6 `Formation_twenty_units_get_distinct_slots`, `Twenty_units_pass_choke_and_arrive`)
2. 목표가 죽거나 사라진 뒤의 공격 명령: 유닛이 멈춰 서지 않고 다음 목표를 고르거나 대기해야 한다. 파괴된 오브젝트를 참조해 예외가 나면 안 된다. (Task 7 `Commanded_target_destroyed_falls_back_to_auto`)
3. 하늘을 못 쏘는 유닛에게 헬기 공격 명령: 명령이 무시되고 그 자리에 남는다. 헬기를 쫓아 끝없이 걷지 않는다. (Task 7 `Cannot_target_air_with_ground_only_weapon`)
4. 화면 밖까지 끌어 네모 선택, 아주 작은 끌기(클릭 실수): 4픽셀 미만 끌기는 클릭으로 본다. 적 유닛은 네모에 들어가도 고르지 않는다. (Task 5 `Tiny_drag_counts_as_click`, `Box_select_ignores_enemies`)
5. 자주포 최소 사거리 안으로 들어온 적: 자주포가 쏘지 않는다(자기 발밑 포격 금지). (Task 7 `Artillery_ignores_targets_inside_min_range`)

---

## 파일 짜임

Unity 프로젝트는 저장소 루트(`D:\d\cnc`)에 둔다. `docs/`와 나란히 `Assets/`, `Packages/`, `ProjectSettings/`가 생긴다.

```
Assets/
  Game/
    Game.Core.asmdef          순수 로직 (UnityEngine.CoreModule만 참조)
    Core/
      Enums.cs                ArmorType, DamageType, ImpactSize, PlaceholderShape
      WeaponDef.cs            ScriptableObject
      UnitDef.cs              ScriptableObject
      DamageTable.cs          ScriptableObject, 배율표 + Multiplier()
      DamageCalc.cs           피해 계산
      DuelMath.cs             같은 값 맞대결 승패 (밸런스 테스트용)
      Health.cs               체력
      TargetSelector.cs       목표 고르기
      FormationPlanner.cs     대형 자리 계산
      SelectionSet.cs         선택 집합, 부대 지정
      ScreenRect.cs           네모 선택 판정
      CameraMath.cs           카메라 범위·확대 계산
      IVisibilityQuery.cs     시야 질의 (계획 3에서 안개로 갈아 끼움)
    Runtime/
      Game.Runtime.asmdef     Game.Core, Unity.AI.Navigation, Unity.InputSystem 참조
      Unit.cs                 유닛 껍데기 (def, team, Health, IMover, Weapon)
      UnitRegistry.cs         살아 있는 유닛 목록, 범위 질의
      Movement/IMover.cs, GroundMover.cs, AirMover.cs
      Combat/WeaponController.cs, Projectile.cs
      Control/RtsCameraController.cs, SelectionController.cs, CommandController.cs
      Feedback/HitFlash.cs, HealthBar.cs, MuzzleFlash.cs, ImpactEffects.cs,
               CameraShake.cs, CommandMarker.cs, FeedbackConfig.cs
      Visual/PlaceholderVisualFactory.cs, TeamColors.cs
      Sandbox/SandboxSpawner.cs
    Data/
      Units/*.asset, Weapons/*.asset, DamageTable.asset, FeedbackConfig.asset
    Scenes/Sandbox.unity
  Editor/
    Game.Editor.asmdef
    ProjectSetup.cs           URP·입력·태그 설정 (batchmode -executeMethod)
    DefaultDataBuilder.cs     초기 수치 자산 만들기 (batchmode -executeMethod)
    SandboxSceneBuilder.cs    시험 맵 씬 만들기 (batchmode -executeMethod)
  Tests/
    EditMode/Game.Tests.EditMode.asmdef  (*Tests.cs)
    PlayMode/Game.Tests.PlayMode.asmdef  (*Tests.cs)
tools/
  run-tests.ps1               batchmode 테스트 실행, 실패 시 종료 코드 1
  run-method.ps1              batchmode -executeMethod 실행
.gitignore
```

## 초기 수치 (DefaultDataBuilder가 넣는 값)

설계서는 실제 수치를 만드는 사람에게 맡겼다. 아래가 그 결정이다. 상성 방향은 Task 2의 `CounterTableTests`가 지킨다.

| id | 이름 | 값 | 체력 | 방어 | 속도 | 시야 | 하늘? | 무기 |
|---|---|---|---|---|---|---|---|---|
| rifle | 소총 보병 | 100 | 100 | Infantry | 3.5 | 9 | 아니오 | rifle_gun |
| at_inf | 대전차 보병 | 200 | 100 | Infantry | 3.0 | 9 | 아니오 | at_launcher |
| tank | 전차 | 700 | 600 | HeavyVehicle | 5.0 | 10 | 아니오 | tank_cannon |
| heli | 공격헬기 | 1000 | 350 | Air | 9.0 | 12 | 예(높이 8) | heli_missile |
| arty | 자주포 | 900 | 250 | LightVehicle | 3.5 | 7 | 아니오 | arty_shell |
| drone | 드론 | 400 | 60 | Air | 8.0 | 18 | 예(높이 6) | 없음 (자폭은 계획 4) |
| aa | 대공 차량 | 600 | 350 | LightVehicle | 5.0 | 12 | 아니오 | aa_gun |

| 무기 | 피해 | 종류 | 사거리 | 최소 사거리 | 재장전(초) | 땅 | 하늘 | 범위 피해 반경 | 연출 크기 |
|---|---|---|---|---|---|---|---|---|---|
| rifle_gun | 8 | Bullet | 7 | 0 | 0.5 | 예 | 예 | 0 | Small |
| at_launcher | 40 | AntiTank | 8 | 0 | 1.8 | 예 | 아니오 | 0 | Medium |
| tank_cannon | 60 | Cannon | 9 | 0 | 1.6 | 예 | 아니오 | 0 | Medium |
| heli_missile | 50 | AntiTank | 8 | 0 | 1.2 | 예 | 아니오 | 0 | Medium |
| arty_shell | 80 | Artillery | 30 | 8 | 5.0 | 예 | 아니오 | 3 | Large |
| aa_gun | 30 | AntiAir | 12 | 0 | 0.6 | 아니오 | 예 | 0 | Small |

배율표 (행 = 피해 종류, 열 = 방어 종류: Infantry, LightVehicle, HeavyVehicle, Air, Building)

| | Inf | Light | Heavy | Air | Bld |
|---|---|---|---|---|---|
| Bullet | 1.0 | 0.4 | 0.1 | 0.5 | 0.1 |
| AntiTank | 0.3 | 1.2 | 1.5 | 0.0 | 0.6 |
| Cannon | 1.0 | 1.0 | 0.8 | 0.0 | 0.8 |
| Artillery | 1.2 | 1.0 | 0.5 | 0.0 | 1.0 |
| AntiAir | 0.2 | 0.2 | 0.1 | 1.5 | 0.1 |
| Explosive | 1.0 | 1.0 | 1.0 | 1.0 | 1.0 |

---

### Task 1: Unity 프로젝트 뼈대와 테스트 실행기

**Files:**
- Create: `Packages/manifest.json`, `ProjectSettings/*` (Unity가 만든다), `.gitignore`, `tools/run-tests.ps1`, `tools/run-method.ps1`
- Create: `Assets/Editor/Game.Editor.asmdef`, `Assets/Editor/ProjectSetup.cs`
- Create: `Assets/Game/Game.Core.asmdef`, `Assets/Game/Runtime/Game.Runtime.asmdef`
- Create: `Assets/Tests/EditMode/Game.Tests.EditMode.asmdef`, `Assets/Tests/PlayMode/Game.Tests.PlayMode.asmdef`
- Test: `Assets/Tests/EditMode/SmokeTests.cs`, `Assets/Tests/PlayMode/SmokePlayTests.cs`

**Interfaces:**
- Produces: `tools/run-tests.ps1 -Platform EditMode|PlayMode [-Filter <name>]` → 종료 코드 0(모두 통과) / 1(실패나 실행 오류), 결과 XML은 `TestResults/<Platform>.xml`. `tools/run-method.ps1 -Method <Class.Method>` → batchmode로 정적 메서드 실행, 실패 시 종료 코드 1, 로그는 `Logs/batch-<Method>.log`.
- Produces: 어셈블리 이름 `Game.Core`, `Game.Runtime`, `Game.Editor`, `Game.Tests.EditMode`, `Game.Tests.PlayMode`.

- [ ] **Step 1: 빈 프로젝트 만들기**

Run: `& "C:\Program Files\Unity\Hub\Editor\6000.3.27f1\Editor\Unity.exe" -batchmode -quit -createProject "D:\d\cnc\_new" -logFile D:\d\cnc\_new.log` 그 다음 `_new` 안의 `Assets`, `Packages`, `ProjectSettings`를 저장소 루트로 옮기고 `_new`, `_new.log`를 지운다. (`-createProject`는 빈 폴더에만 만들 수 있어서 이렇게 한다.)
Expected: `D:\d\cnc\ProjectSettings\ProjectVersion.txt`에 `m_EditorVersion: 6000.3.27f1`.

- [ ] **Step 2: `.gitignore` 쓰기**

넣을 것: `Library/ Temp/ Obj/ obj/ Build/ Builds/ Logs/ UserSettings/ MemoryCaptures/ TestResults/ *.csproj *.sln *.user *.pidb *.booproj *.unityproj .vs/ .vscode/ __pycache__/ *.log _new/`

- [ ] **Step 3: 패키지 넣기**

`Packages/manifest.json`의 dependencies에 `com.unity.render-pipelines.universal`, `com.unity.ai.navigation`, `com.unity.inputsystem`, `com.unity.test-framework`를 넣는다. 버전은 6000.3에서 Package Manager가 권하는 버전(verified)을 쓰고 커밋 메시지에 적는다.

- [ ] **Step 4: `ProjectSetup.Run()` 쓰기** (`Assets/Editor/ProjectSetup.cs`, `public static void Run()`)

하는 일: `Assets/Game/Settings/URP-Asset.asset`과 렌더러 자산을 만들어 `GraphicsSettings.defaultRenderPipeline`과 모든 Quality 단계에 지정한다. Player Settings의 Active Input Handling을 Input System 전용으로 둔다. 색 공간 Linear. 실패하면 `EditorApplication.Exit(1)`.

- [ ] **Step 5: asmdef 다섯 개와 스모크 테스트 쓰기**

`Game.Core` 참조 없음. `Game.Runtime` → Game.Core, Unity.AI.Navigation, Unity.InputSystem. `Game.Editor` → Game.Core, Game.Runtime (Editor 전용). 테스트 asmdef 둘 → Game.Core, Game.Runtime, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`(EditMode만), `nunit.framework.dll` precompiled 참조, `UNITY_INCLUDE_TESTS` 조건.

```csharp
public class SmokeTests { [Test] public void Unity_is_6000_3() =>
    StringAssert.StartsWith("6000.3", UnityEngine.Application.unityVersion); }
public class SmokePlayTests { [UnityTest] public IEnumerator One_frame_passes()
    { int f = Time.frameCount; yield return null; Assert.Greater(Time.frameCount, f); } }
```

- [ ] **Step 6: `tools/run-tests.ps1`, `tools/run-method.ps1` 쓰기**

`run-tests.ps1`: `-batchmode -projectPath <repo> -runTests -testPlatform $Platform -testResults TestResults\$Platform.xml -logFile Logs\test-$Platform.log`(`-quit` 넣지 않음, `-nographics` 넣지 않음). 끝나면 XML의 `test-run` 요소 `failed` 속성과 `result`를 읽어 요약 한 줄(통과/실패 개수)을 찍고, 실패나 XML 없음이면 `exit 1`. `run-method.ps1`: `-batchmode -quit -projectPath <repo> -executeMethod $Method -logFile Logs\batch-$Method.log`, Unity 종료 코드를 그대로 돌려준다. Unity 경로는 Global Constraints의 값을 기본값으로 하되 `$env:UNITY_EXE`가 있으면 그것을 쓴다.

- [ ] **Step 7: 설정 적용과 테스트 실행**

Run: `./tools/run-method.ps1 -Method ProjectSetup.Run` → 종료 코드 0.
Run: `./tools/run-tests.ps1 -Platform EditMode` → `1 passed, 0 failed`.
Run: `./tools/run-tests.ps1 -Platform PlayMode` → `1 passed, 0 failed`.

- [ ] **Step 8: 비밀값 훑고 커밋**

Run: `git grep -nE "eofeo|gmail|C:\\\\Users"` → 결과 없음.
```bash
git add -A && git commit -m "chore: scaffold Unity 6000.3 URP project with test runner"
```

---

### Task 2: 수치 데이터와 피해 계산, 상성 테스트

**Files:**
- Create: `Assets/Game/Core/Enums.cs`, `WeaponDef.cs`, `UnitDef.cs`, `DamageTable.cs`, `DamageCalc.cs`, `DuelMath.cs`
- Create: `Assets/Editor/DefaultDataBuilder.cs`
- Create: `Assets/Game/Data/**.asset` (DefaultDataBuilder가 만든다)
- Test: `Assets/Tests/EditMode/DamageCalcTests.cs`, `Assets/Tests/EditMode/CounterTableTests.cs`

**Interfaces:**
- Produces (Game.Core):
  - `enum ArmorType { Infantry, LightVehicle, HeavyVehicle, Air, Building }`
  - `enum DamageType { Bullet, AntiTank, Cannon, Artillery, AntiAir, Explosive }`
  - `enum ImpactSize { Small, Medium, Large }`
  - `enum PlaceholderShape { Capsule, Box, Cylinder, Sphere }`
  - `class WeaponDef : ScriptableObject { string id; float damage; DamageType damageType; float range; float minRange; float cooldown; bool canHitGround; bool canHitAir; float splashRadius; float projectileSpeed /*0 = 즉시 명중*/; ImpactSize impactSize; }`
  - `class UnitDef : ScriptableObject { string id; string displayName; int cost; float maxHp; ArmorType armor; float speed; float sightRange; bool isAir; float flyHeight; WeaponDef weapon /*null 가능*/; PlaceholderShape shape; Vector3 size; ImpactSize deathSize; }`
  - `class DamageTable : ScriptableObject { float Multiplier(DamageType d, ArmorType a); }` (내부는 직렬화 가능한 `float[]` 길이 6×5, 행 우선)
  - `static class DamageCalc { float PerHit(WeaponDef w, ArmorType a, DamageTable t); float Dps(WeaponDef w, ArmorType a, DamageTable t); bool CanHit(WeaponDef w, bool targetIsAir); }`
  - `static class DuelMath { int EqualCostWinner(UnitDef a, UnitDef b, DamageTable t, int budget); }` → 0이면 a 승, 1이면 b 승, -1이면 승패 없음(둘 다 서로 못 때림)
- Produces (Game.Editor): `DefaultDataBuilder.Build()` → `Assets/Game/Data/Units/<id>.asset`, `Assets/Game/Data/Weapons/<id>.asset`, `Assets/Game/Data/DamageTable.asset`. 이미 있으면 덮어쓰지 않는다(밸런스 손질을 지키려고). `-force` 같은 덮어쓰기 기능은 넣지 않는다.

- [ ] **Step 1: 피해 계산 테스트 쓰기** (`DamageCalcTests.cs`, 자산 없이 `ScriptableObject.CreateInstance`로 만든다)

```csharp
[Test] public void PerHit_applies_multiplier()      // damage 40, AntiTank vs Heavy 1.5 → 60
[Test] public void Dps_is_perhit_over_cooldown()    // 60 / 1.6 = 37.5 (오차 1e-4)
[Test] public void CanHit_respects_air_flags()      // aa_gun: CanHit(air)=true, CanHit(ground)=false
[Test] public void Missing_weapon_deals_no_damage() // UnitDef.weapon == null → DuelMath는 그 유닛을 "못 때림"으로 본다
```

- [ ] **Step 2: 실행해 실패 확인** — Run: `./tools/run-tests.ps1 -Platform EditMode` → 컴파일 오류 또는 FAIL.

- [ ] **Step 3: Enums, WeaponDef, UnitDef, DamageTable, DamageCalc 구현**

`DamageTable.Multiplier`는 `values[(int)d * 5 + (int)a]`. 길이가 30이 아니면 `InvalidOperationException`.

- [ ] **Step 4: `DuelMath.EqualCostWinner` 구현**

```
na = max(1, budget / a.cost), nb = max(1, budget / b.cost)
a가 b를 없애는 시간 ta = (nb * b.maxHp) / (na * Dps(a.weapon, b.armor))   // 못 때리면 무한대
tb = (na * a.maxHp) / (nb * Dps(b.weapon, a.armor))
둘 다 무한대 → -1, ta < tb → 0, 아니면 1
```
사거리와 범위 피해는 셈에 넣지 않는다. 상성 방향만 지키는 거친 검사다.

- [ ] **Step 5: 테스트 통과 확인** — Run: `./tools/run-tests.ps1 -Platform EditMode` → 모두 통과.

- [ ] **Step 6: `DefaultDataBuilder.Build()` 구현과 실행**

위 "초기 수치" 표의 값을 그대로 넣는다. drone.weapon = null.
Run: `./tools/run-method.ps1 -Method DefaultDataBuilder.Build` → 종료 코드 0, `Assets/Game/Data/Units`에 자산 7개.

- [ ] **Step 7: 상성 테스트 쓰기** (`CounterTableTests.cs`, `AssetDatabase.LoadAssetAtPath`로 실제 자산을 읽는다, budget = 4200)

```csharp
[TestCase("at_inf","tank")]  [TestCase("tank","rifle")]  [TestCase("rifle","at_inf")]
[TestCase("heli","tank")]    [TestCase("aa","heli")]     [TestCase("tank","aa")]
[TestCase("tank","arty")]    [TestCase("rifle","drone")] [TestCase("aa","drone")]
public void Strong_side_wins_equal_cost_duel(string strong, string weak)
    => Assert.AreEqual(0, DuelMath.EqualCostWinner(U(strong), U(weak), Table, 4200));
[Test] public void Arty_shell_hits_buildings_full() // Multiplier(Artillery, Building) >= 1.0
[Test] public void Only_rifle_and_aa_hit_air_among_ground_units()
```

- [ ] **Step 8: 실행해 통과 확인** — Run: `./tools/run-tests.ps1 -Platform EditMode` → 모두 통과. 실패하면 코드가 아니라 자산 수치를 고치고, 고친 값을 이 문서의 "초기 수치" 표와 `DefaultDataBuilder`에도 맞춘다.

- [ ] **Step 9: 커밋** — `git commit -m "feat: unit/weapon data, damage table and counter tests"`

---

### Task 3: 체력, 유닛 껍데기, 유닛 목록, 도형 모습

**Files:**
- Create: `Assets/Game/Core/Health.cs`, `Assets/Game/Runtime/Unit.cs`, `UnitRegistry.cs`, `Visual/PlaceholderVisualFactory.cs`, `Visual/TeamColors.cs`
- Test: `Assets/Tests/EditMode/HealthTests.cs`, `Assets/Tests/PlayMode/UnitRegistryTests.cs`

**Interfaces:**
- Consumes: `UnitDef`, `ArmorType` (Task 2)
- Produces:
  - `class Health { Health(float max); float Current; float Max; bool IsDead; float Fraction; void TakeDamage(float amount); event Action<float> Damaged /*받은 양*/; event Action Died; }` — 죽은 뒤 피해는 무시, `Died`는 한 번만.
  - `class Unit : MonoBehaviour { UnitDef Def; int Team; Health Health; IMover Mover; bool IsAir; Vector3 AimPoint; void Init(UnitDef def, int team); }` — `Init`에서 `UnitRegistry.Register`, 죽거나 `OnDestroy`에서 `Unregister`. 죽으면 0.1초 뒤 `Destroy(gameObject)`.
  - `static class UnitRegistry { IReadOnlyList<Unit> All; void Register(Unit u); void Unregister(Unit u); void EnemiesInRange(int team, Vector3 pos, float range, List<Unit> results); }` — `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`에서 비운다. 300기 선형 탐색으로 충분하다.
  - `static class PlaceholderVisualFactory { GameObject Build(UnitDef def, int team, Transform parent); }` — `def.shape`, `def.size`로 기본 도형을 만들고 콜라이더는 남긴다(선택용). 머티리얼은 URP Lit, 색은 `TeamColors.For(team)`.
  - `static class TeamColors { Color For(int team); }` — 0: 파랑 (0.2,0.45,1), 1: 빨강 (1,0.25,0.2).
  - 진영 번호: 0 = 플레이어, 1 = AI.

- [ ] **Step 1: 테스트 쓰기**

```csharp
// HealthTests
[Test] public void Damage_reduces_current()          // max 100, TakeDamage(30) → 70, Fraction 0.7
[Test] public void Died_fires_once_at_zero()          // 60 두 번 → Died 1회, Current 0
[Test] public void Damage_after_death_ignored()
[Test] public void Negative_damage_ignored()          // 회복 경로로 쓰이지 않게
// UnitRegistryTests (PlayMode)
[UnityTest] public IEnumerator EnemiesInRange_filters_team_and_distance() // 아군 1, 적 2(거리 5, 20), range 10 → 1개
[UnityTest] public IEnumerator Destroyed_unit_leaves_registry()
```

- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인** (`run-tests.ps1` EditMode, PlayMode 둘 다)

- [ ] **Step 5: 커밋** — `git commit -m "feat: health, unit shell, registry and placeholder visuals"`

---

### Task 4: 고정 쿼터뷰 카메라

**Files:**
- Create: `Assets/Game/Core/CameraMath.cs`, `Assets/Game/Runtime/Control/RtsCameraController.cs`
- Test: `Assets/Tests/EditMode/CameraMathTests.cs`

**Interfaces:**
- Produces:
  - `static class CameraMath { Vector3 ClampFocus(Vector3 focus, Rect mapBounds); float ClampHeight(float h, float min, float max); Vector2 EdgeScrollDir(Vector2 mouse, Vector2 screen, float borderPx); }`
  - `class RtsCameraController : MonoBehaviour` — 필드: `pitch = 55`, `yaw = 45`(고정, 인스펙터에서도 바꾸지 않게 `const`), `minHeight = 12`, `maxHeight = 45`, `panSpeed = 30`(높이에 비례해 늘림), `edgeBorderPx = 8`, `Rect mapBounds`. 입력: WASD, 화면 가장자리, 마우스 휠. 창이 포커스를 잃었을 때와 마우스가 창 밖일 때는 가장자리 스크롤을 하지 않는다.

- [ ] **Step 1: 테스트 쓰기**

```csharp
[Test] public void Focus_clamped_to_bounds()     // bounds (0,0,200,200), focus (250,0,-10) → (200,0,0)
[Test] public void Height_clamped()              // 5 → 12, 60 → 45
[Test] public void Edge_scroll_left_top()        // mouse (2, 1078), screen (1920,1080), border 8 → (-1, 1)
[Test] public void No_edge_scroll_in_middle()    // (960,540) → (0,0)
[Test] public void Mouse_outside_screen_no_scroll() // (-50, 500) → (0,0)
```

- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `git commit -m "feat: fixed-angle quarter-view RTS camera"`

---

### Task 5: 유닛 고르기와 부대 지정

**Files:**
- Create: `Assets/Game/Core/SelectionSet.cs`, `ScreenRect.cs`, `Assets/Game/Runtime/Control/SelectionController.cs`
- Test: `Assets/Tests/EditMode/SelectionSetTests.cs`, `ScreenRectTests.cs`

**Interfaces:**
- Consumes: `Unit`, `UnitRegistry` (Task 3)
- Produces:
  - `class SelectionSet<T> where T : class { IReadOnlyList<T> Items; void Replace(IEnumerable<T>); void Add(IEnumerable<T>); void Toggle(T); void Clear(); void RemoveDead(Func<T,bool> isDead); void SaveGroup(int slot); void RecallGroup(int slot); event Action Changed; }` — slot 0 → 9.
  - `static class ScreenRect { const float ClickThresholdPx = 4; bool IsClick(Vector2 a, Vector2 b); Rect FromCorners(Vector2 a, Vector2 b); }`
  - `class SelectionController : MonoBehaviour { SelectionSet<Unit> Selection; int LocalTeam = 0; }` — 클릭: 레이캐스트로 유닛 1기. 끌기: 화면 네모 안에 `Camera.WorldToScreenPoint(unit.AimPoint)`가 들어가는 내 유닛 모두. Shift: Add / Toggle. Ctrl+숫자: SaveGroup, 숫자: RecallGroup. 매 프레임 `RemoveDead`. 끌기 중엔 화면에 반투명 네모(초록 테두리)를 그린다. 고른 유닛 발밑에 진영 색 고리를 띄운다.

- [ ] **Step 1: 테스트 쓰기**

```csharp
[Test] public void Replace_then_add_merges_without_duplicates()
[Test] public void Toggle_removes_existing()
[Test] public void Group_save_and_recall_restores_items()
[Test] public void Recall_drops_dead_members()       // isDead 판정 함수로 걸러짐
[Test] public void Tiny_drag_counts_as_click()       // (100,100)→(102,103): IsClick true
[Test] public void FromCorners_normalizes_any_drag_direction() // (300,50)→(100,200) == Rect(100,50,200,150)
[Test] public void Box_select_ignores_enemies()      // SelectionController의 필터 함수 `static bool IsSelectable(Unit u, int localTeam)`를 테스트
```

- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `git commit -m "feat: click/box selection and control groups"`

---

### Task 6: 이동 (땅, 하늘, 대형)

**Files:**
- Create: `Assets/Game/Core/FormationPlanner.cs`, `Assets/Game/Runtime/Movement/IMover.cs`, `GroundMover.cs`, `AirMover.cs`, `Assets/Game/Runtime/Control/CommandController.cs`
- Test: `Assets/Tests/EditMode/FormationPlannerTests.cs`, `Assets/Tests/PlayMode/MovementTests.cs`

**Interfaces:**
- Consumes: `Unit`, `SelectionController.Selection` (Task 3, 5)
- Produces:
  - `interface IMover { void MoveTo(Vector3 dest); void Stop(); bool IsMoving { get; } float StoppingRadius { get; } }`
  - `class GroundMover : MonoBehaviour, IMover` — NavMeshAgent 사용. speed = def.speed, 회피 품질 High, `avoidancePriority`는 유닛마다 30 → 70 사이에서 무작위로 둬서 서로 끝없이 양보하지 않게 한다. 목표 0.5 안에 들어오거나, 1.5초 동안 0.2 미만으로만 움직였고 목표가 2.5 안이면 도착으로 보고 멈춘다(붐빌 때 떨림 막기).
  - `class AirMover : MonoBehaviour, IMover` — NavMesh 없이 `flyHeight` 높이에서 목표로 직선 비행, 가속 12, 목표 근처에선 감속. 하늘 유닛끼리 1.5 안이면 서로 밀어낸다.
  - `static class FormationPlanner { List<Vector3> Slots(Vector3 center, Vector3 facing, int count, float spacing); }` — 정사각형에 가까운 격자, 앞 열이 facing 쪽. 자리끼리 거리 ≥ spacing.
  - `class CommandController : MonoBehaviour` — 오른쪽 클릭: 땅이면 이동. 고른 유닛을 땅/하늘로 나누어 각각 `Slots`를 주고(간격: 땅 = 가장 큰 `def.size.x` + 0.8, 하늘 = 3), 유닛과 자리를 가까운 순으로 짝짓는다(탐욕 매칭으로 충분하다). 적을 클릭하면 공격 명령(Task 7의 `WeaponController.SetCommandedTarget`). 이동 명령을 받으면 공격 명령은 풀린다.

- [ ] **Step 1: 테스트 쓰기**

```csharp
// FormationPlannerTests
[Test] public void Formation_twenty_units_get_distinct_slots() // 20개, 모든 쌍 거리 >= spacing - 1e-3
[Test] public void Formation_centered_on_target()            // 자리 평균이 center에서 spacing/2 안
[Test] public void Single_unit_goes_to_center()
// MovementTests (PlayMode, 코드로 만든 시험 씬: 60x60 바닥 + 가운데 벽, 벽 사이 폭 6 통로, NavMeshSurface.BuildNavMesh())
[UnityTest] public IEnumerator Ground_unit_reaches_destination()      // 10초 안에 목표 1.0 안
[UnityTest] public IEnumerator Twenty_units_pass_choke_and_arrive()   // 소총 보병 20기, 통로 건너편으로, 25초 안에 모두 IsMoving == false, 모두 목표 6 안
[UnityTest] public IEnumerator Air_unit_flies_over_wall_at_fly_height() // 헬기, 벽 너머로, 도중 y가 flyHeight ± 0.5
```

- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인** (EditMode, PlayMode)
- [ ] **Step 5: 커밋** — `git commit -m "feat: ground/air movement with formation slots"`

---

### Task 7: 싸움 (목표 고르기, 사격, 포탄)

**Files:**
- Create: `Assets/Game/Core/TargetSelector.cs`, `IVisibilityQuery.cs`, `Assets/Game/Runtime/Combat/WeaponController.cs`, `Projectile.cs`
- Test: `Assets/Tests/EditMode/TargetSelectorTests.cs`, `Assets/Tests/PlayMode/CombatTests.cs`

**Interfaces:**
- Consumes: `WeaponDef`, `DamageCalc`, `DamageTable` (Task 2), `Unit`, `UnitRegistry`, `Health` (Task 3), `IMover` (Task 6)
- Produces:
  - `interface IVisibilityQuery { bool IsVisibleTo(int team, Vector3 worldPos); }`, `class AlwaysVisible : IVisibilityQuery` — 계획 3에서 안개 구현으로 바꾼다. `static class Visibility { static IVisibilityQuery Current = new AlwaysVisible(); }`
  - `struct TargetCandidate { int Id; Vector3 Pos; bool IsAir; float HpFraction; }`
  - `static class TargetSelector { int Pick(Vector3 self, WeaponDef w, IReadOnlyList<TargetCandidate> cands, int preferredId /*-1 = 없음*/); }` — 규칙: 맞힐 수 있고(`CanHit`) 사거리 안이고 최소 사거리 밖인 후보만. `preferredId`가 그 안에 있으면 그것. 아니면 가장 가까운 것, 거리가 같으면 체력 비율이 낮은 것. 없으면 -1.
  - `class WeaponController : MonoBehaviour { void SetCommandedTarget(Unit t); void ClearCommandedTarget(); Unit CurrentTarget; event Action<Unit> Fired; }` — 0.2초마다 목표를 다시 고른다. 명령 받은 목표가 사거리 밖이면 Mover로 사거리 90%까지 다가간다. 명령 받은 목표를 이 무기가 못 맞히면(하늘/땅) 명령을 무시한다. 목표가 죽거나 사라지면 명령을 풀고 자동 고르기로 돌아간다. 쏠 때 `Visibility.Current.IsVisibleTo(team, target.pos)`가 false면 쏘지 않는다.
  - `class Projectile : MonoBehaviour` — `projectileSpeed`로 날아가 도착점에서 맞힌다. `splashRadius > 0`이면 반경 안 모든 적(하늘 제외, 아군 피해 없음)에게 피해를 주되, 가장자리에서 50%까지 줄인다. `projectileSpeed == 0`이면 즉시 맞힌다.

- [ ] **Step 1: 테스트 쓰기**

```csharp
// TargetSelectorTests
[Test] public void Picks_nearest_in_range()
[Test] public void Prefers_commanded_target_when_valid()
[Test] public void Tie_breaks_on_lower_hp()
[Test] public void Cannot_target_air_with_ground_only_weapon() // tank_cannon, 헬기만 있음 → -1
[Test] public void Artillery_ignores_targets_inside_min_range() // arty_shell, 거리 5 → -1, 거리 20 → 그 후보
[Test] public void Out_of_range_returns_minus_one()
// CombatTests (PlayMode, Task 6의 시험 씬 재사용)
[UnityTest] public IEnumerator Tank_kills_rifle_squad()            // 전차 1 vs 소총 7(같은 값), 60초 안에 소총 모두 죽고 전차 살아 있음
[UnityTest] public IEnumerator Commanded_target_destroyed_falls_back_to_auto() // 목표 A 지정, A를 코드로 Destroy, 다음 0.5초 안에 B를 쏨, 예외 없음
[UnityTest] public IEnumerator Splash_hits_clustered_enemies()     // 자주포 포탄 1발, 반경 안 소총 3기 모두 체력 감소
[UnityTest] public IEnumerator Not_visible_means_no_fire()         // Visibility.Current를 늘 false인 가짜로 바꾸고 3초 동안 Fired 0회 (끝나면 되돌림)
```

- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `git commit -m "feat: targeting, weapons, projectiles with splash"`

---

### Task 8: 맞고 터지는 연출

**Files:**
- Create: `Assets/Game/Runtime/Feedback/FeedbackConfig.cs`, `HitFlash.cs`, `HealthBar.cs`, `MuzzleFlash.cs`, `ImpactEffects.cs`, `CameraShake.cs`, `CommandMarker.cs`
- Create: `Assets/Game/Data/FeedbackConfig.asset` (DefaultDataBuilder에 더한다)
- Test: `Assets/Tests/EditMode/FeedbackConfigTests.cs`, `Assets/Tests/PlayMode/FeedbackTests.cs`

**Interfaces:**
- Consumes: `Health.Damaged`, `Health.Died`, `WeaponController.Fired`, `ImpactSize`, `CommandController`의 명령
- Produces:
  - `class FeedbackConfig : ScriptableObject { ImpactProfile Get(ImpactSize s); float hitFlashSeconds = 0.08f; }`, `[Serializable] struct ImpactProfile { float scale; int particles; float shakeAmplitude; float shakeSeconds; }` — 초기값 Small(0.4, 6, 0, 0), Medium(1.0, 18, 0, 0), Large(2.2, 45, 0.35, 0.25). 흔들림은 Large만.
  - `HitFlash`: `Damaged`를 받으면 `MaterialPropertyBlock`으로 `_BaseColor`를 흰색으로 0.08초 바꿨다 되돌린다.
  - `HealthBar`: 머리 위 빌보드 막대. 다쳤거나 골랐을 때만 보인다. 줄어든 부분은 노란 잔상으로 0.4초에 걸쳐 따라 줄어든다(얼마 맞았는지 보이게).
  - `MuzzleFlash`: `Fired`를 받으면 총구 위치에 작은 빛과 사각형을 0.05초, 크기는 `impactSize`의 scale. 즉시 명중 무기는 탄 궤적 선을 0.06초 그린다.
  - `ImpactEffects`: 맞은 자리와 죽은 자리에 파티클(오브젝트 풀 사용, 크기별 풀 하나씩). 보병 죽음은 `deathSize` Small(작은 연기), 차량은 Medium(폭발과 파편 큐브 4 → 6개가 튐), 큰 포탄은 Large.
  - `CameraShake`: Large 사건이 카메라에서 40 안에서 날 때만 흔든다. 겹치면 큰 쪽을 따른다.
  - `CommandMarker`: 이동 명령 지점에 초록 고리가 0.5초에 걸쳐 작아지며 사라짐. 공격 대상에는 빨간 고리 0.6초.

- [ ] **Step 1: 테스트 쓰기**

```csharp
[Test] public void Only_large_shakes()                      // Small, Medium shakeAmplitude == 0, Large > 0
[Test] public void Impact_scale_increases_with_size()       // Small < Medium < Large
[UnityTest] public IEnumerator Hit_flash_restores_color()   // 피해 후 0.02초: 흰색에 가까움, 0.2초: 진영 색으로 돌아옴
[UnityTest] public IEnumerator Effect_pool_reuses_objects()  // Medium 폭발 30번 → 풀 안 오브젝트 수 30 미만
```

- [ ] **Step 2: 실패 확인** → **Step 3: 구현** → **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `git commit -m "feat: hit flash, health bars, muzzle flash, impacts, shake, command markers"`

---

### Task 9: 시험 전장 씬과 눈으로 보는 확인

**Files:**
- Create: `Assets/Editor/SandboxSceneBuilder.cs`, `Assets/Game/Runtime/Sandbox/SandboxSpawner.cs`, `Assets/Game/Scenes/Sandbox.unity`
- Test: `Assets/Tests/PlayMode/SandboxTests.cs`

**Interfaces:**
- Consumes: 앞 Task들의 모든 것
- Produces: `SandboxSceneBuilder.Build()` → `Sandbox.unity`를 만들고 Build Settings 첫 씬으로 넣는다. 씬 구성: 200×200 바닥(어두운 올리브색), 바위 상자 10여 개와 가운데 폭 8 통로 2곳, NavMeshSurface 굽기, 해 1개(그림자 켬), 카메라(RtsCameraController, mapBounds = 0,0,200,200), SelectionController, CommandController, FeedbackConfig 연결. `SandboxSpawner`: 진영 0은 (30,_,30) 근처, 진영 1은 (170,_,170) 근처에 7병과를 3기씩 세운다.

- [ ] **Step 1: 테스트 쓰기**

```csharp
[UnityTest] public IEnumerator Sandbox_loads_with_42_units()     // 씬 로드 후 UnitRegistry.All.Count == 42, 진영별 21
[UnityTest] public IEnumerator Battle_resolves_when_sent_to_center() // 양쪽 모두에게 (100,0,100) 이동 명령, 120초 안에 한쪽이 전멸하거나 양쪽 합이 21 미만(드론처럼 못 싸우는 유닛이 남을 수 있음)
[UnityTest] public IEnumerator Captures_screenshot_mid_battle()   // 전투 15초째 ScreenCapture.CaptureScreenshot("TestResults/sandbox-battle.png"), 파일이 생겼는지 확인
[UnityTest] public IEnumerator Holds_60fps_with_42_units()        // 5초 평균 프레임 시간 < 16.7ms (참고용, 300기 검사는 계획 6)
```

- [ ] **Step 2: 실패 확인** → **Step 3: `SandboxSceneBuilder`, `SandboxSpawner` 구현 후 `./tools/run-method.ps1 -Method SandboxSceneBuilder.Build`** → **Step 4: 통과 확인** (`run-tests.ps1` EditMode, PlayMode 전부)

- [ ] **Step 5: 그림 확인**

`TestResults/sandbox-battle.png`를 연다. 보여야 할 것: 두 색 유닛이 섞여 싸우는 모습, 체력 막대, 총구 불꽃이나 폭발이 1개 이상. 안 보이면 그 연출의 Task로 돌아가 고친다.

- [ ] **Step 6: 사용자 확인 요청**

사용자에게 Unity 에디터로 `Assets/Game/Scenes/Sandbox.unity`를 열어 Play를 눌러 보라고 알린다. 확인할 것: 네모 선택, 우클릭 이동, 적 우클릭 공격, Ctrl+1 → 1, 카메라 WASD·가장자리·휠, 맞을 때 번쩍임, 큰 폭발 때만 흔들림. (에디터는 사람이 연다. 에이전트가 띄우지 않는다.)

- [ ] **Step 7: 커밋** — `git commit -m "feat: sandbox battlefield scene"`
