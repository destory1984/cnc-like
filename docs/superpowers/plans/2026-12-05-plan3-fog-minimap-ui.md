# 계획 3: 안개·작은지도·화면 다듬기 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 전장의 안개를 깔고, 작은지도와 고른 유닛 정보 칸을 붙이고, 버튼 소리와 실패 표시로 조작 손맛을 채운다.

**Architecture:** 안개 계산은 순수 C# `FogGrid`(진영 하나의 격자)로 두고 EditMode 테스트로 고정한다. 런타임 `FogOfWar`가 두 진영의 격자를 0.2초마다 다시 칠하고 `IVisibilityQuery`를 구현해 `Visibility.Current`를 갈아 끼운다. 그래서 무기의 "보이는 적만 쏜다" 규칙이 그대로 안개를 따른다. 보이는 모습은 `FogPresenter`가 맡는다. 땅 위에 깐 안개판 텍스처를 칠하고, 안 보이는 적은 카메라가 그리지 않는 레이어(31번 `FogHidden`)로 옮긴다. 작은지도, 정보 칸, 소리는 IMGUI와 코드로 만든 소리 조각으로 짓는다. 유료 에셋이나 오디오 파일은 쓰지 않는다.

**Tech Stack:** Unity 6000.3.27f1, URP, AI Navigation, Input System, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (5.6 안개, 5.7 화면, 5.8 연출)

**앞 계획:** `docs/superpowers/plans/2026-12-05-plan2-economy-construction.md` (master `952b6cc`)

## Global Constraints

