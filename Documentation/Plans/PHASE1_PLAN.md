# Phase 1 — Core infrastructure (plan, revision 2.3, step 1 redone for the Assets-only layout)

Date: 2026-12-16. Status: proposed; implementation complete, awaiting the final Phase 1 review. Supersedes revisions 1, 2 and 2.1 (same date). Decisions: ADR-0001 to ADR-0007.

## Goal
Working HybridUI code in `Assets/HybridUI/` of one Unity 6 project (ADR-0008) that presents **screens and dialogs** with typed data and typed results, decided by deterministic, explainable policy resolvers, owned and cleaned up reliably, on:
- UI Toolkit alone,
- uGUI alone,
- both together (one screen on each, one screen with both implementations),
proven by tests on Unity 2022.3.62f3 and 6000.3.10f1.

## Deliverables
| Capability | Phase 1 scope | Reference |
|---|---|---|
| Screen registration | `UICatalog` code registration keyed by exact `System.Type`; `UIDefinition` assets keyed by explicit stable `UIDefinitionId`; startup validation maps ids to types | ADR-0002 |
| Backend resolution | strict overrides, candidate filtering, soft preferences, tie-break; fails clearly | ADR-0006 |
| Explanations | `DecisionReport` for every decision and failure; `Explain<T>()` | ADR-0006 |
| Other policies resolved | layer, basic input ownership (dialogs block below), pooling (Destroy / CacheOne), transition | ADR-0006 |
| Typed data and results | `UIController<TView,TData,TResult>` (one base for screens and dialogs), `UINone`, `UIResult<T>` statuses, `UIHandle<T>` | ADR-0002, 0003 |
| Ticking | opt-in `IUITickable`, one `UITickDispatcher`, Visible only | ADR-0002 |
| View pooling | views pooled by their factory (Destroy / CacheOne); instances never reused | ADR-0004, 0006 |
| Lifecycle | table-driven, all 11 states declared, 7 enabled; instance lifetime separate from view lifetime | ADR-0004 |
| Rendering ownership | `IRenderRoot`, `RenderCapabilities` (Unmeasured by default), `RenderGroup`, `ILayerHost`; view-owned vs shared roots | ADR-0005 |
| Ownership and cleanup | root/scene/instance scopes; outcome latch; children closed first; one 12-step exception-safe cleanup path | ADR-0007 |
| Cancellation | lifetime vs wait tokens; full semantics table | ADR-0003 |
| Explicit DI | `HybridUIRoot` builds `IHybridUI`; factories receive dependencies; no statics | ADR-0003 |
| Backends | minimal uGUI and Toolkit backends with layers, view factories, fade transition | ADR-0005, 0008 |
| Compatibility | Unity 6000.3.10f1 main project; Unity 2022.3.62f3 compile + EditMode check on a copy; uGUI-only, Toolkit-only and both chosen at runtime | ADR-0008 |

## Public API in Phase 1 (nothing else is public)
```csharp
// IHybridUI (also available as UIContext.UI, whose default scope is the calling instance)
Task<UIResult<TResult>> ShowScreenAsync<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
    where TScreen : IUIController<TData, TResult>;
Task<UIResult<UINone>> ShowScreenAsync<TScreen>(ShowOptions options = default, CancellationToken lifetime = default)
    where TScreen : IUIController<UINone, UINone>;
Task<UIResult<TResult>> ShowDialogAsync<TDialog, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
    where TDialog : IUIController<TData, TResult>;
UIHandle<TResult> Open<TUI, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
    where TUI : IUIController<TData, TResult>;
bool Close(UIInstanceId id);          // false if an outcome is already latched
void CloseScope(UIScopeId scope);
void CloseAll();
DecisionReport Explain<TUI>(ShowOptions options = default);

// UIHandle<TResult>
Task Presented; Task<UIResult<TResult>> Result; UIState State;
bool Close(TResult value); bool Dismiss(); Task<UIResult<TResult>> WaitAsync(CancellationToken wait);
```
`ShowOptions` (Phase 1): `Backend`, `Layer`, `Transition`, `Pooling`, `Scope`. Developer base types: `UIController<TView, TData, TResult>`, `UGUIView`, `ToolkitView`, `IUITickable` (ADR-0002). `ShowScreenAsync` with a type registered as a dialog, or the reverse, throws before any UI exists. `Open` registers a screen or dialog only. `ShowPopup`, `ShowHUD`, `ShowNotification`, `ShowAlert` are **not** added until Phase 2 implements their policies. `Open` with category Hud/Popup/Notification/Alert/WorldSpace/Custom fails with "category X is supported from Phase N". No placeholder that silently behaves like a screen.

