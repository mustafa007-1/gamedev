# Hivewreck UI/UX Overhaul Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace every Hivewreck screen and add Settings, Level Select cards, How to Play,
Credits, a blurred Pause and Results, all built by an editor script and verified in Unity.

**Architecture:** Runtime behaviour lives in small scripts in `Assets/_Project/Runtime/UI/`.
Pure logic (settings, progress, formatting, navigation history) is unit-tested. An editor
builder in `Assets/_Project/Editor/UIOverhaul/` generates the prefab and scene hierarchy and
wires every reference. A capture tool renders each page in batch mode for review.

**Tech Stack:** Unity 2020.1.0f1, URP 8.2, uGUI with legacy `Text`, Input System 1.0.2,
Unity Test Framework 1.1.14, C# 7.3.

**Spec:** `docs/superpowers/specs/2026-12-22-ui-ux-overhaul-design.md`

**Execution:** Native (Mustafa: "continue, complete and push").

## Global Constraints

- C# 7.3. No C# 8 features. Every runtime file compiles against the Unity 2020.1 DLLs.
- All UI animation uses `Time.unscaledDeltaTime`.
- Keep the in-game page order: 0 Pause, 1 Victory, 2 Lose, 3 HUD (default). Settings is
  appended as 4. `GameManager.prefab` uses `gameVictoryPageIndex: 1` and
  `gameOverPageIndex: 2`.
- Main-menu page names: `MainPage`, `LevelSelectPage`, `SettingsPage`, `HowToPlayPage`,
  `CreditsPage`.
- Reference resolution 1920 × 1080, match 0.5. Body text at least 24 units, titles at
  least 56.
- Text ink must have at least 4.5:1 contrast against what is behind it.
- Commits are authored as Mustafa, with no AI attribution lines.

## Review Focus

1. Esc while paused on Settings: one Back step (to Pause), not a resume plus a back.
   Owned by Task 2, through the frame guard in `UINavigationHistory`.
2. Back on a root page (main menu, HUD, results) does nothing. Owned by Task 2's test
   `GoBack_OnRoot_ReturnsFalse`.
3. Saved settings outside their range (a hand-edited PlayerPrefs value) are clamped on
   load. Owned by Task 1's test `Load_ClampsOutOfRangeValues`.
4. Next Level from the last scene in Build Settings goes to MainMenu. Owned by Task 1's
   `LevelFlow.NextSceneIndex` test.
5. A page that opens with nothing selected (gamepad stranded). Owned by Task 7, the focus
   check in the capture tool.

---

### Task 1: Pure logic and its tests

**Files:**
- Create: `Runtime/UI/Logic/GameSettings.cs`, `Runtime/UI/Logic/LevelProgress.cs`,
  `Runtime/UI/Logic/ResultsFormat.cs`, `Runtime/UI/Logic/LevelFlow.cs`
- Test: `Assets/_Project/Tests/Editor/UILogicTests.cs`

**Interfaces (Produces):**
- `static class GameSettings`, with properties:
  - `float MasterVolume` [0,1], default 0.8
  - `float MusicVolume` [0,1], default 0.7
  - `float Sensitivity` [0.25,3], default 1
  - `bool InvertY`, default false
  - `bool Fullscreen`, default true
  - `int ResolutionIndex`, default −1 (meaning the current resolution)
  - plus `void Load()`, `void Save()`, `void ResetToDefaults()`, `void Apply()`,
    `event Action Changed`, and `float Clamp01(float)` style helpers.
  - PlayerPrefs keys are `settings.<name>`.
- `static class LevelProgress`: `int GetBest(string scene)` (−1 means never cleared) and
  `bool RecordClear(string scene, int score)` (true when it is a new best). The key is
  `best_<scene>`.
- `static class ResultsFormat`: `string Time(float seconds)` gives "mm:ss" and clamps
  negatives to 00:00.
- `static class LevelFlow`: `int NextSceneIndex(int current, int sceneCount)` returns
  `current + 1`, or 0 past the end.

- [ ] Write the tests: defaults, clamping on load, save and load round trip, new-best rule,
  time formatting (0, 59.9, 61, 3600), next index at the end. Each test cleans up its
  PlayerPrefs keys.
