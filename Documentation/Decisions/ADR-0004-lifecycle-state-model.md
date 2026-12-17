# ADR-0004: Table-driven lifecycle with eleven states

- Status: accepted (revision 2.1; implementation notes from Phase 1 step 4, 2026-12-16)
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
Phase 1 needs show and close. Phase 3 adds covering, suspension and resumption. Adding states later must not mean rewriting the lifecycle manager. Hidden, covered, suspended and destroyed are easy to confuse and must stay distinct. Views can be pooled, so the lifecycle of a **logical UI instance** must not be confused with the lifetime of the **visual view** it uses.

## Two lifetimes
| | Logical UI instance | Visual view |
|---|---|---|
| What | controller, `UIContext`, result, subscriptions, tick registration, place in a scope | uGUI prefab instance or Toolkit subtree, with its view-owned render roots |
| Owner | its scope (ADR-0007) | its backend's view factory / pool (ADR-0005) |
| Lifetime | one presentation: from a show request to Destroyed | as long as the factory keeps it; may serve many instances one after another |
| States | the eleven states below | Pooled (unbound, detached) or Leased (bound to exactly one instance) |

An instance **leases** a view in Loading and returns it during cleanup. A reused view receives a new controller, context, result and subscriptions; nothing from the previous instance carries over (ADR-0002, ADR-0007).

## States of a logical instance
| State | Result pending? | View | Rendering | Input | Controller tick | Reached from |
|---|---|---|---|---|---|---|
| Created | yes | none | none | none | no | — |
| Loading | yes | being leased, attached and bound | off | off | no | Created |
| Showing | yes | leased | on, transition running | off | no | Loading, Hidden |
| Visible | yes | leased | on | per input policy | **yes**, if opted in | Showing, Resuming |
| Covered | yes | leased | per visibility policy | off | per visibility policy (Phase 3) | Visible |
| Suspending | yes | leased | being stopped | off | no | Visible, Covered |
| Suspended | yes | leased, state kept | stopped where the backend supports it (measured, ADR-0005) | off | no | Suspending |
| Resuming | yes | leased | being restored | off | no | Suspended |
| Hiding | outcome latched | leased | on, transition running | off | no | Showing, Visible, Covered, Suspended |
| Hidden | see below | leased and bound, not presented | off | off | no | Hiding |
| Destroyed | no (completed) | returned to its factory | none | none | no | Hidden, or any state on failure / forced cleanup |

- **Hidden**: not presented; view still leased and bound; logical lifetime not ended. In Phase 1 every close passes through Hidden on its way to Destroyed (the cleanup path continues there). Phase 2 may stop at Hidden for "hide without closing" (HUD toggle, screen kept in history); `Show` from Hidden returns to Showing with the same view. A view is never pooled while its instance is Hidden.
- **Covered**: open, something above it; rendering and ticking are the visibility policy's choice (Phase 3).
- **Suspended**: open; rendering, input and tick stopped; state kept; resumes without rebinding.
- **Destroyed**: logical lifetime ended: outcome final, context invalid, subscriptions disposed, removed from its scope. The **view is not necessarily destroyed**: its factory pools or destroys it.

## Decision
The lifecycle manager is a **transition table** plus **one handler per state** (enter, exit, cancel). The table lists allowed `from → to` pairs and the phase that enables each. The manager only validates requests against the table, cancels a running transition when allowed, runs exit/enter handlers, registers/unregisters ticking, and raises events. Phase 3 enables the Covered/Suspending/Suspended/Resuming rows and adds handlers; the manager does not change.

All eleven states exist in the public `UIState` enum from Phase 1 (exposed as `UIHandle.State` and `UIContext.State`). Phase 1 enables Created, Loading, Showing, Visible, Hiding, Hidden, Destroyed. A request that would enter a disabled state fails with an error naming the phase that enables it.

### Controller hooks (paired)
| Opening hook | When | Closing hook |
|---|---|---|
| `OnCreated` | after construction, before a view is leased | `OnDestroyed` |
| `OnBound` | view leased, attached and bound; push data and subscribe to view events here | `OnUnbinding` |
| `OnShowing` | entering Showing | `OnHiding` |
| `OnVisible` | entering Visible | `OnHidden` |
| `OnCovered`, `OnSuspended`, `OnResumed` | Phase 3 | — |

A closing hook runs only if its opening hook started. Hooks are called only by the manager, in a fixed order, never re-entrantly. The close order is defined once, in ADR-0007.

### Ticking
Phase 1: only Visible instances tick (dispatcher defined in ADR-0002). The manager registers an opted-in controller on entering Visible and unregisters it as the first action of leaving Visible, before any exit hook. Phase 3 lets the visibility policy keep a Covered instance ticking. Suspending, Suspended, Resuming, Hiding and Hidden never tick.

## Implementation notes (Phase 1 step 4)
- `UITransitionTable` holds every allowed pair with the phase that enables it; Destroyed is reachable from every state (failure or forced cleanup). `UIInstance` checks every state change against it and throws, naming the phase, for a disabled pair.
- The per-state handlers are methods of `UIInstance` (open steps, `HideAsync`, `ReleaseAsync`), not separate handler classes; Phase 3 adds methods for its four states and enables their table rows.
- `UIController<TView, TData, TResult>` implements an internal hooks interface explicitly, so only the lifecycle can raise hooks. A controller object serves one presentation; presenting it twice fails.
- Tests drive `UIInstance` through `InternalsVisibleTo("Assembly-CSharp-Editor")` until the facade exists (step 5).

## Phase 2 note (2026-12-17, ADR-0010)
Hidden → Showing is enabled (`CurrentPhase` = 2) for screens in navigation history. A history hide goes Visible → Hiding → Hidden with **no outcome**, so "Hiding: outcome latched" in the table above now holds only for closes. The release path skips the hide for an instance already Hidden, so every paired hook still runs at most once per show.

## Options considered
1. Hand-written `switch` per transition: quick for 7 states, grows quadratically, Phase 3 rewrites it.
2. Generic state-machine library: unnecessary dependency.
3. Table + handlers (chosen): small, testable, additive.

## Consequences
- Illegal transitions (show while Destroyed, resume while Hidden) are caught in one place.
- Pooling never changes lifecycle semantics: every instance ends at Destroyed.
- Phase 3 adds behaviour without changing Phase 1 tests.

## Verification
EditMode tests: every enabled pair succeeds, every other pair fails; hook order and pairing on normal and failure paths; disabled Phase 3 states fail with the phase message; tick registered only while Visible; a reused view starts with a new controller and context.
