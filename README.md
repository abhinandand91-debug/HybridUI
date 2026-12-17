# HybridUI

A UI lifecycle manager for Unity: screens, dialogs, popups, alerts, notifications and HUD, on UI Toolkit, uGUI or both.

**Distribution:** HybridUI is currently distributed as source code in `Assets/HybridUI/` of this Unity project (ADR-0008). It is **not** a Unity Package Manager (UPM) package and has no assembly definitions. To use it, copy `Assets/HybridUI/` into a project.

Developers decide **what** to show. HybridUI decides **how**: backend, layer, priority, pooling, transition, input ownership and rendering suspension. Every decision is rule-based, explainable and overridable.

## Status
Phase 1 (Core infrastructure) is implemented and tested on both versions, and awaiting the final Phase 1 review. It is **not approved** yet.

| Phase 1 step | State |
|---|---|
| 1–6: skeleton, catalog, resolvers, lifecycle, scopes and facade, uGUI backend | implemented, tested, approved |
| 7a: Toolkit spike | completed; findings in `Documentation/Technical/SPIKE_TOOLKIT_SUSPENSION.md` |
| Gate: root-destruction Play Mode tests | implemented, passing on both versions, reviewed |
| 7b: Toolkit backend | implemented, passing on both versions, reviewed |
| 8: hybrid integration and release | implemented, passing on both versions; manual checklist partly run (Unity 6 Editor, macOS); awaiting review |

Latest recorded tests (2026-12-17, `Documentation/Technical/TEST_RESULTS.md`): Unity 6000.3.10f1 EditMode 293/293 passed, 0 compiler errors or warnings; Unity 2022.3.62f3 copy 293 passed, 0 failed, 7 skipped (the explicit Toolkit spike and Profiler baseline). These include Phase 2 step 1. Manual checks: checklist steps 5, 7, 8, 11–14 and 17–21 (keyboard navigation, Escape for back, cancel lifetime, root destruction, single-backend installs, Frame Debugger drawing order); step 10 inconclusive by hand; steps 1–4 with both backends and step 6 not run; plus a Profiler-counter baseline, on Unity 6 in the Editor on macOS only. Not checked: 2022.3 by hand, player builds, devices, GPU time. Both include the root-destruction, Toolkit and hybrid Play Mode suites. Play Mode tests run inside the EditMode suite (ADR-0008).

**Try it:** open `Assets/HybridUI/Samples/HybridVerification/HybridVerification.unity` (or build it with Tools > HybridUI > Build Hybrid Verification Scene) and follow `Documentation/Guides/MANUAL_VERIFICATION.md`. One confirm screen and dialog run on uGUI and UI Toolkit with the same controller.

Phase 1 delivers working **screen and dialog** presentation with typed data and results. Phase 2 step 1 adds a **screen stack** (push, replace, pop, pop to root) and **back routing** (ADR-0010, `Documentation/Plans/PHASE2_PLAN.md`): implemented and tested, not yet reviewed or manually verified. Popups, HUD, notifications and alerts arrive with their policies in later Phase 2 steps; their APIs are not exposed before then.

- Development standards (everything needed to contribute is in this repo): [Documentation/DEVELOPMENT_STANDARDS.md](Documentation/DEVELOPMENT_STANDARDS.md)
- Phase 1 plan: [Documentation/Plans/PHASE1_PLAN.md](Documentation/Plans/PHASE1_PLAN.md)
- Phase 2 plan: [Documentation/Plans/PHASE2_PLAN.md](Documentation/Plans/PHASE2_PLAN.md)
- Architecture: [Documentation/Architecture/ARCHITECTURE.md](Documentation/Architecture/ARCHITECTURE.md)
- Decisions: [Documentation/Decisions/](Documentation/Decisions/), statuses below.

| ADR | Status |
|---|---|
| 0001 package and assemblies | superseded by ADR-0008 |
| 0002 controller and views | accepted |
| 0003 async API and facade | accepted |
| 0004 lifecycle state model | accepted |
| 0005 rendering ownership | accepted |
| 0006 presentation policies and resolver | accepted |
| 0007 ownership and failure recovery | accepted |
| 0008 single project, Assets only, no asmdefs | accepted |
| 0009 Toolkit roots and hiding | accepted (architecture only); manual evidence for input and drawing order added, Unity 6 Editor only |
| 0010 screen stack and back | accepted (option A); implementation awaiting review |

## Repository layout
The repository root is one Unity 6000.3.10f1 project. Open this folder in Unity Hub.

| Path | Holds |
|---|---|
| `Assets/HybridUI/` | all HybridUI code: `Core/`, `UGUI/`, `Toolkit/`, `Editor/`, `Tests/` (plain scripts, no asmdefs) |
| `Packages/`, `ProjectSettings/` | Unity project files |
| `Tools/` | `run-tests.sh` (Unity 6 project), `run-compat.sh` (Unity 2022.3 check on a copy) |
| `Documentation/` | architecture, plans, decisions, standards, test and compatibility results |
| `CHANGELOG.md` | changes per step |

## Compatibility targets
Unity 6000.3.10f1 (the project) and the Unity 2022.3 baseline (checked on a copy). uGUI only, UI Toolkit only, or both are chosen at runtime. Compatibility is claimed only where tests have actually run (`Documentation/Technical/COMPATIBILITY.md`). No tween library, TMP or Input System is required.