- [ ] Implement until the EditMode tests pass in batch mode.

### Task 2: Navigation (history, Back, transitions, feedback)

**Files:**
- Create: `Runtime/UI/Logic/UINavigationHistory.cs` (pure: `Push(int page, GameObject selected)`,
  `bool TryPop(out Entry)`, `Clear()`, `int Count`)
- Create: `Runtime/UI/UIScreenTransition.cs`, `Runtime/UI/UIBackHandler.cs`,
  `Runtime/UI/UIButtonFeedback.cs`
- Modify: `Runtime/UI/UIManager.cs`, to add:
  - `GoBack()`, `RestartLevel()`, `LoadNextLevel()`, `LoadMainMenu()`, `static UIManager Current`;
  - history pushes in `GoToPage`;
  - Esc while paused calls `GoBack`, which resumes when the history is empty;
  - one navigation per frame;
  - a frame capture before the pause page is shown.
- Test: `UILogicTests` covers history push and pop order, `TryPop` on empty, and `Clear`.

### Task 3: Settings at runtime

**Files:**
- Create: `Runtime/UI/SettingsScreen.cs`, `Runtime/UI/MusicVolume.cs`,
  `Runtime/UI/GameSettingsBootstrap.cs`
- Modify: `Controller/PlayerController.cs` and `Controller/CameraController.cs`:
  - multiply look speed by `GameSettings.Sensitivity`;
  - effective invert = `invert != GameSettings.InvertY`.

### Task 4: Results and progress hooks

**Files:**
- Modify: `Utility/GameManager.cs`:
  - add `int kills`, `float levelStartTime`, `void RegisterKill()`, `float LevelTime`,
    `bool lastClearWasNewBest`;
  - record per-level best in `LevelCleared`.
- Modify: `Health&Damage/Health.cs`: `Die()` calls `GameManager.instance.RegisterKill()`
  for objects not tagged Player.
- Create: `Runtime/UI/ResultsPanel.cs` (victory or defeat mode) and `Runtime/UI/LevelCard.cs`.

### Task 5: HUD

**Files:**
- Create: `Runtime/UI/HealthBar.cs` (a UIelement: radial fill, number, low-health pulse,
  lives pips from a fixed pool), `Runtime/UI/DamageVignette.cs`, `Runtime/UI/PauseBackdrop.cs`
- Reuse: `WeaponDisplay`, `ScoreDisplay`, `HighScoreDisplay`.

### Task 6: Editor builder

**Files:**
- Create in `Editor/UIOverhaul/`:
  - `UIOverhaulAssets.cs`: generated ring, pip, vignette and soft-rect textures; the
    level thumbnails rendered from each level's camera; materials, including a dark
    "Hive Shadow" HUD preset.
  - `UIFactory.cs`: page, panel, label, button (an instance of `UIButton.prefab`),
    slider, toggle, stepper row, image.
  - `MainMenuBuilder.cs`, `InGameBuilder.cs`, `SettingsBuilder.cs` (shared).
  - `UIOverhaulBuilder.cs`: menu and batch entry; backup; cleans up `MainMenu.unity`'s
    old scene pages and `pages` override; drops prefab-instance overrides whose target
    no longer exists in the level scenes.
- Modify `Editor/UISubsurface/`:
  - add the Hive Shadow preset;
  - make `EnsureMaterials` internal;
  - remove the old Apply and Revert menus, which the builder supersedes.

### Task 7: Verify in Unity, then document and ship

**Files:**
- Create: `Editor/UIOverhaul/UIOverhaulCapture.cs`. It renders every page of MainMenu and
  Level1 to `Screenshots/UI/`, and runs the focus check (each page's `defaultSelected`
  is set, active and interactable).
- Modify: `README.md` (UI section and screenshots), `docs/ui-subsurface.md` (the menu
  changes), `docs/PROJECT_STRUCTURE.md` (Tests folder).
- [ ] Compile: Roslyn runtime and editor checks, then a Unity batch compile with no errors.
- [ ] EditMode tests pass in batch mode.
- [ ] Build the UI in batch mode with no errors. Capture every page. Review the images.
  Measure contrast.
- [ ] Commit as Mustafa with no AI attribution, then push to origin/main.