- Unity 6000.3.27f1, URP. 테스트: `bash tools/test-all.sh` (EditMode 다음 PlayMode, 실패 시 종료 코드 1). 편집기 메서드: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-method.ps1 -Method Game.EditorTools.<Class>.<Method>`.
- 수치는 ScriptableObject 데이터에 둔다. 안개 격자 크기, 갱신 주기 같은 표현용 상수는 코드 상수로 둔다.
- 진영 번호 0 = 플레이어, 1 = AI. 안개는 두 진영 모두 계산한다(계획 5의 AI가 같은 `FogOfWar`를 읽는다). 화면에 그리는 것은 `LocalTeam`(0) 기준이다.
- 연출은 사건 크기에 맞춘다. 버튼은 누르면 눌린 모습과 소리가 난다. 실패한 누름도 받았다는 표시(빨간 번쩍임과 낮은 소리)를 낸다.
- Sandbox 장면은 계속 `AlwaysVisible`을 쓴다. 안개는 Skirmish 장면에만 켠다.
- `git add`에는 경로를 꼭 적는다(`Assets docs tools Packages ProjectSettings .gitignore`). `git add -A`를 쓰지 않는다(`My project/`가 있다).
- 커밋 작성자 주소는 `13573570+destory1984@users.noreply.github.com`. push 하지 않는다. 사용자가 열어 둔 Unity 에디터를 띄우거나 닫지 않는다.

## Review Focus

1. 큰 건물을 사거리 끝에서 치는 유닛: 건물 가운데가 시야 반경 바로 밖이어도 칠 수 있어야 한다. 시야에 1.5 여유를 더한다. (Task 2 `Tank_at_max_range_can_hit_enemy_hq`)
2. 안 보이는 적을 오른쪽 클릭: 공격 명령이 아니라 그 자리로 이동 명령이 되어야 한다. 숨은 적의 위치가 드러나면 안 된다. (Task 3 `Right_click_on_hidden_enemy_moves_instead`)
3. 기억된 적 건물이 안 보는 사이 부서짐: 예외 없이 사라진다. 다시 보기 전에는 "그때 본 모습"이 남지 않아도 된다(아래 결정). (Task 3 `Remembered_building_destroyed_while_unseen_no_exception`)
4. 작은지도 위 클릭: 카메라만 옮기고 전장 고르기·네모 끌기가 같이 일어나면 안 된다. 건물 놓기 중에도 마찬가지다. (Task 4 `Minimap_click_moves_camera_and_blocks_world`)
5. 맵 밖 좌표: 안개 질의는 "안 보임"을 돌려주고, 작은지도는 맵 끝으로 붙인다. 예외가 나면 안 된다. (Task 1 `Outside_map_is_never_visible`, Task 4 `World_to_minimap_clamps`)

결정: 안개판은 땅 높이(y=0.05)에 깐다. 그래서 바위와 능선은 까만 곳에서도 위로 보인다. 높이 띄우면 원근 때문에 보이는 원이 유닛과 어긋나기 때문이다. 기억된 적 건물은 실제 건물을 그대로 보여 주되 체력 막대는 숨긴다. 안 보는 사이 부서지면 바로 사라진다.

---

## 파일 짜임

```
Assets/Game/Core/Fog/FogGrid.cs          격자, 상태(Unseen/Explored/Visible), Reveal, 좌표 변환
Assets/Game/Core/UI/MinimapMath.cs       월드 ↔ 작은지도 좌표
Assets/Game/Core/UI/SelectionSummary.cs  고른 유닛을 종류별로 묶어 세기
Assets/Game/Runtime/Fog/FogOfWar.cs      두 진영 격자 갱신, IVisibilityQuery, 기억된 건물
Assets/Game/Runtime/Fog/FogPresenter.cs  안개판 텍스처, 숨김 레이어, 체력 막대 숨김
Assets/Game/Runtime/UI/Minimap.cs        작은지도(IMGUI), 카메라 이동, 이동 명령
Assets/Game/Runtime/UI/InfoPanel.cs      고른 유닛 정보 칸(IMGUI)
Assets/Game/Runtime/UI/UiSound.cs        코드로 만든 소리 조각과 재생
```

---

### Task 1: FogGrid (순수 로직)

**Files:**
- Create: `Assets/Game/Core/Fog/FogGrid.cs`
- Test: `Assets/Tests/EditMode/FogGridTests.cs`

**Interfaces:**
- Produces: `enum FogState { Unseen, Explored, Visible }`; `class FogGrid(Rect map, float cellSize)` with `int Width, Height`, `float CellSize`, `Rect Map`, `void BeginTick()` (지난번 Visible → Explored), `void Reveal(Vector2 center, float radius)` (가운데가 원 안에 드는 칸 → Visible), `FogState Get(int x, int z)`, `FogState At(Vector3 world)`, `bool IsVisible(Vector3 world)`, `bool IsExplored(Vector3 world)` (Explored 또는 Visible), `bool TryCell(Vector3 world, out int x, out int z)`.
- 상수: `FogGrid.DefaultCellSize = 2f`.

- [ ] **Step 1: 실패하는 테스트**

`FogGridTests` (map `Rect(0,0,200,200)`, cell 2 → 100×100):
- `Starts_unseen`: `At((50,0,50)) == Unseen`.
- `Reveal_marks_circle_visible`: `Reveal((50,50), 10)` → `(50,0,50)`과 `(58,0,50)` Visible, `(62,0,50)` Unseen.
- `Next_tick_turns_visible_into_explored`: Reveal 후 `BeginTick()` → `(50,0,50) == Explored`, `IsExplored` 참, `IsVisible` 거짓.
- `Outside_map_is_never_visible`: `IsVisible((-5,0,50))`, `IsVisible((250,0,50))` 거짓, `Reveal((0,0), 10)` 예외 없음, `TryCell((-1,0,0))` 거짓.
- `Width_and_height_round_up`: `new FogGrid(Rect(0,0,201,99), 2)` → Width 101, Height 50.

- [ ] **Step 2: 실행해 실패 확인** — `bash tools/test-all.sh` → 컴파일 오류(FogGrid 없음).
- [ ] **Step 3: 구현** — `FogState[]` 하나와 칸 좌표 반복. Reveal은 반경을 덮는 칸 상자만 돈다.
- [ ] **Step 4: 통과 확인** — EditMode 전부 통과.
- [ ] **Step 5: 커밋** — `git add Assets && git commit -m "feat: fog grid"`

### Task 2: FogOfWar (진영별 시야, 무기 규칙 연결)

**Files:**
- Create: `Assets/Game/Runtime/Fog/FogOfWar.cs`
- Modify: `Assets/Game/Runtime/Sandbox/SkirmishSetup.cs` (AlwaysVisible 대신 FogOfWar)
- Test: `Assets/Tests/PlayMode/FogTests.cs`

**Interfaces:**
- Consumes: `FogGrid`, `UnitRegistry.All`, `Unit.Def.sightRange`, `Visibility.Current`.
- Produces: `class FogOfWar : MonoBehaviour, IVisibilityQuery` with `const float TickSeconds = 0.2f`, `const float SightMargin = 1.5f`, `static FogOfWar Active`, `Rect Map` (공개 필드, 기본 0,0,200,200), `FogGrid Grid(int team)`, `void Refresh()` (즉시 다시 칠함, 테스트용으로도 씀), `bool IsVisibleTo(int team, Vector3 pos)`, `bool IsUnitVisibleTo(int team, Unit u)` (제 편이면 참. 건물은 발자국 네 귀퉁이나 가운데 중 하나라도 보이면 참), `bool IsRemembered(int team, Unit building)` (그 진영이 한 번이라도 본 적 건물이면 참), `event Action Refreshed`.
- OnEnable에서 `Visibility.Current = this`, `Active = this`. OnDisable에서 `AlwaysVisible`로 되돌리고 `Active = null`.
- 반경 = `sightRange + SightMargin`. 공사 중 건물도 시야를 낸다.
- 정적 상태는 `SubsystemRegistration`에서 `Active = null`로 되돌린다.

- [ ] **Step 1: 실패하는 테스트** — `FogTests` (TestArena, FogOfWar를 붙인 GameObject, Map `Rect(-30,-30,60,60)`):
  - `Far_enemy_is_not_visible_and_not_shot`: 우리 tank (−20,0,−20), 적 rifle (20,0,20). `Refresh()` 뒤 `IsUnitVisibleTo(0, rifle)` 거짓. 2초 뒤 rifle 체력이 그대로이다.
  - `Approaching_reveals_and_explored_stays`: 우리 rifle을 적 rifle 6칸 옆에 놓고 `Refresh()` → 보임. 우리 rifle을 멀리 옮기고 `Refresh()` → 그 자리는 `Grid(0).IsExplored` 참, `IsVisibleTo` 거짓.
  - `Tank_at_max_range_can_hit_enemy_hq`: 적 hq (10,0,0). 우리 tank를 hq 가장자리에서 8.5 떨어진 (−11.5,0,0)에 놓는다(가운데까지 21.5, 시야 10보다 멀다). 공격 명령 후 5초 안에 hq 체력이 줄어든다.
  - `Teams_have_separate_fog`: 적 rifle만 있는 곳은 `IsVisibleTo(1, …)` 참, `IsVisibleTo(0, …)` 거짓.
  - `Remembers_seen_enemy_building`: 적 power를 한 번 보이게 했다가 시야에서 뺀다 → `IsRemembered(0, power)` 참, `IsUnitVisibleTo(0, power)` 거짓.
- [ ] **Step 2: 실패 확인** — 컴파일 오류(FogOfWar 없음).
- [ ] **Step 3: 구현** — Update에서 `TickSeconds`마다 `Refresh()`. Refresh는 두 진영 격자에 `BeginTick()`을 부르고, 살아 있는 유닛마다 제 진영 격자에 Reveal한다. 그 뒤 적 건물 중 보이는 것을 진영별 `HashSet<Unit>`에 기억한다. `SkirmishSetup.Awake`는 같은 GameObject에 FogOfWar를 붙이고 `Refresh()`를 한 번 부른다(첫 프레임부터 기지가 보이게).
- [ ] **Step 4: 통과 확인** — `bash tools/test-all.sh` 전부 통과. Skirmish 테스트도 안개 아래에서 그대로 통과해야 한다.
- [ ] **Step 5: 커밋** — `feat: per-team fog of war drives weapon visibility`

### Task 3: FogPresenter (보이는 모습, 숨은 적 클릭 막기)

**Files:**
- Create: `Assets/Game/Runtime/Fog/FogPresenter.cs`
- Modify: `Assets/Editor/ProjectSetup.cs` (31번 레이어 이름 `FogHidden`), `Assets/Game/Runtime/Control/CommandController.cs`, `Assets/Game/Runtime/Feedback/HealthBar.cs`, `Assets/Editor/SkirmishSceneBuilder.cs`
- Test: `Assets/Tests/PlayMode/FogTests.cs`에 더함

**Interfaces:**
- Consumes: `FogOfWar.Active`, `Refreshed`, `IsUnitVisibleTo`, `IsRemembered`, `Grid(team)`.
- Produces: `class FogPresenter : MonoBehaviour` with `int LocalTeam = 0`, `Camera cam`, `const int HiddenLayer = 31`, `Texture2D FogTexture`, `static bool ShownToLocal(Unit u)` (FogPresenter가 없으면 늘 참).
- 안개판: 맵 크기의 Quad, y=0.05, `Sprites/Default` 재질, 텍스처 크기 = 격자 크기, Bilinear. 칸 알파: Unseen 1.0, Explored 0.55, Visible 0. 색은 검정.
- 적 유닛: 보이면 원래 레이어. 안 보이면 HiddenLayer(자식까지). 기억된 건물은 보이는 것처럼 둔다. 카메라 cullingMask에서 31을 뺀다.
- HealthBar: `FogPresenter.ShownToLocal(unit)`이 거짓이거나, 기억만 된 건물이면 막대를 숨긴다.
- CommandController: 맞은 적이 `ShownToLocal` 거짓이면 공격 대신 그 지점으로 이동.

- [ ] **Step 1: 실패하는 테스트**
  - `Hidden_enemy_moves_to_hidden_layer`: 적 rifle을 멀리 두고 `Refresh()` 뒤 한 프레임 → rifle의 layer == 31. 우리 유닛을 붙이면 원래 레이어로 돌아온다.
  - `Fog_texture_marks_unseen_black`: `FogTexture.GetPixel`로 우리 유닛 칸 알파 < 0.1, 먼 구석 알파 > 0.9.
  - `Right_click_on_hidden_enemy_moves_instead`: `CommandController.IssueAttack` 대신 쓰는 판단 함수 `CommandController.TargetFor(Unit hit, int team)`이 숨은 적에 null을 돌려준다. 보이는 적이면 그 유닛을 돌려준다.
  - `Remembered_building_destroyed_while_unseen_no_exception`: 기억된 적 power를 안 보는 사이 `Destroy` → 두 번의 Refresh 동안 오류 로그가 없다(`LogAssert.NoUnexpectedReceived()`).
- [ ] **Step 2: 실패 확인** — 컴파일 오류.
- [ ] **Step 3: 구현** — `Refreshed`가 올 때만 텍스처를 칠하고(`SetPixels32` 한 번, `Apply`), 레이어는 상태가 바뀐 유닛만 바꾼다. ProjectSetup은 TagManager의 `layers[31]`에 `FogHidden`을 적는다. 실행은 `tools/run-method.ps1 -Method Game.EditorTools.ProjectSetup.Run`. SkirmishSceneBuilder는 Game 오브젝트에 FogPresenter를 붙이고 다시 빌드한다.
- [ ] **Step 4: 통과 확인** — 전부 통과.
- [ ] **Step 5: 커밋** — `feat: fog overlay, hidden enemies and no clicks on unseen units`

### Task 4: 작은지도

**Files:**
- Create: `Assets/Game/Core/UI/MinimapMath.cs`, `Assets/Game/Runtime/UI/Minimap.cs`
- Modify: `Assets/Game/Runtime/UI/InputGate.cs` (`MinimapRect`, BlocksWorld가 그 안도 막음), `Assets/Editor/SkirmishSceneBuilder.cs`
- Test: `Assets/Tests/EditMode/MinimapMathTests.cs`, `Assets/Tests/PlayMode/MinimapTests.cs`

**Interfaces:**
- Produces: `static class MinimapMath` with `Vector2 WorldToMinimap(Vector3 world, Rect map, Rect screenRect)` (맵 밖은 끝에 붙임, 화면 좌표는 GUI 기준 y 아래로), `Vector3 MinimapToWorld(Vector2 gui, Rect map, Rect screenRect)`, `bool Contains(Rect screenRect, Vector2 gui)`.
- `class Minimap : MonoBehaviour` with `int LocalTeam`, `Camera cam`, `RtsCameraController camCtl`, `SelectionController selection`, `CommandController commands`, `const float Size = 200f`, `const float Margin = 8f`, `Rect ScreenRect` (화면 왼쪽 아래), `Texture2D Texture` (128×128, 0.25초마다 다시 칠함), `bool HandleClick(Vector2 gui, int button)` (왼쪽: `camCtl.JumpTo`, 오른쪽: 고른 유닛 이동 명령. 사각 밖이면 거짓).
- 그림: 땅색 바탕, 바위/능선 회색(시작할 때 Physics로 한 번 굽는다), 안개(Unseen 검정, Explored 반쯤 어둡게), 제 편 유닛·건물 진영 색 점(건물 3×3 픽셀), 보이는 적과 기억된 적 건물. 카메라가 보는 땅 네 귀퉁이를 흰 선으로 그린다.

- [ ] **Step 1: 실패하는 테스트**
  - `MinimapMathTests.World_to_minimap_corners`: map (0,0,200,200), rect (8, 100, 200, 200) → world (0,0,0) → (8, 300), (200,0,200) → (208, 100).
  - `World_to_minimap_clamps`: world (−50,0,250) → (8, 100).
  - `Minimap_round_trip`: (37,0,151) → gui → world 오차 0.01 이하.
  - PlayMode `Minimap_click_moves_camera_and_blocks_world` (Skirmish 장면): `HandleClick(rect 가운데, 0)` 뒤 `camCtl.Focus`가 (100,0,100)에서 2 이내. `InputGate.BlocksWorld(rect 가운데)` 참.
  - PlayMode `Minimap_shows_own_hq`: 0.5초 뒤 HQ 자리 픽셀이 진영 색에 가깝다(파랑 성분 > 빨강 성분).
- [ ] **Step 2: 실패 확인** — 컴파일 오류.
- [ ] **Step 3: 구현** — IMGUI로 텍스처와 선을 그린다. 입력은 OnGUI의 MouseDown/MouseDrag(왼쪽 끌기로 카메라 따라감)를 `HandleClick`으로 넘기고 `Use()`.
- [ ] **Step 4: 통과 확인** — 전부 통과.
- [ ] **Step 5: 커밋** — `feat: minimap with fog, units, camera box and click to move`

### Task 5: 고른 유닛 정보 칸

**Files:**
- Create: `Assets/Game/Core/UI/SelectionSummary.cs`, `Assets/Game/Runtime/UI/InfoPanel.cs`
- Modify: `Assets/Game/Runtime/Control/SelectionController.cs` (`SelectOnly(Func<Unit,bool>)` 더함), `Assets/Editor/SkirmishSceneBuilder.cs`
- Test: `Assets/Tests/EditMode/SelectionSummaryTests.cs`, `Assets/Tests/PlayMode/InfoPanelTests.cs`

**Interfaces:**
- Produces: `static class SelectionSummary` with `List<(UnitDef def, int count)> Group(IEnumerable<UnitDef> defs)` (많은 순, 같으면 displayName 순, null은 뺌).
- `class InfoPanel : MonoBehaviour` with `SelectionController selection`, `Rect ScreenRect` (작은지도 오른쪽부터 사이드바 왼쪽까지, 높이 120, 화면 아래), `string Describe()` (테스트용 글: 한 기면 "이름  HP 현재/최대" + 수확 트럭 "Load n/200" + 생산 건물 "Queue n", 여럿이면 "Tank x4, Rifle Infantry x2"처럼). 칸 안 클릭은 InputGate가 막는다(`InputGate.PanelRect`).
- 여럿일 때 묶음 단추를 누르면 그 종류만 남긴다(`selection.SelectOnly(u => u.Def == def)`).

- [ ] **Step 1: 실패하는 테스트**
  - `Group_counts_and_orders`: [tank, rifle, tank, null] → [(tank,2), (rifle,1)].
  - `Group_ties_by_name`: [rifle, aa] → aa(AA Vehicle)가 먼저.
  - PlayMode `Describes_single_and_group`: rifle 1기 고름 → `Describe()`에 "Rifle Infantry"와 "100/100". tank 2기 더 고름 → "Main Battle Tank x2".
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — 한 기: 이름, 체력 막대(초록 → 빨강), 수치. 여럿: 묶음 단추 줄. 정보는 OnGUI에서 그린다.
- [ ] **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: selection info panel`

