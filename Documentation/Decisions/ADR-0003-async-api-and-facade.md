# ADR-0003: Task-based API, injected IHybridUI, and cancellation semantics

- Status: accepted (revision 2.1; implementation notes from Phase 1 step 4, 2026-12-16)
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
The baseline is Unity 2022.3 (no `Awaitable`). The shared standard forbids mutable statics and singletons. The package must not require UniTask. Cancelling must never leave orphaned or half-built UI, and it must be clear whether a cancellation closes the UI or only stops the caller waiting.

## Decision
### Types and access
- `Task<T>` + `CancellationToken` on every async entry point. No static facade: game code receives `IHybridUI` from `HybridUIRoot` (Inspector reference, constructor, or DI).
- `UIResult<T>` (readonly struct): `Status` (Completed, Dismissed, Cancelled, ClosedByOwner, Failed), `Value`, `Exception` (primary exception, Failed only), `CleanupErrors` (null unless cleanup threw; ADR-0007).
- `Show*Async` returns `Task<UIResult<TResult>>`. UI outcomes are **statuses, not exceptions**. Exceptions are thrown only for caller errors detected before any UI exists: unregistered type, invalid override, unsupported category in this phase (ADR-0006 explains the failure).
- `Open<TUI, TData, TResult>(data, options, lifetime)` returns `UIHandle<TResult>` for callers that need more control: `Presented` (Task, completes on reaching Visible or with the outcome if it never does), `Result` (Task<UIResult<TResult>>), `State`, `Close(TResult)` and `Dismiss()` (both return false if an outcome is already latched), `WaitAsync(waitToken)`.

### Who owns the lifetime
- The **UI instance** owns its lifetime (ADR-0007), not the caller's `await`.
- The token passed to `Show*Async`/`Open` is the **lifetime token**: cancelling it closes the UI.
- `handle.WaitAsync(waitToken)` cancels **only the wait**: it throws `OperationCanceledException` for that caller and the UI stays open. Use it when a caller stops caring but the UI should remain.

### Semantics
| Event | UI | Result status | Caller's task |
|---|---|---|---|
| Lifetime token cancelled before presentation starts | never created | Cancelled | completes |
| Cancelled during Loading | creation stops at next await, parts released | Cancelled | completes |
| Cancelled while Showing | transition snaps, then Hiding → released | Cancelled | completes after release |
| Cancelled while Visible | normal close (transition runs unless the token is the root/scene shutdown token) | Cancelled | completes after close |
| User dismisses (back, close button) | closes | Dismissed (Value default) | completes |
| Controller completes with a value | closes | Completed | completes |
| Parent instance or scope closes | closed by owner | ClosedByOwner | completes |
| Close requested again while closing or closed | ignored; `Close` returns false | unchanged (first wins) | unchanged |
| Initialisation failure (factory, bind, hooks) | cleaned up (ADR-0007); a partly initialised view is destroyed, never pooled | Failed + primary exception, logged once | completes |
| Transition cancelled by a new request (close during Showing) | snapped to the end state of the new direction | from the close request | — |
| Wait token cancelled | unaffected | — | `OperationCanceledException` |

Results complete exactly once, after cleanup, on the main thread.

### Outcome latch and cleanup errors
The first accepted close, dismiss, cancellation, owner closure or failure latches the outcome (ADR-0007). Everything after it — transitions, hooks, unbinding, child cleanup, factory release — can only add to `CleanupErrors`; it never replaces the status, the value, or the primary exception. Examples:
- Dialog completed with `true`, then `OnHidden` throws → Completed, `true`, one cleanup error.
- `OnBound` throws, then `view.Unbind()` throws → Failed, primary = the `OnBound` exception, one cleanup error, view destroyed (not pooled).
- Lifetime token cancelled while Visible, then a child's cleanup throws → Cancelled, one cleanup error; siblings and parent still released.

### What is not Task-based
HUD values, counters, timers and any frequently changing data use direct calls or events on the controller/view (Phase 2 HUD API). Tasks are only for open/close operations.

## Implementation notes (Phase 1 step 4)
- `UIResult<T>`, `UIHandle<TResult>` and the latch exist; every row of the table above except "Parent instance or scope closes" through a real scope is tested with a fake backend (owner closure is tested through the instance; scopes come in step 5).
- The context's lifetime token is the instance's own: cancelled first when any outcome is latched. The caller's token is linked to it by registration.
- `UIContext.UI` and `UIContext.Explain()` are added with the facade in step 5.
- EditMode tests clear the `SynchronizationContext` so awaits resume inline; Test Framework 1.1.33 (Unity 2022.3) has no async tests. In the Editor and player, continuations return to Unity's main-thread context.

## Options considered
Async type: `Task<T>` (chosen; works on both versions, allocates per call), Unity 6 `Awaitable` (missing in 2022.3), own awaitable (lowest allocation, more to maintain). Access: static `UI` facade (global state, untestable) vs injected instance (chosen).

## Consequences
- Same API on 2022.3 and Unity 6. The spec's `UI.ShowScreenAsync` becomes `m_UI.ShowScreenAsync`.
- Callers pattern-match a status instead of catching exceptions for normal UI outcomes.
- Per-call Task allocation is accepted for open/close; Phase 3 measures it. An `Awaitable` overload can be added under `UNITY_6000_0_OR_NEWER` later without breaking callers.

## Verification
EditMode tests (fake backend, controllable transitions) for every row of the table, including "completes exactly once", "result after cleanup", and each latch example above with a throwing step.
