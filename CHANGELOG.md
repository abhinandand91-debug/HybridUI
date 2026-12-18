# Changelog

Notable changes per implementation step. Format: Keep a Changelog.

## [Unreleased]

### Added (Phase 2 step 1, screen stack and back routing, ADR-0010)
- `IHybridUI.Push`, `Replace`, `Pop`, `PopToRoot`, `HandleBack` and `StackDepth`. The screen below hides into history (view and controller kept) and shows again when the screen above closes.
- `UIController.OnBackRequested()`: true (default) dismisses on back, false refuses.
- Verification panel: Push screen, Replace, Pop, Pop to root, Back; Escape sends a back request.
- Tests: `NavigationTests` (22), `NavigationPlayModeTests` (2).

### Changed (Phase 2 step 1)
- The lifecycle enables Hidden → Showing (current phase 2). No change for UI opened with `Open`, `ShowScreenAsync` or `ShowDialogAsync`.
- **Breaking for code deriving from `UIInstanceBase` (internal; tests only):** new abstract members.

### Fixed
- Same-layer warning: counts only views that are shown (from the show until a hide starts or an outcome latches), not attached ones. A stack of uGUI and UI Toolkit screens no longer warns; two views of different backends shown together in one layer still do. Warning text now says "shown at once".
- Navigation: pushing a screen from the `OnVisible` hook of the screen below hung the main thread (the reconcile loop retried a screen still in its open forever). The screen below now hides into history once its open has ended. Regression test `PushFromOnVisible_HidesTheOpeningScreenAfterItsOpen`.
- UI Toolkit fade: a hide on a view whose opacity comes from USS (no inline value) started at 1 instead of the resolved opacity, causing a visible jump.

### Added
- Tests: 4 `ToolkitBackendTests` and 2 `ToolkitPlayModeTests` for the fade start opacity (fresh, shown, hidden, USS-styled and pooled views).
- `ProfilerBaselineTests` (explicit, category Baseline): 20 open/close cycles per backend with Profiler counters and an idle control sample. Measurement only; no pass/fail threshold.
- Recorded the first manual verification run (Unity 6 Editor, macOS): real-click input and Frame Debugger drawing order across backends.

## [0.1.0] - 2026-12-17
Phase 1 (screens and dialogs on uGUI and UI Toolkit). Distributed as source under `Assets/HybridUI/`; no package version or tag.

