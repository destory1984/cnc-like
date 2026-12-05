# Plan 9: AI vs AI Full Match Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Prove spec goal 1 ("맵 1장에서 시작부터 승패가 날 때까지 한 판을 끝까지 할 수 있다") end to end: two AI opponents play the real Skirmish scene until one side has no buildings, and fix whatever stalls them.

**Architecture:** A PlayMode test loads the Skirmish scene, adds a second `AiController` for team 0 with the same definitions as the scene's team 1 AI, runs at a high time scale and logs a timeline (buildings, army, credits per side each game minute) to `TestResults/ai-vs-ai.json`. Any stall found becomes a fix with its own failing test.

**Tech Stack:** Unity 6000.3, C#, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-12-04-modern-rts-design.md`

## Global Constraints

- The AI keeps playing under fog (spec 5.6); the test must not switch fog off to make the match finish.
- Time scale at most 10, so movement and combat steps stay close to real play.
- The match must end within 40 game minutes.

## Review Focus

1. Both AIs build a base, an army, and attack: the timeline shows each side reaching at least a factory and 8 army units.
2. The match ends by `MatchController` (a side without buildings), not by the test's clock.
3. Neither AI stalls with money and nothing to do (credits above 3000 for 3 game minutes while its army is under 8).
4. The scene is unloaded after the test, so its MatchController and AIs cannot touch later tests.
5. The timeline file is written even when the test fails, so a stall can be read afterwards.

---

### Task 1: AI vs AI match test

**Files:**
- Create: `Assets/Tests/PlayMode/AiVsAiTests.cs`

- [ ] **Step 1: Test** `Two_ais_finish_a_match`: as described above; asserts outcome is not Ongoing within 40 game minutes, and both sides reached a factory and 8 army units at some point. Writes the timeline in a `finally`.
- [ ] **Step 2: Run** `-Filter "AiVsAi"`. Record the result and the timeline summary in the ledger.
- [ ] **Step 3:** If it fails, each stall found gets its own task below (a failing unit test that reproduces it, then the fix), added to this plan as Task 2, 3, ...
- [ ] **Step 4: Commit** `test: two AIs play a full skirmish to the end`
