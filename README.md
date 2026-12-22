# Hivewreck

<p align="center"><img src="docs/logo.png" alt="Hivewreck logo" width="600"></p>

**A first-person shooter in Unity where you fight insect enemies across three levels and defeat the Hive Queen.**

Hivewreck (working title: *Insect Planet*) is a 3D first-person shooter for Windows and the web, made as a team student project. The player moves through desert levels, collects keys to open gates, and fights ground and flying insects with three weapons.

![Unity](https://img.shields.io/badge/Unity-6000.3.29f1-000000?logo=unity)
![C#](https://img.shields.io/badge/C%23-9.0-239120?logo=csharp)
![Render pipeline](https://img.shields.io/badge/URP-17.3.0-4B4B4B)
![Platforms](https://img.shields.io/badge/builds-Windows%20%7C%20WebGL-blue)
![License](https://img.shields.io/badge/license-MIT-green)

> **Course / context:** Game Development (AIC 377) · BS Artificial Intelligence, Bahria University
> **Team of 3:** Abdullah Khan, Ammar Sultan, Mustafa Waheed (names from the game's About screen)
> **My role:** Project lead and core senior developer

![Hivewreck main menu](Screenshots/UI/menu_0_MainPage.png)

_The main menu with the painted terrain, light rig and colour grade, captured in Unity 6000.3.29f1. More screens are in [Interface](#interface)._

![Eight seconds of Level 1: spiders and wasps close in while the player strafes and fires the pistol](docs/gameplay.gif)

_Eight seconds of Level 1 in Play Mode, recorded by `GameplayRecorder` (see [Record the gameplay GIF](#record-the-gameplay-gif)). An autopilot plays through the game's own input: it walks, aims with the mouse-look maths and fires. The player was made invincible for the clip._

---

## Contents

- [What it does](#what-it-does)
- [Key results](#key-results)
- [Features](#features)
- [What changed since the first version](#what-changed-since-the-first-version)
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
| How do I win? | Clear the levels. Level 2 has the Hive Queen boss; when the boss object is destroyed it calls `GameManager.LevelCleared()`. |
| What happens when I get hit? | You lose health. After a hit you are invincible for 3 seconds. At 0 health you lose a life and respawn at the last checkpoint after 3 seconds. |
| How do I recover? | Pick up health, ammo and extra-life items placed in the levels. |
| Is my progress kept? | Score, high score, lives and health are saved with Unity `PlayerPrefs` between levels and sessions. |
| Can I play without installing Unity? | Not from this repository: builds are not stored in Git. Make one with Unity 6 (see [Make a build](#make-a-build)). |

---

## Key results

This is a game, not a model, so there are no accuracy scores. The table lists what was counted or run in this repository.

| Measure | Value | Condition / how it was measured |
|---|---|---|
| **Scripts that compile** | **0 errors, 0 warnings** | Every script in `Assets/_Project` (79 game scripts plus editor tools and tests), compiled by Unity 6000.3.29f1 in batch mode |
| Lines of game code | 8,405 | All 79 `.cs` files in `Assets/_Project/Runtime`, counted with `wc -l` |
| **Automated tests** | **54 of 54 pass** | Unity Test Framework, EditMode, run in batch mode on Unity 6000.3.29f1 |
| **UI focus check** | **Pass on all 10 screens** | `UIOverhaulCapture`: every screen with controls (9; the HUD has none) opens with one selected, and no explicit navigation leaves the screen |
| Playable scenes | 4 | Main menu plus 3 levels, all enabled in Build Settings |
| Enemies placed in levels | Level 1: 40 · Level 2: 1 boss · Level 3: 8 | Counted from prefab instances in the scene files; spawners add more during play |
| Enemy spawners placed | Level 1: 7 · Level 2: 4 · Level 3: 3 | Counted from prefab instances in the scene files |
| **Active directional lights** | **First version: 6 · Now: 3** | `Lights.prefab` after `Tools → Animated Film Look`, applied on this branch |
| **Terrain layers repainted** | **8 of 8** | The shared terrain layers used by all four terrains, repainted by `AnimatedFilmTerrainStyler` |
| **Materials switched to the stylized shader** | **First version: 0 · Now: all opaque game materials** | 68 `.mat` files converted by the tool, plus every material inside the game's model files, switched as they import. 1 transparent material stays on URP. |
| **Guns with new models** | **3 of 3** | Pistol, shotgun and electro gun use Kenney Blaster Kit models (CC0); stats, fire points and animators unchanged |
| **Enemies with new models** | **5 of 5** | Spiders and wasps from Quaternius' Easy Animated Enemy Pack (CC0), with idle, move, attack and death animations; behaviour, colliders and ragdolls unchanged |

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
- **Animated-film art style:** painted terrain, a warm key / cool fill light rig, lavender haze, a new sky and a colour grade in every scene; the stylized shader on every opaque material, models included; squash and stretch on enemies and spawners. See [Animated-film art style](#animated-film-art-style).
- **Smoother controls:** mouse look no longer depends on frame rate, movement eases in and out instead of snapping, and enemies and projectiles are interpolated between physics steps.
- **Name and logo:** the game is now called Hivewreck. The logo is the main-menu title, the app icon and a splash-screen logo. See [Name and logo](#name-and-logo).
- **New interface:** a rebuilt main menu, level select, settings, how-to-play, credits, pause and results screens, and a new HUD. Every screen works with a gamepad. See [Interface](#interface).

---

## What changed since the first version

The first version is the Unity 2020.1 game shown in `Screenshots/` (the scene captures; `Screenshots/UI/` shows the current game). These changes were made after it.

| Problem in the first version | Now |
|---|---|
| Holding the trigger on an empty gun started a new reload coroutine every frame. | `Gun.cs` tracks `isReloading` and starts one reload at a time. The flag resets in `OnDisable`, so switching weapons mid-reload can't lock the gun. |
| The UI was not refreshed when a reload finished. | `Gun.Reload` calls `GameManager.UpdateUIElements()` when it finishes. |
| An enemy's ragdoll could be switched on twice when it died (`Health.Die` called `EnableRagdoll` in two places). | `RagdollHandler.EnableRagdoll` now ignores any call after the first. |
| Pickups spun by adding to their Euler angles each frame, and all pickups bobbed in step. | `PickupAnimation` rotates with `Transform.Rotate` and starts each pickup at a random point in its bounce. |
| Six equal directional lights from every side flattened all shading. | The editor tool rebuilds them as a warm key light with soft shadows, a cool fill and a warm bounce. The other three are switched off, not deleted. |
| No scene had a post-processing volume, and the player camera had post-processing off. | The editor tool adds a global volume to each scene and turns post-processing on for the cameras. |
| The four terrain files were stored in Git with line-ending conversion (`*.asset text eol=lf`), which removed bytes from the binary data, so a fresh clone could not load the terrain. | `.gitattributes` marks binary-serialised terrain, NavMesh and lighting assets as `binary`, and the original terrain files are restored. |
| The terrain used photographic textures with normal maps, tiled every 2 m. | Painted, tileable textures (soft colour bands, sand ripples, rock strata with plum shadow lines) tiled every 14–18 m, with no normal maps. |
| On a 21:9 screen the main menu's best-score line ran into the Quit button. | The UI canvas scales by height, so every aspect ratio keeps the full 1080 units of height. |
| Every level could be started from Level Select. | Levels unlock in order (see [Features](#features)). |
| The project was on Unity 2020.1.0f1 with URP 8.2. | It now runs on Unity 6000.3.29f1 (Unity 6.3) with URP 17.3. Obsolete API calls were updated. |
| Mouse look multiplied the per-frame mouse movement by `Time.deltaTime`, so turning got slower as the frame rate went up. | `LookMath.Degrees` uses the mouse movement as it comes (it is already per frame) and turns gamepad sticks at a rate per second. At 60 fps the mouse feels the same as before. |
| Level 3's player turned 4× faster sideways than up and down (`lookSpeed` 20 on the prefab, 5 in Levels 1–2). | The player prefab uses 5, matching the other levels and the vertical look. |
| The player reached full speed, and stopped, in a single frame. | `MovementMath.Accelerate` eases to full speed in 0.08 s on the ground and 0.1 s in the air. |
| Enemy and projectile rigidbodies were not interpolated, so they juddered between physics steps at high frame rates. | Both use `RigidbodyInterpolation.Interpolate`. |
| Projectiles are triggers, which get no continuous collision, so a fast shot could skip past a thin target. | Each physics step `Projectile.SweptStep` casts ahead and stops on the first target it would pass. Walls without `Health` still let shots through as before. |
| Guns were thin, untextured placeholder meshes, and the HUD showed a flat orange outline. | Kenney Blaster Kit models fitted to each gun's old size and fire point, with HUD icons rendered from the models. The old meshes' renderers are removed; their objects and the gun animator stay. |
| After the gun swap the old pistol reappeared, large, whenever it fired: its idle and shoot animations switch its renderers back on, so switching them off was not enough. | The swap tools remove the old renderers instead, and a test fails if any animation could switch an old mesh back on. Found by watching the recorded gameplay. |
| The insects were the team's first low-poly models, and for three of the five the `Enemy` script drove no animation (their idle, move and attack names were blank). | Animated spiders and wasps from Quaternius' Easy Animated Enemy Pack (CC0), driven by the enemies' own idle, move and attack states, plus a death animation when the ragdoll starts. |

Earlier versions of every changed file are in the Git history.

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

`InputManager` reads the Input System actions. The player's `Shooter` fires the equipped `Gun`, which spawns projectiles that carry a `Damage` component. Anything with a `Health` component (player, enemies, spawners) takes that damage and reports to the `GameManager`, which updates the UI and saves progress to `PlayerPrefs`.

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

### Creature models

![The five enemies, left to right: ground melee spider, ground shooter spider, flying shooter wasp, self-destructing wasp, Hive Queen](docs/creatures.png)

| Enemy | Prefab | Model (Quaternius Easy Animated Enemy Pack) | Colour |
|---|---|---|---|
| Ground melee | `GroundMelee.prefab` | Spider | Original (charcoal, red eyes) |
| Ground shooter | `GroundShooterEnemy.prefab` | Spider | Teal |
| Flying shooter | `FlyingShooterEnemy.prefab` | Wasp | Original (yellow and black) |
| Flying self-destructing | `FlyingSelfDestructingEnemy.prefab` | Wasp | Ember orange |
| Boss (Hive Queen) | `Boss.prefab` | Wasp | Violet |

`Tools → Creature Models → Swap In Quaternius Creatures` (`Assets/_Project/Editor/CreatureModels/CreatureModelSwapper.cs`) does the swap and can be run again:

- **Fit:** it scales each creature to the old model's largest size. Spiders stand on the old model's feet; wasps sit at its centre. A `Creature Model` object keeps that place and size, so a re-run gives the same result.
- **Animation:** it builds an animator controller per enemy in `Content/Animation/Creatures/`. The enemy's own idle, move and attack states drive it, so `Enemy.cs` is unchanged. Wasps use their flying loop for idle and move.
- **Death:** `RagdollHandler` gained an optional death animator. When the ragdoll starts it plays the creature's death animation and hangs the model on the body part that falls.
- **What stays:** the old ragdoll parts, colliders, NavMesh agents and attack points stay, so the gameplay is unchanged. Only the old meshes' renderers are removed.
- **Colours:** tinted copies of the models' materials go in `Content/Materials/Creatures/`. The models' own materials are switched to the stylized shader on import, and the copies keep it.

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

`Tools → Gun Models → Swap In Kenney Blasters` (`Assets/_Project/Editor/GunModels/GunModelSwapper.cs`) fits each model to the old gun: barrel on the old gun's longest axis, scaled to fit its length and height (then to 65 %, because the blocky models read larger on screen), and the front placed where the old barrel ended so shots still leave the muzzle. It also renders the HUD icons. It removes the old meshes' renderers rather than switching them off, because the old pistol's animations switch them back on. Running it again replaces its own model in the place the first run fitted.

| Player setting | Value |
|---|---|
| Move speed | 20, reached in 0.08 s on the ground and 0.1 s in the air |
| Jump power | 8 (double jump allowed; the late-jump window is set to 0 s on the player prefab) |
| Health | starts at 3, maximum 5 |
| Lives | starts at 3, maximum 5 |
| Invincibility after a hit | 3 s |
| Respawn delay | 3 s |

---

## Animated-film art style

This adds a look inspired by modern Disney-style CG feature animation: soft light, coloured shadows and springy motion. It uses only general art-style techniques and no characters, logos or assets from any film. The light rig, painted terrain, sky, fog, colour grade, stylized materials and squash and stretch are **applied**.

| Part | File | What it does |
|---|---|---|
| Stylized shader | `Assets/_Project/Content/Shaders/AnimatedFilm/AnimatedFilmLit.shader` | Soft wrapped light, lavender shadows, a warm glow where light turns to shadow, a soft rim light and small soft highlights. Uses URP Lit property names, so materials can be switched back. |
| Material converter | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmMaterialConverter.cs` | Switches opaque URP Lit and Simple Lit `.mat` files in `Assets/_Project` to the new shader and records the original shader so the change can be reverted. Skips transparent materials. |
| Model materials | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmModelMaterialPostprocessor.cs` | Materials inside model files can't be edited as files, and extracting them would break the prefabs that point at them, so this import postprocessor switches them to the new shader as the models under `Content/Art/` import. Delete it and reimport to go back. |
| Scene styler | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmSceneStyler.cs` | Key/fill/bounce lights, a blue-to-warm ambient gradient, distance fog, a sky material and a colour grade (bloom, saturation, warm white balance, split toning, vignette). |
| Terrain painter | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmTerrainStyler.cs` | Generates a tileable painted texture for each of the 8 terrain layers (apricot sand with ripple crests, rose-clay dirt, terracotta cliffs in bands) into `Art/Terrain Textures and Layers/Painted/`, and removes the photographic normal maps. The layers are changed in place, so every level keeps its painted layout. |
| Prefab setup | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmPrefabSetup.cs` | Adds `SquashStretch` to enemies and spawners that can take damage, and turns on post-processing for the player camera. |
| Settings | `Assets/_Project/Editor/AnimatedFilmLook/AnimatedFilmPalette.cs` | Every colour and number used above, in one file. |
| Squash and stretch | `Assets/_Project/Runtime/Animation/SquashStretch.cs` | A springy squash on hit and a pop-in when an object appears. It keeps volume, and it scales only the model, so colliders keep their size. |
| Bouncing pickups | `Assets/_Project/Runtime/Pickups/PickupAnimation.cs` | Pickups bounce like a rubber ball. The `bounce` checkbox brings back the old hover. |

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

**Hivewreck** replaces the working title *Insect Planet*. The name says what you do: break into the insect hive and take down its queen. Web searches in December 2026 found no other game with this exact title. That is not a trademark check.

The emblem is a hexagonal honeycomb badge with antennae, a cheeky bug face and a crack running through the rim. Its colours match the animated-film palette: warm amber-to-coral, dark plum outlines, mint antenna tips that echo the green menu buttons, and cream sparkles. The lettering uses Sofachrome, the font the menus used before the switch to Fredoka.

| Where | What was changed |
|---|---|
| Main menu title | `TitleText` in `Assets/_Project/Content/Prefabs/UI/UIManagerMainMenu.prefab` is now `TitleLogo`, an Image showing the logo (300 × 72, aspect kept). The scene override that set the title text to "Space Shooter" was removed from `MainMenu.unity`. |
| Product name | `productName` in `ProjectSettings/ProjectSettings.asset` changed from `3DFPS` to `Hivewreck` (window title and default build name) |
| App icon | Default icon for all platforms: `Assets/_Project/Content/Art/UI/Logo/Hivewreck_Icon.png` (1024 × 1024) |
| Splash screen | `Hivewreck_Logo.png` added as a splash-screen logo for 2 seconds |
| README | `docs/logo.png` and `docs/icon.png` |

| File | Size | Use |
|---|---|---|
| `Assets/_Project/Content/Art/UI/Logo/Hivewreck_Logo.png` | 2048 × 493 | Horizontal logo, imported as a UI sprite |
| `Assets/_Project/Content/Art/UI/Logo/Hivewreck_Icon.png` | 1024 × 1024 | Emblem only, used as the app icon |
| `Tools/Logo/make_logo.py` | — | Pillow script that draws both images. Run `python Tools/Logo/make_logo.py "Assets/_Project/Content/Art/UI/sofachrome rg.ttf" <out_dir>` to redraw them. |

Earlier versions of the three edited Unity files are in the Git history.

---

## Interface

The whole interface was rebuilt: new screens, a new HUD, settings that are saved, and full gamepad support. An editor tool builds every screen from code, so the layout can be rebuilt instead of edited by hand.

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
| Credits | Team, course, font and gun-model credits |
| Pause | Resume, Settings, Restart, Main Menu, Quit, over a blurred copy of the frame |
| Level cleared / Wrecked | Score for the level, best score, kills and time, with Next Level, Restart or Retry, and Main Menu. A "New best" tag shows when you beat your best score. |
| HUD | Health ring (turns coral and pulses below 30 %), lives, score and best score, weapon and ammo, a coral flash when you take damage, and the boss bar in Level 2 |

### How it works

- **Screen stack:** `UIManager` remembers which screen you came from. Esc or the gamepad B button goes back one screen and restores the button you had selected. On the HUD, Esc or Start pauses the game.
- **Gamepad and keyboard:** every screen opens with one control selected. Navigation is set by hand, so focus never jumps to a hidden screen. Moving the mouse over a button selects it too.
- **Look:** panels and buttons use the subsurface UI shader, described in [docs/ui-subsurface.md](docs/ui-subsurface.md). Headings and buttons use Fredoka SemiBold, and body text and the HUD use Nunito Bold. Both are SIL Open Font License fonts from Google Fonts, cut to fixed weights from their variable versions. The colours are the logo's honey, coral, plum and cream.
- **Pause:** pausing sets `Time.timeScale` to 0, so all UI animation uses unscaled time.
- **Text contrast:** measured on the captures against the median background beside each label (WCAG 2.x). Body and hint text measure 6.3–12.7 : 1, button labels 10.7 : 1 and honey headings 4.6–6.4 : 1. The boss name sits over open sky, so it has a plum outline (14.7 : 1 against the outline).

### Rebuild the interface

1. Open the project in Unity 6000.3.29f1.
2. Choose **Tools → Hivewreck UI → Build Full UI**. It rebuilds both UI prefabs, restyles the boss bar, hooks the music up to the volume setting and cleans old overrides out of the four scenes.
3. Choose **Tools → Hivewreck UI → Capture UI Screenshots** to redraw `Screenshots/UI/` and run the focus check.

The first build copies every file it changes into `_StyleBackup/UIOverhaul/`, which Git ignores. **Restore UI From Backup** puts those copies back. Objects a scene adds under a UI screen, such as the Level 2 boss bar, are moved to the new screen of the same name.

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
| Other packages | Timeline 1.8.13, Unity Test Framework 1.6.0 (31 EditMode tests) |
| Third-party plugin | Google Mobile Ads Unity plugin (imported; no game script calls it) |
| Builds | Windows (x86 player), WebGL (Gzip) |

---

## Repository structure

```text
SpaceShooter/
├── Assets/
│   ├── _Project/
│   │   ├── Runtime/             # Gameplay systems and 77 C# scripts
│   │   ├── Editor/              # Project-owned Unity Editor automation (art style, UI builder, gun and creature models, gameplay recorder)
│   │   ├── Tests/Editor/        # EditMode tests for settings, progress, screen history, gameplay maths and the swapped models
│   │   └── Content/
│   │       ├── Scenes/          # MainMenu, Level1, Level2, Level3
│   │       ├── Prefabs/         # Player, enemies, guns, pickups, environment, lights, UI
│   │       ├── Art/             # Models, animations, textures and UI art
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
├── Tools/Logo/make_logo.py      # Script that draws the logo and icon
├── Tools/Media/frames_to_gif.py # Turns recorded gameplay frames into docs/gameplay.gif
├── Screenshots/                 # Original scene screenshots; UI/ holds the interface captures
├── Packages/manifest.json       # Unity package list
└── ProjectSettings/             # Unity project settings (Unity version, quality, input)
```

---

## Getting started

### Requirements

- Unity **6000.3.29f1** (from `ProjectSettings/ProjectVersion.txt`), installed through Unity Hub
- The Windows Build Support and Web Build Support modules, to make builds

### Make a build

Builds are not stored in the repository (`Build/` is in `.gitignore`). In Unity choose **File → Build Profiles**, pick Windows or Web, and press **Build**. From the command line, a Windows build is:

```bash
Unity.exe -batchmode -quit -projectPath . -buildWindows64Player Build/Windows/Hivewreck.exe
```

### Open the project in Unity

1. Clone the repository:

   ```bash
   git clone https://github.com/mustafa007-1/gamedev.git
   ```

2. In Unity Hub, choose **Add** and pick the project folder. Open it with Unity 6000.3.29f1.
3. Open `Assets/_Project/Content/Scenes/MainMenu.unity` and press Play.

### Apply the animated-film art style

1. Back up the project folder first. The tool changes materials and prefabs and saves every scene.
2. In Unity, choose **Tools → Animated Film Look → Convert Whole Project**.
3. Check the Console for shader or script errors, then press Play.

| Command | What it does |
|---|---|
| `Tools → Animated Film Look → Convert Whole Project` | Runs the steps below (materials, lights, terrain, prefabs, scenes) and saves the scenes listed in Build Settings |
| `Steps → 1. Convert Materials` | Switches opaque URP Lit materials to the stylized shader and reimports the models |
| `Steps → 2. Restyle Lights Prefab` | Rebuilds `Lights.prefab` as key/fill/bounce lights |
| `Steps → 3. Add Squash & Stretch + Camera Post-Processing to Prefabs` | Adds `SquashStretch` to damageable enemies and spawners, and turns on post-processing for prefab cameras |
| `Steps → 4. Style Open Scene` | Ambient light, fog, sky and colour grade for the open scene only, without saving |
| `Steps → 5. Repaint Terrain Layers` | Regenerates the painted terrain textures and applies them to the 8 terrain layers |
| `Revert Materials to URP` | Switches converted `.mat` files back to their original URP shader (model materials follow the postprocessor) |

The scene ambiance alone (lights, terrain, sky, fog and grade, without touching materials or prefabs) can be applied from the command line, which is how this branch was styled:

```bash
Unity.exe -batchmode -projectPath . -executeMethod AnimatedFilmLookTools.AnimatedFilmLookMenu.ApplyAmbianceFromCommandLine

# Materials and prefabs (steps 1 and 3)
Unity.exe -batchmode -projectPath . -executeMethod AnimatedFilmLookTools.AnimatedFilmLookMenu.ConvertMaterialsFromCommandLine
```

Run **Build Full UI** with `-forceThumbnails` afterwards so the level cards show the new look.

### Record the gameplay GIF

`Tools → Media → Record Gameplay Frames` (`Assets/_Project/Editor/Media/GameplayRecorder.cs`) works like this:

- It opens Level 1 and enters Play Mode at a fixed 15 frames per second.
- An autopilot then plays through `InputManager`: it heads for the nearest bug or hive, turns with the same maths as mouse look, strafes and fires when on target.
- Recording starts once a bug is within 35 m (or after 40 s). It saves 8 seconds of the player camera, with the HUD, to `Logs/GameplayFrames/`.
- The player is invincible for the recording. Nothing in the project is changed.

```bash
# Unity must not have the project open; leave out -quit, the recorder exits by itself
Unity.exe -batchmode -projectPath . -executeMethod MediaTools.GameplayRecorder.RecordFromCommandLine

# Needs Pillow (pip install pillow)
python Tools/Media/frames_to_gif.py Logs/GameplayFrames docs/gameplay.gif --width 600 --fps 15
```

---

## Deployment

A Web build is a static site: `index.html` plus compressed files. Decompression fallback is on in Player Settings, so a host doesn't need to send special compression headers. It can go on any static host. The game is not deployed anywhere at the moment.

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
| EditMode tests (`Assets/_Project/Tests/Editor/GameplayTests.cs`) | Mouse look the same at 60 and 240 fps and unchanged at 60 fps; stick look as a rate per second; movement easing reaches full speed in the set time; projectile sweep stops at a target with `Health` and not at a wall | 1 | 6 of 6 pass |
| EditMode tests (`Assets/_Project/Tests/Editor/ModelSwapTests.cs`) | For the 5 enemy and 3 gun prefabs: each enemy's animator has the booleans its `Enemy` sets and a clip in every state; the death state is reachable and plays on the new model; no old mesh draws, and no animation can switch one back on | 1 | 23 of 23 pass |
| UI focus check (`UIOverhaulCapture`) | All 10 screens: each screen with controls opens with one selected (the HUD has none); explicit navigation stays on the screen; every button has an action | 2 scenes | Pass |

What this does **not** cover:

- The stylized shader on a phone. It renders in the editor captures on Windows (no magenta, banded shading), but no mobile GPU was tried.
- The shotgun and electro gun models in a running game. Only the pistol, which is equipped at the start, appears in the captures; the other two were fitted by the same code.
- Gameplay beyond the recorded clip. The gameplay recorder plays 8 seconds of Level 1 in Play Mode with the new creatures and guns. No level has been played through to the end on Unity 6, and no creature's death animation has been watched in play.
- Unlocking in a real run. The unlock rules are tested; clearing a level in play and seeing the next card open was not tried.

---

## Limitations and next steps

- **No current build:** no build has been made with Unity 6 yet, so the game can only be played in the editor until one is made. Publishing builds as GitHub Release assets would keep them out of the repository.
- **Saved progress resets after the rename (Windows):** the Windows player stores `PlayerPrefs` under the company and product name, so after changing `3DFPS` to `Hivewreck` the game starts with a fresh high score and lives.
- **Few gameplay tests:** 6 tests cover look, movement easing and the projectile sweep, and 23 check the swapped models' wiring; the other 25 cover the interface and level unlocking. Play-mode tests for `Health`, `Gun` reloads and `AmmoTracker` would catch regressions.
- **Interface not played with a real gamepad:** the focus check runs in the editor. Moving through every menu with a gamepad in a running game is still to do.
- **Some scenery lets shots through:** as before, a projectile stops only at a collider with a `Health` component. Walls and rocks meant to block shots carry an always-invincible `Health`; scenery without one lets shots pass. Giving every blocking piece a `Health` would close the gaps.
- **Mobile performance unknown:** post-processing and the extra shader work have not been measured on a phone, and the Google Mobile Ads plugin suggests a mobile target was planned.
- **Level models unchanged:** the guns and enemies have new models, but the level pieces keep their shapes and get the new look through materials, light and motion. Rounder shapes would be the next step toward the full style.
- **Ragdolls still use the old shapes:** the hidden old parts still carry the colliders and the ragdoll, so the hit areas follow the old insects' shapes and may not match a creature's outline exactly. Fitting colliders to the new models would fix this. On death the creature plays its death animation while riding the falling ragdoll body. An enemy that dies in the middle of a squash keeps that squash as it falls, so it can look slightly sheared.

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
| URP settings and presets | `Assets/UniversalRenderPipelineAssets/` | Unity's terms for package content (the unused URP sample scene and assets were removed) |

---

## Sources

- [Unity 6.3 manual](https://docs.unity3d.com/6000.3/Documentation/Manual/index.html)
- [Universal Render Pipeline 17 documentation](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/manual/index.html)
- [Unity Input System documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/index.html)
- [Google Mobile Ads Unity plugin](https://github.com/googleads/googleads-mobile-unity)