## Out of scope (unchanged phases)
Phase 2: navigation history and back, stack rules, queue, priority arbitration and interrupts, full input ownership, Input System adapter, popup/HUD/notification/alert APIs.
Phase 3: Covered/Suspending/Suspended/Resuming, visibility and suspension policies, bounded pools and eviction, profiler markers, counters, benchmarks.
Phase 4: Hybrid UI Manager window, wizard. Phase 5: demo project.
Not planned yet: Addressables loading adapter.

## Repository layout after Phase 1
```
Assets/HybridUI/
  Core/              catalog, resolver, lifecycle, controllers, results, scopes, contracts
  UGUI/              uGUI views, view factory, layer host
  Toolkit/           UI Toolkit views, view factory, layer host
  Editor/            layer bakers, validators (Assembly-CSharp-Editor)
  Tests/Editor/      EditMode tests; PlayMode cases enter Play Mode from EditMode
  Tests/Fixtures/    test-only types needing a second assembly (#if UNITY_EDITOR)
Packages/manifest.json, ProjectSettings/   Unity 6000.3.10f1 project at the repository root
Tools/run-tests.sh   main project, EditMode or PlayMode
Tools/run-compat.sh  copy of Assets/HybridUI in a throwaway 2022.3.62f3 project (TestOutput/, ignored)
CHANGELOG.md
Documentation/Technical/  COMPATIBILITY.md, TEST_RESULTS.md, SPIKE_TOOLKIT_SUSPENSION.md
```

## Steps (original eight, extended; each compiles and passes tests before the next)

Status key: **implemented** (code exists), **tested** (automated tests ran and passed in a recorded session), **manually verified** (done by hand in the Editor and recorded), **approved** (accepted by the owner in review).

Progress (2026-12-17; Phase 1 is implemented and tested, not yet approved as a whole):
| Step | Implemented | Tested | Manually verified | Approved |
|---|---|---|---|---|
| 1–6 | yes | yes, both versions | uGUI views in the verification scene (Unity 6 Editor) | yes |
| 7a spike | yes | n/a (measurements) | no | ADR-0009 accepted (architecture only) |
| Root-destruction gate | yes | yes, both versions | no | yes |
| 7b Toolkit backend | yes | yes, both versions | Toolkit views in the verification scene (Unity 6 Editor) | yes |
| 8 hybrid integration | yes | yes, both versions | partly: checklist steps 7, 8, 15 and the draw and input part of 9; step 16 as a scripted Profiler-counter baseline; Unity 6 Editor on macOS only | no: awaiting the final Phase 1 review |