### Task 6: 소리와 누름 표시 다듬기

**Files:**
- Create: `Assets/Game/Runtime/UI/UiSound.cs`
- Modify: `Assets/Game/Runtime/UI/Sidebar.cs`, `Assets/Game/Runtime/UI/PlacementGhost.cs`, `Assets/Editor/SkirmishSceneBuilder.cs`
- Test: `Assets/Tests/PlayMode/UiFeedbackTests.cs`

**Interfaces:**
- Produces: `enum UiCue { Click, Deny, Place, Coin }`; `class UiSound : MonoBehaviour` with `static void Play(UiCue cue)`, `static event Action<UiCue> Played`, `static AudioClip Clip(UiCue cue)` (코드로 만든 소리: Click 1200Hz 0.04초, Deny 140Hz 사각파 0.15초, Place 90Hz에서 50Hz로 내려가는 0.12초, Coin 1320Hz 다음 1760Hz 각 0.06초). 같은 소리는 0.05초 안에 다시 울리지 않는다. 사운드가 없는 배치 모드에서도 예외가 없어야 한다.
- Sidebar: 성공한 누름 → Click(또는 건물 단추면 Click), 실패한 누름(못 짓는 건물, 대기열 가득, 못 뽑는 유닛) → Deny와 빨간 번쩍임 0.15초. 우리 편 하역 → Coin.
- PlacementGhost: 놓기 성공 → Place, 못 놓는 자리 클릭 → Deny.

