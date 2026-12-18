# HybridUI architecture

Status: revision 2.7 (2026-12-17; layout per ADR-0008; frame driver and async supervision from the pre-Toolkit review; Toolkit backend and hybrid integration; manual verification evidence; Phase 2 step 1, screen stack and back, ADR-0010). Implemented and tested: Phase 1 steps 1–8. Approved: steps 1–7b. Step 8 and Phase 1 as a whole: awaiting the final Phase 1 review. Manually verified (Unity 6 Editor, macOS only): see `../Technical/TEST_RESULTS.md`. Decisions are in `../Decisions/` (ADR-0001 superseded; ADR-0002 to ADR-0009 accepted). *(Phase n)* marks parts designed now and built later.

## 1. Flow of a request
```
Game code ── m_UI.ShowDialogAsync<ConfirmDialog, ConfirmData, bool>(data, token)
  1. Catalog      typeof(TController) → registration (definition, factories), dictionaries built and validated at startup
  2. Resolver     independent policy resolvers → PresentationDecision (+ DecisionReport on demand/failure)
  3. Scope        decides the owner: root, scene, or the calling instance (child)
  4. Lifecycle    Created → Loading → Showing → Visible … Hiding → Hidden → Destroyed (table-driven)
  5. Backend      view leased from its factory (new or pooled), attached by the layer host, bound
  6. Result       UIResult<bool> completes once, after cleanup, on the main thread
```

## 2. Project layout (ADR-0008)
One Unity 6000.3.10f1 project at the repository root; all code in `Assets/HybridUI/`, no asmdefs.
```
Assets/HybridUI/
  Core/          no uGUI, UI Toolkit, TMP, Input System or UnityEditor      (Assembly-CSharp)
  UGUI/          Core + UnityEngine.UI, never UI Toolkit                    (Assembly-CSharp)
  Toolkit/       Core + UnityEngine.UIElements, never uGUI                  (Assembly-CSharp)
  Editor/        bakers and validators                                      (Assembly-CSharp-Editor)
  Tests/Editor/  EditMode tests; PlayMode via EnterPlayMode                 (Assembly-CSharp-Editor)
  Tests/Fixtures/ test-only types needing a second assembly, #if UNITY_EDITOR (Assembly-CSharp)
  Samples/HybridVerification/  verification scene: public API only; Editor/ builds it (Assembly-CSharp / -Editor)
```
Backends never use each other; Core never uses a backend. Both backends are always compiled; which ones run is chosen at runtime. Enforced by `SourceRuleTests`. Unity 2022.3 compatibility is checked on a throwaway copy (`Tools/run-compat.sh`).

## 3. Core concepts
| Concept | Defined in | Phase |
|---|---|---|
| `UICategory` (Screen, Hud, Dialog, Popup, Alert, Notification, WorldSpace, Custom) | Core | 1 (Screen, Dialog presentable; others rejected with a clear message until their phase) |
| `UIDefinition` (stable `UIDefinitionId`, category, one `UIViewAsset` per backend, no type names), `UIRegistry` | `Core/Registration/` | 1 (step 2) |
| `UIProfile`, `HybridUISettings`, `UIOptional<T>`, `CategoryDefaults`, `LayerDefinition` | `Core/Configuration/` | 1 (step 3) |
| `UICatalog` (`Screen`/`Dialog` registration `(id, factory)`, runtime keys = exact `System.Type`, `Validate` reports every problem in one pass), `UIRegistration`, `UICatalogValidation` | `Core/Registration/` | 1 (step 2) |
| `UIController<TView,TData,TResult>` (only controller base), `IUIController<TData,TResult>`, `UINone`, `UIContext`, `UISubscriptions` | `Core/Controllers/` | 1 (step 4) |
| `IUITickable`, `UITime`, `UITickDispatcher` | `Core/Ticking/` | 1 (step 4) |
| `UGUIView`, `UGUIBackendRoot`, uGUI layer host, view factory, fade, `WithUGUIView` | `UGUI/` | 1 (step 6) |
| `UGUIBackendBaker` (Bake uGUI Layers) | `Editor/` | 1 (step 6) |
| `ToolkitView`, Toolkit layer host, view factory | `Toolkit/` | 1 (step 7b, pending) |
| `IRenderRoot`, `RootOwnership`, `ILayerHost`, `RenderGroup`, `RenderGroupSet` | `Core/Rendering/` | 1 (contracts, step 5; suspension in 3) |
| `UITransitionTable`, `UIInstance` (open path, latch, release path) | `Core/Lifecycle/` | 1 (7 states, step 4), 3 (4 more) |
| `IUIView`, `IUIViewFactory`, `IUITransitionPlayer`, `IUIBackend` | `Core/Views/` | 1 (step 4; roots, layer host and capabilities in step 5; `Advance` frame contract in the pre-Toolkit review) |
| Policy values (`PolicyDecision<T>`, `RenderOrder`, `InputPriority`, `LayerId`, `TransitionId`, `ShowOptions`, `RenderCapabilities`) | `Core/Policies/` | 1 (step 3) |
| `PresentationConfiguration`, one resolver per policy, `PresentationResolver` (`TryResolve`, `Explain`), `DecisionReport` | `Core/Resolution/` | 1 (5 policies, step 3), 2–3 (4 more) |
| Scopes and ownership tree (`UIScopeId`, root/scene/instance scopes) | `Core/Scopes/` | 1 (step 5) |
| `IHybridUI`, `HybridUIRoot` (composition root, frame driver, awaitable `ShutdownAsync`) | `Core/Facade/`, `Core/` | 1 (step 5; `ShutdownAsync` and frame driver in the pre-Toolkit review) |
| `UIResult<T>`, `UIResultStatus`, `UIHandle<T>` | `Core/Results/` | 1 (step 4) |
| Layers (shared roots per layer) | Core + backends | 1 basic, 2 full |
| Navigation, stack, queue, priority arbitration, input ownership | Core | 2 |
| Suspension, visibility policy, bounded pools, eviction, diagnostics | Core + backends | 3 |
| Hybrid UI Manager window, wizard | Editor | 4 |

