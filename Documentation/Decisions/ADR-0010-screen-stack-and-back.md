# ADR-0010: Screen stack and back routing

- Status: accepted 2026-12-17 (option A chosen by the owner; implemented in Phase 2 step 1)
- Date: 2026-12-17
- Deciders: Abhinandan

## Context
Phase 2 starts with navigation: a stack of screens (push, replace, pop, pop to root) and back routing. ADR-0004 reserved the Hidden → Showing transition for Phase 2 ("screen kept in history"); the Covered state belongs to Phase 3 with the visibility policy.

## Decision
1. **The screen below hides into history.** Push takes the screen below through Visible → Hiding → Hidden **without an outcome**. Its view stays leased, attached and bound; its controller, data and subscriptions stay. When the screen above closes, it goes Hidden → Showing → Visible with the same view and controller. Its hooks run again: `OnHiding`, `OnHidden`, then `OnShowing`, `OnVisible`. `OnBound` does not run again.
2. **API** (`IHybridUI`): `Push`, `Replace`, `Pop`, `PopToRoot`, `HandleBack`, `StackDepth`. `Open` and `ShowScreenAsync` are unchanged and do not use the stack.
3. **Ownership:** one stack per `HybridUIRoot`. A stacked screen belongs to the root scope, or to `ShowOptions.Scope`. It is never a child of the instance whose context pushed it, so replacing that screen does not close it.
4. **Outcomes:**

   | Operation | Screen that closes | Status |
   |---|---|---|
   | `Pop`, back | top | Dismissed |
   | `Replace` | old top | ClosedByOwner, no transition |
   | `PopToRoot` | all above the bottom | ClosedByOwner, no transition |
   | the screen completes, is dismissed, is cancelled or fails | itself | its own status; the screen below shows again if it was the top |
5. **Back routing:** `HandleBack()` is called by game code; Core reads no input. The newest open dialog gets the request first, then the top screen. `UIController.OnBackRequested()` returns true by default, which dismisses the UI. Returning false refuses the request; it is still consumed. A throwing hook is logged and counts as a refusal. The bottom screen is never asked: `HandleBack` returns false, so the game can show its own exit prompt. A request while the target is not Visible, or while the stack is navigating, is consumed and ignored.
6. **Consistency:** operations change the stack list at once. A single reconcile loop then makes the states match: the top screen shown, every screen below hidden into history. Hides below and the show on top run at the same time (cross-fade), with input off on both. `Pop` returns false while the loop runs.
7. **Owner closes do not reveal the screen below by themselves.** A screen closed as ClosedByOwner leaves the list without a reconcile. The operation that closed it reconciles when it is done (`Replace`, `PopToRoot`, `CloseScope`, scene unload). `CloseAll` and root teardown reconcile nothing, so no screen is shown again during teardown.

## Options considered
| Option | For | Against |
|---|---|---|
| **A: hide into history (chosen)** | uses the reserved Hidden → Showing row; no drawing cost for history screens; state kept | views in history stay in memory; nothing below shows through a transparent screen (overlays should be dialogs) |
| B: enable Covered early | lower screens keep drawing | pulls the Phase 3 visibility policy forward |
| C: destroy and recreate on pop | least memory | loses state; result semantics unclear |

## Lifecycle changes (ADR-0004)
- `UITransitionTable.CurrentPhase` is 2. That enables only Hidden → Showing; the Covered, Suspending, Suspended and Resuming rows stay Phase 3.
- Hiding no longer always means an outcome is latched: a history hide has none. A close during a history hide latches at once and releases after the hide ends. An owner close snaps the running fade.
- The release path skips the hide step for a screen already in Hidden, so hooks are never paired twice.

## Known limits
- The same-layer warning (`LayerBackendMonitor`) counts only shown views, so a mixed stack does not trigger it (fixed 2026-12-17; it counted attached views before). A fading-out view stops counting when its hide starts, so the 0.2 s crossfade between a uGUI and a UI Toolkit screen is not reported, although both draw in an undefined order during it.
- Dialogs are not part of the stack. A dialog stays open when a screen is pushed over the screen that opened it.
- A screen whose view is destroyed outside HybridUI closes as ClosedByOwner and does not reveal the screen below.
- `Replace` and `PopToRoot` remove screens without a transition; only the newly shown screen fades.
- No queue, priority or interrupt rules yet (later Phase 2 steps).

## Verification
- EditMode: `Navigation/NavigationTests` (22): push from the lower screen's `OnVisible` (regression for a main-thread hang found in review), push, pop, replace, pop to root, completion, cancellation, close of a history screen, `CloseAll`, wrong category, back order, refusal, a throwing hook, back during a transition, the navigation lock, a dismiss and an owner close during the history fade, ticking in history, wrong-state calls.
- Play Mode: `PlayMode/NavigationPlayModeTests` (2): a mixed uGUI and Toolkit stack with real fades and back; a uGUI stack with replace and pop to root.
- A mutation probe that disabled the re-show and the history-fade snap failed 10 of the 23 navigation tests (before the regression test was added).
- Manual (Unity 6000.3.10f1 Editor, macOS): checklist steps 17–21 pass, including Escape as the back source (TEST_RESULTS, 2026-12-17 review).
