# Phase 1 plan — revisions 2, 2.1 and 2.2 summary

Date: 2026-12-16. Responds to the Phase 1 architecture review (points 1–12).

## What changed and why
| Review point | Change | Where |
|---|---|---|
| 1 Lifecycle | 11 states declared; table + per-state handlers so Phase 3 enables rows, not rewrites; hidden/covered/suspended/destroyed defined side by side | ADR-0004 (new) |
| 2 Rendering ownership | `IRenderRoot` (Owned/Shared), `RenderGroup`, `RenderCapabilities`; per-root counted suspension in Phase 3; Toolkit suspension listed as hypotheses to measure, `display:none` ≠ disabling `UIDocument` | ADR-0005 (new) |
| 3 Presentation decision | nine independent policies, each with value, source, reasons; four distinct priority types; fields appear only when their phase ships | ADR-0006 (new) |
| 4 Controller / view | responsibility table for controller, view interface, `IUIView`, backend views, both factories, `UIContext`; single-backend shape without interface; delegate registration, no runtime reflection; bind/unbind and subscription-bag ownership | ADR-0002 rev 2 |
| 5 Async | `Task<UIResult<T>>` with statuses; lifetime token closes UI, wait token only stops waiting; table for all eight cases; no Tasks for HUD values | ADR-0003 rev 2 |
| 6 Resolver | eight separate inputs; strict request/definition overrides fail, never fall back; soft preferences; tie-break reported as warning | ADR-0006 (new) |
| 7 API scope | Phase 1 public API limited to screens and dialogs (+ `Open`, close, `Explain`); popup/HUD/notification/alert entry points removed until Phase 2 | PHASE1_PLAN |
| 8 Ownership | root/scene/instance scopes; children close first (`ClosedByOwner`); one guarded `Release` path; failure table | ADR-0007 (new) |
| 9 Compatibility | package facts checked in both installed editors (TMP moved into ugui 2.0.0 on Unity 6); asmdef table with versionDefines; 2 versions × 3 configurations matrix; identifier `com.abhinandan.hybridui` confirmed | ADR-0001 rev 2 |
| 10 Performance | rule table (allocations, reflection, lookups, rebuilds, subscriptions, pools, retention) with how each is checked; no claims | ARCHITECTURE §10, PHASE1_PLAN |
| 11 Deliverables | same 8 steps, extended; step 7 split into spike + backend; capability/deliverable table | PHASE1_PLAN |
| 12 Outputs | all seven documents updated; ADR-0004 to 0007 added | — |

## Unchanged
Package-with-optional-backends structure, two test hosts, `Task` + `CancellationToken`, injected `IHybridUI` (no static facade), backend-agnostic controllers with per-backend views, deterministic and overridable decisions, phase boundaries (queues, navigation, priority arbitration, suspension, full pooling, editor tooling stay in Phases 2–4).

## Future phases affected
- Phase 2: must add input ownership, queue and presentation-priority policies as new resolvers in the ADR-0006 shape, and popup/HUD/notification/alert APIs with their categories.
- Phase 3: enables Covered/Suspending/Suspended/Resuming rows (ADR-0004), adds `Suspend`/`Resume` to `IRenderRoot` with per-root counting (ADR-0005), visibility/suspension policies, bounded pools reusing the `Release` path (ADR-0007).
- Phase 4: editor window renders `DecisionReport` and the ownership tree; wizard generates controller + view interface + views (ADR-0002).

## Unresolved risks
- Toolkit suspension behaviour on 2022.3 vs Unity 6 is unknown until the step-7a spike; it may change the Toolkit owned-root type (contract unaffected).
- Whether an Editor project can disable the UIElements module for a true "uGUI only" build check is unverified.
- Controller/view boilerplate for two-backend screens; reviewed after Phase 2.
- Phase 1 is larger than revision 1 (ownership, cancellation, matrix).

## Decisions requiring approval
ADR-0001 rev 2, ADR-0002 rev 2, ADR-0003 rev 2, ADR-0004, ADR-0005, ADR-0006, ADR-0007, and PHASE1_PLAN revision 2.

---

# Revision 2.1 — final consistency amendments

Date: 2026-12-16. Targeted amendments only; every revision 2 decision is kept.