## 4. Separate responsibilities
| Service | Controls | Phase |
|---|---|---|
| Catalog / registry | which UI exists, how it is created | 1 |
| Resolver | each policy decision, with source and reasons | 1 → 3 |
| Lifecycle | state of each instance, hook order | 1 → 3 |
| Scopes / ownership | who closes and releases what | 1 |
| Layers | render order (`RenderOrder`) and shared roots | 1 basic |
| Input ownership | who receives input (`InputPriority`) | 1 basic (dialogs block below), 2 full |
| Navigation | where the user goes, back history | 2 (step 1: screen stack and back routing, ADR-0010) |
| Stack | what sits above what | 2 (step 1: screens only) |
| Queue | what appears next (`QueuePriority`) | 2 |
| Presentation priority / interrupts | which request wins (`PresentationPriority`) | 2 |
| Suspension / visibility | rendering, input and update work of covered UI | 3 |
| View pooling | view reuse, bounds, eviction (views only; instances are never reused) | 1 cache-one, 3 full |
| Ticking | one dispatcher, opt-in, Visible only | 1 |
| Diagnostics | explanations, markers, counters | 1 explanations, 3 full |
The four priority-like values are distinct types and never compared with each other (ADR-0006).

## 4a. Screen stack and back (ADR-0010, Phase 2 step 1)
One `UINavigationStack` per root. `Push` hides the screen below into history (Visible → Hiding → Hidden, no outcome, view kept); when the top closes, the one below goes Hidden → Showing → Visible with the same view and controller. `Replace` and `PopToRoot` close screens as ClosedByOwner. `HandleBack` goes to the newest open dialog, then the top screen (`OnBackRequested` can refuse); the bottom screen is never asked. Operations change the list at once; one reconcile loop brings the states in line.

## 5. Lifecycle (ADR-0004)
Two lifetimes: a **logical instance** (controller, context, outcome, subscriptions, scope; one presentation) and a **view** (owned by its backend factory, possibly pooled, leased by one instance at a time). Eleven instance states: Created, Loading, Showing, Visible, Covered, Suspending, Suspended, Resuming, Hiding, Hidden, Destroyed. Table + per-state handlers; Phase 1 enables seven. **Hidden** = not presented, view still leased, lifetime not ended (Phase 1 passes through it on close). **Covered** = open, something above it. **Suspended** = open, rendering/input/tick stopped, state kept. **Destroyed** = logical lifetime ended; the view is pooled or destroyed by its factory. Paired hooks: `OnCreated`/`OnDestroyed`, `OnBound`/`OnUnbinding`, `OnShowing`/`OnHiding`, `OnVisible`/`OnHidden`.

## 6. Rendering ownership (ADR-0005)
Render roots are **view-owned** (the view's nested Canvas or Toolkit root element; destroyed only by the view factory) or **shared** (layer Canvas / layer UIDocument, owned by the backend's `ILayerHost` inside `HybridUIRoot`, never destroyed at runtime). The layer host owns attachment: it attaches a leased view in Loading and detaches it during cleanup, clearing its group memberships and requests. Groups reference roots and never own them. Capabilities are Unmeasured until evidence exists.

**Hybrid ordering (step 8).** Each layer has a Canvas (uGUI) and a panel (UI Toolkit), both sorted by the layer's `RenderOrder`. Between layers, input order across backends is tested: the higher layer gets the raycast first in both directions. Within one layer, the relative order of uGUI and Toolkit views is undefined. `LayerBackendMonitor` logs one warning per layer when both backends have views shown there at once (a view counts from its show until its hide starts or its outcome latches). Drawing order was observed once in the Frame Debugger (Unity 6000.3.10f1 Editor, macOS, Metal): Canvas and panel draws interleave by sort order, and at an equal order the panel drew after the Canvas, matching the input tie-break. Not checked on 2022.3 or in a player; the within-layer order stays undefined by contract (ADR-0009).