History:
- Steps 1–6 implemented and approved. A pre-Toolkit review added async supervision, `HybridUIRoot.ShutdownAsync` and the central frame driver (`IUIBackend.Advance`).
- Spike 7a completed; ADR-0009 accepted 2026-12-17 (architecture only). Draw calls, CPU time, Canvas/panel drawing order and 2022.3 mesh generation were not measurable in batchmode and need interactive profiling.
- Root-destruction gate reviewed. Step 7b (Toolkit backend) implemented and passing on both versions (Toolkit only); awaiting review. Combined uGUI + Toolkit tests belong to step 8. Phase 2 does not start until both backends pass their independent and combined integration tests.
- Step 7b reviewed. Step 8 (hybrid integration, verification scene and checklist) implemented and passing on both versions; awaiting review and a manual checklist run.
- Root-destruction gate (2026-12-17): `HybridUIRootDestructionTests` 6/6 on both versions; awaiting review.
- Final consistency pass (2026-12-17): Toolkit fade start opacity fixed for views styled by USS; real-input, Frame Debugger and Profiler baseline runs recorded on Unity 6. Latest test counts are in `Documentation/Technical/TEST_RESULTS.md` (this list no longer repeats them).
1. **Project skeleton and rule tests.** Unity 6 project at the repository root, `Assets/HybridUI/` module folders with READMEs, `SourceRuleTests` (no asmdefs, folder boundaries, no runtime reflection or `Find*`, with self-tests of the rules), `run-tests.sh`, `run-compat.sh`. Exit: zero compile errors and all EditMode tests passing on Unity 6 and on the 2022.3 copy.
2. **Catalog and assets.** Enums (`UICategory`, `UIBackendKind`, `UIState`), `UINone`, `IUIController<TData,TResult>`, `UIDefinitionId`, `UIDefinition`, `UIViewAsset`, `UIRegistry`, `UICatalog` with factory delegates, `UIRegistration`, startup validation (`UICatalogValidation`, `UICatalogProblem`). `UIProfile` and `HybridUISettings` move to step 3, where their fields are first read (creating them empty here would be placeholders). Exit: EditMode tests for lookup by `Type`, id format and uniqueness, missing and duplicate registrations, the same `Type` registered twice, same-`Type.Name` controllers in two namespaces and in a second assembly (`Tests/Fixtures/`, Assembly-CSharp), no instantiation on registration, and the runtime source scan for `Type.GetType`/`Activator`/`Assembly.Load`.
3. **Policy resolvers and explanations.** `UIProfile` and `HybridUISettings` assets with the fields the resolvers read; `PolicyDecision<T>`, distinct priority types, backend resolver (8 inputs, strict overrides), layer, input (basic), pooling, transition resolvers, `DecisionReport`. Exit: one test per rule and per exclusion reason, determinism test, strict-override failure tests.
4. **Lifecycle, controller, context, results, ticking.** Transition table and handlers (7 enabled states), `UIController<TView,TData,TResult>`, `UINone`, `UIContext` with subscription bags, `UIResult<T>`, `UIHandle<T>`, `UITickDispatcher`, fake backend and fake view factory with pooling and controllable async transitions. Exit: transition-table tests, paired hook order, every row of ADR-0003's cancellation table, "result completes once, after cleanup", Visible-only ticking, no allocation per tick, a pooled fake view reused by a new instance with a fresh controller.
5. **Scopes, ownership, cleanup, facade.** Root/scene/instance scopes, outcome latch, the 12-step `Release` path with per-step guards, `IRenderRoot`/`RenderGroup`/`ILayerHost` contracts, `HybridUIRoot` composition, `IHybridUI`. Exit: every row of ADR-0007's failure table; a throwing step at each of the 12 positions (cleanup continues, outcome unchanged, inconsistent view destroyed not pooled); parent closes children; releasing one instance leaves others' roots and groups unchanged; shared roots never destroyed.
6. **uGUI backend.** Layer Canvases and pool container (baked by an editor command), `ILayerHost` attach/detach by reparenting, `UGUIView`, prefab view factory with CacheOne, fade transition, `IRenderRoot` for view-owned nested Canvases, `WithUGUIView<T>` registration. Exit: PlayMode tests: show/result/reuse, bind/unbind listener counts, failure during bind destroys the view, scene unload closes scene scope.
7. **Toolkit spike, then Toolkit backend.**
   - 7a Spike (time-boxed, 1 day): measure on both versions `display:none`, `visible=false`, disabling `UIDocument`, separate `PanelSettings`: state survival, tree rebuild, draw calls, CPU markers, allocations. Output: SPIKE_TOOLKIT_SUSPENSION.md + an ADR with `RenderCapabilities` for Toolkit roots and the chosen owned-root type (written as ADR-0009, because ADR-0008 was taken by the project layout). Draw calls and CPU markers could not be captured in batchmode; see the spike report.
   - 7a also measures how uGUI Canvas and Toolkit panel sort orders interleave (drawing and input) on both versions.
   - 7b Backend: layer `UIDocument`+`PanelSettings`, `ILayerHost` attach/detach in the layer container, `ToolkitView`, `VisualTreeAsset` view factory (instantiate once per view) with CacheOne, fade transition, `WithToolkitView` registration. Exit: the same PlayMode tests as uGUI, plus "reuse and show/hide do not re-instantiate".