## Inconsistencies found and how they were resolved
| # | Inconsistency in revision 2 | Resolution | Docs |
|---|---|---|---|
| 1 | ADR-0004 defined Hidden as "closed, retained for reuse", mixing instance and view lifetimes | Two lifetimes: logical instance vs pooled view. Hidden = not presented, view still leased, lifetime not ended; every close passes through it to Destroyed. Destroyed ends the instance, not necessarily the view | ADR-0004, 0006, ARCHITECTURE |
| 2 | ADR-0005 said an instance owns and destroys its roots; ADR-0007 said it owns its view. Both contradict pooling | Views are owned by the backend view factory; view-owned roots are destroyed only by that factory; instances lease views | ADR-0005, 0007 |
| 3 | Attachment, detachment and group cleanup had no owner | `ILayerHost` per backend owns attach/detach; detach clears group memberships and requests; only `HybridUIRoot` teardown removes shared roots | ADR-0005 |
| 4 | Single-backend shape put logic on `UGUIScreen<…>` MonoBehaviours, so a pooled view would carry state, and it conflicted with "controllers are plain C#" | One controller base `UIController<TView,TData,TResult>`; single-backend uses the concrete view class as `TView` | ADR-0002, ARCHITECTURE, PHASE1_PLAN |
| 5 | Six overlapping base classes (`UIController<TData,TResult>`, `<TResult>`, plain, `UGUIScreen`, `ToolkitScreen`, `<TView,…>`) | One base plus `UINone`; dialogs use the same base, category from registration | ADR-0002, PHASE1_PLAN |
| 6 | `view.Bind(controller)` gave views a controller reference | Views never know their controller; `Bind()`/`Unbind()` take no controller | ADR-0002 |
| 7 | ADR-0004 ticked Showing/Hiding/Resuming; ARCHITECTURE said Visible only; no dispatcher defined | Opt-in `IUITickable`, one `UITickDispatcher` driven by `HybridUIRoot.Update`, registered by the lifecycle manager on Visible only | ADR-0002, 0004, ARCHITECTURE |
| 8 | `HybridUI.Backends.Tests` needed both backends, so single-backend configurations ran no backend tests; `HybridUI.Editor` referenced whichever backends exist | Test assemblies split into Core/UGUI/Toolkit/Hybrid; editor split into Core/UGUI/Toolkit editor assemblies; each declares its own versionDefines; zero tests run counts as failure | ADR-0001, PHASE1_PLAN |
| 9 | Hook names unpaired (`OnLoaded` without a counterpart); close order in ADR-0002 differed from ADR-0007 | Paired hooks (`OnBound`/`OnUnbinding` etc.); the close order is defined only in ADR-0007 (12 steps) and referenced elsewhere | ADR-0002, 0004, 0007 |
| 10 | Cleanup failures could overwrite the outcome; child transitions and context-token cancellation were unspecified | Outcome latch; every step guarded; `CleanupErrors` collected but never replace status, value or primary exception; children released snapped; lifetime token cancelled at latch | ADR-0003, 0007 |
| 11 | `RenderCapabilities` flags implied backend support without evidence | Tri-state Supported/Unsupported/Unmeasured; suspension entries Unmeasured until measured | ADR-0005 |
| 12 | `UIContext` was given `Complete` but is not generic | `Complete(TResult)` lives on the controller; context has `Dismiss()` | ADR-0002 |
| 13 | ARCHITECTURE performance rows spoke of cloning "per instance" and caching "hidden instances" | Restated per view; only views are retained by pools; Canvas-rebuild isolation marked "to be confirmed" | ARCHITECTURE |

## Public API and lifecycle agreement (checked)
- `UIHandle.State` / `UIContext.State` expose `UIState`, the same eleven-state enum as ADR-0004.
- `Presented` completes on reaching Visible (or with the outcome if it never does); `Result` completes at cleanup step 12, after `Destroyed`.
- `Close`/`Dismiss`/`IHybridUI.Close` return false once an outcome is latched, matching ADR-0007's latch and ADR-0003's "close twice" row.
- `ShowScreenAsync`/`ShowDialogAsync`/`Open` constraints use `IUIController<TData,TResult>`, which the single controller base implements; no other base classes appear in the API.
- Lifetime-token cancellation maps to the latch (Cancelled) and to cleanup step 1; wait-token cancellation does not touch the lifecycle.
- No Phase 2/3 API (popup, HUD, notification, alert, suspend) is public; Phase 3 states exist in the enum but cannot be entered.

