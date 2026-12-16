# ADR-0006: Presentation decision as independent policies, with strict overrides

- Status: accepted (revision 2.1; implementation notes from Phase 1 step 3, 2026-12-16)
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
A presentation decision covers much more than the backend. Mixing render order, queue priority, input priority and navigation priority into one number produces bugs that are hard to explain (a critical alert drawn above a modal but not receiving input). Overrides must never be silently replaced.

## Decision
`PresentationDecision` is a set of **independent policy decisions**, each produced by its own resolver and each carrying its own source and reasons:

| Policy | Value type | Phase resolved |
|---|---|---|
| Backend | `UIBackendKind` | 1 |
| Layer (render order) | `LayerId` → `RenderOrder` | 1 |
| Input ownership | `InputOwnership` (None, BlockBelow, Exclusive) + `InputPriority` | 1 basic (BlockBelow for dialogs), 2 full |
| Pooling (views, not instances) | `PoolingPolicy` (Destroy: the factory destroys the view on release; CacheOne: the factory keeps at most one unbound view per definition and backend; bounded pools in 3) | 1 basic, 3 full |
| Transition | `TransitionId` | 1 |
| Presentation priority | `PresentationPriority` | 2 |
| Queue behaviour | `QueuePolicy` (Immediate, Enqueue, Replace, Drop, Merge) + `QueuePriority` | 2 |
| Visibility (what covered UI does) | `VisibilityPolicy` | 3 |
| Rendering suspension | `SuspensionPolicy` | 3 |

`RenderOrder`, `InputPriority`, `PresentationPriority` and `QueuePriority` are **distinct struct types**, not interchangeable ints. Navigation order is the navigation stack's own data (Phase 2), never a priority value.

Each policy decision is `PolicyDecision<T> { Value, Source, Reasons }` where `Source` is one of: RequestOverride, DefinitionOverride, ProfilePreference, CategoryDefault, ProjectDefault, BuiltInDefault. Policies are added in later phases without changing existing ones. The decision type exposes only the policies resolved so far; later fields appear when their phase ships, so nothing unimplemented looks supported.

### Backend resolver inputs, kept separate
1. **Registered implementations**: which backend views the definition provides.
2. **Installed backends**: which backend adapters the `HybridUIRoot` was built with.
3. **Backend capabilities**: what each backend declares (ADR-0005).
4. **Required capabilities**: what the definition needs (for example WorldSpace).
5. **Developer overrides**: per request (`ShowOptions.Backend`) and per definition (`ForcedBackend`).
6. **Profile preference**.
7. **Category default** (settings).
8. **Project default** (settings).

### Backend precedence
1. Candidates = registered ∩ installed ∩ capable. Every excluded backend gets a reason.
2. Request override set → it must be a candidate, else **fail** with why (not registered / not installed / lacks capability X). No fallback.
3. Definition override set → same strict rule.
4. No candidates → fail, listing each exclusion.
5. One candidate → chosen.
6. Profile preference, if a candidate. If not a candidate, record why and continue (preferences are soft).
7. Category default, if a candidate (soft).
8. Project default, if a candidate (soft).
9. Fixed tie-break order from settings (default: UGUI, Toolkit) so the result is always defined. Reaching this rule is reported as a warning in the explanation.

Other policies use the same order without the candidate filtering: request override → definition override → profile → category default → project default → built-in default. Overrides that are invalid (unknown layer) fail; they are never replaced.

### Explanations
`Explain<T>()` and every failure return the same structured `DecisionReport` (policies, sources, reasons, exclusions), rendered as text for logs and later the editor window. Built only when asked for or on failure, so normal presentation does not allocate report strings.

## Implementation notes (Phase 1 step 3)
- **Two extra sources.** Backend rules 5 and 9 report `OnlyCandidate` and `TieBreak`; the six sources above did not cover them.
- **Reasons live in the report.** `PolicyDecision<T>` carries `Value` and `Source`; reasons, exclusions, failures and warnings are recorded in `DecisionReport` only when `Explain` runs. `TryResolve` (the show path) builds no strings. Allocation is not measured yet.
- **Soft preferences with two backends.** With two backends, a soft preference can only miss when a single candidate remains, so the backend rule 6 note ("not a candidate, skipped") is recorded on the `OnlyCandidate` decision.
- **Every policy is resolved, even after a failure**, so one explanation lists all failures.
- **Built-in defaults:** layer `screen` (screens) / `dialog` (dialogs); input BlockBelow for dialogs, None otherwise; pooling Destroy; transition `none`. Any layer or transition chosen, from any source, must be declared in `HybridUISettings`, otherwise the decision fails.
- **Configuration validated once.** `PresentationConfiguration` snapshots settings, profile and installed backends and throws listing every problem: tie-break must list each backend once; layer and transition ids valid and unique; one defaults entry per category; each backend installed once.
- `PresentationPriority` and `QueuePriority` are created in Phase 2 with their policies; Phase 1 has `RenderOrder` and `InputPriority`.

## Consequences
- Each policy is testable alone; adding queue or suspension policies does not touch the backend resolver.
- More types than one decision struct with ints; that is the cost of not conflating priorities.
- Developers get a clear error instead of a surprise backend.

## Verification
EditMode tests for each rule and each exclusion reason, strict override failures, tie-break reporting, and that identical inputs always give identical decisions.