- [ ] **Step 1: 실패하는 테스트**
  - `Clips_have_expected_lengths`: Click 0.04초 ±0.005, Deny 0.15초 ±0.005.
  - `Failed_unit_click_denies` (Skirmish 장면): 병영 없이 `Sidebar.PressUnit(rifle)`(누름 처리를 OnGUI 밖으로 뺀 공개 메서드) → `Played`에 Deny가 오고 `Sidebar.IsDenied(rifle)` 참.
  - `Placing_plays_place`: `PlacementGhost.TryPlaceAt(spot)`(왼쪽 클릭 처리를 뺀 공개 메서드) 성공 → Place.
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — AudioSource 하나(카메라에 붙임)로 `PlayOneShot`. 클립은 처음 쓸 때 만든다.
- [ ] **Step 4: 통과 확인**
- [ ] **Step 5: 커밋** — `feat: ui sounds and deny feedback`

### Task 7: Skirmish 장면 묶기와 확인 사진

**Files:**
- Modify: `Assets/Editor/SkirmishSceneBuilder.cs`, `Assets/Tests/PlayMode/SkirmishTests.cs`

- [ ] **Step 1: 실패하는 테스트** — `Skirmish_has_fog_minimap_panel_and_sound`: 장면에 FogOfWar, FogPresenter, Minimap, InfoPanel, UiSound가 하나씩 있다. 적 HQ는 처음에 `IsUnitVisibleTo(0, …)` 거짓이다. 사진 `TestResults/skirmish-fog.png`을 남긴다(우리 기지는 밝고 둘레는 까맣다).
- [ ] **Step 2: 실패 확인**
- [ ] **Step 3: 구현** — 빠진 컴포넌트를 SkirmishSceneBuilder에 붙이고 `SkirmishSceneBuilder.Build`를 다시 돌린다.
- [ ] **Step 4: 통과 확인** — 전부 통과, 사진을 직접 열어 본다.
- [ ] **Step 5: 커밋** — `feat: skirmish scene with fog, minimap, info panel and sounds`
