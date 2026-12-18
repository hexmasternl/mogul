# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project status

Mogul is a 3D ski resort building and management simulator. The repository is in the **pre-code design phase**: there is no source code, build system, or test suite yet. The engine is **Unity 6.6** (`6000.6.x`, moving to 6.7 LTS when available); see `docs/engine.md` for project setup, packages, architecture and builds. The Unity project will live in `game/`.

- `docs/game-plan.md` — the authoritative game design document (vision, gameplay loop, lifts, pistes, economy, MVP scope, open questions). Read it before proposing features.
- `openspec/` — OpenSpec spec-driven workflow (`schema: spec-driven`). Changes are proposed under `openspec/changes/`, archived to `openspec/changes/archive/`, and accepted specs live in `openspec/specs/`. Use the `openspec-*` skills (propose, apply, archive, sync) to work through changes rather than editing specs ad hoc.
- `design-system/mogul-design.md` — the Mogul design system (tokens, typography, layout and touch, HUD, art direction). After creating or modifying a design element of the game (UXML, USS, tokens, a HUD or panel element, icons, 3D art), run the `mogul-design-critic` agent (`.claude/agents/mogul-design-critic.md`) on the changed files and address its findings before committing the task as done.
- `tools/unity/` — fast verification: `compile.ps1` (a `dotnet build` compile check without starting Unity) after each task, and `test.ps1` (Unity tests split over parallel shards with `-Shards N`) for test runs. Test a task that touches layout or shared UI right away with its guarding test class; run the full suites once at the end. Run reviews and documentation work in parallel sub-agents while tests run. Details in `docs/engine.md` §11.
- `.claude/skills/git-workflow/` — the git workflow to follow for all git work. Work happens on `development` or on branches taken from it. A proposal or archive is committed and pushed to `development` straight away. A change is applied in its own worktree under `worktrees/`, with at least one commit per task and a PR into `development`.

## Design constraints that apply to all work

These come from the game plan and should shape every feature, spec, and implementation:

- **Desktop first, touch-ready from day one.** Target is Windows/macOS/Linux with mouse + keyboard, but every interaction must also work with touch alone so a later mobile port needs no redesign:
  - No hover-only interactions (tooltips, menus, info must be reachable by click/tap; inspect via a details panel).
  - Right-click is never required; any right-click shortcut needs an on-screen button or long-press equivalent.
  - Keyboard shortcuts are optional extras — every action must be reachable through the UI.
  - Hit targets ~44×44 px at mobile scale; UI scales with resolution and uses edge-anchored, collapsible panels.
  - Object placement uses a preview with explicit **Confirm / Cancel**, not cursor position.
  - Camera: pan/rotate/zoom/tilt each map to a touch gesture or on-screen control.
- **Lift building always follows: base station → support poles → end station**, with validity feedback (too steep, too far apart, obstacles). For tow lifts (Button lift, T-bar) the poles are placed automatically about every 30 m; the player places only the two stations.
- **Piste difficulty derives from slope steepness** (green/blue/red/black).
- **3D look follows `docs/look-and-feel.md`**: grounded realism with a soft edge (never cartoon, never hyper-real), built by the Blender scripts in `art/blender/` with the recipe in §8 of that document (shared kit, detail atlas, baked AO, modelled snow, props, review renders). Staff wear fixed uniforms: orange instructors, red workers, white medics with a red cross.
- **MVP scope** (§15) is the first target: one mountain + village, touch-compatible camera, drag-lift build flow, simple piste drawing, basic skier simulation, lift-pass income/upkeep, first-lift tutorial, one area unlock and one research item. Keep early work within this scope unless asked otherwise.
