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
| `StreetMesher` | Marching-squares ground: asphalt, 15 cm sidewalks, granite kerbs with ramped road-to-sidewalk transitions, Medina cobbles, lane paint, zebra crossings, stop lines. |
| `ArchStyle` | Seven families: Colonial (Haussmann/Beaux-Arts), Art Deco, 1960s Modernist, Brutalist, Glass tower, Hôtel Africa, Medina house — palettes + proportions. |
| `BuildingGenerator` | Facades with recessed windows, joinery, persiennes (open/closed/half), wrought-iron balconies, shopfronts (glass, roller shutters, signs, awnings), cornices, string courses, pilasters, AC units, parapets and rooftop clutter (water tanks, solar heaters, dishes, antennas). |
| `Landmarks` | Clock Tower + fountain, Bourguiba memorial, Cathédrale Saint-Vincent-de-Paul, Bab Bhar, Hôtel du Lac. |
| `PropGenerator` | Avenue cast-iron lanterns, modern street lights, traffic lights, ficus, palms, benches, café terraces, flag bunting. |
| `TunisCityGenerator` | Orchestrates: OSM buildings, street-frontage infill lots, block-interior fill, props, scene assembly. |
| `CityStreamer` | Detail streaming (see below). |
| `ClockHands` | Drives the four clock dials from the game's `WorldClock` (the computer clock in edit mode). |
| `Poi/PoiCatalog` | Points of interest: OSM `amenity`/`shop`/`tourism`/`historic` tags, café terraces placed by the generator (grouped into fictional cafés), and hand-placed landmarks. Business names become generic; monuments keep their real names. Each POI has a sidewalk frontage point and opening hours (`PoiSchedule`). |
| `Poi/PoiDatabase`, `CityPoiRegistry` | The POIs are saved to `Assets/Generated/City/TunisCity_Pois.asset` on every build; systems read them through `CityPoiRegistry.Database`. |

### Time of day (`Tunisia.Core` + `Tunisia.World.Lighting`)
- `WorldClock` (on the `CitySimulation` object) runs game time from `GameConfig`: the day length, start date and hour, and UTC+1. It publishes `HourChanged`, `PhaseChanged` and `DayChanged` on the `EventBus`.
- Phases: Night, Dawn, Morning, MiddayLull (13–16), Afternoon, Maghrib, EveningKharja (until 23:00). Dawn and maghrib follow the real sunrise and sunset (`SolarMath`, within a few minutes of published Tunis times).
- `SunController` (on the directional light) follows the real sun path over Tunis and grades the sun, a moon after dark, the trilight ambient, fog, reflections and sky exposure. It uses a runtime copy of the sky material.
- `NightGlow` raises the emission of the lamp glass, shopfronts, clock dials and traffic lights at night. It changes the shared materials only in Play mode and restores them afterwards.
- `StreetLightPool` lights the 32 lamps nearest the camera with shadowless point lights after dusk (Forward+). The ~900 lamp heads are recorded by `PropGenerator` during the build into `Assets/Generated/City/TunisCity_StreetLights.asset`.
- `WeatherController` applies the day's `WeatherForecast` (deterministic per day and season): clear most days; cloudy (grey sky, soft shadows); a rain shower of 30 min to 2 h between 07:00 and 18:00 with rain around the camera and roads that dry over 2 game hours; the summer chehili (warm dust haze). Tunis odds: rain on 25% of winter days, 2% in summer; chehili on 15% of summer days. Set `forceKind` and call `Reroll()` to preview (a forced shower lasts all day).
- Debug: F3 overlay, F6 +1 h, F7 next phase, F8 1× / 10× / 60× (`TimeDebugControls`, editor and development builds only).
- Edit-mode captures: `using (CitySimulationSetup.PreviewTime(18.5f)) CityShowcase.Capture(...)`.

Editor side (`Assets/Editor/City`): `CityTextureFactory` (procedural tileable PBR textures,
incl. pseudo-script shop signs and the Tunisian flag), `CityMaterialLibrary` (URP materials),
`TunisCityBuildMenu` (menu, mesh packing, GTA look, `CityShowcase.Capture` for review renders),
`CitySimulationSetup` (POI database, the `CitySimulation` object, sun and night-glow wiring, `PreviewTime`).
On Avenue Habib Bourguiba, pollarded ficus rows use a 6.5 m planting rhythm and fuller crowns to
create the continuous shade canopy seen along the promenade.

