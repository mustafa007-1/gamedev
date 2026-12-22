# Hivewreck UI/UX overhaul: design

Date: 2026-12-22. Status: design approved by Mustafa in conversation ("yes add new screens, go ahead").

## Intent

Replace Hivewreck's UI with a complete, modern one. Today every screen is the same grey
see-through box with stacked green buttons. The aim is a game that looks finished in
screenshots and in a short demo, for the AIC 377 course submission and the GitHub
portfolio. It must also be pleasant to play: readable, quick to move through, and usable
with mouse, keyboard and gamepad.

## Goals

1. Redesign every existing screen: main menu, level select, about, instructions, HUD,
   pause, victory and defeat.
2. Add the screens and features the game is missing:
   - a Settings screen (audio, controls, display), saved between sessions;
   - victory and defeat results with score, best score, kills and time;
   - a level select with a card per level showing its best score;
   - a visual How to Play page instead of a text wall;
   - a pause screen with a blurred game behind it, plus Restart and Settings.
3. One visual language: the subsurface wax/ice material from `docs/ui-subsurface.md` for
   buttons, cards and panels; uGUI `Text` (see "Changes during the build"); the logo's
   amber, coral and plum colours.
4. Every screen works without a mouse. Something is focused when a screen opens, Back
   (Esc, or gamepad B) goes up one level, and the focus ring is always visible.
5. Screens animate in and out with a short fade-and-slide, and still animate while paused.

## Non-goals

- Key rebinding, localisation, UI Toolkit, and new music or sound effects.
- Hand-painted art. Icons and shapes are generated or drawn by the shader.
- Changes to gameplay rules, except the two small hooks the results screen needs (a kill
  counter and a level timer).

## Anti-goals (failure even if it "works")

- HUD that covers the action or makes the crosshair hard to find.
- Text below 4.5:1 contrast, or body text below 18 px at 1080p.
- Breaking the existing flow: GameManager's victory and defeat page indices, pause, the
  lives and health carried in PlayerPrefs between levels, or level loading.
- A menu that strands a gamepad player with nothing selected.

## Constraints

- Unity 2020.1.0f1, URP 8.2, uGUI, Input System 1.0.2 (`InputSystemUIInputModule` is
  already used), TextMeshPro 3.0.0-preview.1 (installed, not yet set up), C# 7.3.
- The 2020.1 canvas keeps only the first two components of each UV channel. The
  subsurface shader's vertex layout already accounts for this.
- Pause sets `Time.timeScale = 0`, so all UI animation uses unscaled time.
- `GameManager` addresses pages by index (`gameVictoryPageIndex`, `gameOverPageIndex`)
  and `UIManager` has `pausePageIndex` and `defaultPage`. Keep that API working.
- The main menu's sub-pages (about, instructions, level select) live in
  `MainMenu.unity`. The main page lives in `UIManagerMainMenu.prefab`. The in-game pages
  live in `UIManagerInGame.prefab`, which every level scene uses.
- Unity is installed (`C:/Users/ANIS/Unity/Editors/2020.1.0f1`). The project last failed
  to compile only because the Input System package could not download. The registry is
  reachable now.
- Git is the safety net: the current UI is committed (`1ecc2d6`). Nothing is committed
  without Mustafa asking.

## Approaches considered

| Approach | Trade-off | Verdict |
|---|---|---|
| **A. Editor "UI builder" script** creates the whole UI hierarchy (prefabs and the main-menu pages) from C#. It runs from a menu or in batch mode, and the result is checked with rendered screenshots. | More code up front. In return the build is repeatable and reviewable, and nobody hand-edits Unity YAML. Designers can still tweak the generated prefabs in the Inspector afterwards. | **Chosen** (my call; Mustafa handed over the how) |
| B. Edit the prefab and scene YAML files directly | No editor step, but very fragile: file IDs, nested prefab overrides, persistent listeners. One mistake corrupts a scene. | Rejected |
| C. Build the UI at runtime from code on `Start` | No asset edits, but nothing is visible in the editor, layout is hard to tweak, and every scene pays the build cost. | Rejected |

