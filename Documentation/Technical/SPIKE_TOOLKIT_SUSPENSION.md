# Spike 7a: UI Toolkit hiding/suspension mechanisms and Canvas/panel ordering

- Date: 2026-12-16 (claims corrected the same day after review). Time box: 1 day (used: part of one session).
- Versions: Unity 6000.3.10f1 (main project) and 2022.3.62f3 (compat copy). Editor, batchmode, `-nographics`, Play Mode entered from EditMode tests.
- Code: `Assets/HybridUI/Tests/Editor/Spikes/ToolkitSuspensionSpike.cs` (+ `SpikeView.uxml`, `SpikeTheme.tss`). `[Explicit]`, category `Spike`: run with `-testFilter HybridUI.Tests.ToolkitSuspensionSpike`.
- Raw output for both versions: `SPIKE_TOOLKIT_SUSPENSION_RAW.txt`.

## What was and was not measured
| Kind of evidence | Unity 6000.3.10f1 | Unity 2022.3.62f3 |
|---|---|---|
| Element state, identity and layout values after hide/show | measured | measured |
| Picking while hidden | measured | measured |
| Synchronous managed allocation of the hide and show calls | measured | measured |
| Geometry changes (`GeometryChangedEvent` on a probe) | observed | observed |
| Mesh generation (`generateVisualContent` calls on a probe) | measured | **unmeasured**: 0 calls even while visible, so UI Toolkit did not repaint in 2022.3 batchmode and a 0 while hidden says nothing |
| CPU time (layout, style, render-data markers) | **unmeasured**: `ProfilerRecorder` captured no frames in batchmode | **unmeasured** |
| Draw calls, SetPass calls, GPU time, Canvas/panel drawing order | **unmeasured**: batchmode renders nothing | **unmeasured** |

Geometry changes are an observation of layout results, not a measurement of layout cost.

## Setup
One UIDocument per layer (shared `PanelSettings`, default runtime theme) holding a view cloned from a UXML: a `TextField` (value "typed"), a `Toggle` (on), a `ScrollView` with 60 rows scrolled to y=300, and 300 code-added labels plus a probe element. Each mechanism hides the view for 3 + 60 frames, then shows it. During 30 hidden and 30 visible frames the labels' text and the probe's width change every frame and the probe is marked dirty for repaint.

**Probe limitation:** the probe is found through the layer document's root. With `RemoveFromHierarchy()` the view is not under that root while hidden; with `UIDocument.enabled = false` the root is null. In both cases the probe was not dirtied during the hidden phase, so their hidden-phase zeros are not evidence. The same holds for the disabled-document case after show, because the rebuilt tree has no probe.

## State results (measured, identical on both versions unless stated)
| Mechanism | State after show | Same elements (no rebuild) | Layout while hidden | Picked while hidden | Sync allocation hide / show |
|---|---|---|---|---|---|
| `style.display = None` | text, toggle, 300 children kept; **scroll offset kept on 6000.3, reset to 0 on 2022.3** | yes | collapsed (width 0) | no | 0 B / 0 B |
| `visible = false` | all kept, scroll offset kept | yes | kept | no | 0 B / 0 B |
| `UIDocument.enabled = false` | **all lost**: text empty, toggle off, scroll 0, code-added children gone | **no**: tree re-cloned from the UXML | n/a: `rootVisualElement` is **null** while disabled | no | 0 B / 0 B |
| `RemoveFromHierarchy()` then re-add | all kept, scroll offset kept | yes | last layout kept (stale) | no | 0 B / 0 B |
| own `PanelSettings` + `display = None` | as `display = None` (scroll reset on 2022.3) | yes | collapsed | no | 0 B / 0 B |

## Work results while hidden (30 dirtied frames)
| Mechanism | Geometry changes, 6000.3 | Geometry changes, 2022.3 | Mesh generations, 6000.3 | Mesh generations, 2022.3 |
|---|---|---|---|---|
| Visible control (any mechanism, after show) | 29–30 | 29–30 | 30 | 0 (no repaint in batchmode) |
| `display = None` | 0 | 0 | 0 | unmeasured |
| `visible = false` | **29** | **29** | 0 | unmeasured |
| own `PanelSettings` + `display = None` | 0 | 0 | 0 | unmeasured |
| `RemoveFromHierarchy()` | not exercised (probe unreachable) | not exercised | not exercised | not exercised |
| `UIDocument.enabled = false` | not exercised (root null) | not exercised | not exercised | not exercised |

## Canvas and panel ordering (input only, measured on both versions)
`EventSystem.RaycastAll` at the screen centre with a full-screen uGUI Image on an overlay Canvas and a full-screen picking element on a panel:
| Canvas `sortingOrder` | Panel `sortingOrder` | First hit (both versions) |
|---|---|---|
| 10 | 20 | panel |
| 20 | 10 | Canvas |
| 10 | 10 | **panel** (ties go to the panel) |

The `PanelRaycaster` result reports `sortingOrder` 0, but the EventSystem still orders by the panel's sort order. So for input, one `RenderOrder` interleaves Canvases and panels, with ties going to Toolkit. Drawing order was not measured.

## Still requires interactive profiling
In the interactive Editor, about 15 minutes per version:
- Draw calls, SetPass calls and GPU time for visible versus each hidden mechanism (Frame Debugger).
- CPU time of layout, style and render-data work while hidden (Profiler window).
- Which of an overlapping Canvas and panel draws on top at orders 10/20, 20/10 and 10/10.
- Mesh generation on 2022.3, and the detach and disabled-document cases with a probe reachable while hidden.

Devices, players and IL2CPP were not covered either.

## Conclusions for step 7b
1. **Disabling a `UIDocument` is not a hide or suspend mechanism** (measured on both versions). It rebuilds the tree from its asset, drops all state, and nulls `rootVisualElement` meanwhile. So a view-owned root should not be a `UIDocument`. Views stay `TemplateContainer`s under one `UIDocument` per layer (ADR-0005's fallback is not needed).
2. **Detach by `RemoveFromHierarchy()`** (ADR-0005) keeps the full element state, and the hide and show calls allocate nothing synchronously (measured on both versions). Whether detached content still costs work was **not exercised**. Pooled Toolkit views are safe for state; cost is unverified.
3. **Hide (`SetVisible(false)`) by `display = None`.**
   - Observed on both versions: no geometry changes while hidden, and picking blocked.
   - Measured on Unity 6 only: no mesh regeneration while hidden. On 2022.3 this is unmeasured.
   - CPU and GPU cost are unmeasured.
   - Phase 1 destroys or pools an instance right after Hidden, so the 2022.3 scroll-offset reset does not affect Phase 1. Phase 3 suspension must account for it, or use `visible = false`, which keeps state and layout but kept producing geometry changes while hidden.
4. **Capabilities for Toolkit roots:**
   - `Hide`: Supported. Element hidden and not pickable (measured).
   - `PreserveLayoutWhenHidden`: Unsupported with `display` (layout collapses, measured). Phase 3 may revisit with `visible`.
   - `PreserveStateWhenSuspended`: Unmeasured. It is version-dependent with `display` and needs a Phase 3 choice of mechanism.
   - `SuspendRendering`: Unmeasured. There is no draw-call evidence, and no mesh evidence on 2022.3.
   - `BlockInput`: not covered by this spike; measured in 7b with the chosen blocking mechanism.
5. **Hybrid ordering**: input interleaves by one sort order on both versions, with ties going to the panel. Claim input ordering only, and avoid equal Canvas/panel orders. Drawing order stays unverified until the Frame Debugger check.
