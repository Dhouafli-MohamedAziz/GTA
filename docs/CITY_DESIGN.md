# Tunis Centre-Ville — City Design System

Procedural, data-driven reconstruction of downtown Tunis for the GTA-style game:
Place du 14 Janvier 2011 (Clock Tower), Avenue Habib Bourguiba, the Ville Européenne grid,
Bab Bhar / Porte de France and the eastern edge of the Medina.

## Build

| Menu (Unity) | What it does |
|---|---|
| **Tunisia ▸ City ▸ Build Tunis Centre-Ville (GTA)** | Builds the whole city from `Assets/tunis_centreville.json` (~20 s). |
| **Tunisia ▸ City ▸ Rebuild Textures + Centre-Ville** | Also regenerates every procedural texture. |
| **Tunisia ▸ City ▸ Apply GTA Look (Light + Post)** | Sun, ambient, haze, sky reflections, ACES grade, bloom. |

The build creates a `TunisCentreVille` root and deactivates (does not delete) the legacy
blockout roots `MedinaCity`, `ClockTower` and `AvenueBourguiba`.
`Assets/Scenes/TunisCentreVille.unity` is a saved copy of the built scene.
Generated meshes live in `Assets/Generated/City/Meshes/` and are git-ignored: rebuild after cloning.

## Data

- `Assets/tunis_centreville.json` — Overpass export, bbox `36.7950,10.1715 → 36.8050,10.1925`
  (≈1.9 km × 1.1 km), snapshot 2026-11-27. Buildings, highways, trees, parks, gardens, grass.
  Map data © OpenStreetMap contributors (ODbL).
- Origin (0,0,0) = the Clock Tower (36.800244, 10.1862). +X east, +Z north, 1 unit = 1 m.
- Proportions, materials and street furniture were checked against Google Maps satellite and
  Street View (Nov 2026). Those captures are reference only and are not part of the project.

## Architecture (`Assets/Scripts/World/City`, namespace `Tunisia.World.City`)

| File | Role |
|---|---|
| `OsmCity` | Parses Overpass JSON: footprints, roads (widths from `lanes`/type), junction nodes, trees, parks, plazas. |
| `StreetField` | Signed-distance raster (0.75 m) of carriageways and all ways + 1 m occupancy grid. |
| `StreetMesher` | Marching-squares ground: asphalt, 15 cm sidewalks, granite kerbs with real vertical faces, Medina cobbles, lane paint, zebra crossings, stop lines. |
| `ArchStyle` | Seven families: Colonial (Haussmann/Beaux-Arts), Art Deco, 1960s Modernist, Brutalist, Glass tower, Hôtel Africa, Medina house — palettes + proportions. |
| `BuildingGenerator` | Facades with recessed windows, joinery, persiennes (open/closed/half), wrought-iron balconies, shopfronts (glass, roller shutters, signs, awnings), cornices, string courses, pilasters, AC units, parapets and rooftop clutter (water tanks, solar heaters, dishes, antennas). |
| `Landmarks` | Clock Tower + fountain, Cathédrale Saint-Vincent-de-Paul, Bab Bhar, Hôtel du Lac. |
| `PropGenerator` | Avenue cast-iron lanterns, modern street lights, traffic lights, ficus, palms, benches, café terraces, flag bunting. |
| `TunisCityGenerator` | Orchestrates: OSM buildings, street-frontage infill lots, block-interior fill, props, scene assembly. |
| `CityStreamer` | Detail streaming (see below). |
| `ClockHands` | Drives the four clock dials from the system time. |

Editor side (`Assets/Editor/City`): `CityTextureFactory` (procedural tileable PBR textures,
incl. pseudo-script shop signs and the Tunisian flag), `CityMaterialLibrary` (URP materials),
`TunisCityBuildMenu` (menu, mesh packing, GTA look, `CityShowcase.Capture` for review renders).

## Streaming (performance)

Every building keeps only a silhouette (LOD1) and a collider in the scene (~2.9 M vertices for
6 900+ buildings). Full-detail LOD0 is regenerated deterministically from a compact
`BuildingRecord` when the camera is within `loadRadius` (260 m) and released beyond
`unloadRadius` (330 m), within a per-frame time budget. Works in the Scene view and in Play mode
(`focus` can be set to the player transform). Persisted meshes use a 28-byte vertex format.

## Tuning

- Landmark overrides (OSM ids) are at the top of `TunisCityGenerator`.
- District rules: `OsmCity.MedinaEdgeX` (Medina west of Bab Bhar), `PickStyle`, `DefaultFloors`.
- Colours: `CityMaterialLibrary.Defs()`; facade proportions: `StyleParams.For()`.
- Everything is seeded by OSM id, so rebuilds are identical unless data or rules change.

## Known limits / next steps

- OSM has few real footprints downtown; most blocks are procedural infill around real streets.
- Interiors of the Medina are approximated with courtyard houses; souk covered streets are not modelled yet.
- Hôtel du Lac is built from OSM; confirm whether it should remain (demolition was planned).
- The Player spawns on the Avenue Bourguiba promenade at (-65, 1.2, -10), facing the Clock Tower. If it falls through the map, it is returned to that spawn point.
