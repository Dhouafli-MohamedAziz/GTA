---
name: tunis-visual-check
description: Render and review the Tunis city in the Unity editor through Unity MCP — rebuild the city, capture fixed showcase viewpoints (Clock Tower, Avenue Bourguiba, Bab Bhar, Medina) at chosen times of day, and compare against references. Use after any change to city generation, materials, lighting, time of day, props, NPC/traffic visuals, or when asked to "show", "capture", "screenshot", "check how it looks" or "compare with Street View".
---

# Tunis visual check

Verify visual changes with real renders. Don't reason about the visuals without them.

## Rules
1. **Rebuild and capture in separate `Unity_RunCommand` calls.** If you do both in one call, the GPU Resident Drawer logs "invalid Batch/Mesh" errors for meshes that were just destroyed.
2. Never leave city objects `BatchingStatic`. In Play mode it renders them black. The build menu strips the flag, so keep it that way.
3. If geometry looks blurry or doubled, check for duplicate scene roots first: `TunisCentreVille` vs. the legacy `MedinaCity` and `AvenueBourguiba`.
4. LOD0 facades are streamed (`CityStreamer`). `CityShowcase.Capture` already calls `CityStreamer.ForceLoadAround(pos, 260)`. Any custom camera must do the same.
5. After each capture, call `Unity_GetConsoleLogs` and report any errors next to the images.

## Steps
1. **Rebuild** (only if the generator changed):
   `Tunisia.EditorTools.City.TunisCityBuildMenu.Build(false)`. Pass `true` when the texture factory changed.
2. **Set the time of day.** In edit mode, wrap captures in
   `using (Tunisia.EditorTools.City.CitySimulationSetup.PreviewTime(18.5f)) { ... }`. It lights the scene like the
   `SunController` and `NightGlow`, then restores it. In Play mode, call `Tunisia.Core.WorldClock.Current.SkipTo(18.5f)`.
3. **Capture** with
   `Tunisia.EditorTools.City.CityShowcase.Capture(file, pos, lookAt, fov, w, h)`.
   - Write the files to `Temp/Showcase/<label>_<hh>.png`. `Temp/` is git-ignored.
   - Read each PNG back with the Read tool to look at it.
4. **Standard viewpoints.** World origin = the Clock Tower; +X = east, +Z = north; 1 unit = 1 m.

   | Label | Position | Look at |
   |---|---|---|
   | clocktower | (35, 6, -30) | (0, 12, 0) |
   | bourguiba | (-60, 1.7, 0) | (-400, 3, 0). Use the median between the ficus rows; get the exact Z from the `Avenue Habib Bourguiba` road points. |
   | babbhar | 40 m east of the bounds centre of the `Bab_Bhar_Porte_de_France` object, eye height 1.7 | its centre + (0, 6, 0) |
   | medina | 30 m west of the Bab Bhar centre, eye height 1.7 | 80 m further west |
   | aerial | (300, 220, -300) | (-300, 0, 0) |

   Read landmark positions from the scene (`GameObject.Find(...).GetComponentInChildren<Renderer>().bounds`). Never hard-code them: they come from OSM polygons.
5. **Times of day.** For any lighting change, capture 06:00, 12:00, 18:30 and 22:00.
6. **Compare** with real Tunis.
   - Street View frames can be fetched as static thumbnails: `https://streetviewpixels-pa.googleapis.com/v1/thumbnail?panoid=<id>&w=1600&h=900&yaw=<deg>&pitch=0`. The WebGL viewer is black in headless Playwright.
   - Judge against the art bible (`docs/ART_BIBLE.md`, from the `tunis-art-bible` skill) when one exists.

## UI captures (HUD, phone, menus)
`cam.Render()` does not include UI Toolkit. In Play mode (paused):
1. Render the camera into a 1920×1080 RenderTexture.
2. Set `Assets/UI/AhlaPanelSettings.asset`'s `targetTexture` to that same RT, with `clearColor = false`.
3. Call `EditorApplication.Step()` once, so the panel draws over the camera image, then read the RT back.
4. When you are done, set `targetTexture` back to null.

Don't composite the UI into its own RT by hand: translucent panels accumulate (with no clear) or come out wrong (with a clear).

Also:
- Pause in one RunCommand call and Step in the next. Stepping in the same call trips "PlayerLoop called recursively".
- `GameMenu.Resume()` closes the title screen; `GameMenu.OpenPause()` opens the pause menu.

## Report
- One line per image: what improved, and what is still wrong (with an object or file pointer).
- Console errors, verbatim.
- Never call a change "looks good" without a capture taken after the change.
