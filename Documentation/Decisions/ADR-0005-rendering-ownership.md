# ADR-0005: Render roots, attachment and render groups

- Status: accepted (revision 2.1; implementation notes from Phase 1 step 5, 2026-12-16)
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
A logical UI (one screen, one HUD) can render through several roots: a Toolkit subtree, a uGUI Canvas, or both. Phase 3 must suspend one screen, one HUD element or one group without affecting unrelated UI. Layer roots are shared and must never be destroyed or suspended by one screen. Views are pooled (ADR-0004), so render roots outlive individual UI instances.

## Contracts (Core, Phase 1)
- **`IRenderRoot`**: `Backend`, `Ownership` (ViewOwned or Shared), `Capabilities`, `SetVisible(bool)`, `SetInteractable(bool)`. Phase 3 adds `Suspend()`/`Resume()`.
- **`RenderCapabilities`**: per capability (`Hide`, `BlockInput`, `SuspendRendering`, `PreserveStateWhenSuspended`, `PreserveLayoutWhenHidden`) a value **Supported, Unsupported or Unmeasured**. Entries become Supported/Unsupported only with test or profiler evidence recorded in this repo. Phase 1 tests establish `Hide` and `BlockInput`; every suspension entry stays Unmeasured until the step-7a spike (Toolkit) and Phase 3 captures. The resolver treats Unmeasured as unavailable and says so in explanations.
- **`ILayerHost`** (one per backend): holds each layer's shared root and performs `Attach(view, layer)` / `Detach(view)`.
- **`RenderGroup`** (Core): named set of root references carrying visibility and (Phase 3) suspension requests.

## Ownership
| Object | Owner | Destroyed by | When |
|---|---|---|---|
| Shared layer root (uGUI layer Canvas; Toolkit layer UIDocument + PanelSettings) | backend `ILayerHost`, part of the baked `HybridUIRoot` hierarchy | nobody at runtime; destroyed with `HybridUIRoot` | root teardown / scene unload |
| View-owned root (uGUI view's nested Canvas; Toolkit view's root element) | the view, which its backend view factory owns | the view factory, when it destroys the view | pool full, eviction (Phase 3), inconsistent view, root teardown |
| Attachment (a view root placed in a layer root) | the `ILayerHost` | the `ILayerHost`, by Detach | instance cleanup (ADR-0007, step 8) |
| Group membership and requests | the group, by reference only | the `ILayerHost` clears them on Detach | instance cleanup |
| Logical instance | its scope | — | ADR-0007 |

Rules:
- An instance never creates, destroys or reparents render objects. It asks the layer host to attach (Loading) and detach (cleanup), and returns the view to the factory.
- Only `HybridUIRoot` teardown removes shared roots. No instance, view, factory or group destroys, disables or suspends a shared root. Hiding or suspending a whole layer (Phase 3) is a request on a root-owned group, counted like any other request.
- Detach removes every group membership and request that refers to the view's roots. A pooled view therefore never returns hidden or suspended by a group, and releasing one instance never changes another instance's roots, attachment or group state.

## Backend attachment
### uGUI
- Shared: one baked screen-space Canvas per layer under `HybridUIRoot`, sorting order from the layer's `RenderOrder`.
- View-owned: the view prefab root carries a nested `Canvas` (override sorting), a `GraphicRaycaster` and a `CanvasGroup`. The editor validator requires them; runtime adds no components.
- Attach: `SetParent(layerCanvas.transform, false)`, stretch to the layer, set the nested Canvas sorting order from the layer order plus the view's position in that layer.
- Detach: `SetParent(poolContainer, false)`. The pool container is a baked inactive child of `HybridUIRoot`, so pooled views are inactive.
### UI Toolkit
- Shared: one baked `UIDocument` per layer with a `PanelSettings` asset sorted by `RenderOrder`; its root holds a layer container element.
- View-owned: the `TemplateContainer` instantiated once per view from the definition's `VisualTreeAsset`, stretched by a package USS class.
- Attach: `layerContainer.Add(viewRoot)`; order within the layer by element index.
- Detach: `viewRoot.RemoveFromHierarchy()`; the factory keeps the element referenced while pooled.
- If the spike shows per-view suspension needs one `UIDocument` per view, the view-owned root becomes a `UIDocument` under the layer object sharing the layer's `PanelSettings`. The ownership rules above stay the same.

