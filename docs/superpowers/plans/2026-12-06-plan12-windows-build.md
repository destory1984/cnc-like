# Plan 12: Playable Windows Build Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the project into something a person can play outside the editor: a Windows build of the Skirmish match, a smoke check that the built game starts a match and keeps running, and a README that says how to play and build.

**Architecture:** An editor method builds `Builds/Windows/CncLike.exe` from the Skirmish scene. A runtime `SmokeRun` component does nothing unless the player is started with `-smoke <seconds>`; then it logs the match state once a second and quits with exit code 0 if a match ran for that long with both sides alive, else 1. A script builds and runs the smoke check in batch mode.

**Tech Stack:** Unity 6000.3 (Windows standalone, Mono), C#, PowerShell.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md` (1: Windows PC only, mouse and keyboard; 5.5 controls).

## Global Constraints

- The build contains only the Skirmish scene (the sandbox is a dev tool).
- Product name `CncLike`, company `destory1984`; no personal paths or names in the build or README.
- `Builds/` stays git-ignored (already in `.gitignore`).
- README follows the user's doc rules: plain "~다" style, numbers instead of vague words, no tilde, → for ranges.

## Review Focus

1. Without `-smoke`, SmokeRun must do nothing in a normal game (no quit, no logging).
2. The smoke check must fail (exit 1) when the match is not running: no MatchController, the match ended early, or a side has no buildings at the end.
3. The build must not include test assemblies or the sandbox scene.
4. The build script must report a failed Unity build as a failure, not as success with an old exe.
5. README controls must match what the code actually binds (spec 5.5), checked against CommandController/SelectionController/camera code.

---

### Task 1: Build and smoke check

**Files:**
- Create: `Assets/Editor/WindowsBuild.cs`, `Assets/Game/Runtime/SmokeRun.cs`, `Assets/Tests/EditMode/SmokeRunTests.cs`, `tools/build-windows.ps1`
- Modify: `Assets/Editor/SkirmishSceneBuilder.cs` (adds SmokeRun to the scene), `ProjectSettings/ProjectSettings.asset` (product and company name, via the build method)

**Interfaces:**
- `SmokeRun.ParseSeconds(string[] args) -> float` (0 when `-smoke` is absent or not a positive number).
- `SmokeRun.Verdict(bool matchFound, MatchOutcome outcome, int buildings0, int buildings1) -> bool`: true only when a match exists, is still Ongoing, and both sides have buildings.
- `Game.EditorTools.WindowsBuild.Build()`: sets product/company, builds Skirmish only to `Builds/Windows/CncLike.exe`, exits non-zero on failure.

- [ ] **Step 1: Tests** `SmokeRunTests`: `ParseSeconds` for `{"-smoke","20"}` → 20, `{}` → 0, `{"-smoke"}` → 0, `{"-smoke","x"}` → 0, `{"-smoke","-5"}` → 0; `Verdict` true for (true, Ongoing, 3, 2), false for each of (false, …), (true, Victory, …), (true, Ongoing, 0, 2), (true, Ongoing, 3, 0).
- [ ] **Step 2: Run** `-Platform EditMode -Filter SmokeRun`. Expected: FAIL (missing type), then FAIL on stubs.
- [ ] **Step 3: Implement** SmokeRun and the build method; rebuild the Skirmish scene so it carries SmokeRun.
- [ ] **Step 4: Run** `tools/build-windows.ps1` (build, then `CncLike.exe -batchmode -nographics -smoke 30 -logFile ...`). Expected: build exit 0, smoke exit 0, log shows 30 once-a-second lines.
- [ ] **Step 5: Run** full suite. Expected: PASS.
- [ ] **Step 6: Commit** `feat: Windows build with a smoke check that a match runs`

### Task 2: README

**Files:**
- Create: `README.md`

- [ ] **Step 1:** Write the README: what the game is (1v1 against an AI under fog, 7 unit types, 7 buildings), controls as bound in code, how to build (`tools/build-windows.ps1`) and test (`bash tools/test-all.sh`, counts and time), requirements (Unity 6000.3.27f1), measured numbers (300 units: frame time from `TestResults/perf-300.json`; AI vs AI match length from plan 9/10 runs).
- [ ] **Step 2:** Check each control line against the code; check no tilde and no personal data (`git grep`).
- [ ] **Step 3: Commit** `docs: README with how to play, build and test`
