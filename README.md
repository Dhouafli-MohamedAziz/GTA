# Tunis GTA

A Unity 6 project for a GTA-style game set in downtown Tunis. The city is generated from
OpenStreetMap data and combines procedural buildings, roads, landmarks, and streetscape props
with a playable third-person character.

## Requirements

- Unity **6.6.4f1** (see `ProjectSettings/ProjectVersion.txt`)
- URP and other Unity packages are resolved through `Packages/manifest.json`

## Getting started

1. Clone the repository and open its root folder in Unity Hub.
2. Open `Assets/Scenes/TunisCentreVille.unity`.
3. If the generated city meshes are missing, run **Tunisia > City > Build Tunis Centre-Ville (GTA)**.
   The build uses `Assets/tunis_centreville.json`; generated meshes are rebuildable and ignored by
   Git.
4. Enter Play mode to try the scene.

For city generation, streaming, data, and known limitations, see
[`docs/CITY_DESIGN.md`](docs/CITY_DESIGN.md). For the protagonist and controls, see
[`docs/CHARACTER.md`](docs/CHARACTER.md).

## Project layout

- `Assets/Scripts/` — gameplay and city runtime code
- `Assets/Editor/` — Unity editor builders and setup tools
- `Assets/Scenes/` — playable and test scenes
- `Assets/Generated/` — generated materials and assets
- `Assets/tunis_centreville.json` — OpenStreetMap city data
- `docs/` — project and system documentation

## Attribution

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), available
under the [Open Database Licence](https://opendatacommons.org/licenses/odbl/).

Character source assets and their licences are documented in
[`docs/CHARACTER.md`](docs/CHARACTER.md).