8. **Hybrid and release.** Multi-backend screen (one controller, two views) tested on each backend and with both installed; Unity 6 run and 2022.3 compatibility run; TEST_RESULTS.md, COMPATIBILITY.md, ARCHITECTURE.md and CHANGELOG.md updated; version 0.1.0.
   - Manual verification scene `Assets/HybridUI/Samples/HybridVerification.unity`: a baked root with both backends; one confirm screen and one dialog, each with a uGUI prefab and a UXML view on the same controller. Controls: backend switch (uGUI / Toolkit / auto), Open, Complete, Dismiss, Cancel lifetime, Destroy root; a panel showing handle state, result and the `DecisionReport`. Built by an editor baker (runtime code builds no GameObjects); sample code may use only public APIs and stays out of runtime folders.
   - `Documentation/Guides/MANUAL_VERIFICATION.md`: a step-by-step checklist with the expected result per step, covering what batchmode cannot: real pointer and keyboard input, fades on screen, Canvas/panel drawing and input order, and Profiler / Frame Debugger checks. Results are recorded in TEST_RESULTS.md only when someone has run them.
   - Not a tutorial or a polished demo: those stay in Phases 4–5.

## Performance work in Phase 1 (rules, not claims)
Followed from step 1: no reflection after startup, lookups only at bind time, no `Update` in views, subscriptions only through context bags or bind/unbind, one Canvas per uGUI instance, one clone per Toolkit instance, CacheOne at most. Tests check the rules that are testable (listener counts, clone counts, no `Activator`). Allocation and frame-time numbers are Phase 3 measurements; Phase 1 makes no performance claim.

## Risks
| Risk | Effect | Handling |
|---|---|---|
| Toolkit suspension behaviour differs by version or loses state | owned-root type for Toolkit may change | spike in 7a before the backend; contract (ADR-0005) does not change |
| Controller/view split adds boilerplate | slower adoption | single-backend shape; Phase 4 wizard; review after Phase 2 |
| Task allocation per open/close | GC on frequent popups | measured in Phase 3; `Awaitable` overload on Unity 6 if needed |
| External destruction of views (scene change) | stale instances | backend destroy callback + check on next lifecycle call (ADR-0007) |
| Scope is larger than revision 1 | Phase 1 takes longer | steps unchanged in number; ownership and cancellation tests are the main addition |
| uGUI and Toolkit draw/input order may not interleave by one `RenderOrder` | hybrid layering limited | measured in 7a; until then ordering is claimed within one backend only |
| Pooled views leaking display state between instances | wrong data shown briefly | `Unbind` resets display state; controllers set everything in `OnBound`; reuse test per backend; CacheOne off by default |
| Boundaries are enforced by tests, not the compiler (no asmdefs) | a forbidden reference compiles | `SourceRuleTests` fails the run; run before every report |

## Decisions needing approval
| ADR | Decision |
|---|---|
| 0001 | superseded by ADR-0008 (one Unity 6 project, Assets only, no asmdefs) |
| 0002 rev 2 accepted | controller/view/factory/context responsibilities; single- and multi-backend shapes; delegate factories, no runtime reflection |
| 0003 rev 2 | `Task<UIResult<T>>`, statuses not exceptions, lifetime vs wait token, cancellation table |
| 0004 new | 11-state table-driven lifecycle, 7 enabled in Phase 1 |
| 0005 new | render roots (owned/shared), groups, capabilities; Toolkit spike before backend |
| 0006 new | independent policy decisions, distinct priority types, strict backend precedence |
| 0007 new | scopes, parent-child ownership, single guarded cleanup path |
| 0008 accepted | one Unity 6 project, all code in `Assets/HybridUI/`, no asmdefs; boundaries enforced by `SourceRuleTests`; 2022.3 checked on a copy |
| 0009 accepted | Toolkit view roots are `TemplateContainer`s under one `UIDocument` per layer; hide by `display:none`; detach by `RemoveFromHierarchy`; Toolkit capabilities; input-only Canvas/panel ordering claim |

Revision 2.1 amends 0001–0007 without changing these decisions; see PHASE1_REVISION2_SUMMARY.md.
