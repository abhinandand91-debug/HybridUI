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
| `BlockInput` | Supported (7b; unchanged after the manual run) | not covered by the spike; `ToolkitPlayModeTests.HiddenOrNonInteractableRoots_AreNotPicked` shows `panel.Pick` returns the blocker, not the button, on both versions. Real mouse clicks (Unity 6000.3.10f1 Editor, macOS, 2026-12-17) gave no evidence against it, but did not exercise the blocker itself: see "Manual run" below |

No declaration claims more than the evidence shows.

## Evidence limits
- Unity 6000.3.10f1: element state, picking, allocation of the hide/show calls and geometry changes observed. Mesh generation measured with a probe for `display` and `visible` only.
- Unity 2022.3.62f3: element state, picking, allocation and geometry changes observed. Mesh generation is **unmeasured**, because UI Toolkit did not repaint in batchmode even while visible.
- Both versions: work while detached (`RemoveFromHierarchy`) or while the document is disabled was **not exercised**, because the probe was unreachable.
- Both versions (spike): CPU time, draw calls, GPU time and Canvas/panel drawing order were **unmeasured** in batchmode. The manual run below covers drawing order and a CPU/GC baseline on Unity 6 only; GPU time is still unmeasured, and draw calls only as Frame Debugger event counts.

## Implementation notes (step 7b, 2026-12-17)
- Non-interactable = a transparent, full-size blocker element as the view tree's last child (`pickingMode = Position`), not `SetEnabled(false)`, so controls keep their normal look during fades. The blocker also stops pointer input to elements of the same panel below the view; uGUI's non-interactable views let it through. The view container itself is `PickingMode.Ignore`.
- Views in one layer stack by attach order inside the layer document; the layer `RenderOrder` is the panel's `sortingOrder`, set by the baker.
- Getting the view delegate to the factory needed one Core change: `IUIViewFactory.LeaseAsync` takes the registered `Func<IUIView>` (null for uGUI).
- Verified Toolkit only. Pointer blocking was checked with `IPanel.Pick`, not with real input events; cross-panel and Canvas/panel blocking and drawing order are step-8 integration tests.

## Hybrid results (step 8, 2026-12-17)
- Input across backends, between layers: with a uGUI screen (layer order 0) and a Toolkit dialog (100), the first `EventSystem.RaycastAll` hit is the `PanelRaycaster`. With a Toolkit screen and a uGUI dialog, it is the dialog's `GraphicRaycaster` hit. Both versions; `HybridPlayModeTests.BothInstalled_HigherLayerReceivesInputAcrossBackends`.
- Within one layer, the order is undefined (Canvas order = layer order + sibling index; panel order = layer order). The settings-time warning in the Decision was replaced by a runtime warning, once per layer, when both backends have views attached there (`LayerBackendMonitor`). Since 2026-12-17 (ADR-0010) it counts only views that are shown: from the show until a hide starts or an outcome latches, so screens in history and fading-out views do not count. Both backends bake from the same layers, so a settings check would fire on every hybrid project.
- Unmeasured at step 8: drawing order and real pointer events. Both are now observed on Unity 6 (next section); keyboard events are still unchecked.

## Manual run (2026-12-17, Unity 6000.3.10f1 Editor, macOS, Metal, Game view)
One session, verification scene, real mouse clicks. Full record in `Documentation/Technical/TEST_RESULTS.md`.
- **Drawing order (Frame Debugger, `UI.RenderOverlays`).** uGUI screen (order 0) + Toolkit dialog (100): `Canvas.RenderOverlays` (2 draws, the screen), then `UIR.DrawChain` (1 draw, the dialog). Toolkit screen (0) + uGUI screen (0) + uGUI dialog (100): `Canvas.RenderOverlays` (uGUI screen), `UIR.DrawChain` (Toolkit screen), `Canvas.RenderOverlays` (dialog). So Canvas and panel draws interleave by sort order, and at an equal order the panel was drawn after the Canvas, on top. This matches the input tie-break (ties go to the panel). One observation in the Editor on one platform; 2022.3 and player builds not checked. The within-layer order remains undefined by contract and still triggers the warning.
- **Input across backends.** With a modal dialog on either backend over a screen on the other, clicks on covered screen buttons, on the dialog backdrop and on the dialog panel did not reach the screen; the dialog's own buttons worked. After the dialog closed, the screen's buttons worked again. At an equal order the Toolkit screen received the click where both screens' buttons overlapped.
- **What this does and does not show for `BlockInput`.** The isolation above happened while the dialog was Visible and interactable, so it came from the dialog's full-screen backdrop being hit first. The non-interactable blocker (during fades) was not tested with real clicks; checklist step 10 was not run. Declaration unchanged: Supported, on the `IPanel.Pick` evidence.
- **Non-modal views.** Not separately verifiable with this sample: both views have a full-screen backdrop that takes pointer input whatever the input policy, and both sit centred, so no lower button is reachable beside an upper view. HybridUI adds no blocker for a Visible view with input policy None (by code inspection, not by a real-click test).

## Consequences
- ADR-0005's contracts stay as they are; only the Toolkit owned-root type is fixed.
- Phase 3 must choose a suspension mechanism with the 2022.3 scroll-offset finding in mind, and get draw-call evidence.
- Drawing order is observed on Unity 6 in the Editor only; 2022.3 and player builds still need a Frame Debugger check. GPU time and per-frame draw-call counters need a rendering Profiler session (batchmode recorded none).
