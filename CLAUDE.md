# Ahla Tunis: Unity 6 (6000.6) URP project

A cozy, non-violent life-sim in real Tunis. **The design source of truth is `docs/GAME_DESIGN.md`:** read its pillars and guardrails before adding features. The city generator is documented in `docs/CITY_DESIGN.md` and the protagonist in `docs/CHARACTER.md`.

## Code layout
Runtime modules live in `Assets/Scripts/<Module>/Tunisia.<Module>.asmdef`:
- `Core`: `EventBus`, `GameConfig`. References nothing.
- `World`: the city generator in `World/City`, namespace `Tunisia.World.City`.
- `Player`, `AI`, `Vehicles`, `Audio`, `UI`, `Game` (which references everything).

Editor tools:
- `Assets/Editor/City/*`, namespace `Tunisia.EditorTools.City`.
- `Assets/Editor/Character/*`.

All new code goes into one of these asmdefs and gets a `Tunisia.*` namespace. Nothing new goes in `Assets/*.cs`.

## Rules learned the hard way
- **Never mark city objects BatchingStatic.** With the GPU Resident Drawer, they render black in Play mode.
- **Generated meshes and the pedestrian NavMesh are git-ignored** (`Assets/Generated/City/Meshes`, `TunisCity_PedestrianNavMesh.asset`). After cloning, rebuild with *Tunisia > City > Build Tunis Centre-Ville (GTA)*.
- **The NavMesh path search runs out of nodes on long routes** (> ~400 m comes back `PathPartial`). Keep NPC trips local; don't make the mesh finer.
- **LOD0 facades are streamed** by `CityStreamer` and are never saved. Teleports and captures must call `CityStreamer.ForceLoadAround(pos, r)` first.
- **The protagonist's quirks:**
  - The Player root is scaled to (0.7, 1, 0.7), and the avatar counter-scales.
  - The source mesh faces -Z.
  - Clips use feet-based height.
  - Delete and recreate the skinned mesh assets; don't overwrite them.
- **Downloads:** some sites (quaternius, itch.io, opengameart) fail TLS on this network. Don't bypass that; ask the user to download the file instead.

## Verifying in Unity (Unity MCP)
- `Unity_RunCommand` runs C# in the editor. Call `AssetDatabase.Refresh()` after writing scripts, then check `Unity_GetConsoleLogs` for compile errors.
- **Rebuild and capture in separate RunCommand calls.** Use the `tunis-visual-check` skill.
- EditMode tests live in `Assets/Tests/EditMode` (`Tunisia.Tests.EditMode`).

## Skills in `.claude/skills`
| Skill | Use it for |
|---|---|
| `tunis-visual-check` | Renders and comparisons. |
| `tunis-perf-profile` | Budgets and profiling. |
| `tunis-playtest-report` | Turning play notes into a structured report. |
| `tunis-art-bible` | Writing `docs/ART_BIBLE.md` and checking art against it. |
| `uw-state-machine` | Jobs, NPC behaviour and UI flow. |
| `uw-game-feel-integrator` | Juice and feedback. |

The `uw-*` skills read `docs/ProjectConfig.yaml`.

## Conventions
- Units: 1 unit = 1 m. World origin = the Clock Tower (36.800244, 10.1862); +X = east, +Z = north.
- Player-facing text is localised (Derja / FR / EN). Real brands and clubs are fictionalised.
- Commits follow conventional commits (`feat:`, `fix:`, `chore:`).