## Screen flow

```
Main menu ─┬─ Play ──────────────► Level 1
           ├─ Level Select ─► [Level 1 | Level 2 | Level 3] cards ─► level
           ├─ Settings ─► Audio · Controls · Display
           ├─ How to Play
           ├─ Credits
           └─ Quit

In game: HUD ─ Esc/Start ─► Pause ─┬─ Resume
                                   ├─ Restart level
                                   ├─ Settings (same screen as the main menu's)
                                   └─ Main menu
         Hive destroyed ─► Victory results ─► Next level / Retry / Main menu
         Out of lives   ─► Defeat results  ─► Retry / Main menu
```

Back always returns to the screen you came from: `UIManager` keeps a history stack, and
`GoToPage(index)` keeps its meaning. On level 3, Victory shows "Main menu" in place of
"Next level".

## What each screen looks like (1920 × 1080 reference)

- **Main menu.** The 3D menu scene stays visible. On the left: the Hivewreck logo, then a
  column of six Honey Wax buttons (Play, Level Select, Settings, How to Play, Credits,
  Quit). Bottom-left shows the version and the course line; bottom-right shows the best
  score. No full-screen box.
- **Level select.** A "Select Level" title and three Alabaster cards side by side. Each card
  shows the level screenshot (from `Screenshots/`), "Level N", its name, and "Best: N" (or
  "Not played"). Selecting a card loads the level.
- **Settings.** One panel with three groups:
  - Audio: master and music volume sliders, each showing 0–100 %;
  - Controls: mouse sensitivity (0.25×–3×) and an invert-Y toggle;
  - Display: fullscreen toggle and a resolution dropdown.
  Changes apply immediately and are saved to PlayerPrefs. A "Reset to defaults" button.
- **How to Play.** A two-column table of keys and actions, with key caps drawn as small
  wax chips, plus a one-paragraph objective. The content comes from the current
  instructions text and `InputManager`'s bindings.
- **Credits.** The team (Mustafa Waheed: project lead and core developer; Abdullah Khan;
  Ammar Sultan), the course (Game Development, AIC 377, Bahria University) and the asset
  credits from the current About page.
- **HUD.**
  - Bottom-left: a curved health bar (radial fill) with the number inside, and life pips
    beside it. Below 30 % health it pulses coral.
  - Bottom-right: the weapon icon and a large ammo count.
  - Top-right: the score.
  - Centre: the existing crosshair.
  - Taking damage flashes a red vignette at the screen edges for 0.35 s.
  - All of it is event-driven. The current destroy-and-rebuild of icons on every update
    goes away.
- **Pause.** The last game frame, blurred and dimmed, behind a centred Alabaster panel:
  "Paused" with Resume, Restart, Settings and Main Menu.
