# ADR-0007: Ownership scopes, cleanup order and failure recovery

- Status: accepted (revision 2.1; implementation notes from Phase 1 step 5, 2026-12-16)
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
Dialogs opened by a screen must not outlive it. Shared resources must not be destroyed by one screen. Failed initialisation, cancellation and scene unloading must leave nothing half-built. Pooled views outlive instances (ADR-0004). Cleanup itself can throw and must not hide the original outcome.

## Ownership tree
- **`HybridUIRoot`** owns the backends, their layer hosts and shared roots, the view factories and pools, the tick dispatcher and the root scope.
- **Scopes** own logical instances: the **root scope**, **scene scopes** (closed when their scene unloads) and **instance scopes** (every instance is the scope for the UI it opens through its `UIContext`).
- UI opened through `IHybridUI` goes into the root scope unless `ShowOptions.Scope` names a scene scope. UI opened through `UIContext` is a **child** of that instance.
- A logical instance owns its controller, its `UIContext` (lifetime token, subscription bags), its outcome and result task, its tick registration and its children. It **leases** a view and does not own it.
- A view is owned by its view factory; its render roots are owned by the view (ADR-0005). Shared roots, pools, definition assets and backends are never owned by an instance.

## Outcome latch
Each instance has one outcome: status (Completed, Dismissed, Cancelled, ClosedByOwner, Failed), value, primary exception. The **first** accepted of these sets it and starts cleanup: a close or dismiss request, lifetime-token cancellation, closure by its owner, or a failure. Later ones are ignored (`Close` returns false). Nothing that happens during cleanup changes the outcome.

## Cleanup order (the single `Release` path)
Every close, cancellation, failure, scene unload, owner closure and root teardown runs these steps in this order. A step runs only if the state it undoes was reached (for example step 6 only if `OnBound` started).
1. Latch the outcome; cancel the context's lifetime token so the controller's own async work stops.
2. Unregister from the tick dispatcher.
3. Release children, newest first, each with `ClosedByOwner` and no transitions. Each child runs this whole path independently.
4. `OnHiding`, then the hide transition. Snapped (no animation) for: failures, owner closure, scene unload, root teardown, a hook that threw in this step, or a close during Showing.
5. View roots hidden (`SetVisible(false)`); state Hidden; `OnHidden`.
6. `OnUnbinding` (controller unsubscribes from view events); visible-scope subscriptions disposed.
7. `view.Unbind()` (view removes its own widget callbacks and resets instance-specific display state).
8. Layer host detaches the view's roots and clears their group memberships and requests (ADR-0005).
9. View returned to its factory: pooled only if the pooling policy allows **and** binding had completed **and** steps 6–8 succeeded; otherwise the factory destroys it.
10. `OnDestroyed`; lifetime-scope subscriptions disposed; state Destroyed.
11. Removed from its scope.
12. Result task completed with the latched outcome, on the main thread.

## Exception safety
- Each step is wrapped on its own. If it throws, the exception is logged once (instance id, definition, step), appended to the outcome's `CleanupErrors`, and the next step runs.
- Cleanup errors **never** change the latched status, value or primary exception. A dialog completed with `true` whose `OnHidden` throws still completes as Completed with `true`. A Failed initialisation keeps its original exception as primary. A Cancelled instance stays Cancelled.
- If step 6, 7 or 8 throws, the view counts as inconsistent and step 9 destroys it instead of pooling it. If destruction throws too, the reference is dropped and the leak is reported (counted by Phase 3 diagnostics).
- A child whose cleanup throws does not stop the release of its siblings or its parent.
- Re-entrancy: close, show or cancel requests for an instance already in cleanup are ignored; a close for a child that its parent is already releasing is ignored.
- A transition interrupted by an exception is treated as snapped; the view is still hidden in step 5.
- `CleanupErrors` is null when empty, so the normal path allocates nothing for it.

## Failure and cancellation cases
| Case | Steps that run | Outcome |
|---|---|---|
| Controller factory throws | 11–12 only | Failed, primary = factory exception |
| `OnCreated` throws | 10–12 | Failed |
| View lease or creation throws (Loading) | 10–12; any partly created view destroyed by the factory | Failed |
| `Bind` or `OnBound` throws | 6 (if `OnBound` started), 7–12; view destroyed, never pooled | Failed |
| `OnShowing` or `OnVisible` throws | full path, transitions snapped | Failed |
| Lifetime token cancelled during Loading | creation stops at the next await; steps for what exists | Cancelled |
| Scene unload | the scene scope releases its instances, snapped | ClosedByOwner |
| View destroyed externally | detected by the backend's destroy callback or the next lifecycle call; steps 7–9 skipped for the missing view | ClosedByOwner, warning logged |
| Root teardown | all scopes released, snapped; then factories destroy pooled views | ClosedByOwner |


