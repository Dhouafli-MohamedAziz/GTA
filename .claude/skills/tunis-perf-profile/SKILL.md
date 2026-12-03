---
name: tunis-perf-profile
description: Performance profile for the Tunis city game — measure frame time, CPU hot paths, draw calls/batches, memory and LOD0 streaming cost against the project budgets, and write a ranked optimisation report. Use when asked to profile, optimise, find lag/stutter/low FPS, check budgets, or before calling a milestone done. Adapted from Donchitos/Claude-Code-Game-Studios perf-profile (MIT).
---

# Tunis performance profile

## Budgets (target PC quality level, `PC_RPAsset`)
| Metric | Budget |
|---|---|
| Frame time | 16.6 ms (60 fps) during the worst case: Avenue Bourguiba, evening kharja, full crowd and traffic |
| LOD0 streaming | ≤ 6 ms per frame (`CityStreamer.frameBudgetMs`) |
| Main-thread GC alloc | 0 B per frame in steady state; spikes only when streaming |
| Visible pedestrians | `GameConfig.maxPedestrians` (60) |
| Traffic cars | `GameConfig.maxTrafficCars` (20) |
| SetPass calls | ≤ 400, read from the Rendering profiler module |

If the user hasn't confirmed a budget, say so in the report. Don't invent one.

## Insufficient input → NOT ASSESSED
A metric with no measurement is `NOT ASSESSED — NO DATA`. It is never a pass and never an estimate dressed up as a measurement. Absence of evidence is not evidence of absence. If Unity MCP is unavailable, the only possible output is a static-analysis report, labelled as such.

## Steps
1. **Scope:** a single system (e.g. `crowd`, `traffic`, `streaming`, `lighting`) or `full`.
2. **Static scan** (Grep and Read) of the systems in scope. Look for:
   - per-frame `Update` / `LateUpdate` work,
   - `GameObject.Find`, `GetComponent`, LINQ, string building or `new` inside hot paths,
   - Physics casts every frame,
   - `Instantiate` / `Destroy` churn (pool instead),
   - Animator count with no culling,
   - real-time lights per lamp instead of a pooled set,
   - transparent overdraw (souk awnings, foliage cards),
   - missing LODGroups.
3. **Runtime measurement through Unity MCP** (`Unity_RunCommand`):
   - Enter Play mode and teleport the player to the worst-case spot. Call `CityStreamer.ForceLoadAround(pos, 260)` first, then let streaming settle.
   - Sample for 300 frames with `ProfilerRecorder` (`Main Thread`, `GC Allocated In Frame`, `SetPass Calls Count`, `Batches Count`, `Triangles Count`, `System Used Memory`) and report average, p95 and max.
   - Sample streaming separately: walk the camera 400 m along Bourguiba and record the cost of each `CityStreamer.Tick`.
4. **Write the report** to `docs/perf/<scope>-<yyyy-mm-dd>.md` (ask first). Keep any NOT ASSESSED rows in the file.

```markdown
## Performance Profile: <scope> — <date>, commit <sha>, quality <level>
### Budgets
| Metric | Budget | Measured (avg / p95 / max) | Status OK·WARN·OVER·NOT ASSESSED |
### Hotspots
| # | file:line | Issue | Measured or estimated cost | Fix effort S/M/L |
### Recommendations (priority order) — change, expected gain, risk, approach
### Quick wins (< 1 h)
### Needs runtime confirmation
```

## Rules
- Measure before optimising. Re-measure after optimising and report before → after.
- Every recommendation names its expected gain against a budget line.
- Never re-enable static batching or turn off the GPU Resident Drawer as a "fix" (see the `tunis-visual-check` rules).
