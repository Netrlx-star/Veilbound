---
title: Veilbound Vault Map
tags:
  - index
---

# Veilbound Vault Map

Veilbound is a top-down twin-stick roguelite (Godot 4.7.2 .NET, C#), diploma project 2026.
These starter notes summarise what is **already built** (as of 2026-12-22). Deep detail lives in
the repo's `docs/` and `reports/` folders; the notes point there instead of repeating them.

**Starting a new session?** Read [[HANDOFF|Handoff]] first: rules, verified state, open bugs and the next task.

## Game Design (`GDD/`)
- [[GDD/Game Overview|Game Overview]] — pitch, run loop, floors, controls
- [[GDD/Heroes|Heroes]] — the 8 playable heroes and how each unlocks
- [[GDD/Items and Synergies|Items and Synergies]] — relics, actives, trinkets, Omens, pools, sets
- [[GDD/Enemies and Bosses|Enemies and Bosses]] — enemy roster, the three bosses
- [[GDD/Progression and Meta|Progression and Meta]] — achievements, difficulty ladder, Soul Ash, Trials, Daily Rite

## Code & Systems (`Architecture/`)
- [[Architecture/Project Overview|Project Overview]] — engine setup, folders, autoloads, scene flow
- [[Architecture/Runs and Rooms|Runs and Rooms]] — run lifecycle, floor generation, seeds, events
- [[Architecture/Combat and Items|Combat and Items]] — player, hit pipeline, item effects, synergies
- [[Architecture/Bosses|Bosses]] — boss base, the three bosses, the shared boss spine
- [[Architecture/Persistence and Cloud|Persistence and Cloud]] — saves, SQLite progression, Cloudflare backend
- [[Architecture/UI|UI]] — HUD, menus, windows, the HUD.cs rule
- [[Architecture/Testing and Tools|Testing and Tools]] — headless test suites, runner, export script, docs

## Work & Bugs (`Tasks/`)
- Add current goals and bug list here.
