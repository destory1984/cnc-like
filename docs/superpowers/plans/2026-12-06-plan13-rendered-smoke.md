# Plan 13: Rendered Smoke Check Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The Windows build check also proves the game draws: it renders one frame from the game camera, saves it as a PNG and fails if the picture is broken.

**Architecture:** Plan 12's smoke run uses `-nographics`, so a stripped or broken shader that shows as magenta, or a black screen, still passes. Plan 13 adds a second run of the built game with graphics (`-batchmode` only, no window) and `-shot <png>`. At the end of the run, SmokeRun renders `Camera.main` into a RenderTexture, saves the PNG and judges the pixels with a pure function `ShotCheck.Judge`. The build script runs the headless check first, then the rendered one.

**Tech Stack:** Unity 6000.3.27f1, URP, NUnit EditMode tests, PowerShell.

**Spec:** docs/superpowers/specs/2026-12-04-modern-rts-design.md (5.7 화면, 5.8 연출; 3 제약: placeholder shapes in team colors)

## Global Constraints

- Never launch or close the user's Unity editor; batch mode only. The built game runs with `-batchmode`, which opens no window.
- `git add` explicit paths only. LF line endings. Commit email `13573570+destory1984@users.noreply.github.com`.
- Repo docs: plain "다" style, numbers, no tilde.

## Review Focus

- A GPU-less machine: if a rendered run cannot create a graphics device, the script must say so and fail. It must not pass silently.
- A shot taken before the camera has drawn anything (frame 0) would be black: the shot is taken at the end of the run, after at least 1 s of frames.
- A legitimately dark map: the black-screen rule must allow a dark but drawn picture (fog). It requires 16 or more distinct colors, not brightness.
- Paths with spaces in `-shot` and `-logFile`: the script quotes them.
- A rendered run that never quits uses the same timeout and kill as the headless run.

---

### Task 1: ShotCheck verdict

**Files:**
- Create: `Assets/Game/Core/ShotCheck.cs` (namespace Game, no UnityEngine types beyond Color32)
- Test: `Assets/Tests/EditMode/ShotCheckTests.cs`

**Interfaces:**
- Produces: `public static string ShotCheck.Judge(Color32[] pixels)` returns null when the picture is fine, else a short reason.
- Produces: `public static Color32 ShotCheck.Magenta`.

Rules:
- Empty array → "no pixels".
- Pixels that are magenta make up more than 1% → "magenta (broken shader) N%". A pixel counts as magenta when r ≥ 200, b ≥ 200 and g ≤ 60.
- Fewer than 16 distinct colors → "flat picture (N colors)". Color quantised to 5 bits per channel before counting.

- [ ] Step 1: tests `Fine_picture_passes`, `Broken_shader_magenta_fails`, `Black_or_flat_picture_fails`, `Little_magenta_is_allowed` (0.5%), `Empty_fails`. Build the arrays in code (gradient = fine).
- [ ] Step 2: run `tools/run-tests.ps1 -Platform EditMode -Filter ShotCheck`. Expected: compile error (no ShotCheck).
- [ ] Step 3: implement.
- [ ] Step 4: same command. Expected: 5 passed.
- [ ] Step 5: commit `feat: ShotCheck judges a rendered frame`.

### Task 2: SmokeRun takes the shot; build script runs it

**Files:**
- Modify: `Assets/Game/Runtime/Match/SmokeRun.cs`
- Modify: `Assets/Tests/EditMode/SmokeRunTests.cs`
- Modify: `tools/build-windows.ps1`
- Modify: `README.md` (build section; minimap row "끌면 카메라도 따라 움직인다" only if the code does it)

**Interfaces:**
- Produces: `public static string SmokeRun.ParseShot(string[] args)` returns the path after `-shot`, or null.
- Consumes: `ShotCheck.Judge`.

- [ ] Step 1: test `Shot_path_comes_from_the_shot_argument`: `{"-shot","a b.png"}` → "a b.png"; no argument → null; `{"-shot"}` → null.
- [ ] Step 2: run EditMode filter SmokeRun. Expected: compile error.
- [ ] Step 3: implement ParseShot. At the end of the run, when a shot path is given: if `SystemInfo.graphicsDeviceType == Null` log `[smoke] shot: no graphics device` and fail. Else render `Camera.main` into a 1280x720 RenderTexture, ReadPixels into a Texture2D, write PNG, log `[smoke] shot <path> <reason or ok>`, and fail if Judge returns a reason. A missing Camera.main fails with a reason.
- [ ] Step 4: EditMode filter SmokeRun. Expected: 3 passed.
- [ ] Step 5: build-windows.ps1: put the run into a function `Invoke-Smoke($extraArgs, $logName)`; quote each argument; run headless (`-nographics`, Logs/smoke.log), then rendered (`-shot Logs/smoke.png`, Logs/smoke-render.log, 10 s). Fail if either fails.
- [ ] Step 6: run `tools/build-windows.ps1`. Expected: both runs print `ok`, script exit 0, Logs/smoke.png shows the base in team colors (open it and look).
- [ ] Step 7: wiring RED check: run the built exe by hand with `-batchmode -nographics -smoke 3 -shot x.png`. Expected: `[smoke] shot: no graphics device`, exit 1 (proves a shot failure fails the run).
- [ ] Step 8: README build section names both runs and the PNG. Commit `feat: build check renders a frame and judges it`.