## 7. Controllers and views (ADR-0002)
One controller base, `UIController<TView, TData, TResult>`, for screens and dialogs (category comes from registration). Single-backend: `TView` is the concrete `UGUIView`/`ToolkitView` class, no interface. Multi-backend: `TView` is a backend-neutral interface, one view class per backend; the controller sees no rendering type. Catalog validation checks that each declared view implements the controller's `TView`, and that a definition with a Toolkit asset declares `WithToolkitView`. Views never know their controller and keep no instance state after `Unbind`. Factories are delegates registered at composition time; no runtime reflection. `UIContext` provides the lifetime token, `Complete`/`Dismiss`, child UI and subscription bags. Ticking is opt-in (`IUITickable`), driven by one `UITickDispatcher` from `HybridUIRoot.Update`, registered by the lifecycle manager for Visible instances only.

**Frame driver.** `HybridUIRoot.Update` is the only HybridUI `Update`. Each frame it ticks Visible controllers, then calls `IUIBackend.Advance(UITime)` on every installed backend for its frame work (Phase 1: transitions; uGUI fades use unscaled time). Backends, backend roots and views have no `Update` of their own. A backend that throws in `Advance` is logged once and keeps being advanced.

## 8. Async and cancellation (ADR-0003)
`Task<UIResult<T>>`; the lifetime token closes the UI, a wait token only stops waiting. UI outcomes are statuses; exceptions only for caller errors before any UI exists. Results complete once, after cleanup.

**Supervision.** The open and release paths each have a top-level guard. An exception that escapes the per-step guards becomes the Failed outcome if no outcome was latched yet, otherwise a cleanup error. Release then runs steps 9–12 with the view treated as inconsistent, so `Result` always completes and the instance's lifetime `CancellationTokenSource` is always disposed. Fire-and-forget work (open, release, scope closes, `OnDestroy` shutdown) goes through `UITasks.Forget`, which logs a fault instead of losing it. `HybridUIRoot.ShutdownAsync` is awaitable: it finishes every scope release and pooled-view release, then faults with the collected errors if any step threw. `OnDestroy` starts it as a best-effort fallback.

## 9. Ownership and failure recovery (ADR-0007)
Root scope, scene scopes, instance scopes. The first accepted outcome is latched. One 12-step cleanup path for every case (ADR-0007): latch → untick → children → hide → unbind → detach → return view → `OnDestroyed` → leave scope → complete result. Each step is guarded; cleanup errors are logged and collected but never replace the outcome. A view whose binding or unbinding failed is destroyed, never pooled.

## 10. Performance rules (designed in; measured in Phase 3)
| Area | Rule | How checked |
|---|---|---|
| Allocations | no per-frame allocations from the framework in steady state; open/close may allocate (Task, handle) | Profiler GC Alloc on a steady HUD scene (Phase 3) |
| Reflection | none; catalog keyed by exact `Type`, built once; no type-name matching anywhere | source-scan test for `Type.GetType`/`Activator`/`Assembly.Load` in runtime code |
| Component and element lookups | only when a view is created or bound (`GetComponent<IUIView>` once, `Q<T>` once per widget) | review; Phase 3 counters |
| Visual tree rebuilding (Toolkit) | a view's tree is instantiated once per view and reused across instances; show/hide does not reclone | PlayMode test counts instantiations |
| Canvas rebuilds (uGUI) | each view has its own nested Canvas so its changes are expected not to dirty siblings (to be confirmed) | Profiler `Canvas.BuildBatch` (Phase 3) |
| Update work | one `Update` (on `HybridUIRoot`) for all UI: controller ticks, then backend `Advance` (transitions); opt-in ticks for Visible instances only; no `Update` in views or backends | tests: dispatcher allocations and registration states; tick-then-advance order (`HybridUIRootTests`) |
| Event subscriptions | only through context bags or view bind/unbind; counted | test: listener counts before/after |
| Render root ownership | owned vs shared, never destroyed by non-owners | test |
| Pools | Phase 1 keeps at most one unbound view per definition and backend (CacheOne, per profile); Phase 3 bounded pools with eviction | test |
| Memory retention | only views are retained when pooled; controllers, contexts and results are released at Destroyed; pooled views listed by diagnostics | Phase 3 memory capture |
| Async | one Task per open/close; no Tasks in HUD update paths | review |
No performance claim is made until a profiler capture in this repo supports it.

## 11. Rules
- Deterministic: same catalog, settings and request → same decision.
- Every automatic decision is overridable; an override that cannot be honoured fails with an explanation.
- Configuration in ScriptableObjects; runtime state never stored in them.
- An API is public only when its phase implements it.