- **Victory and defeat.** A results card: the title ("Hive destroyed" or "You were
  overrun"), score, best score (with a "New best!" tag), kills and time (mm:ss), then the
  buttons for that outcome.

## Technical design (the parts decided)

- **Builder.** `Assets/_Project/Editor/UIOverhaul/` holds a `UIOverhaulBuilder` (menu
  **Tools > Hivewreck UI > Build Full UI**, plus a batch-mode entry point). Small
  factory helpers (button, card, slider, toggle, dropdown, label, panel) keep it
  readable. It:
  - rebuilds the page children of both UIManager prefabs and the main-menu pages in
    `MainMenu.unity`;
  - wires `UIManager.pages`, the page indices on GameManager and UIManager, each page's
    `defaultSelected`, and button `onClick` listeners as persistent listeners;
  - sets the CanvasScaler to 1920 × 1080, match 0.5;
  - copies the files it changes to `_StyleBackup/UIOverhaul/` before the first run.
- **Fonts.** Headings and buttons use the game's `sofachrome rg.ttf`; body text uses
  Unity's built-in Arial. Both through uGUI `Text` (see "Changes during the build").
- **New runtime scripts** (`Assets/_Project/Runtime/UI/`), each small and single-purpose:
  - `UIScreenTransition`: CanvasGroup fade plus a 24-unit slide, about 0.2 s, unscaled.
  - `UINavigation`: the Back/Cancel handler that forwards to `UIManager.GoBack()`.
  - `GameSettings`: a static PlayerPrefs-backed store with defaults and `Apply()`.
    Volume goes through `AudioListener.volume`; display through `Screen`.
  - `SettingsScreen`: binds the controls to `GameSettings`.
  - `MusicVolume`: on music AudioSources. The builder finds them by their clip, one of
    the three files in `Content/Audio/Music`.
  - `LevelCard`, `ResultsPanel`, `HealthBar`, `AmmoCounter`, `DamageVignette`,
    `PauseBackdrop` (captures the frame and blurs it by repeated downsampling).
- **Changes to existing scripts**, kept minimal:
  - `UIManager`: animated page switches, a history stack and `GoBack()`, `Restart()`.
    Existing method signatures are kept.
  - `GameManager`: a kill counter, a level start time, per-level best score
    (`best_<sceneName>`) saved in `LevelCleared`, and a `RegisterKill()` called from
    `Health.Die()` for non-player deaths.
  - `PlayerController` and `CameraController`: multiply the look speed by the sensitivity
    setting, and invert Y.
- **Tests.** EditMode tests (Unity Test Framework 1.1.14, already in the package cache)
  cover:
  - `GameSettings`: defaults, clamping, save and load;
  - results formatting: time as mm:ss, the "New best" rule;
  - the UIManager history stack: Back from nested pages, Back at the root does nothing.
  The tests run in batch mode.
- **Verification on the real project, in batch mode.**
  1. Packages resolve and everything compiles.
  2. The builder runs.
  3. A capture harness renders every page to PNG at 1920 × 1080.
  4. A focus check opens each page and fails if nothing is selected.
  5. Contrast is measured on the captures.

## Calls made while checking the design (Claude's, for Mustafa to check)

- **Next level** loads the next scene in Build Settings order (`buildIndex + 1`), or the
  main menu after Level 3. Today only Level 1's scene sets its Next Level target. Level 2's
  Next Level falls back to the prefab default, "MainMenu", which is a bug this fixes.
- **Restart** reloads the current scene. The lives and health saved in PlayerPrefs are only
  written when a level is cleared, so a restart begins with the values the level started
  with. That is the existing rule.
- **Play** keeps the current New Game behaviour: load Level 1 (`LevelLoadButton`).
- Existing click and navigation effects (`UIManager.CreateClickEffect`,
  `CreateNavigationEffect`) stay wired to every new button.
- The Unity Test Framework (1.1.14) is already in `Packages/manifest.json`.

## Left to the builder (implementer)

- Exact spacing, font sizes (at least 18 px body and 36 px titles at 1080p) and animation
  curves, within the look above.
- Icon shapes (life pip, key-cap chip, weapon fallback), drawn by the shader or
  generated as small textures.
- Level names on the cards. If the project has none, "Level 1", "Level 2" and "Level 3"
  with no subtitle.

## Changes during the build

- **Text stays uGUI `Text`, not TextMeshPro.** TMP 3.0.0-preview.1 was never set up in
  the project, and every existing UI element (score, ammo, health) uses `Text`. Keeping
  one text system kept the change smaller and the HUD elements unchanged.
- **No separate Back handler.** `UIManager` polls the cancel action of the
  `InputSystemUIInputModule` (Esc, gamepad East) and calls `GoBack()`, so no
  `UINavigation` / `UIBackHandler` component exists.
- **Scene additions are carried over.** Level 2 adds the boss health bar under the old
  HUD page. The builder lifts such objects out before it rebuilds the UI prefab, then
  puts them under the new page of the same name, so scene references such as the bar's
  `targetHealth` are kept.
