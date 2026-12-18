# Hivewreck

<p align="center"><img src="docs/logo.png" alt="Hivewreck logo" width="600"></p>

**A first-person shooter in Unity where you fight insect enemies across three levels and defeat the Hive Queen.**

Hivewreck (working title: *Insect Planet*) is a 3D first-person shooter for Windows and the web, made as a team student project. The player moves through desert levels, collects keys to open gates, and fights ground and flying insects with three weapons.

![Unity](https://img.shields.io/badge/Unity-2020.1.0f1-000000?logo=unity)
![C#](https://img.shields.io/badge/C%23-7.3-239120?logo=csharp)
![Render pipeline](https://img.shields.io/badge/URP-8.2.0-4B4B4B)
![Platforms](https://img.shields.io/badge/builds-Windows%20%7C%20WebGL-blue)
![License](https://img.shields.io/badge/license-MIT-green)

> **Course / context:** Game Development (AIC 377) · BS Artificial Intelligence, Bahria University
> **Team of 3:** Abdullah Khan, Ammar Sultan, Mustafa Waheed (names from the game's About screen)
> **My role:** Project lead and core senior developer

![Level 1 gameplay with the pause menu open](docs/level1-gameplay.png)

_Level 1 with the pause menu open. This screenshot shows the original art style and the old title, before the animated-film conversion and the new name and logo described below._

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
| Can I play without installing Unity? | Yes. There is a Windows build and a WebGL build in `Build/`. |

---

## Key results

This is a game, not a model, so there are no accuracy scores. The table lists what was counted or run in this repository.

| Measure | Value | Condition / how it was measured |
|---|---|---|
| **Game scripts that compile** | **60 of 60, 0 errors** | `Assets/Scripts`, compiled as C# 7.3 with `csc` against the Unity 2020.1 DLLs in `Build/Windows/3DFPS_Data/Managed` (compiler warnings suppressed) |
| Lines of game code | 6,356 | All 60 `.cs` files in `Assets/Scripts`, counted with `wc -l` |
| Playable scenes | 4 | Main menu plus 3 levels, all enabled in Build Settings |
| Enemies placed in levels | Level 1: 40 · Level 2: 1 boss · Level 3: 8 | Counted from prefab instances in the scene files; spawners add more during play |
| Enemy spawners placed | Level 1: 7 · Level 2: 4 · Level 3: 3 | Counted from prefab instances in the scene files |
| Windows build size | 155 MiB (71 MiB zipped) | `Build/Windows` and `Build/Windows.zip`, measured with `du` |
| WebGL build size | 54 MiB | `Build/WebGL`, Gzip compression, measured with `du` |
| **Active directional lights** | **First version: 6 · Now: 3** | Only after running the art-style tool in Unity. **Not yet run.** |
| **Materials switched to the stylized shader** | **First version: 0 · Now: 68** | 68 opaque URP Lit materials found in the project. Applied only after running the tool. **Not yet run.** |

---

## Features

- **Three levels and a boss:** a main menu, three levels and the Hive Queen boss in Level 2, with victory and defeat screens.
- **Five enemy types:** ground melee, ground shooter, flying shooter, flying self-destructing, and the boss. Enemies can need line of sight before they move or attack.
- **Spawners:** four spawner prefabs create enemies during play.
- **Three player weapons:** pistol, shotgun (20 pellets per shot) and electro gun. You switch with `1` / `2`, the mouse wheel or gamepad shoulder buttons.
- **Ammo, health and lives:** pickups for ammo (one type per weapon), health, extra lives and keys.
- **Keys and gates:** key and keycard pickups go onto a key ring that opens matching doors.
- **Checkpoints:** a checkpoint moves the player's respawn point.
- **Saved progress:** score, high score, lives and health are stored in `PlayerPrefs`.
- **Keyboard, mouse and gamepad:** all input goes through the Unity Input System.
- **Animated-film art style (new, not yet applied):** a stylized shader, a new light rig, a colour grade and squash-and-stretch motion. A menu in the Unity editor applies them. See [Animated-film art style](#animated-film-art-style).
- **Name and logo:** the game is now called Hivewreck. The logo is the main-menu title, the app icon and a splash-screen logo. See [Name and logo](#name-and-logo).

---

## What changed since the first version

The first version is the one in `Build/` and `Screenshots/`. These changes were made after it.

| Problem in the first version | Now |
|---|---|
| Holding the trigger on an empty gun started a new reload coroutine every frame. | `Gun.cs` tracks `isReloading` and starts one reload at a time. The flag resets in `OnDisable`, so switching weapons mid-reload can't lock the gun. |
| The UI was not refreshed when a reload finished. | `Gun.Reload` calls `GameManager.UpdateUIElements()` when it finishes. |
| An enemy's ragdoll could be switched on twice when it died (`Health.Die` called `EnableRagdoll` in two places). | `RagdollHandler.EnableRagdoll` now ignores any call after the first. |
| Pickups spun by adding to their Euler angles each frame, and all pickups bobbed in step. | `PickupAnimation` rotates with `Transform.Rotate` and starts each pickup at a random point in its bounce. |
| Six equal directional lights from every side flattened all shading. | The editor tool rebuilds them as a warm key light with soft shadows, a cool fill and a warm bounce. The other three are switched off, not deleted. |
| No scene had a post-processing volume, and the player camera had post-processing off. | The editor tool adds a global volume to each scene and turns post-processing on for the cameras. |

Originals of the edited scripts are in `_StyleBackup/Scripts/`.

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

---

## Weapons and player

| Weapon | Prefab | Shot | Fire delay | Spread |
|---|---|---|---|---|
| Pistol | `PlayerPistol.prefab` | 1 projectile | 0.02 s | 0° |
| Shotgun | `Shotgun_C.prefab` | 20 icicle projectiles | 1 s | up to 2.5° |
| Electro gun | `Electro Gun.prefab` | 1 lightning shot (`LightningFireEffect.prefab`) | 0.02 s | 0° |

These values come from the weapon prefabs. `Shooter.prefab` turns on ammo use for two of the three weapons.

| Player setting | Value |
|---|---|
| Move speed | 20 |
| Jump power | 8 (double jump allowed; the late-jump window is set to 0 s on the player prefab) |
| Health | starts at 3, maximum 5 |
| Lives | starts at 3, maximum 5 |
| Invincibility after a hit | 3 s |
| Respawn delay | 3 s |

---

## Animated-film art style

This adds a look inspired by modern Disney-style CG feature animation: soft light, coloured shadows and springy motion. It uses only general art-style techniques and no characters, logos or assets from any film. The code is in the repository, but **it has not been run in Unity yet**.

| Part | File | What it does |
|---|---|---|
| Stylized shader | `Assets/Shaders/AnimatedFilm/AnimatedFilmLit.shader` | Soft wrapped light, lavender shadows, a warm glow where light turns to shadow, a soft rim light and small soft highlights. Uses URP Lit property names, so materials can be switched back. |
| Material converter | `Assets/Editor/AnimatedFilmLook/AnimatedFilmMaterialConverter.cs` | Switches opaque URP Lit and Simple Lit `.mat` files to the new shader and records the original shader so the change can be reverted. Skips transparent materials. |
| Scene styler | `Assets/Editor/AnimatedFilmLook/AnimatedFilmSceneStyler.cs` | Key/fill/bounce lights, a blue-to-warm ambient gradient, distance fog, a sky material and a colour grade (bloom, saturation, warm white balance, split toning, vignette). |
| Prefab setup | `Assets/Editor/AnimatedFilmLook/AnimatedFilmPrefabSetup.cs` | Adds `SquashStretch` to enemies and spawners that can take damage, and turns on post-processing for the player camera. |
| Settings | `Assets/Editor/AnimatedFilmLook/AnimatedFilmPalette.cs` | Every colour and number used above, in one file. |
| Squash and stretch | `Assets/Scripts/Animation/SquashStretch.cs` | A springy squash on hit and a pop-in when an object appears. It keeps volume, and it scales only the model, so colliders keep their size. |
| Bouncing pickups | `Assets/Scripts/Pickups/PickupAnimation.cs` | Pickups bounce like a rubber ball. The `bounce` checkbox brings back the old hover. |

Main settings (from `AnimatedFilmPalette.cs`):

| Setting | Value |
|---|---|
| Key light | warm (1.00, 0.87, 0.70), intensity 1.15, soft shadows, shadow strength 0.65 |
| Fill light | cool (0.60, 0.70, 1.00), intensity 0.3, no shadows |
| Bounce light | warm (1.00, 0.68, 0.50), intensity 0.15, no shadows |
| Fog | linear, 30 to 160 units, lavender (0.62, 0.64, 0.82) |
| Bloom | threshold 0.95, intensity 0.55, scatter 0.72 |
| Colour adjustments | exposure +0.15, contrast +6, saturation +18, white balance +6 |
| Vignette | intensity 0.22, smoothness 0.45 |

---

## Name and logo

<p align="center"><img src="docs/icon.png" alt="Hivewreck icon" width="160"></p>

**Hivewreck** replaces the working title *Insect Planet*. The name says what you do: break into the insect hive and take down its queen. Web searches in December 2026 found no other game with this exact title. That is not a trademark check.

The emblem is a hexagonal honeycomb badge with antennae, a cheeky bug face and a crack running through the rim. Its colours match the animated-film palette: warm amber-to-coral, dark plum outlines, mint antenna tips that echo the green menu buttons, and cream sparkles. The lettering uses Sofachrome, the font the menus already use.

| Where | What was changed |
|---|---|
| Main menu title | `TitleText` in `Assets/Prefabs/UI/UIManagerMainMenu.prefab` is now `TitleLogo`, an Image showing the logo (300 × 72, aspect kept). The scene override that set the title text to "Space Shooter" was removed from `MainMenu.unity`. |
| Product name | `productName` in `ProjectSettings/ProjectSettings.asset` changed from `3DFPS` to `Hivewreck` (window title and default build name) |
| App icon | Default icon for all platforms: `Assets/Art/UI/Logo/Hivewreck_Icon.png` (1024 × 1024) |
| Splash screen | `Hivewreck_Logo.png` added as a splash-screen logo for 2 seconds |
| README | `docs/logo.png` and `docs/icon.png` |

| File | Size | Use |
|---|---|---|
| `Assets/Art/UI/Logo/Hivewreck_Logo.png` | 2048 × 493 | Horizontal logo, imported as a UI sprite |
| `Assets/Art/UI/Logo/Hivewreck_Icon.png` | 1024 × 1024 | Emblem only, used as the app icon |
| `Tools/Logo/make_logo.py` | — | Pillow script that draws both images. Run `python Tools/Logo/make_logo.py "Assets/Art/UI/sofachrome rg.ttf" <out_dir>` to redraw them. |

Originals of the three edited Unity files are in `_StyleBackup/Branding/`.

---

## Controls

From `Assets/Prefabs/Input/InputActions.inputactions`:

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | W A S D | Left stick |
| Look | Mouse | Right stick |
| Fire | Left mouse button | Right trigger |
| Jump | Space | South button |
| Next / previous weapon | `1` / `2`, mouse wheel | Right / left shoulder |
| Pause | Esc | Start |

---

## Tech stack

| Layer | Tools |
|---|---|
| Engine | Unity 2020.1.0f1 |
| Language | C# (Unity's Mono runtime) |
| Rendering | Universal Render Pipeline 8.2.0, Shader Graph (effect shaders), HLSL (stylized shader) |
| Input | Unity Input System 1.0.2 |
| UI | Unity UI (uGUI) 1.0.0, TextMeshPro 3.0.0-preview.1 |
| Other packages | Timeline 1.3.4, Unity Test Framework 1.1.14 (installed, no tests written) |
| Third-party plugin | Google Mobile Ads Unity plugin (imported; no game script calls it) |
| Builds | Windows (x86 player), WebGL (Gzip) |

---

## Repository structure

```text
SpaceShooter/
├── Assets/
│   ├── _Scenes/                 # MainMenu, Level1, Level2, Level3
│   ├── Scripts/                 # 60 game scripts
│   │   ├── Animation/           # SquashStretch (new)
│   │   ├── Controller/          # PlayerController, CameraController
│   │   ├── Enemies/             # Enemy base + Ground/Flying/Turret, attackers, spawner, Hive boss
│   │   ├── Environment/         # Checkpoints, level load trigger, moving platforms
│   │   ├── Health&Damage/       # Health, Damage, Destructable, RagdollHandler
│   │   ├── Keys&Doors/          # KeyRing, Door
│   │   ├── Pickups/             # Health, ammo, life, key and gun pickups; PickupAnimation
│   │   ├── Projectile/          # Projectile movement
│   │   ├── Shooter/             # Shooter, Gun, AmmoTracker, gun smoke
│   │   ├── UI/                  # UIManager, pages, HUD elements
│   │   └── Utility/             # GameManager, InputManager, cursor, spawning helpers
│   ├── Editor/
│   │   └── AnimatedFilmLook/    # Editor menu that applies the art style (new)
│   ├── Shaders/
│   │   └── AnimatedFilm/        # AnimatedFilmLit.shader (new)
│   ├── Prefabs/                 # Player, enemies, guns, pickups, environment, lights, UI
│   ├── Art/UI/Logo/             # Hivewreck logo and app icon (new)
│   ├── Art/, Materials/, Audio/ # Models, animations, materials, music and sound effects
│   └── GoogleMobileAds/         # Third-party plugin (not used by game code)
├── Build/
│   ├── Windows/                 # 3DFPS.exe and data
│   └── WebGL/                   # index.html and Gzip build files
├── docs/                        # Logo, icon and screenshots used in this README
├── Tools/Logo/make_logo.py      # Script that draws the logo and icon (new)
├── Screenshots/                 # Original scene screenshots
├── _StyleBackup/                # Copies of files before the art-style and branding changes
├── Packages/manifest.json       # Unity package list
└── ProjectSettings/             # Unity project settings (Unity version, quality, input)
```

---

## Getting started

### Requirements

- Unity **2020.1.0f1** (from `ProjectSettings/ProjectVersion.txt`), installed through Unity Hub
- Windows, to run the Windows build
- Python 3 or any static web server, to run the WebGL build locally

### Play the existing builds

```bash
# Windows
Build/Windows/3DFPS.exe

# WebGL: serve the folder, then open http://localhost:8000
cd Build/WebGL
python -m http.server 8000
```

### Open the project in Unity

1. Clone the repository:

   ```bash
   git clone https://github.com/mustafa007-1/gamedev.git
   ```

2. In Unity Hub, choose **Add** and pick the project folder. Open it with Unity 2020.1.0f1.
3. Open `Assets/_Scenes/MainMenu.unity` and press Play.

### Apply the animated-film art style

1. Back up the project folder first. The tool changes materials and prefabs and saves every scene.
2. In Unity, choose **Tools → Animated Film Look → Convert Whole Project**.
3. Check the Console for shader or script errors, then press Play.

| Command | What it does |
|---|---|
| `Tools → Animated Film Look → Convert Whole Project` | Runs all four steps below and saves the scenes listed in Build Settings |
| `Steps → 1. Convert Materials` | Switches opaque URP Lit materials to the stylized shader |
| `Steps → 2. Restyle Lights Prefab` | Rebuilds `Lights.prefab` as key/fill/bounce lights |
| `Steps → 3. Add Squash & Stretch + Camera Post-Processing to Prefabs` | Adds `SquashStretch` to damageable enemies and spawners, and turns on post-processing for prefab cameras |
| `Steps → 4. Style Open Scene` | Ambient light, fog, sky and colour grade for the open scene only, without saving |
| `Revert Materials to URP` | Switches converted materials back to their original URP shader |

---

## Deployment

The WebGL build (`Build/WebGL`) is a static site: `index.html` plus Gzip-compressed files. Decompression fallback is on in Player Settings, so a host doesn't need to send Gzip headers. It can go on any static host. It is not deployed anywhere at the moment.

---

## Testing

The project has no automated tests. The Unity Test Framework package is installed, but no test files exist. The only check that can run without Unity is a compile check of the game scripts against the Unity DLLs in the Windows build:

```bash
# Run from the project root (Git Bash) with the .NET SDK installed.
# CSC: path to Roslyn's csc.dll in your .NET SDK.
# Assembly-CSharp.dll is the build's own copy of the game scripts, so leave it out.
CSC="/c/Program Files/dotnet/sdk/<version>/Roslyn/bincore/csc.dll"
M=Build/Windows/3DFPS_Data/Managed
REFS=$(for d in $M/*.dll; do [ "$(basename $d)" != Assembly-CSharp.dll ] && echo -n " -r:$d"; done)
find Assets/Scripts -name "*.cs" > files.txt
dotnet "$CSC" -nologo -noconfig -nostdlib -target:library -langversion:7.3 \
  -nowarn:0618,0649,0414,0169,0219 -out:GameScripts.dll $REFS @files.txt
```

| Suite | What it checks | Files | Result |
|---|---|---|---|
| Runtime script compile | All game scripts compile as C# 7.3 against Unity 2020.1 runtime DLLs | 60 | 0 errors |
| **Total** | | **60** | **0 errors** |

What this does **not** cover:

- The 5 editor scripts in `Assets/Editor/AnimatedFilmLook/`. They need `UnityEditor.dll`, which is not in the build.
- The stylized shader. Only Unity compiles shaders.
- Any gameplay behaviour. Nothing was played or run in Unity for this README.
- The art-style conversion. It has not been applied, so there are no before/after screenshots.

---

## Limitations and next steps

- **Old builds keep the old name:** `Build/` was made before the rename, so it still says `3DFPS` and has no logo. Rebuild to get the new name, icon and splash logo.
- **Saved progress resets after the rename (Windows):** the Windows player stores `PlayerPrefs` under the company and product name, so after changing `3DFPS` to `Hivewreck` the game starts with a fresh high score and lives.
- **Art style not yet seen in Unity:** the shader and editor tool were written without a Unity editor on hand, so they still need a first run, a fix pass for any errors, and new screenshots.
- **No automated tests:** a few Unity Test Framework play-mode tests for `Health`, `Gun` reloads and `AmmoTracker` would catch regressions.
- **Level clear can fire at the wrong time:** `Hive` calls `GameManager.LevelCleared()` from `OnDestroy`, which also runs when the scene unloads, not only when the boss is killed.
- **Enemy movement timing:** `Enemy` moves its Rigidbody in `LateUpdate` instead of `FixedUpdate`, which can make movement jitter.
- **Projectiles can pass through thin walls:** projectiles move by setting their position each frame, so fast shots can skip past thin colliders.
- **Mobile performance unknown:** post-processing and the extra shader work have not been measured on a phone, and the Google Mobile Ads plugin suggests a mobile target was planned.
- **Models and UI unchanged:** the art-style work changes lighting, colour and motion only. Rounder shapes and a warmer UI would be the next step toward the full style.
- **Large build files:** `Build/Windows.zip` (71 MiB), `Build/WebGL.zip` (54 MiB) and `Build/Windows/3DFPS_Data/sharedassets0.assets.resS` (58 MiB) are over GitHub's 50 MiB warning size. Publishing builds as GitHub Release assets would keep the repository small.
- **Not pushed yet:** the GitHub repository is empty and the local folder is not a git repository. It needs a Unity `.gitignore` so `Library/`, `Temp/`, `obj/` and `Logs/` are left out.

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
| Sofachrome font (menus and logo lettering) | `Assets/Art/UI/sofachrome rg.ttf` | The font author's licence; source in `Assets/Art/UI/Font Source.txt` |
| URP example assets | `Assets/Universal Render Pipeline Assests/` | Unity's terms for package sample content |

---

## Sources

- [Unity 2020.1 manual](https://docs.unity3d.com/2020.1/Documentation/Manual/index.html)
- [Universal Render Pipeline 8.2 documentation](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@8.2/manual/index.html)
- [Unity Input System 1.0 documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.0/manual/index.html)
- [Google Mobile Ads Unity plugin](https://github.com/googleads/googleads-mobile-unity)