## Implementation notes (Phase 1 step 5)
- Scopes: root, one per scene (by scene handle, created on first use, dropped on unload) and one per instance (`UIContext.UI`). `ShowOptions.Scope` accepts root or scene; an instance scope there throws.
- Each release step is guarded on its own; failing steps 6–8 stop pooling. `UIReleaseStepFailureTests` throws at every step that has a callee; steps 3, 11 and 12 have none (a child's errors stay in the child's result).
- External view destruction is detected at the next lifecycle call: when release starts, a view that is a destroyed Unity object marks the view lost; steps 7–9 are skipped and a warning is logged (step 6). `UIInstance.OnViewLost` closes at once and is not called by the uGUI backend; a destroy callback is not added in Phase 1.
- Step 6 fixed the step-4 pooling rule to match the failure table: a view is pooled only if `Bind` and `OnBound` both completed and steps 6–8 succeeded.
- `IHybridUI` caller errors (unregistered type, wrong category, an override that cannot be honoured, shut down) throw before any UI exists; everything after that is a `UIResult` status.

## Implementation notes (pre-Toolkit review, 2026-12-16)
- Top-level guards: `UIInstance.OpenAsync` and `ReleaseAsync` catch what escapes the per-step guards. Before an outcome it becomes Failed (logged); after one it is appended to `CleanupErrors` with stage `open (unexpected)` or `release (unexpected)`, and the latch is kept.
- An exception that escapes steps 2–8 skips to steps 9–12 with the view treated as inconsistent (destroyed, not pooled). Steps it skipped, such as detach, do not run. `CompleteRelease` always sets Destroyed, leaves the scope, disposes the lifetime source and completes `Presented` and `Result`.
- Snapping the show transition (`CancellationTokenSource.Cancel`) is guarded. An error raised after the result already completed, for example by a snap callback that ends the transition and then throws, is logged only.
- `UIScope.ReleaseAllAsync` never faults: a throwing close is logged and the rest are released. Root shutdown (`HybridUIRoot.ShutdownAsync`) runs every step, then faults with an `AggregateException` of the errors.

## Implementation notes (root destruction, 2026-12-17)
- An owner close (parent, scope, scene or root teardown) that arrives while the hide transition runs now snaps that transition. The latched outcome is unchanged and the request still returns false. Before this change, a root destroyed mid-fade left the release waiting on a fade that nothing advanced, so the handle never completed. `ShutdownAsync` and `CloseScope` also no longer wait for a running hide fade, which matches "owner closes have no transitions".
- The destroyed-view check runs at release start and again after each await (children, hide transition). During root teardown a view destroyed with the root is expected, so no warning is logged.
- **`OnDestroy` limitations** (best-effort path; `ShutdownAsync` is the awaitable one):
  - Unity destroys the root's children (layer Canvases, views, pool) in the same pass, sometimes before `HybridUIRoot.OnDestroy` runs. Release then skips view `Unbind`, detach and return for those views (view lost). `OnUnbinding`, `OnDestroyed` and both subscription bags still run, and the GameObjects are destroyed by Unity, not by the view factory.
  - Release continues on the following frames through Unity's synchronization context. In tests every handle completed within the 5 s wait, usually within a frame or two. If the player quits or Play Mode exits before then, completion is not guaranteed; quitting was not tested.
  - Nothing can await `OnDestroy`, so a shutdown that faults is logged (`UITasks.Forget`), never thrown.

## Consequences
- No orphaned dialogs: every instance has exactly one owner and children go first.
- A pooled view never carries a previous instance's controller, context, outcome, subscriptions or scope.
- The close order is defined only here; ADR-0002, 0003 and 0004 refer to it.

## Verification
EditMode tests with a fake backend: every row above; a throwing hook at each step (cleanup continues, outcome unchanged, view destroyed rather than pooled when steps 6–8 throw); a parent with two child dialogs; close during cleanup; a second instance reusing a pooled view gets a fresh controller and no leftover subscriptions. PlayMode: scene unload on both backends.
