---
name: tunis-art-bible
description: Author or update docs/ART_BIBLE.md — the visual identity of the Tunis game (mood, palette, shape language, architecture styles, characters, UI, asset standards, references) — and check new art against it. Use before adding new building styles, props, NPC outfits, UI, lighting moods, or when asked "what should it look like", "art direction", "style guide", "is this on-style". Adapted from Donchitos/Claude-Code-Game-Studios art-bible (MIT).
---

# Tunis art bible

**Inputs:**
- `docs/GAME_DESIGN.md` (pillars and guardrails)
- `docs/CITY_DESIGN.md` and `Assets/Generated/StyleGuide.md` (existing styles and hex colours)
- `Assets/Scripts/World/City/ArchStyle.cs` (`Palette.For`, `StyleParams.For`)
- `Assets/Editor/City/CityMaterialLibrary.cs`

If `docs/GAME_DESIGN.md` is missing, stop and say so. Pillars come first.

## Sections (`## N. Name`)
1. **Visual identity statement**: one sentence plus three rules every image must follow.
2. **Mood by time of day**: dawn, midday, golden hour, maghrib, night. For each: key light colour and angle, sky, fog, post-processing intent, and a reference photo.
3. **Shape language**: Haussmann and Art Nouveau curves on the avenue, Art Deco verticals, Medina arches and studded doors, ficus canopy masses.
4. **Colour system**: whitewash and limestone, Tunis blue (doors and shutters), ochre, ficus green, the taxi-jaune yellow accent, the evening sodium-orange street light. Give hex values and say where each colour is *not* allowed.
5. **Characters and NPC outfits**: silhouettes by persona (jebba and chechia, sefsari, suits, students, tourists), the protagonist's palette, and readability at 30 m.
6. **Environment language**: ground-floor density (shops, awnings, roller shutters), roof clutter (dishes, water tanks, laundry), grime levels, Medina vs. Ville Nouvelle contrast at Bab Bhar.
7. **UI / HUD / phone**: typography that works for Latin and Arabic (bilingual labels), the phone frame, the minimap style.
8. **Asset standards**: triangle and texture budgets per prop class, texel density, generated-mesh rules (`MeshBuffer`, LOD0 streamed / LOD1 persisted), material reuse through `CityMaterialId`, CC0 / licensed sources only, and logging in the licence list.
9. **References**: Street View panorama ids and photo sources for each landmark. No copyrighted images are stored in the repo; link to them only.

## Workflow
- **Fresh:** draft one section at a time in the chat. Write each to `docs/ART_BIBLE.md` only after the user approves it. Keep the `## N.` headings stable.
- **Update:** grep the headings and fill only the empty or `TBD` sections. Never rewrite approved sections unless asked.
- **Check mode** (`check <asset or screenshot>`): compare against sections 2–8 and list on-style and off-style points, each with a concrete fix.

## Guardrails
- No real brand logos, club crests or political imagery. Use fictional signage only.
- Respectful depiction of mosques and religious dress.
