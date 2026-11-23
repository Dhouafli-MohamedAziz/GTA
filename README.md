# Tunis GTA - 100% Offline City Setup

This project builds a fully offline, baked 3D environment of downtown Tunis and the Medina for a GTA-style game in Unity 6 (Universal Render Pipeline).

No external APIs, Cesium packages, Google Cloud keys, or internet connections are required. All geometry, textures, and navigation are generated and baked directly within Unity.

---

## Quick Start (Zero-Setup Workflow)

1. **Export OpenStreetMap Data**:
   - Go to [overpass-turbo.eu](https://overpass-turbo.eu/).
   - Query downtown Tunis and export as JSON.
   - Save the file directly as `Assets/tunis_centre.json`.

2. **One-Click Setup And Build**:
   - In Unity's top menu bar, click **Tunisia > 0 Quick Setup And Build**.
   - This automatically creates the `Medina` object, loads `tunis_centre.json`, calculates the origin from the bounding box, generates default materials, builds all geometry, and marks the scene dirty.

---

## Features

- **Procedural Facade Generation**: Editor tool that generates 4 distinct tileable architectural styles (Colonial, Haussmann, Medina, and Modern) with matched normal maps and low-smoothness URP Lit materials.
- **Downtown & Medina Scaling**: Buildings inside the Medina radius (default 250 m) stay at traditional heights (6 to 10 m). Buildings outside in downtown Tunis scale up to 15 to 28 m high-rises.
- **OpenStreetMap Data**: Footprints, roads, and alleys are loaded from `Assets/medina.json` or `Assets/tunis_centre.json` (Overpass JSON).
- **Tactical Minimap**: Press `[TAB]` or `[M]` during gameplay to inspect the full-screen Medina map with real-time player location and orientation.
- **Pedestrian Crowd AI**: Agents walk along the baked road NavMesh.
- **Attribution**: Small persistent on-screen UI crediting: `Map data (c) OpenStreetMap contributors`.

---

## Offline Workflow & Details

### 1. Generate Facade Materials (Optional Custom Variety)
1. In the Unity top menu bar, select **Tunisia > Generate Facade Materials**.
2. This creates:
   - 4 tileable 512x512 albedo textures in `Assets/Generated/Facades/`.
   - 4 procedural normal map textures.
   - 4 URP Lit materials (`Mat_Colonial`, `Mat_Haussmann`, `Mat_Medina`, `Mat_Modern`).
3. These materials tile seamlessly at 3.2 m floor modules (`textureTileSize = 3.2`).

### 2. Build the City in the Scene
1. Open your main game scene.
2. Run **Tunisia > 0 Quick Setup And Build** or click **Medina > Setup Complete Scene**.
3. In the Inspector for `MedinaCity` or `Medina`:
   - Verify `Overpass Json` points to `Assets/tunis_centre.json` or `Assets/medina.json`.
   - `Texture Tile Size` is set to `3.2`.
   - `Downtown Mode` is enabled with `Medina Radius` set to `250`.
4. Right-click the `MedinaBuilder` component header and click **Build**, or trigger it via the menu.
5. Road ribbons, extruded building meshes, and ground will build immediately.

### 3. Play the Game
1. Press the **Play** button in Unity.
2. WASD / Arrow keys: Walk and run.
3. Mouse: Orbit camera.
4. `[TAB]` or `[M]`: Toggle the tactical minimap view.
