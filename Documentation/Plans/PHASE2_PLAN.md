# Phase 2 — Navigation, stacking, queue and input (plan)

Date: 2026-12-17. Status: step 1 implemented and tested; later steps not planned in detail yet. Phase 1 is implemented and tested, and awaits its final review.

Status key, as in PHASE1_PLAN: **implemented**, **tested** (automated, recorded), **manually verified** (by hand, recorded), **approved** (by the owner in review).

## Scope (from PHASE1_PLAN "Out of scope")
Navigation history and back, stack rules, queue, priority arbitration and interrupts, full input ownership, Input System adapter, popup/HUD/notification/alert APIs.

## Steps
| # | Step | Implemented | Tested | Manually verified | Approved |
|---|---|---|---|---|---|
| 1 | Screen stack and back routing (ADR-0010) | yes | yes, Unity 6 and 2022.3 (see TEST_RESULTS) | yes, steps 17–21, Unity 6 Editor on macOS only | plan and option A approved; code reviewed (one hang fixed); owner approval pending |
| 2+ | Queue and `QueuePriority`; presentation priority and interrupts; popups, notifications, alerts and HUD with their policies; full input ownership; Input System adapter | no | no | no | not planned in detail |

Each later step is planned and approved before it starts, as in Phase 1.

## Step 1 — screen stack and back routing
Decision: ADR-0010 (option A: the screen below hides into history and shows again on pop).

Delivered:
- `IHybridUI`: `Push`, `Replace`, `Pop`, `PopToRoot`, `HandleBack`, `StackDepth`.
- `UIController.OnBackRequested()` (true by default: dismiss; false: refuse).
- `Core/Navigation/UINavigationStack` (internal): the list, dialog tracking for back, and the reconcile loop.
- `UIInstance`: hide into history and show from history, back request, navigation-aware close latch. `UITransitionTable.CurrentPhase` = 2 (enables Hidden → Showing only).
- Verification panel: Push screen, Replace, Pop, Pop to root, Back (and the Escape key).

Behaviour change for existing calls: none. Only stacked screens rest in Hidden.

Not in this step: dialogs in the stack, transitions for `Replace` and `PopToRoot` on the screens they close, keyboard or Input System back sources in Core.
