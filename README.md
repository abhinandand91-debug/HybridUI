# HybridUI

A Unity package that manages the whole UI lifecycle: screens, dialogs, popups, alerts, notifications and HUD, on UI Toolkit, uGUI or both.

Developers decide **what** to show. HybridUI decides **how**: backend, layer, priority, pooling, transition, input ownership and rendering suspension. Every decision is rule-based, explainable and overridable.

## Status
Phase 1 (Core infrastructure) is in progress; it is **not complete**.

| Phase 1 step | State |
|---|---|
| 1–6: skeleton, catalog, resolvers, lifecycle, scopes and facade, uGUI backend | implemented, tested, approved |
| 7a: Toolkit spike | completed; findings in `Documentation/Technical/SPIKE_TOOLKIT_SUSPENSION.md` |
| 7b: Toolkit backend | pending (waits for approval of ADR-0009) |
| 8: hybrid integration and release | pending |

Latest recorded tests (2026-12-16, `Documentation/Technical/TEST_RESULTS.md`): Unity 6000.3.10f1 EditMode 223/223 passed, 0 compiler errors or warnings; Unity 2022.3.62f3 copy 223 passed, 0 failed, 6 skipped (the explicit Toolkit spike). Play Mode tests run inside the EditMode suite (ADR-0008).

Phase 1 delivers working **screen and dialog** presentation with typed data and results. Popups, HUD, notifications and alerts arrive with their policies in Phase 2; their APIs are not exposed before then.

- Development standards (everything needed to contribute is in this repo): [Documentation/DEVELOPMENT_STANDARDS.md](Documentation/DEVELOPMENT_STANDARDS.md)
- Phase 1 plan: [Documentation/Plans/PHASE1_PLAN.md](Documentation/Plans/PHASE1_PLAN.md)
- Architecture: [Documentation/Architecture/ARCHITECTURE.md](Documentation/Architecture/ARCHITECTURE.md)
- Decisions: [Documentation/Decisions/](Documentation/Decisions/), statuses below.

| ADR | Status |
|---|---|
| 0001 package and assemblies | superseded by ADR-0008 |
| 0002 controller and views | proposed (its file has not been marked accepted) |
| 0003 async API and facade | accepted |
| 0004 lifecycle state model | accepted |
| 0005 rendering ownership | accepted |
| 0006 presentation policies and resolver | accepted |
| 0007 ownership and failure recovery | accepted |
| 0008 single project, Assets only, no asmdefs | accepted |
| 0009 Toolkit roots and hiding | proposed (awaiting approval before step 7b) |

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