## Remaining unresolved technical risks
- Toolkit suspension behaviour (display:none, visible, UIDocument disable, separate PanelSettings) on 2022.3 vs Unity 6: unknown until spike 7a.
- Draw and input ordering between uGUI Canvases and Toolkit panels under one `RenderOrder`: unverified; hybrid layering claimed within one backend only until 7a.
- Whether excluded assemblies' references and a versionDefine on `com.unity.modules.uielements` behave as ADR-0001 expects: verified first in step 1.
- Whether an Editor project can disable the UIElements module: if not, "uGUI only" proves runtime composition, not compilation.
- Pooled views showing stale data if a view's `Unbind` does not reset everything: mitigated by tests and CacheOne off by default, not provable by the framework.
- Nested-Canvas rebuild isolation and per-call Task allocation: Phase 3 measurements.

---

# Revision 2.2 — final consistency fix

Date: 2026-12-16. Two corrections only. No ADR decision changed; the five-phase roadmap is unchanged.

## 1. Controller registration identity
| Before (2.1) | After (2.2) | Why |
|---|---|---|
| Definitions matched to registrations "by controller type name once at startup" (ADR-0002) | Serialized identity = explicit stable `UIDefinitionId` in the `UIDefinition` asset and in the registration call; runtime identity = exact `System.Type` as dictionary key; startup validation maps ids to types | Type names are ambiguous (same `Type.Name` in two namespaces or assemblies) and break on rename/move; ids are stable and reflection-free |

- `UIDefinition` stores no type name. Ids: required, unique, `[a-z0-9._-]`.
- Registration: `catalog.Screen<TController, TData, TResult>(id, factory)`; dictionaries keyed by `Type` and by id, built once.
- Validation reports, in one pass: missing definition, unregistered definition, duplicate id, same `Type` registered twice, category/backend mismatch.
- `Show*`, `Open`, `Explain`: dictionary lookup by `typeof(TController)` only; no string comparison, `Type.GetType`, `Activator`, assembly scanning or attributes.
- New tests: same-`Type.Name` controllers in two namespaces and in a second test assembly (`HybridUI.Core.Tests.Fixtures`, added to ADR-0001 and the matrix); duplicate id across them fails; runtime source scan for `Type.GetType`/`Activator`/`Assembly.Load`.
- Documents: ADR-0002, ADR-0001, ARCHITECTURE (flow, concepts, performance row), PHASE1_PLAN (deliverables, step 2, layout).

## 2. Portable development rules
| Before (2.1) | After (2.2) |
|---|---|
| `CLAUDE.md` inherited the shared standard from a file outside the repository; `.editorconfig` header named a template outside the repository | New `Documentation/DEVELOPMENT_STANDARDS.md` holds the required rules (workflow, C# style, package architecture rules, async, performance, testing, Git, done criteria, ADR template); `CLAUDE.md` points only to repository files and states that personal/global instructions are optional; `.editorconfig` header points to the standards file |

- The shared standard's private-field rule (`camelCase`) differs from this repo's `m_`/`s_` convention; the repository file states the repo's convention, which `.editorconfig` already enforced.
- README links the standards file.

## External local-file dependencies
A search of every tracked file for home-directory, absolute-path, `Documents/Unity` and `.claude/` references returns nothing. Developing the repository requires only its own files. Tools needed but not stored in the repo: Unity 2022.3.62f3 and 6000.3.10f1 (named in ADR-0001 and README) and Git.

## Remaining risks
Unchanged from revision 2.1. No new risks introduced.

---

# Revision 2.3 — single project, Assets only

Date: 2026-12-16. Requested by the maintainer after step 1: everything in `Assets`, no framework packaging, no asmdefs; keep Unity 6.

| Changed | From | To |
|---|---|---|
| Layout | UPM package + 11 asmdefs + two host projects | one Unity 6000.3.10f1 project at the repository root; code in `Assets/HybridUI/` (ADR-0008, supersedes ADR-0001) |
| Boundary enforcement | compiler (asmdef references) | `SourceRuleTests` (no asmdefs, folder rules, no reflection or `Find*`) |
| Backend selection | compile time (versionDefines) and runtime | runtime only; both backends always compiled |
| 2022.3 baseline | second host project | throwaway copy built by `Tools/run-compat.sh` |
| Same-name controller test | second test assembly | `Tests/Fixtures/` in Assembly-CSharp (`#if UNITY_EDITOR`) |

Unchanged: ADR-0002 to ADR-0007 decisions, the public API, the five phases, the eight Phase 1 steps.
Removed with approval: `Packages/com.abhinandan.hybridui/`, `Hosts/`, `Tools/run-matrix.sh`.
