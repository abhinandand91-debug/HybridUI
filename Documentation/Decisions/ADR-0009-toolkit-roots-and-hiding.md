# ADR-0009: UI Toolkit view roots, hiding mechanism and capabilities

- Status: accepted 2026-12-17 as the Toolkit backend architecture (from spike 7a, 2026-12-16; evidence claims corrected 2026-12-16). The approval covers the architecture only, not unverified claims about cross-backend input blocking, drawing order or performance; those need integration testing.
- Date: 2026-12-16
- Deciders: Abhinandan
- Evidence: `Documentation/Technical/SPIKE_TOOLKIT_SUSPENSION.md`

## Context
ADR-0005 left the Toolkit view-owned root type and the Toolkit capability entries open until spike 7a measured `display:none`, `visible=false`, disabling `UIDocument` and a separate `PanelSettings` on 2022.3.62f3 and 6000.3.10f1. (The plan called this "ADR-0008"; that number was used for the single-project layout, so this is ADR-0009.)

## Decision
1. View-owned root: the `TemplateContainer` cloned once per view from the definition's `VisualTreeAsset`, under one baked `UIDocument` per layer with its own `PanelSettings` (`sortingOrder` = layer `RenderOrder`). No `UIDocument` per view.
2. Attach: add to the layer container. Detach: `RemoveFromHierarchy()`.
3. `SetVisible`: `style.display` None/Flex.
4. Toolkit `RenderCapabilities` in Phase 1:
   - `Hide`: Supported.
   - `PreserveLayoutWhenHidden`: Unsupported.
   - `SuspendRendering` and `PreserveStateWhenSuspended`: Unmeasured.
   - `BlockInput`: Supported only once a 7b test shows the chosen mechanism blocks pointer input; Unmeasured until then.
5. Hybrid ordering: one `RenderOrder` drives both `Canvas.sortingOrder` and `PanelSettings.sortingOrder`. Input interleaving is claimed; drawing interleaving is not. Ties go to the panel, so settings validation warns when a uGUI layer and a Toolkit layer share an order.

## Options considered
| Option | For | Against |
|---|---|---|
| `UIDocument` per view, hide by disabling it | one component toggle | rebuilds the tree, loses all state, null root while disabled (measured) |
| `visible = false` for hide | keeps all state and layout | geometry kept changing on every dirtied frame while hidden (observed on both versions; cost unmeasured) |
| **`display = None` for hide (chosen)** | no geometry changes while hidden (observed on both versions); no mesh regeneration while hidden (measured on Unity 6 only; unmeasured on 2022.3); blocks picking; keeps element identity | collapses layout; 2022.3 resets ScrollView offset (irrelevant in Phase 1, where Hidden is followed by pool or destroy); CPU and GPU cost unmeasured |

## Capability check against the spike (2026-12-17)
| Capability | Declared | Spike evidence |
|---|---|---|
| `Hide` | Supported | `display = None`: element hidden, layout collapsed, not picked; measured on both versions |
| `PreserveLayoutWhenHidden` | Unsupported | layout collapses to width 0 with `display = None`; measured on both versions |
| `PreserveStateWhenSuspended` | Unmeasured | state kept on Unity 6, ScrollView offset reset on 2022.3; no suspension mechanism chosen (Phase 3) |
| `SuspendRendering` | Unmeasured | no draw-call evidence; mesh evidence on Unity 6 only |
| `BlockInput` | Supported (7b) | not covered by the spike; `ToolkitPlayModeTests.HiddenOrNonInteractableRoots_AreNotPicked` shows `panel.Pick` returns the blocker, not the button, on both versions |

No declaration claims more than the evidence shows.

## Evidence limits
- Unity 6000.3.10f1: element state, picking, allocation of the hide/show calls and geometry changes observed. Mesh generation measured with a probe for `display` and `visible` only.
- Unity 2022.3.62f3: element state, picking, allocation and geometry changes observed. Mesh generation is **unmeasured**, because UI Toolkit did not repaint in batchmode even while visible.
- Both versions: work while detached (`RemoveFromHierarchy`) or while the document is disabled was **not exercised**, because the probe was unreachable.
- Both versions: CPU time, draw calls, GPU time and Canvas/panel drawing order are **unmeasured**. They need interactive profiling (Profiler and Frame Debugger).

## Implementation notes (step 7b, 2026-12-17)
- Non-interactable = a transparent, full-size blocker element as the view tree's last child (`pickingMode = Position`), not `SetEnabled(false)`, so controls keep their normal look during fades. The blocker also stops pointer input to elements of the same panel below the view; uGUI's non-interactable views let it through. The view container itself is `PickingMode.Ignore`.
- Views in one layer stack by attach order inside the layer document; the layer `RenderOrder` is the panel's `sortingOrder`, set by the baker.
- Getting the view delegate to the factory needed one Core change: `IUIViewFactory.LeaseAsync` takes the registered `Func<IUIView>` (null for uGUI).
- Verified Toolkit only. Pointer blocking was checked with `IPanel.Pick`, not with real input events; cross-panel and Canvas/panel blocking and drawing order are step-8 integration tests.

## Consequences
- ADR-0005's contracts stay as they are; only the Toolkit owned-root type is fixed.
- Phase 3 must choose a suspension mechanism with the 2022.3 scroll-offset finding in mind, and get draw-call evidence.
- Draw calls and drawing order still need an interactive Frame Debugger check on both versions.