### Hybrid ordering
Interleaving uGUI layer Canvases and Toolkit panels by one `RenderOrder` (how a panel's sort order compares with a screen-space Canvas sort order, for drawing and for input) is **unverified** on both Unity versions. It is measured in step 7a. Until then, ordering is claimed only within one backend.

## Render groups
- Groups reference roots; they never own a root or keep one alive.
- A group is owned either by `HybridUIRoot` (declared in settings; may contain shared layer roots) or by an instance (for its own sub-elements, for example a HUD's minimap; released with that instance).
- A root may belong to several groups. Phase 3: a root is suspended while at least one request on it is active, and resumed when the last request is withdrawn.

## Backend suspension facts to establish (unverified hypotheses)
Measured on 2022.3.62f3 and 6000.3.10f1, in step 7a (Toolkit) and Phase 3 (uGUI): `Canvas.enabled = false`; Toolkit `style.display = None`; `visible = false`; disabling the `UIDocument` component (suspected to rebuild the tree from its asset and lose element state); a separate `PanelSettings` per group. For each: element/component state survival, tree rebuild, draw calls (Frame Debugger), UIElements and Canvas CPU markers (Profiler), allocations. `display:none` and disabling a `UIDocument` are treated as different mechanisms. Results go to `Documentation/Technical/SPIKE_TOOLKIT_SUSPENSION.md` and an ADR; only then do capability entries leave Unmeasured.


## Implementation notes (Phase 1 step 5)
- Contracts in `Core/Rendering/`: `IRenderRoot` (`SetVisible`, `SetInteractable`, `Ownership`), `ILayerHost` (`Attach`, `Detach`), `RenderGroup`, `RenderGroupSet` (owned by `HybridUIRoot`). `IUIView.Roots` lists a view's own roots for its whole life.
- Core shows roots before `OnShowing`, makes them interactable on entering Visible, and reverses both on release. Attach leaves roots hidden and non-interactable.
- On detach Core removes the view's roots from every group, even if the layer host's `Detach` threw; a view whose detach threw is destroyed, not pooled.
- Group visibility and suspension requests stay in Phase 3; Phase 1 groups only hold references.


## Implementation notes (Phase 1 step 6, uGUI)
- `UGUIBackendRoot` is baked by GameObject > HybridUI > Bake uGUI Layers: a screen-space overlay Canvas per settings layer (sorting order = layer order) and an inactive `Pool` container. Re-baking reuses objects and never deletes.
- `Hide` = `Canvas.enabled`; `BlockInput` = `CanvasGroup.interactable` and `blocksRaycasts`. Both are Supported for uGUI, from `HiddenOrNonInteractableRoots_ReceiveNoRaycasts` on both versions.
- A disabled nested Canvas still reports `isRootCanvas` and ignores `overrideSorting`; attach enables the Canvas, sets sorting, then hides it in the same frame.
- Sorting within a layer is layer order + sibling index. More views in one layer than the gap to the next layer would overlap it; Phase 2 stacking replaces this.


## Spike 7a outcome
Proposed in ADR-0009: the Toolkit view-owned root stays a `TemplateContainer` (a `UIDocument` per view is rejected: disabling it rebuilds the tree and loses state). Input interleaving of Canvases and panels by one sort order is measured; drawing interleaving is still unverified.

## Consequences
- Core never touches `Canvas` or `VisualElement`.
- Pooling and ownership are compatible: roots live with views, attachment lives with the layer host.
- The Toolkit view-owned root type may change after the spike; the contracts do not.

## Verification
Phase 1: releasing one instance leaves another instance's roots, attachment and group membership unchanged; no code path destroys a shared root; a pooled view is detached and in no group; hybrid test with roots from both backends in one group. Phase 3: profiler captures per backend in `Documentation/Technical/`.
