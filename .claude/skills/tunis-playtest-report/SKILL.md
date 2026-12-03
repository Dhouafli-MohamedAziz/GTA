---
name: tunis-playtest-report
description: Create a blank playtest report template, or turn raw playtest notes for the Tunis game into a structured report checked against the design pillars, with findings routed into design changes, tuning, bugs and polish. Use when the user says playtest, "I played it", "feedback from testers", or shares play notes. Adapted from Donchitos/Claude-Code-Game-Studios playtest-report (MIT).
---

# Tunis playtest report

## Modes
- `new`: print the blank template below and stop. Save nothing.
- `analyze <path or pasted notes>`: fill in the template from the notes.
  - Cross-check every finding against the pillars and guardrails in `docs/GAME_DESIGN.md`.
  - Flag anything that conflicts with the design intent. Typical conflicts: the game reads as violent, a joke punches down, a real brand or club appears, the city feels empty at kharja time.

## Template
```markdown
# Playtest — <date> — build <commit> — tester <id>
Platform / input: <PC KB+M | gamepad> · Duration: <min> · Session: <first time | returning | targeted>
## Focus
## First 5 minutes — understood goal? controls? first feeling?
## Did it feel like Tunis? — which pillar landed, which was missing (Two cities · Café & kharja · Street food · Warm chaos · Light & colour · Hospitality · Rhythm)
## What worked
## Pain points (severity H/M/L)
## Confusion points
## Moments of delight / laughs — which easter eggs were found, which fell flat
## Bugs
| # | Description | Severity S1–S4 | Repro steps | Reproducible |
## Feature feedback — jobs (taxi, delivery, errands, guide, postcards, café), events, NPC life
## Performance felt — stutters, where
## Overall — play again? pacing? session length?
## Top 3 priorities
```

## Routing (analyze mode)
Sort every finding into exactly one bucket:
- **Design change:** propose an edit to `docs/GAME_DESIGN.md` and show the diff.
- **Tuning:** name the asset or field, e.g. a `GameConfig` field, a persona schedule or an event weight.
- **Bug:** it plainly breaks (crash, softlock, falling through the world, an NPC stuck in a wall). Give repro steps, and a `file:line` if you can find it.
- **Polish:** friction or feel. Suggest the `uw-game-feel-integrator` skill where it fits.

Ask before saving to `docs/playtests/playtest-<date>-<tester>.md`.