### Added (step 8, hybrid integration)
- Catalog validation: `UndeclaredToolkitView` (a definition has a Toolkit asset but its registration has no `WithToolkitView`) and `ViewTypeMismatch` (a declared view does not implement the controller's `TView`). The controller's `TView` is read once at registration from its type hierarchy.
- Runtime warning, once per layer, when uGUI and UI Toolkit views are attached to the same layer at once (their relative order is undefined).
- Sample `Samples/HybridVerification`: `IConfirmView`, `ConfirmController` (one controller for both backends), `ConfirmViewUGUI`, `ConfirmViewToolkit`, and `HybridVerificationPanel`. **Tools > HybridUI > Build Hybrid Verification Scene** builds the scene and its assets.
- `Documentation/Guides/MANUAL_VERIFICATION.md`.
- Tests: `HybridCatalogTests` (5), `HybridPlayModeTests` (8: each backend alone, choice and overrides, result contract, input across backends, same-layer warning, root destruction, `ShutdownAsync`, the built scene).

### Changed (step 8)
- **Behaviour:** catalogs with the two mistakes above now fail validation at startup instead of failing when the UI opens.

### Added (step 7b, Toolkit backend)
- `ToolkitView` (plain class: `OnCreated` once, `OnBind`, `OnUnbind`), `WithToolkitView(() => new MyView())`, `ToolkitBackendRoot`, and the editor command GameObject > HybridUI > Bake Toolkit Layers. The command creates one `UIDocument` per layer and one `PanelSettings` asset per layer, copied from a template and sorted by the layer order.
- Toolkit view factory: the UXML is cloned once per view; CacheOne pooling. Fade transition on `style.opacity`, advanced by `IUIBackend.Advance`.
- Capabilities: Hide and BlockInput Supported, PreserveLayoutWhenHidden Unsupported, suspension Unmeasured.
- Tests: `ToolkitBackendTests` (13 EditMode), `ToolkitPlayModeTests` (8 Play Mode, Toolkit only).

### Changed (step 7b)
- **Breaking for custom view factories:** `IUIViewFactory.LeaseAsync(definition, createView, cancellation)` receives the registered view delegate.
- The uGUI baker's child and component helpers moved to `Editor/BakerUtility` (no behaviour change).

### Added (root destruction gate)
- `HybridUIRootDestructionTests` (Play Mode, 6): destroying the HybridUIRoot GameObject with a visible, opening or closing screen, a child dialog, pooled views, and running fades.

### Changed (root destruction gate)
- ADR-0002 and ADR-0009 accepted. The README states that HybridUI is distributed as source in `Assets/HybridUI/`, not as a UPM package.
- An owner close during a running hide transition now snaps it (outcome unchanged). This affects `ShutdownAsync`, `CloseScope`, `CloseAll`, scene unload and parent close, which no longer wait for a running hide fade.

### Fixed (root destruction gate)
- Destroying the root while a hide fade ran left the handle incomplete forever.
- Release touched views that Unity had already destroyed with the root (a destroyed-view check now runs after each await). It also logged a misleading "destroyed outside HybridUI" warning during root teardown.
- The uGUI fade player wrote to destroyed CanvasGroups when a fade was snapped or advanced after its view was destroyed. Such fades now end without touching the group.

### Added (pre-Toolkit review)
- `HybridUIRoot.ShutdownAsync()`: awaitable teardown that finishes every scope and pooled-view release, then faults with the collected errors if a step threw. Repeated calls return the same task. `OnDestroy` remains a best-effort fallback that logs a fault.
- `IUIBackend.Advance(in UITime)`: the backend's frame work, called by `HybridUIRoot.Update` after controller ticks. **Breaking for custom backends**: implement `Advance`.

### Changed (pre-Toolkit review)
- `UGUIBackendRoot` no longer has an `Update`; uGUI fades advance through `HybridUIRoot` (same unscaled time). They only advance while the `HybridUIRoot` is initialized, which is already required to show UI.
- The internal `HybridUIRoot.Shutdown()` used by tests is replaced by `ShutdownAsync()`.

### Fixed (pre-Toolkit review)
- An exception escaping the step guards in the open or release path left `Result` incomplete and the instance stuck in its scope. Both paths now have a top-level guard, and release always completes.
- A throwing snap callback in a transition player made `Close`/`Dismiss` (and scope release or shutdown) throw.
- Fire-and-forget operations (open, release, `CloseScope`, `CloseAll`, `CloseScene`, `OnDestroy` shutdown) could lose exceptions. They are now supervised and logged.
- Root shutdown discarded its task, and one throwing step stopped the rest of shutdown.
- The instance lifetime `CancellationTokenSource` and the show-transition source were never disposed.

### Corrected (pre-Toolkit review)
- Spike 7a report and ADR-0009 separate Unity 6 measurements from 2022.3 unmeasured results, label geometry changes as observations, and mark the detach and disabled-document hidden phases as not exercised.

### Added (step 7a)
- Spike `ToolkitSuspensionSpike` (explicit, category `Spike`) and report `Documentation/Technical/SPIKE_TOOLKIT_SUSPENSION.md` with raw output; ADR-0009 (proposed): Toolkit view roots are `TemplateContainer`s, hide by `display:none`, detach by `RemoveFromHierarchy`, Toolkit capabilities.

### Added (step 6)
- uGUI backend (`UGUI/`): `UGUIView` (requires Canvas, CanvasGroup, GraphicRaycaster on the prefab root), `UGUIBackendRoot` (baked; pass `Backend` to `HybridUIRoot.Initialize`), layer host (reparent to the layer Canvas, override sorting, detach into the inactive pool), prefab view factory with CacheOne, `none`/`fade` transitions on CanvasGroup alpha, `WithUGUIView<TView>()`.
- Editor command GameObject > HybridUI > Bake uGUI Layers (`UGUIBackendBaker`): a Canvas per `HybridUISettings` layer and an inactive pool container; re-baking updates and never deletes.
- Catalog validation of declared views: `RegisteredViewMissing`, `InvalidViewAsset`.
- Play Mode tests run as EditMode tests that enter Play Mode (ADR-0008).

### Fixed (step 6)
- A view whose controller's `OnBound` threw was returned for pooling; it is now destroyed (ADR-0007 failure table).
- A Unity view destroyed outside HybridUI is detected when the instance is released (unbind, detach and return skipped, warning logged).

### Added (step 5)
- `IHybridUI` (`ShowScreenAsync`, `ShowDialogAsync`, `Open`, `Close`, `CloseScope`, `CloseAll`, `Explain`) and `HybridUIRoot` (`Initialize(register, backends)`, drives the tick dispatcher, closes scene scopes on unload, tears down on destroy).
- Scopes: `UIScopeId` (root, scene), instance scopes behind `UIContext.UI`; children close newest first before their parent hides; requests into a closing scope end as `ClosedByOwner`.
- `UIInstanceId`; `UIContext.UI` and `UIContext.Explain`; `ShowOptions.Scope`.
- Rendering contracts: `IRenderRoot`, `RootOwnership`, `ILayerHost`, `RenderGroup`, `RenderGroupSet`; `IUIView.Roots`; `IUIBackend.Capabilities` and `LayerHost`; `IUIViewFactory.ReleasePooled`.
- Release path completed to ADR-0007's 12 steps: roots shown before `OnShowing`, interactable only while Visible; detach and group clearing between `Unbind` and return; a view destroyed outside HybridUI skips steps 7–9.

### Changed (step 5)
- `UIContext.InstanceId` is a `UIInstanceId` (was `int`).
- A controller whose `Tick` throws is logged once and stops ticking (ADR-0002); step 4 kept ticking it.

### Added (step 4)
- `UIController<TView, TData, TResult>` with paired hooks, `UIContext`, `UISubscriptions`.
- `UIResult<T>`, `UIResultStatus`, `UIHandle<TResult>` (`Presented`, `Result`, `State`, `Close`, `Dismiss`, `WaitAsync`).
- `UITransitionTable` and `UIInstance`: table-checked lifecycle, outcome latch, guarded release path (cleanup errors never change the outcome; inconsistent views destroyed, not pooled).
- `IUIView`, `IUIViewFactory`, `IUITransitionPlayer`, `IUIBackend`; `IUITickable`, `UITime`, `UITickDispatcher` (Visible-only, allocation-free tick).

### Added (step 3)
- `HybridUISettings` and `UIProfile` assets, `UIOptional<T>`, `CategoryDefaults`, `LayerDefinition`; `UIDefinition` overrides (forced backend, layer, transition, pooling, input ownership and priority, required capabilities).
- Policy values: `PolicyDecision<T>`, `PolicySource`, `RenderOrder`, `InputPriority`, `LayerId`, `TransitionId`, `InputOwnership`/`InputPolicy`, `PoolingPolicy`, `RenderCapability`/`CapabilitySupport`/`RenderCapabilities`, `InstalledBackend`, `ShowOptions` (backend, layer, transition, pooling).
- Resolvers: backend (ADR-0006 precedence, strict overrides), layer, input (basic), pooling, transition; `PresentationResolver.TryResolve` and `Explain` returning `DecisionReport`; `PresentationConfiguration` validation.

### Added (step 2)
- `UICategory`, `UIBackendKind`, `UIState` (11 states), `UINone`, `IUIController<TData, TResult>`.
- `UIDefinitionId` (stable serialized id), `UIDefinition`, `UIViewAsset`, `UIRegistry` (ScriptableObjects; no type names stored).
- `UICatalog`: `Screen`/`Dialog` registration with factory delegates keyed by exact `System.Type`; `Validate` links ids to definitions once and reports every problem in one pass (`UICatalogValidation`, `UICatalogProblem`, `UICatalogProblemKind`); lookups by `Type` or id; no reflection, factories never called during registration or validation.
- Tests: id format and equality, every validation problem, lookup rules, same-`Type.Name` controllers in two namespaces and in a second assembly (`Tests/Fixtures/`).

### Changed
- Layout: one Unity 6000.3.10f1 project at the repository root with all code in `Assets/HybridUI/`; no package, no asmdefs (ADR-0008, supersedes ADR-0001). The step-1 package and the two host projects were removed.

### Added
- Phase 1 step 1: `Assets/HybridUI/` module folders (`Core`, `UGUI`, `Toolkit`, `Editor`, `Tests`) with READMEs.
- `SourceRuleTests`: no asmdefs; Core uses no backend, TMP, Input System or editor code; backends do not use each other; runtime code uses no reflection or `Find*`; self-tests of the rules.
- `Tools/run-tests.sh` (Unity 6 project) and `Tools/run-compat.sh` (Unity 2022.3 check on a copy).
