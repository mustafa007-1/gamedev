# Hivewreck

<p align="center"><img src="docs/logo.png" alt="Hivewreck logo" width="600"></p>

**A first-person shooter in Unity where you fight insect enemies across three levels and defeat the Hive Queen.**

Hivewreck is a 3D first-person shooter for Windows and the web, made as a team student project. The player moves through desert levels, collects keys to open gates, and fights spiders and wasps with three weapons.

![Unity](https://img.shields.io/badge/Unity-6000.3.29f1-000000?logo=unity)
![C#](https://img.shields.io/badge/C%23-9.0-239120?logo=csharp)
![Render pipeline](https://img.shields.io/badge/URP-17.3.0-4B4B4B)
![Platforms](https://img.shields.io/badge/builds-Windows%20%7C%20WebGL-blue)
[![Play in your browser](https://img.shields.io/badge/play-in%20your%20browser-FFB23E)](https://mustafa007-1.github.io/gamedev/)
![License](https://img.shields.io/badge/license-MIT-green)

> **Course / context:** Game Development (AIC 377) · BS Artificial Intelligence, Bahria University
> **Team of 3:** Abdullah Khan, Ammar Sultan, Mustafa Waheed (names from the game's About screen)
> **My role:** Project lead and core senior developer

**Play it in your browser:** <https://mustafa007-1.github.io/gamedev/> (desktop browser with keyboard and mouse, or a gamepad; the first load downloads about 30 MB)

![Hivewreck main menu](Screenshots/UI/menu_0_MainPage.png)

_The main menu with the painted terrain, light rig and colour grade, captured in Unity 6000.3.29f1. More screens are in [Interface](#interface)._

![Eight seconds of Level 1: the player strafes and fires the pistol, shoots down a spider and a wasp, and picks up health](docs/gameplay.gif)

_Eight seconds of Level 1 in Play Mode, recorded by `GameplayRecorder` (see [Record the gameplay GIF](#record-the-gameplay-gif)). An autopilot plays through the game's own input: it walks, aims at each creature's drawn body with the mouse-look maths and fires. In this clip its shots kill a ground-shooter spider and a flying-shooter wasp, and it picks up a health pack. The player is invincible for the clip._

---

## Contents

- [What it does](#what-it-does)
- [Key results](#key-results)
- [Features](#features)
- [System architecture](#system-architecture)
- [Levels and enemies](#levels-and-enemies)
- [Weapons and player](#weapons-and-player)
- [Animated-film art style](#animated-film-art-style)
- [Name and logo](#name-and-logo)
- [Interface](#interface)
- [Controls](#controls)
- [Tech stack](#tech-stack)
- [Repository structure](#repository-structure)
- [Getting started](#getting-started)
- [Deployment](#deployment)
- [Testing](#testing)
- [Limitations and next steps](#limitations-and-next-steps)
- [Author](#author)
- [License](#license)
- [Sources](#sources)

---

## What it does

| Question a player has | How the game answers it |
|---|---|
| What do I do in each level? | Fight enemies, collect keys or keycards to open locked gates, and reach the end of the level. |
| How do I win? | Clear the levels. Level 2 has the Hive Queen boss; when the boss is destroyed it calls `GameManager.LevelCleared()`. |
| What happens when I get hit? | You lose health. After a hit you are invincible for 3 seconds. At 0 health you lose a life and respawn at the last checkpoint after 3 seconds. |
| How do I recover? | Pick up health, ammo and extra-life items placed in the levels. |
| Is my progress kept? | Score, high score, lives and health are saved with Unity `PlayerPrefs` between levels and sessions. |
| Can I play without installing Unity? | Yes, in a desktop browser: the Web build is on GitHub Pages at <https://mustafa007-1.github.io/gamedev/>. Builds are not stored on `main`; to make your own, see [Make a build](#make-a-build). |

---

## Key results

This is a game, not a model, so there are no accuracy scores. The table lists what was counted or run in this repository.

| Measure | Value | Condition / how it was measured |
|---|---|---|
| **Scripts that compile** | **0 errors, 0 warnings** | Every script in `Assets/_Project` (80 game scripts plus editor tools and tests), compiled by Unity 6000.3.29f1 in batch mode |
| Lines of game code | 8,656 | All 80 `.cs` files in `Assets/_Project/Runtime`, counted with `wc -l` |
| **Automated tests** | **75 of 75 pass** | Unity Test Framework, EditMode, run in batch mode on Unity 6000.3.29f1 |
| **UI focus check** | **Pass on all 10 screens** | `UIOverhaulCapture`: every screen with controls (9; the HUD has none) opens with one selected, and no explicit navigation leaves the screen |
| Playable scenes | 4 | Main menu plus 3 levels, all enabled in Build Settings |
| Enemies placed in levels | Level 1: 40 · Level 2: 1 boss · Level 3: 8 | Counted from prefab instances in the scene files; spawners add more during play |
| Enemy spawners placed | Level 1: 7 · Level 2: 4 · Level 3: 3 | Counted from prefab instances in the scene files |
| Directional lights | 3 | A warm key light, a cool fill and a warm bounce in `Lights.prefab` |
| **Painted terrain layers** | **8 of 8** | The shared terrain layers used by all four terrains, painted by `AnimatedFilmTerrainStyler` |
| **Materials on the stylized shader** | **All opaque game materials** | 68 `.mat` files, plus every material inside the game's model files, switched as they import. 1 transparent material uses URP Lit. |
| **Animated enemy models** | **5 of 5** | Spiders and wasps from Quaternius' Easy Animated Enemy Pack (CC0), with idle, move, attack and death animations |
| **Gun models** | **3 of 3** | Pistol, shotgun and electro gun use Kenney Blaster Kit models (CC0) with matching HUD icons |

---

## Features

- **Three levels and a boss:** a main menu, three levels and the Hive Queen boss in Level 2, with victory and defeat screens.
- **Five enemy types:** ground melee, ground shooter, flying shooter, flying self-destructing, and the boss. Spiders walk the ground and wasps fly, each with idle, move, attack and death animations; see [Levels and enemies](#levels-and-enemies). Enemies can need line of sight before they move or attack.
- **Spawners:** four spawner prefabs create enemies during play.
- **Three player weapons:** pistol, shotgun (20 pellets per shot) and electro gun, with chunky toy-blaster models from the Kenney Blaster Kit and matching HUD icons. You switch with `1` / `2`, the mouse wheel or gamepad shoulder buttons.
- **Ammo, health and lives:** pickups for ammo (one type per weapon), health, extra lives and keys.
- **Keys and gates:** key and keycard pickups go onto a key ring that opens matching doors.
- **Checkpoints:** a checkpoint moves the player's respawn point.
- **Saved progress:** score, high score, lives and health are stored in `PlayerPrefs`.
- **Levels unlock in order:** Level 1 is always open. Clearing it opens Level 2, and clearing Level 2 opens Level 3. A locked card shows a padlock and says which level to clear first.
- **Keyboard, mouse and gamepad:** all input goes through the Unity Input System.
- **Animated-film art style:** painted terrain, a warm key / cool fill light rig, lavender haze, a painted sky and a colour grade in every scene; the stylized shader on every opaque material, models included; squash and stretch on enemies and spawners. See [Animated-film art style](#animated-film-art-style).
- **Smooth controls:** mouse look is independent of frame rate, movement eases in and out, and enemies and projectiles are interpolated between physics steps. Fast projectiles sweep ahead each physics step, so they can't skip past a thin target.
- **Name and logo:** the logo is the main-menu title, the app icon and a splash-screen logo. See [Name and logo](#name-and-logo).
- **Interface:** main menu, level select, settings, how-to-play, credits, pause and results screens, and a HUD. Every screen works with a gamepad. See [Interface](#interface).

---

## System architecture

```mermaid
flowchart LR
    Input[InputManager<br/>Unity Input System] --> Player[PlayerController<br/>CameraController]
    Input --> Shooter[Shooter]
    Shooter --> Gun[Gun]
    Gun --> Ammo[AmmoTracker]
    Gun --> Proj[Projectile + Damage]
    Enemy[Enemy subclasses<br/>Ground / Flying / Turret / Hive] --> Attacker[EnemyAttacker<br/>Melee / Ranged / Explosive]
    Attacker --> Proj
    Spawner[EnemySpawner] --> Enemy
    Proj --> Health[Health]
    Health --> Ragdoll[RagdollHandler]
    Health --> Squash[SquashStretch]
    Health --> GM[GameManager]
    Pickups[Pickups<br/>Health / Ammo / Life / Key] --> Health
    Pickups --> Ammo
    Pickups --> Keys[KeyRing] --> Door[Door]
    Checkpoint[Checkpoint] --> Health
    GM --> UI[UIManager + UI elements]
    GM --> Prefs[(PlayerPrefs)]
    LevelLoad[LevelLoadTrigger] --> Scenes[SceneManager]
```

`InputManager` reads the Input System actions. The player's `Shooter` fires the equipped `Gun`, which spawns projectiles that carry a `Damage` component. Anything with a `Health` component (player, enemies, spawners) takes that damage and reports to the `GameManager`, which updates the UI and saves progress to `PlayerPrefs`. When an enemy dies, `RagdollHandler` turns it into a ragdoll and plays the creature's death animation.

---

## Levels and enemies

Counts come from prefab instances in each scene file. Spawners create more enemies at runtime.

| Placed in scene | Level 1 | Level 2 | Level 3 |
|---|---|---|---|
| Ground melee | 14 | 0 | 2 |
| Ground shooter | 7 | 0 | 3 |
| Flying shooter | 12 | 0 | 1 |
| Flying self-destructing | 7 | 0 | 2 |
| Boss (Hive Queen) | 0 | 1 | 0 |
| Enemy spawners | 7 | 4 | 3 |
| Health pickups | 11 | 4 | 6 |
| Extra-life pickups | 7 | 3 | 2 |
| Ammo pickups (all types) | 21 | 6 | 8 |
| Keycards | 2 | 0 | 1 |

### Creatures

![The five enemies, left to right: ground melee spider, ground shooter spider, flying shooter wasp, self-destructing wasp, Hive Queen](docs/creatures.png)

| Enemy | Prefab | Model (Quaternius Easy Animated Enemy Pack) | Colour |
|---|---|---|---|
| Ground melee | `GroundMelee.prefab` | Spider | Charcoal with red eyes |
| Ground shooter | `GroundShooterEnemy.prefab` | Spider | Teal |
| Flying shooter | `FlyingShooterEnemy.prefab` | Wasp | Yellow and black |
| Flying self-destructing | `FlyingSelfDestructingEnemy.prefab` | Wasp | Ember orange |
| Boss (Hive Queen) | `Boss.prefab` | Wasp | Violet |

`Tools → Creature Models → Swap In Quaternius Creatures` (`Assets/_Project/Editor/CreatureModels/CreatureModelSwapper.cs`) sets up the five enemy prefabs and can be run again with the same result:

- **Fit:** each creature is scaled to the enemy's body size. Spiders stand on the ground; wasps are centred on the body. A `Creature Model` object holds that place and size.
- **Animation:** one animator controller per enemy in `Content/Animation/Creatures/`, driven by the idle, move and attack states that `Enemy.cs` sets. Wasps use their flying loop for idle and move.
- **Death:** when the ragdoll starts, `RagdollHandler` plays the creature's death animation and hangs the model on the body part that falls.
- **Hit area:** each creature's own skinned mesh is its hit area (`CreatureHitArea`). It is posed as the creature is drawn before a shot can reach it, so a shot hits exactly where the creature appears, legs and wings included. The pose is cooked on a background job and costs under 1 ms on the main thread.
- **Collision:** physics colliders, ragdoll parts, NavMesh agents and attack points sit on hidden parts under each creature. Player shots pass these parts and stop only at the hit area. The `PlayerProjectile` and `EnemyHitArea` layers keep the two apart (`CreatureHitAreaBuilder`).
- **Colours:** tinted copies of the models' materials in `Content/Materials/Creatures/`, on the stylized shader.

---

## Weapons and player

| Weapon | Prefab | Shot | Fire delay | Spread |
|---|---|---|---|---|
| Pistol | `PlayerPistol.prefab` | 1 projectile | 0.02 s | 0° |
| Shotgun | `Shotgun_C.prefab` | 20 icicle projectiles | 1 s | up to 2.5° |
| Electro gun | `Electro Gun.prefab` | 1 lightning shot (`LightningFireEffect.prefab`) | 0.02 s | 0° |

These values come from the weapon prefabs. `Shooter.prefab` turns on ammo use for two of the three weapons.

| Weapon | Model (Kenney Blaster Kit) | HUD icon |
|---|---|---|
| Pistol | `blaster-c` | `Art/UI/WeaponIcons/PistolIcon.png` |
| Shotgun | `blaster-q` | `Art/UI/WeaponIcons/ShotgunIcon.png` |
| Electro gun | `blaster-d` | `Art/UI/WeaponIcons/ElectroGunIcon.png` |

`Tools → Gun Models → Swap In Kenney Blasters` (`Assets/_Project/Editor/GunModels/GunModelSwapper.cs`) fits each blaster to its gun:

- **Barrel:** along the gun's long axis, with the muzzle where shots leave the barrel.
- **Size:** fitted to the gun's length and height, then shrunk to 65 %, because blocky models look larger on screen.
- **HUD icons:** rendered from the models.

It can be run again with the same result.

| Player setting | Value |
|---|---|
| Move speed | 20, reached in 0.08 s on the ground and 0.1 s in the air |
| Look speed | 5 on both axes; mouse look follows the mouse movement each frame, stick look is a rate per second |
| Jump power | 8 (double jump allowed; the late-jump window is set to 0 s on the player prefab) |
| Health | starts at 3, maximum 5 |
| Lives | starts at 3, maximum 5 |
| Invincibility after a hit | 3 s |
| Respawn delay | 3 s |

---

## Animated-film art style

The look is inspired by modern CG feature animation: soft light, coloured shadows and springy motion. It uses only general art-style techniques and no characters, logos or assets from any film.

| Part | File | What it does |
|---|---|---|
| Stylized shader | `Assets/_Project/Content/Shaders/AnimatedFilm/AnimatedFilmLit.shader` | Soft wrapped light, lavender shadows, a warm glow where light turns to shadow, a soft rim light and small soft highlights. Uses URP Lit property names, so any material can go back to URP Lit. |
| Material converter | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmMaterialConverter.cs` | Puts opaque URP Lit and Simple Lit `.mat` files in `Assets/_Project` on the stylized shader and records each material's URP shader, so it can be switched back. Skips transparent materials. |
| Model materials | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmModelMaterialPostprocessor.cs` | Materials inside model files can't be edited as files, and extracting them would break the prefabs that point at them, so this import postprocessor puts them on the stylized shader as the models under `Content/Art/` import. |
| Scene styler | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmSceneStyler.cs` | Key/fill/bounce lights, a blue-to-warm ambient gradient, distance fog, a sky material and a colour grade (bloom, saturation, warm white balance, split toning, vignette). |
| Terrain painter | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmTerrainStyler.cs` | Generates a tileable painted texture for each of the 8 terrain layers (apricot sand with ripple crests, rose-clay dirt, terracotta cliffs in bands) into `Art/Terrain Textures and Layers/Painted/`, with no normal maps. Each level keeps its own painted layout. |
| Prefab setup | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmPrefabSetup.cs` | Adds `SquashStretch` to enemies and spawners that can take damage, and turns on post-processing for the player camera. |
| Settings | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmPalette.cs` | Every colour and number used above, in one file. |
| Squash and stretch | `Assets/_Project/Runtime/Animation/SquashStretch.cs` | A springy squash on hit and a pop-in when an object appears. It keeps volume, and it scales only the model, so colliders keep their size. |
| Bouncing pickups | `Assets/_Project/Runtime/Pickups/PickupAnimation.cs` | Pickups bounce like a rubber ball, each starting at a random point in its bounce. Untick `bounce` for a gentle hover. |

Main settings (from `AnimatedFilmPalette.cs`):

| Setting | Value |
|---|---|
| Key light | warm (1.00, 0.87, 0.70), intensity 1.15, soft shadows, shadow strength 0.65 |
| Fill light | cool (0.60, 0.70, 1.00), intensity 0.3, no shadows |
| Bounce light | warm (1.00, 0.68, 0.50), intensity 0.15, no shadows |
| Fog | linear, 45 to 300 units, lavender (0.62, 0.64, 0.82) |
| Terrain tiling | sand every 18 m, dirt every 14 m, cliffs every 16 m; 512 × 512 textures |
| Bloom | threshold 0.95, intensity 0.55, scatter 0.72 |
| Colour adjustments | exposure +0.15, contrast +6, saturation +18, white balance +6 |
| Vignette | intensity 0.22, smoothness 0.45 |

---

## Name and logo

<p align="center"><img src="docs/icon.png" alt="Hivewreck icon" width="160"></p>

The name says what you do: break into the insect hive and take down its queen. Web searches in December 2026 found no other game with this exact title. That is not a trademark check.

The emblem is a hexagonal honeycomb badge with antennae, a cheeky bug face and a crack running through the rim. Its colours match the animated-film palette: warm amber-to-coral, dark plum outlines, mint antenna tips and cream sparkles. The lettering uses Sofachrome.

| Where | What it uses |
|---|---|
| Main menu title | `TitleLogo`, an Image showing the logo (300 × 72, aspect kept), in `Assets/_Project/Content/Prefabs/UI/UIManagerMainMenu.prefab` |
| Product name | `productName` in `ProjectSettings/ProjectSettings.asset` is `Hivewreck` (window title and default build name) |
| App icon | Default icon for all platforms: `Assets/_Project/Content/Art/UI/Logo/Hivewreck_Icon.png` (1024 × 1024) |
| Splash screen | `Hivewreck_Logo.png` as a splash-screen logo for 2 seconds |
| README | `docs/logo.png` and `docs/icon.png` |

| File | Size | Use |
|---|---|---|
| `Assets/_Project/Content/Art/UI/Logo/Hivewreck_Logo.png` | 2048 × 493 | Horizontal logo, imported as a UI sprite |
| `Assets/_Project/Content/Art/UI/Logo/Hivewreck_Icon.png` | 1024 × 1024 | Emblem only, used as the app icon |
| `Tools/Logo/make_logo.py` | — | Pillow script that draws both images. Run `python Tools/Logo/make_logo.py "Assets/_Project/Content/Art/UI/sofachrome rg.ttf" <out_dir>` to redraw them. |

---

## Interface

Every screen is built from code by an editor tool, so the layout is rebuilt rather than edited by hand. Settings are saved, and every screen works with a gamepad.

| | |
|---|---|
| ![Level select](Screenshots/UI/menu_1_LevelSelectPage.png) | ![Settings](Screenshots/UI/menu_2_SettingsPage.png) |
| ![HUD in Level 1](Screenshots/UI/ingame_3_InGamePage.png) | ![HUD in Level 2 with the boss bar](Screenshots/UI/level2_hud.png) |
| ![Pause menu](Screenshots/UI/ingame_0_PausePage.png) | ![Level cleared](Screenshots/UI/ingame_1_VictoryPage.png) |

_Captured in Unity 6000.3.29f1 at 1920 × 1080 by `Tools → Hivewreck UI → Capture UI Screenshots`. All 15 captures, including 1280 × 720 and 2560 × 1080 versions, are in `Screenshots/UI/`._

### Screens

| Screen | What it has |
|---|---|
| Main menu | Logo, tagline, New Game, Level Select, Settings, How to Play, Credits, Quit, and the best score |
| Level select | One card per level with a picture of the level and its best score, or "Not cleared yet". Levels 2 and 3 show a padlock and "Clear Level 1 first" / "Clear Level 2 first" until the level before them is cleared; a locked card can be selected but not started. |
| Settings | Master and music volume, look sensitivity, invert look, fullscreen, resolution, and Reset. Values are saved in `PlayerPrefs` and applied at start-up. |
| How to play | Keyboard and gamepad controls, and the goal of each level |
| Credits | Team, course, font and model credits |
| Pause | Resume, Settings, Restart, Main Menu, Quit, over a blurred copy of the frame |
| Level cleared / Wrecked | Score for the level, best score, kills and time, with Next Level, Restart or Retry, and Main Menu. A "New best" tag shows when you beat your best score. |
| HUD | Health ring (turns coral and pulses below 30 %), lives, score and best score, weapon and ammo, a coral flash when you take damage, and the boss bar in Level 2 |

### How it works

- **Screen stack:** `UIManager` remembers which screen you came from. Esc or the gamepad B button goes back one screen and restores the button you had selected. On the HUD, Esc or Start pauses the game.
- **Gamepad and keyboard:** every screen opens with one control selected. Navigation is set by hand, so focus never jumps to a hidden screen. Moving the mouse over a button selects it too.
- **Look:** panels and buttons use the subsurface UI shader, described in [docs/ui-subsurface.md](docs/ui-subsurface.md). Headings and buttons use Fredoka SemiBold, and body text and the HUD use Nunito Bold. Both are SIL Open Font License fonts from Google Fonts, cut to fixed weights from their variable versions. The colours are the logo's honey, coral, plum and cream.
- **Scaling:** the canvas scales by height, so every aspect ratio, 21:9 included, keeps the full 1080 units of height.
- **Pause:** pausing sets `Time.timeScale` to 0, so all UI animation uses unscaled time.
- **Text contrast:** measured on the captures against the median background beside each label (WCAG 2.x). Body and hint text measure 6.3–12.7 : 1, button labels 10.7 : 1 and honey headings 4.6–6.4 : 1. The boss name sits over open sky, so it has a plum outline (14.7 : 1 against the outline).

### Rebuild the interface

1. Open the project in Unity 6000.3.29f1.
2. Choose **Tools → Hivewreck UI → Build Full UI**. It builds both UI prefabs, styles the boss bar, hooks the music up to the volume setting and cleans stray overrides out of the four scenes.
3. Choose **Tools → Hivewreck UI → Capture UI Screenshots** to redraw `Screenshots/UI/` and run the focus check.

The first build copies every file it changes into `_StyleBackup/UIOverhaul/`, which Git ignores. **Restore UI From Backup** puts those copies back. Objects a scene adds under a UI screen, such as the Level 2 boss bar, are kept on the screen of the same name.

---

## Controls

From `Assets/_Project/Content/Prefabs/Input/InputActions.inputactions`:

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Look | Mouse | Right stick |
| Fire | Left mouse button | Right trigger |
| Jump | Space | South button |
| Next / previous weapon | `1` / `2`, mouse wheel | Right / left shoulder |
| Pause | Esc | Start |
| Back (menus) | Esc | East button (B / Circle) |

---

## Tech stack

| Layer | Tools |
|---|---|
| Engine | Unity 6000.3.29f1 (Unity 6.3) |
| Language | C# (Unity's Mono runtime) |
| Rendering | Universal Render Pipeline 17.3.0 (Forward path), Shader Graph (effect shaders), HLSL (stylized shader) |
| Input | Unity Input System 1.20.1 |
| UI | Unity UI (uGUI) 2.0.0 with legacy `Text`; fonts Fredoka and Nunito |
| Other packages | Timeline 1.8.13, Unity Test Framework 1.6.0 (75 EditMode tests) |
| Third-party plugin | Google Mobile Ads Unity plugin (imported; no game script calls it) |
| Builds | Windows (x86 player), WebGL (Gzip) |

---

## Repository structure

```text
SpaceShooter/
├── Assets/
│   ├── _Project/
│   │   ├── Runtime/             # Gameplay systems and 80 C# scripts
│   │   ├── Editor/              # Unity Editor automation (art style, UI builder, gun and creature models, gameplay recorder, Web build)
│   │   ├── Tests/Editor/        # EditMode tests for settings, progress, screen history, gameplay maths, model wiring and hit areas
│   │   └── Content/
│   │       ├── Scenes/          # MainMenu, Level1, Level2, Level3
│   │       ├── Prefabs/         # Player, enemies, guns, pickups, environment, lights, UI
│   │       ├── Art/             # Models, animations, textures and UI art (third-party models in Art/ThirdParty/)
│   │       ├── Animation/       # Creature animator controllers
│   │       ├── Audio/           # Music and sound effects
│   │       ├── Materials/       # Project material instances
│   │       ├── Rendering/       # URP assets and rendering configuration
│   │       ├── Shaders/         # Project shaders and shader graphs
│   │       ├── Terrains/        # Terrain data
│   │       └── Layers/          # Terrain layers
│   ├── GoogleMobileAds/         # Third-party plugin (not used by game code)
│   ├── ExternalDependencyManager/
│   ├── Plugins/
│   └── UniversalRenderPipelineAssets/  # URP quality settings and presets the project uses
├── docs/                        # Logo, icon, gameplay GIF and images used in this README
├── Tools/Deploy/build-web.bat   # Command-line Web (WebGL) build into Build/Web
├── Tools/Logo/make_logo.py      # Draws the logo and icon
├── Tools/Media/frames_to_gif.py # Turns recorded gameplay frames into docs/gameplay.gif
├── Screenshots/                 # Scene screenshots; UI/ holds the interface captures
├── Packages/manifest.json       # Unity package list
└── ProjectSettings/             # Unity project settings (Unity version, quality, input)
```

---

## Getting started

### Requirements

- Unity **6000.3.29f1** (from `ProjectSettings/ProjectVersion.txt`), installed through Unity Hub
- The Windows Build Support and Web Build Support modules, to make builds
- Git LFS, for the images, fonts and models

### Open the project in Unity

1. Clone the repository:

   ```bash
   git clone https://github.com/mustafa007-1/gamedev.git
   ```

2. In Unity Hub, choose **Add** and pick the project folder. Open it with Unity 6000.3.29f1.
3. Open `Assets/_Project/Content/Scenes/MainMenu.unity` and press Play.

### Make a build

Builds are not stored in the repository (`Build/` is in `.gitignore`). In Unity choose **File → Build Profiles**, pick Windows or Web, and press **Build**. From the command line, a Windows build is:

```bash
Unity.exe -batchmode -quit -projectPath . -buildWindows64Player Build/Windows/Hivewreck.exe
```

A Web build goes to `Build/Web`. In Unity choose **Hivewreck → Build → Web (WebGL)**, or close Unity and run `Tools/Deploy/build-web.bat` (it calls `BuildTools.WebBuild.BuildFromCommandLine` and writes `Logs/web-build.log`):

```bash
Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod BuildTools.WebBuild.BuildFromCommandLine -logFile Logs/web-build.log
```

### Apply the animated-film art style

The project already has the style applied. To apply it again, for example after adding materials:

1. Back up the project folder first. The tool edits materials and prefabs and saves every scene.
2. In Unity, choose **Tools → Animated Film Look → Convert Whole Project**.
3. Check the Console for shader or script errors, then press Play.

| Command | What it does |
|---|---|
| `Tools → Animated Film Look → Convert Whole Project` | Runs the steps below (materials, lights, terrain, prefabs, scenes) and saves the scenes listed in Build Settings |
| `Steps → 1. Convert Materials` | Puts opaque URP Lit materials on the stylized shader and reimports the models |
| `Steps → 2. Restyle Lights Prefab` | Builds `Lights.prefab` as key/fill/bounce lights |
| `Steps → 3. Add Squash & Stretch + Camera Post-Processing to Prefabs` | Adds `SquashStretch` to damageable enemies and spawners, and turns on post-processing for prefab cameras |
| `Steps → 4. Style Open Scene` | Ambient light, fog, sky and colour grade for the open scene only, without saving |
| `Steps → 5. Repaint Terrain Layers` | Generates the painted terrain textures and applies them to the 8 terrain layers |
| `Revert Materials to URP` | Puts the `.mat` files back on their recorded URP shader (model materials follow the postprocessor) |

From the command line:

```bash
# Scene ambiance: lights, terrain, sky, fog and grade
Unity.exe -batchmode -projectPath . -executeMethod AnimatedFilmLookTools.AnimatedFilmLookMenu.ApplyAmbianceFromCommandLine

# Materials and prefabs (steps 1 and 3)
Unity.exe -batchmode -projectPath . -executeMethod AnimatedFilmLookTools.AnimatedFilmLookMenu.ConvertMaterialsFromCommandLine
```

Run **Build Full UI** with `-forceThumbnails` afterwards so the level cards match the scenes.

### Record the gameplay GIF

`Tools → Media → Record Gameplay Frames` (`Assets/_Project/Editor/Media/GameplayRecorder.cs`) works like this:

- It opens Level 1 and enters Play Mode at a fixed 15 frames per second.
- An autopilot plays through `InputManager`: it heads for the nearest bug or hive, turns with the same maths as mouse look and strafes. It aims at the centre of the creature's drawn mesh (its hit area) and fires only within 2.5° of it.
- Recording starts once a bug is within 35 m (or after 40 s). It saves 8 seconds of the player camera, with the HUD, to `Logs/GameplayFrames/`.
- The player is invincible for the recording. Nothing in the project is saved.
- When it finishes, the log names the bugs the autopilot aimed at and the ones that died, for example `6 bugs aimed at, killed: GroundShooterEnemy 1, FlyingShooterEnemy 2`.

```bash
# Unity must not have the project open; leave out -quit, the recorder exits by itself
Unity.exe -batchmode -projectPath . -executeMethod MediaTools.GameplayRecorder.RecordFromCommandLine

# Needs Pillow (pip install pillow)
python Tools/Media/frames_to_gif.py Logs/GameplayFrames docs/gameplay.gif --width 600 --fps 15
```

---

## Deployment

The Web build is live on GitHub Pages: **<https://mustafa007-1.github.io/gamedev/>**

| Item | Value |
|---|---|
| Host | GitHub Pages, served from the `gh-pages` branch (build files only, not Git LFS) |
| Build | Unity 6000.3.29f1, WebGL, 4 scenes, Gzip with decompression fallback |
| Size | About 28 MB to download (`Web.data` 18 MB, `Web.wasm` 11 MB) |
| Works on | Desktop browsers with WebGL 2, played with keyboard and mouse or a gamepad (tested in Chrome). Phones are not supported: there are no touch controls. |

A Web build is a static site: `index.html` plus compressed files. Decompression fallback is on in Player Settings, so a host doesn't need to send special compression headers.

To update the live game:

1. Make a Web build (see [Make a build](#make-a-build)).
2. Copy the contents of `Build/Web` over the files on the `gh-pages` branch, keeping `index.html`'s page title and link-preview tags, `og.png`, `TemplateData/icon.png` and `.nojekyll`.
3. Commit and push `gh-pages`. Pages updates within a few minutes.

---

## Testing

There are two checks, both run by Unity 6000.3.29f1 in batch mode. Both compile every script first, so a compile error fails them.

```bash
# EditMode tests (Unity must not have the project open)
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults tests.xml

# Interface captures and focus check: exits with 0 on pass, 2 on a focus failure
Unity.exe -batchmode -projectPath . -executeMethod UIOverhaulTools.UIOverhaulCapture.CaptureFromCommandLine
```

| Suite | What it checks | Files | Result |
|---|---|---|---|
| Script compile (Unity 6000.3.29f1) | Game scripts, editor tools and tests | all in `Assets/_Project` | 0 errors, 0 warnings |
| EditMode tests (`Assets/_Project/Tests/Editor/UILogicTests.cs`) | Settings load, save, clamp and reset; best scores per level; results formatting; next-level order; resolution list; screen history; level unlock order | 1 | 25 of 25 pass |
| EditMode tests (`Assets/_Project/Tests/Editor/GameplayTests.cs`) | Mouse look the same at 60 and 240 fps; stick look as a rate per second; movement easing reaches full speed in the set time; projectile sweep stops at a target with `Health` and not at a wall | 1 | 6 of 6 pass |
| EditMode tests (`Assets/_Project/Tests/Editor/ModelSwapTests.cs`) | For the 5 enemy and 3 gun prefabs: each enemy's animator has the booleans its `Enemy` sets and a clip in every state; the death state is reachable and plays on the creature model; only the creature or blaster model draws, and no animation clip can switch on a hidden mesh | 1 | 23 of 23 pass |
| EditMode tests (`Assets/_Project/Tests/Editor/HitAreaTests.cs`) | Layers: the hit area meets only shots and explosions; player shots are on their own layer; shots pass each enemy's hidden body and stop at its hit area; the hit area damages its enemy and is not part of the ragdoll; mid-stride, the hit area covers at least 99% of the creature's drawn outline from three sides, posed in under 2 ms on the main thread | 1 | 21 of 21 pass |
| UI focus check (`UIOverhaulCapture`) | All 10 screens: each screen with controls opens with one selected (the HUD has none); explicit navigation stays on the screen; every button has an action | 2 scenes | Pass |

What this does **not** cover:

- The stylized shader on a phone. It renders in the editor captures on Windows (no magenta, banded shading), but no mobile GPU was tried.
- The shotgun and electro gun models in a running game. Only the pistol, which is equipped at the start, appears in the captures; the other two are fitted by the same code.
- Gameplay beyond the recorded clip. The gameplay recorder plays 8 seconds of Level 1 in Play Mode. No level has been played through to the end in an automated run. The clip shows a spider dying, but not every creature's death animation has been watched in play.
- Unlocking in a real run. The unlock rules are tested; clearing a level in play and seeing the next card open was not tried.

---

## Limitations and next steps

- **No published build:** builds are not stored in the repository and none is published, so the game is played in the editor or from a local build. Publishing builds as GitHub Release assets would keep them out of the repository.
- **Few gameplay tests:** 6 tests cover look, movement easing and the projectile sweep, 23 check the model wiring and 21 the hit areas; the other 25 cover the interface and level unlocking. Play-mode tests for `Health`, `Gun` reloads and `AmmoTracker` would catch regressions.
- **Interface not played with a real gamepad:** the focus check runs in the editor. Moving through every menu with a gamepad in a running game is still to do.
- **Some scenery lets shots through:** a projectile stops only at a collider with a `Health` component. Walls and rocks meant to block shots carry an always-invincible `Health`; scenery without one lets shots pass. Giving every blocking piece a `Health` would close the gaps.
- **Mobile performance unknown:** post-processing and the shader work have not been measured on a phone, and the Google Mobile Ads plugin suggests a mobile target was planned.
- **Level pieces are simple shapes:** the levels get their look from materials, light and motion. Rounder level models would be the next step toward the full style.
- **Kills don't add to the score:** nothing calls `GameManager.AddScore`, so the score stays at 0 during play, as in the GIF. Kills and time are still counted for the results screen; the best score stays at 0 with it. Calling `AddScore` when an enemy's `Health` reaches 0 would fix it.
- **Squash on death:** an enemy that dies in the middle of a squash keeps that squash as it falls, so it can look slightly sheared.
- **Hit areas in a crowd:** each creature's hit area is posed only when a shot's path comes near it, so the cost grows with the number of creatures a burst passes. It has been measured on one creature at a time, not with a full wave on screen.

---

## Author

**Mustafa Waheed** · 01-136232-101 · [@mustafa007-1](https://github.com/mustafa007-1) · [LinkedIn](https://www.linkedin.com/in/mustafawaheed) · BS Artificial Intelligence, Bahria University

Team members: Abdullah Khan, Ammar Sultan, Mustafa Waheed (project lead and core senior developer).

Repository: [github.com/mustafa007-1/gamedev](https://github.com/mustafa007-1/gamedev)

---

## License

The team's code and original assets are released under the [MIT License](LICENSE). Copyright (c) 2025-2026 Mustafa Waheed, Abdullah Khan and Ammar Sultan.

Third-party items in the project keep their own licences and are not covered by the MIT License:

| Item | Location | Licence |
|---|---|---|
| Google Mobile Ads Unity plugin | `Assets/GoogleMobileAds/` | Apache License 2.0 (`Assets/GoogleMobileAds/LICENSE`) |
| Fredoka font (headings and buttons) | `Assets/_Project/Content/Art/UI/Fonts/Fredoka-SemiBold.ttf` | SIL Open Font License 1.1 (`Fonts/Fredoka-OFL.txt`); a fixed-weight cut of the variable font from [Google Fonts](https://github.com/google/fonts/tree/main/ofl/fredoka) |
| Nunito font (body text and HUD) | `Assets/_Project/Content/Art/UI/Fonts/Nunito-Bold.ttf` | SIL Open Font License 1.1 (`Fonts/Nunito-OFL.txt`); a fixed-weight cut of the variable font from [Google Fonts](https://github.com/google/fonts/tree/main/ofl/nunito) |
| Sofachrome font (logo lettering) | `Assets/_Project/Content/Art/UI/sofachrome rg.ttf` | The font author's licence; source in `Assets/_Project/Content/Art/UI/Font Source.txt` |
| Kenney Blaster Kit 2.1 (gun models) | `Assets/_Project/Content/Art/ThirdParty/KenneyBlasterKit/` | CC0 1.0, public domain (`KenneyBlasterKit/License.txt`); from [kenney.nl](https://kenney.nl/assets/blaster-kit). Credit is not required, but it is given in the game's credits. |
| Quaternius Easy Animated Enemy Pack (spider and wasp models) | `Assets/_Project/Content/Art/ThirdParty/QuaterniusEasyEnemies/` | CC0 1.0, public domain (`QuaterniusEasyEnemies/License.txt`); from [quaternius.itch.io](https://quaternius.itch.io/animated-easy-enemies). Credit is not required, but it is given in the game's credits. |
| URP settings and presets | `Assets/UniversalRenderPipelineAssets/` | Unity's terms for package content |

---

## Sources

- [Unity 6.3 manual](https://docs.unity3d.com/6000.3/Documentation/Manual/index.html)
- [Universal Render Pipeline 17 documentation](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/manual/index.html)
- [Unity Input System documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/index.html)
- [Google Mobile Ads Unity plugin](https://github.com/googleads/googleads-mobile-unity)
- [Kenney Blaster Kit](https://kenney.nl/assets/blaster-kit)
- [Quaternius Easy Animated Enemy Pack](https://quaternius.itch.io/animated-easy-enemies)