### Residents (`Tunisia.AI`)
- **Pedestrian NavMesh** (`PedestrianNavMeshBaker`, baked by every city build, ~10 s, git-ignored): sidewalks, plazas, kerbs and Medina alleys are walkable; asphalt is the "Road" area (cost 6), so people cross streets but prefer the pavement; buildings block. Loaded by the `NavMeshSurface` on `CitySimulation`. Long routes (> ~400 m) can come back partial, so trips stay local.
- **Personas** (`Assets/Data/Personas`, created by `PersonaLibrary`, tune them in the Inspector): commuter, café regular, Khalti at the market, lost tourist, student, Hajja. Each lists which places it visits in which phases, for how long, plus a Friday bonus (the mosque at midday).
- **`CityResident`** loops plan → walk → stay → plan using `ResidentPlanner` (one of the three nearest open places of the chosen type within 300 m, or a stroll).
- **`PedestrianCrowd`** sizes the crowd to `GameConfig.maxPedestrians × CrowdDensity` (morning rush 0.8, midday lull 0.5 / 0.3 in summer, kharja 1.0, night 0.06), spawns on pavements out of sight, and recycles people more than 90 m from the player. Bodies are tinted capsules until the M3 characters.

### Traffic (`Tunisia.Vehicles`)
- **Lane graph** (`LaneGraph`, saved by every city build to `Assets/Generated/City/TunisCity_Lanes.asset`, ~1 300 lanes): OSM car roads split at junctions, one lane per direction offset to the right (one-way streets and roundabouts down the middle, in their legal direction). Each lane lists the lanes leaving its end junction; no U-turns except at dead ends. Speed limits per road class (primary 50 km/h, residential ~30).
- **`TrafficCar`** is kinematic: it follows its lane, keeps `MinGap + speed × headway` to the car ahead (`TargetSpeed`), brakes for the player standing in front, and takes a random exit at each junction. Taxis drive a little keener.
- **`TrafficManager`** (on the `Traffic` object) keeps `GameConfig.maxTrafficCars × Density(time)` cars around the player (80 at rush hour, at least 50 % off-peak), spawning them 30–100 m away out of view and recycling them beyond 125 m. Mix: 35 % taxis jaunes, 12 % white louages with a red band, 8 % bâchée pickups, the rest private cars. Bodies are placeholder boxes until real vehicle models arrive.
- Not yet: traffic lights, lane changes, double parking, honking.

## Streaming (performance)

Every building keeps only a silhouette (LOD1) and a collider in the scene (~2.9 M vertices for
6 900+ buildings). Full-detail LOD0 is regenerated deterministically from a compact
`BuildingRecord` when the camera is within `loadRadius` (260 m) and released beyond
`unloadRadius` (330 m), within a per-frame time budget. Works in the Scene view and in Play mode
(`focus` can be set to the player transform). Persisted meshes use a 28-byte vertex format.

## Tuning

- Landmark overrides (OSM ids) are at the top of `TunisCityGenerator`; the Bourguiba memorial uses its Google Maps pin (36.8001688, 10.1856375), projected from the Clock Tower origin. A 10 m clear radius plus an 8 m half-width west approach corridor keeps trees, street props and kerbside parking from crowding or obscuring the statue.
- District rules: `OsmCity.MedinaEdgeX` (Medina west of Bab Bhar), `PickStyle`, `DefaultFloors`.
- Colours: `CityMaterialLibrary.Defs()`; facade proportions: `StyleParams.For()`.
- Everything is seeded by OSM id, so rebuilds are identical unless data or rules change.

## Known limits / next steps

- OSM has few real footprints downtown; most blocks are procedural infill around real streets.
- Interiors of the Medina are approximated with courtyard houses; souk covered streets are not modelled yet.
- Hôtel du Lac is built from OSM; confirm whether it should remain (demolition was planned).
- The Player spawns on the Avenue Bourguiba promenade at (-65, 1.2, -10), facing the Clock Tower. If it falls through the map, it is returned to that spawn point.
