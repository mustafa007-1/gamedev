# Project structure

The Unity project separates project-owned content from imported third-party packages.

## Unity assets

| Path | Responsibility |
|---|---|
| `Assets/_Project/Runtime/` | Runtime C# systems and gameplay logic. |
| `Assets/_Project/Editor/` | Project-owned Unity Editor tools. |
| `Assets/_Project/Tests/Editor/` | EditMode tests (Unity Test Framework). |
| `Assets/_Project/Content/Scenes/` | Main menu and gameplay scenes. |
| `Assets/_Project/Content/Prefabs/` | Reusable gameplay, UI, environment, and effect prefabs. |
| `Assets/_Project/Content/Art/` | Models, animations, textures, and UI art authored for the game. |
| `Assets/_Project/Content/Audio/` | Music and sound effects. |
| `Assets/_Project/Content/Materials/` | Project material instances. |
| `Assets/_Project/Content/Rendering/` | URP assets and project rendering configuration. |
| `Assets/_Project/Content/Shaders/` | Project shader graphs and shaders. |
| `Assets/_Project/Content/Terrains/` | Terrain data and level terrain assets. |
| `Assets/_Project/Content/Layers/` | Terrain layer assets. |

Imported third-party packages remain at their package-defined paths:

- `Assets/GoogleMobileAds/`
- `Assets/ExternalDependencyManager/`
- `Assets/Plugins/`
- `Assets/UniversalRenderPipelineAssets/`

## Repository files

| Path | Responsibility |
|---|---|
| `ProjectSettings/` | Unity project settings and build configuration. |
| `Packages/` | Unity package manifest and lock data. |
| `docs/` | Repository documentation and README media. |
| `Tools/` | Standalone project tools, such as logo generation. |
| `Screenshots/` | Source screenshots for documentation and review. `Screenshots/UI/` is written by **Tools > Hivewreck UI > Capture UI Screenshots**. |
| `_StyleBackup/` | Archived pre-style-change source snapshots. The UI tools' own backups (`UIOverhaul/`, `UISubsurface/`) are local only and ignored by Git. |
| `Build/` | Local generated player builds. This directory is intentionally ignored by Git. |

## Rules

- Put new game code in `Assets/_Project/Runtime/`.
- Put project-owned editor automation in `Assets/_Project/Editor/`.
- Put tests in `Assets/_Project/Tests/`.
- Put authored gameplay content under `Assets/_Project/Content/`.
- Do not modify third-party package folders unless the package itself requires it.
- Keep Unity `.meta` files with their assets.
- Never commit `Library/`, `Logs/`, `Temp/`, `obj/`, generated `.csproj` files, or generated solutions.
