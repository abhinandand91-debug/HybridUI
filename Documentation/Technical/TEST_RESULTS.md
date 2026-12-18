# Test results

Newest first. Every entry is a run made and read in the stated session; nothing is copied from expectations.

## 2026-12-17 — Same-layer warning counts shown views only
`LayerBackendMonitor` now counts a view from its show until its hide starts or its outcome latches (it counted from attach to detach). Screens in navigation history and fading-out views no longer count.

| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| Unity 6000.3.10f1, EditMode on a copy | 294 | 294 | 0 | 0 (explicit not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 301 | 294 | 0 | 7 (explicit: spike 6, baseline 1) | 0 / 0 |
| Probe (Unity 6, `NavigationPlayModeTests` only): history hide left counted | 2 | 1 | 1 (expected: 1 warning instead of 0) | 0 | 0 / 0 |

- New: `HybridCatalogTests.LayerMonitor_DoesNotWarnWhenTheOtherBackendWasHiddenFirst`.
- `NavigationPlayModeTests.MixedStack...` now asserts zero same-layer warnings over push, back and pop. A first version asserted no unexpected log at all; it failed on 2022.3 only, because Unity 2022.3 logs "No Theme Style Sheet set to PanelSettings" when the test rig creates its panel settings. The test now counts same-layer warnings only.
- `HybridPlayModeTests.SameLayerWarning` (two views of different backends open together) still sees exactly one warning.
- Not rechecked by hand: manual step 17 (its expectation in the guide is updated to "no warning").

## 2026-12-17 — Review and manual checks (Phase 1 open steps, Phase 2 step 1)
Code review of `418dba7` (screen stack and back) found one defect, fixed here:
- **Hang:** pushing a screen from the `OnVisible` hook of the screen below looped forever on the main thread. That screen is Visible but still in its open, so `HideIntoHistoryAsync` returned at once and the reconcile loop retried it without end. Fix: the hide waits for the open to end (`UIInstance.HideIntoHistoryAsync`). Regression test `NavigationTests.PushFromOnVisible_HidesTheOpeningScreenAfterItsOpen`: before the fix the run never finished (stopped after 240 s, no result file); after the fix it passes.

| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| Unity 6000.3.10f1, EditMode on a copy | 293 | 293 | 0 | 0 (explicit not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 300 | 293 | 0 | 7 (explicit: spike 6, baseline 1) | 0 / 0 |

`uq secrets --changed`: 0 problems.

Manual checks (Unity 6000.3.10f1 Editor, macOS, Metal, verification scene, driven by screen control with real clicks and keys):

| Step | Result |
|---|---|
| 5 Keyboard on a UI Toolkit dialog | Pass. Tab and the arrow keys moved focus; Enter submitted Confirm (`Completed (True)`). The focus outline is faint, so the first Tab target was not identified. |
| 10 Click Confirm during the fade-in | **Inconclusive.** The scripted click landed after the 0.2 s fade (the screen closed `Completed (True)`). Input blocking while showing remains covered by the automated Play Mode tests only. |
| 11 Cancel lifetime on a dialog | Pass. `Cancelled`; view gone; no errors. |
| 12 Destroy root with a screen, a stacked screen and a dialog open | Pass. Panel shows "HybridUIRoot destroyed"; last result `ClosedByOwner`; no errors in the Editor log. |
| 13 Install = UGUIOnly, steps 1–4 (the panel's Complete and Dismiss used instead of clicking Confirm and Cancel) | Pass. Screen and dialog on uGUI, decision `OnlyCandidate`; `Completed (True)`, `Dismissed`. |
| 14 Install = ToolkitOnly, steps 1–4 (same substitution) | Pass. Screen and dialog on UI Toolkit, `OnlyCandidate` ("UGUI skipped: not a candidate"); `Completed (True)`, `Dismissed`. Install set back to Both afterwards; scene not saved, file unchanged. |
| 17 Push uGUI then UI Toolkit screen | Pass. Stack 2, UI Toolkit screen on top, uGUI screen not drawn; exactly one same-layer warning in the log. |
| 18 Escape | Pass. Top dismissed (hooks end `Hiding, Hidden, Unbinding, Destroyed`); first screen back with its original text; stack 1. |
| 19 Escape on the bottom screen | Pass. Nothing changed. |
| 20 Two screens, a dialog, Escape × 3 | Pass. Dialog dismissed first, then the top screen, then nothing. |
| 21 Push three, Replace, Pop to root | Pass. Replace swapped the top at once (stack stayed 4); Pop to root left stack 1 with the bottom screen shown. Its Confirm button then worked (input restored after history). |

Still not run by hand: steps 1–4 with both backends installed (covered in the earlier manual pass only for steps 7–8), step 6, and any check on 2022.3, player builds or devices.

## 2026-12-17 — Phase 2 step 1, screen stack and back routing
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| Unity 6000.3.10f1, EditMode on a copy (the Editor had the project open) | 292 | 292 | 0 | 0 (explicit spike and baseline not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 299 | 292 | 0 | 7 (explicit: spike 6, baseline 1) | 0 / 0 |
| Mutation probe (Unity 6, navigation tests only): re-show of the top disabled and the history-fade snap removed | 23 | 13 | 10 (expected) | 0 | 0 / 0 |

New suites:
- `Navigation/NavigationTests` (21): push hides into history (view kept, bound, hidden, no input, no outcome); pop shows the same view again without rebinding, with hooks in pairs; pop on the bottom or an empty stack; replace (ClosedByOwner) keeps history; replace on an empty stack; pop to root; the top completing or being cancelled shows the one below; closing a history screen releases it without a second hide; `CloseAll` shows nothing again; a dialog type cannot be pushed; back goes to the newest dialog, then the top screen, then returns false on the bottom; refusal; a throwing `OnBackRequested` is logged and refuses; back during a show transition is ignored; `Pop` is locked while the screen below fades out; a dismiss during the history fade releases after it; an owner close snaps the history fade; ticking stops in history and resumes; history calls in the wrong state do nothing.
- `PlayMode/NavigationPlayModeTests` (2): a uGUI screen under a UI Toolkit screen with real fades (Canvas disabled and raycasts off in history; back restores both; the controller kept its subscriptions); a uGUI stack with replace and pop to root.
- `UITransitionTableTests` now expects Hidden → Showing to be enabled (8 tests).

Manual checklist steps 17–21 (stack and back): **not run.**

## 2026-12-17 — Final Phase 1 consistency pass
### Automated
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| Unity 6000.3.10f1, EditMode on a copy (`TestOutput/Main6Copy`; the Editor had the project open) | 269 | 269 | 0 | 0 (explicit spike and baseline not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 276 | 269 | 0 | 7 (explicit: spike 6, baseline 1) | 0 / 0 |
| `ProfilerBaselineTests` alone, Unity 6 copy, batchmode without `-nographics` | 1 | 1 | 0 | 0 | 0 / 0 |

New tests (Toolkit fade opacity, `ToolkitFadeTransitionPlayer.CurrentOpacity`):
- `ToolkitBackendTests` +4: fresh detached view with no inline opacity starts a hide at 1; a previously shown view hides from its shown value; a previously hidden view shows from 0 and ends at 1; a show snapped halfway ends opaque.
- `ToolkitPlayModeTests` +2: a fresh view styled by USS (`opacity: 0.5`, no inline value) starts its hide at the resolved 0.5, with no jump; a pooled view reused three times fades from 0 on each show and from 1 on each hide, with one UXML clone.
- Defect fixed: with no inline opacity, `CurrentOpacity` returned 1 even when USS set another value, so a hide fade jumped to 1 first. It now returns the resolved style while the element is in a panel, and 1 when detached. No mutation probe was run; by inspection the old code fails the USS test.

### Manual (Unity 6000.3.10f1 Editor, macOS 26, Metal, Game view, Free Aspect; one session)
Real mouse clicks in the verification scene, Install = Both, fade transition, CacheOne.
| Check | Result |
|---|---|
| Checklist 7: uGUI screen (order 0), then Toolkit dialog (100, BlockBelow) | Pass. Blue dialog drawn over the orange screen. Clicks on the dialog panel text and on its backdrop: nothing happened (dialog stayed Visible, no result). Click where the dialog's Cancel covers the screen's Confirm: dialog `Completed (False)`, the screen stayed open. Then the screen's own Confirm: screen closed (input resumed). |
| Checklist 8: Toolkit screen (0), then uGUI dialog (100) | Pass. Orange dialog drawn over the blue screen. Click on the covered Toolkit Confirm area (under the backdrop) and on the dialog panel text: nothing happened. Dialog Confirm: `Completed (True)`, the Toolkit screen stayed. Then the Toolkit Confirm: screen closed. |
| Checklist 9, draw and input only: uGUI screen and Toolkit screen, both order 0 | Toolkit screen drawn on top. The click where both screens' buttons overlap went to the Toolkit screen (`Completed (False)`); the uGUI screen then took its own Confirm. The Console warning was **not checked**. |
| Non-modal UI does not block unexpectedly | **Not verifiable with this sample**: both views have full-screen backdrops that take pointer input, and both are centred, so no lower button is reachable beside an upper view. Not a pass. |
| Checklist 15, Frame Debugger, `UI.RenderOverlays` | uGUI screen + Toolkit dialog: Clear, `Canvas.RenderOverlays` (2 draws, screen), Clear, Clear, `UIR.DrawChain` (1 draw, dialog). Toolkit screen + uGUI screen (both 0) + uGUI dialog (100): Clear, `Canvas.RenderOverlays` (2, uGUI screen), Clear, `UIR.DrawChain` (1, Toolkit screen), `Canvas.RenderOverlays` (2, dialog), Clear. Draws interleave by sort order; at an equal order the panel drew after the Canvas. |
| Checklist 1–6, 10–14 | **Not run** (including keyboard input, input during fades, cancel lifetime, destroy root, single-backend installs). |

The IMGUI control panel stayed clickable throughout; IMGUI is not part of the EventSystem, so this says nothing about blocking.

### Profiler baseline (checklist 16, scripted; not an optimisation claim)
`ProfilerBaselineTests`, Unity 6000.3.10f1 copy, batchmode Editor Play Mode, Metal, macOS. Per backend: one rig with only that backend installed, the sample screen, fade and CacheOne; 1000 idle frames (nothing open) as a control; one warm-up cycle; then 20 cycles of open → Visible → Dismiss → closed. `ProfilerRecorder` last-frame values summed every frame. Single run; no repeat runs, so no variance figure.

The batchmode Editor runs uncapped (about 860–1000 frames per cycle), so totals are dominated by Editor per-frame cost. Compare per-frame values with the idle control.
| Counter (per frame) | uGUI idle | uGUI 20 cycles | Toolkit idle | Toolkit 20 cycles |
|---|---|---|---|---|
| Frames | 1001 | 19897 | 1001 | 17224 |
| GC Allocated In Frame | 23.8 KB | 23.4 KB | 23.7 KB | 26.0 KB |
| GC allocations in frame (count) | 294 | 293 | 292 | 326 |
| Main Thread | 0.340 ms | 0.367 ms | 0.333 ms | 0.426 ms |
| `Canvas.BuildBatch` | 0.2 µs | 15.1 µs | 0.2 µs | 0.2 µs |
| `Layout` | 0.9 µs | 0.4 µs | 0.4 µs | 0.5 µs |
| `PreLateUpdate.UIElementsUpdatePanels` | 36.1 µs | 6.7 µs | 6.8 µs | 6.8 µs |
| `UIR.Allocate` | — | — | — | 0.008 µs |

Observations:
- uGUI: per-frame GC equals the idle control within the noise; `Canvas.BuildBatch` rises from 0.2 to 15.1 µs per frame while a view is open or fading (Canvas batching active). No `Canvas.SendWillRenderCanvases` or graphic-rebuild marker was in the recorder list, so Canvas rebuilds were not counted separately.
- UI Toolkit: about 2.3 KB and 34 allocations more per frame than idle (about 2 MB per cycle over ~860 frames), and +0.09 ms main thread per frame. Not attributed: no deep profile or allocation call stacks were taken, and the Editor's own UI Toolkit (debugger, inspectors) shares the counters.
- Warm-up (first instantiation): uGUI 20.2 MB GC over 525 frames, Toolkit 22.4 MB over 444 frames, with `UIElementsUpdatePanels` at 39 ms total and `UIR.Allocate` 1.7 ms in the Toolkit warm-up (first layout and mesh allocation).
- uGUI idle `UIElementsUpdatePanels` (36 µs) is higher than the other three samples; cause unknown (it is the first sample after entering Play Mode).
- Draw calls, SetPass calls and batches: **not recorded** (batchmode does not render the Game view). The Frame Debugger event counts above are the only draw evidence. GPU time: unmeasured.

## 2026-12-17 — Step 8, hybrid integration
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 263 | 263 | 0 | 0 (explicit spike not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 269 | 263 | 0 | 6 (explicit spike) | 0 / 0 |
| First Unity 6 run | 263 | 261 | 2 | 0 | 0 / 0 |
| Mutation probe (Unity 6): both catalog checks and the layer warning disabled | 263 | 258 | 5 (expected) | 0 | 0 / 0 |

The first run failed 2 existing catalog tests: their Toolkit asset was a `TextAsset` placeholder, which the new checks correctly reject. The tests now use the test UXML.

New suites:
- `Hybrid/HybridCatalogTests` (5): one controller with both views is valid; `UndeclaredToolkitView`; `ViewTypeMismatch`; layer monitor warns once per layer; the built scene's registry validates and its layer PanelSettings have a theme.
- `PlayMode/HybridPlayModeTests` (8):
  - each backend alone: same data, result, hook sequence and CacheOne reuse;
  - both installed: project default, category default, request override, definition override;
  - complete, dismiss and cancel give the same outcomes on both backends;
  - `EventSystem.RaycastAll` puts the higher layer first in both directions;
  - the same-layer warning appears once;
  - root destruction closes both backends with ClosedByOwner, clears both pools and logs no errors;
  - `ShutdownAsync` closes both;
  - the built scene, loaded additively, opens and completes on each backend.

Manual checklist (`Documentation/Guides/MANUAL_VERIFICATION.md`): **not run yet.**

## 2026-12-17 — Step 7b, Toolkit backend
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 250 | 250 | 0 | 0 (explicit spike not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 256 | 250 | 0 | 6 (explicit spike) | 0 / 0 |

New suites, with only the Toolkit backend installed:
- `Toolkit/ToolkitBackendTests` (13): baker (one document and PanelSettings per layer, sorting order = layer order, re-bake adds nothing, layer asset copied from template once then kept); factory (one UXML clone per view, reuse, CacheOne, release, missing delegate, non-UXML asset); catalog check; render root display and blocker; fade advance and snap; backend advance; capabilities.
- `PlayMode/ToolkitPlayModeTests` (8): typed show/complete/reuse; no listeners after unbind; failure during bind destroys the view; close during show fade; picking (`IPanel.Pick`) of visible, non-interactable and hidden roots; three presentations make one UXML clone; lifetime cancellation cleans up and pools; root destruction closes with ClosedByOwner and clears the pool without errors.

No mutation probe was run for this step.

## 2026-12-17 — Root destruction gate
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 229 | 229 | 0 | 0 (explicit spike not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 235 | 229 | 0 | 6 (explicit spike) | 0 / 0 |
| `HybridUIRootDestructionTests` only, before the fixes (Unity 6) | 6 | 3 | 3 | 0 | 0 / 0 |
| Mutation probe (Unity 6): hide snap and fade null check removed | 229 | 227 | 2 (expected) | 0 | 0 / 0 |

New suite: `PlayMode/HybridUIRootDestructionTests` 6 (enter Play Mode; `Object.Destroy(root.gameObject)`; no `ShutdownAsync` before destruction; every Error/Exception/Assert log captured and asserted empty; `LogAssert.NoUnexpectedReceived`).
- Visible screen: ClosedByOwner, handle completes, lifetime token cancelled, visible and lifetime subscriptions disposed, `OnDestroyed` once, view GameObject destroyed.
- Opening screen (show fade running): ClosedByOwner, `Presented` and `Result` complete, Destroyed, not left in the instance directory, view destroyed.
- Closing screen (hide fade running after `Close(42)`): first outcome kept (Completed, 42), `OnUnbinding` and `OnDestroyed` once each.
- Child dialog: parent and child ClosedByOwner, child destroyed before parent.
- Pooled views: pool entries cleared (`PooledCount` 0); the pooled view and the pool container GameObjects are destroyed.
- Running hide and show fades: both handles complete (Dismissed, ClosedByOwner); no active fades remain over the following frames; no destroyed-object access.
- Every test then checks: the root GameObject is destroyed; calling `ShutdownAsync` afterwards returns the finished task (RanToCompletion), and the same task again; `Dismiss` on the finished handle returns false.

Before the fixes, three tests failed. Closing and running-fade timed out: the hide fade was never snapped, so the handle never completed. Opening hit the unexpected "destroyed outside HybridUI" warning.

## 2026-12-16 — Pre-Toolkit review (async supervision, frame driver)
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 223 | 223 | 0 | 0 (explicit spike not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 229 | 223 | 0 | 6 (explicit spike) | 0 / 0 |
| Mutation probe (Unity 6): open guard, snap guard and backend advance removed | 223 | 218 | 5 (expected) | 0 | 0 / 0 |

New tests (11):
- `UIUnexpectedFailureTests` 5: an escaped exception in open and in release (via a log handler that throws once), a throwing snap callback during show, lifetime source disposal, and scope release past a throwing close.
- `HybridUIFacadeTests` +2: shutdown with a throwing step finishes everything and then faults; a throwing backend `Advance` is logged once.
- `HybridUIRootTests` +3: tick-then-advance order, no advance before Initialize or after shutdown, and `ShutdownAsync` before Initialize.
- `UGUIBackendTests` +1: `UGUIBackend.Advance` drives fades with unscaled time.

The mutation probe failed the two new open/snap tests, the two root frame-driver tests, and the existing uGUI Play Mode facade test (its fades no longer advanced). Files were restored and checked with `cmp`.

## 2026-12-16 — Phase 1 step 7a (Toolkit spike)
| Run | Tests | Passed | Failed | Skipped | Compiler errors / warnings |
|---|---|---|---|---|---|
| Spike, `-testFilter HybridUI.Tests.ToolkitSuspensionSpike` (Unity 6000.3.10f1) | 6 | 6 | 0 | 0 | 0 / 0 |
| Spike, same filter (Unity 2022.3.62f3 copy) | 6 | 6 | 0 | 0 | 0 / 0 |
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 212 | 212 | 0 | 0 (explicit spike not listed) | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy) | 218 | 212 | 0 | 6 (explicit spike) | 0 / 0 |

The spike cases measure and log; they pass when the measurement completes. Results are in `SPIKE_TOOLKIT_SUSPENSION.md`.

## 2026-12-16 — Phase 1 step 6 (uGUI backend)
| Run | Tests | Passed | Failed | Compiler errors / warnings |
|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 212 | 212 | 0 | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy, EditMode) | 212 | 212 | 0 | 0 / 0 |
| `Tools/run-tests.sh PlayMode` (Unity 6000.3.10f1) | 0 | 0 | 0 | 0 / 0 (Play Mode tests run under EditMode, see below) |

New fixtures: `UGUIBackendTests` 20 (Edit Mode), `UGUIPlayModeTests` 7 (enter Play Mode: show/complete/reuse, no listeners after unbind, failure in bind destroys the view, scene unload closes its scope, close during fade snaps, `HybridUIRoot.Update` ticks Visible controllers only, raycasts blocked by Hide and BlockInput), `UIFailureTests` +1 (`OnBoundThrows_ViewIsDestroyedNotPooled`).

Findings while building:
- The Play Mode test found that a view whose `OnBound` threw was pooled (step-4 rule); fixed in `UIInstance`.
- A disabled uGUI Canvas keeps reporting `isRootCanvas` after reparenting and ignores `overrideSorting`; the layer host now sets sorting while the Canvas is enabled and hides it in the same frame (checked on both versions by the attach tests).
- Spike for ADR-0008 Play Mode tests: entering Play Mode reloads the domain and restores the test enumerator, so a lambda-captured local created before the reload is null afterwards; test bodies run in a nested enumerator started after the reload. On Test Framework 1.1.33 (2022.3) EditMode tests may yield only `null`, so waits are loops.

Probe: pooling after a throwing `OnBound`, setting sorting before enabling the Canvas, detach not reparenting, `SetInteractable` not blocking raycasts, and fades jumping to the end gave 7 failures (`OnBoundThrows_ViewIsDestroyedNotPooled`, `FailureDuringBind_DestroysTheViewInsteadOfPoolingIt`, `Attach_ParentsStretchesSortsAndLeavesTheRootHidden`, `Detach_MovesTheViewIntoTheInactivePool`, `HiddenOrNonInteractableRoots_ReceiveNoRaycasts`, `Fade_AdvancesWithUnscaledTimeThenCompletes`, `Fade_HideStartsFromTheCurrentAlpha`); files restored byte-identical, rerun 212/212.

## 2026-12-16 — Phase 1 step 5 (scopes, cleanup, render-root contracts, facade)
| Run | Tests | Passed | Failed | Compiler errors / warnings |
|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 184 | 184 | 0 | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy, EditMode) | 184 | 184 | 0 | 0 / 0 |
| `Tools/run-tests.sh PlayMode` (Unity 6000.3.10f1) | 0 | 0 | 0 | 0 / 0 (no PlayMode tests exist yet) |

New fixtures: `HybridUIFacadeTests` 13, `UIScopeTests` 10, `HybridUIRootTests` 5, `RenderOwnershipTests` 7, `UIReleasePathTests` 8, `UIReleaseStepFailureTests` 13 (one case per throwing release step). Existing step-4 tests updated for the new `Attach`/`Detach` log entries and for a throwing tick that now stops ticking.

Probe: releasing children after the parent hides, not clearing group membership on detach, enabling input during Showing, and releasing a scope oldest first gave 7 failures (`PooledView_IsDetachedAndInNoGroup`, `ReleasingOneInstance_LeavesAnothersRootsAttachmentAndGroupsUnchanged`, `Roots_AreShownBeforeOnShowingAndInteractableOnlyWhileVisible`, `DetachThrows_ViewIsNotPooledAndLeavesItsGroups`, `ChildOpenedThroughContext_ClosesBeforeTheParentHides`, `ChildRequestedWhileTheParentReleases_EndsClosedByOwnerWithoutAController`, `CloseScope_ReleasesNewestFirst`); files restored byte-identical, rerun 171/171 (before the 13 per-step cases were added).

## 2026-12-16 — Phase 1 step 4 (lifecycle, controller, context, results, ticking)
| Run | Tests | Passed | Failed | Compiler errors / warnings |
|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 128 | 128 | 0 | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy, EditMode) | 128 | 128 | 0 | 0 / 0 |
| `Tools/run-tests.sh PlayMode` (Unity 6000.3.10f1) | 0 | 0 | 0 | 0 / 0 (no PlayMode tests exist yet) |

New fixtures: `UITransitionTableTests` 8, `UIInstanceTests` 9, `UICancellationTests` 8, `UIFailureTests` 12, `UITickingAndPoolingTests` 8.
`Tick_DoesNotAllocate` uses Unity's `Is.Not.AllocatingGCMemory()` (Editor, Mono); it passed on both versions.

Probe: pooling after a failed unbind, not snapping a close during Showing, unticking after `OnHiding`, and one allocation per tick gave exactly 6 failures (`CancelledWhileShowing_SnapsThenReleases`, `CloseDuringShowing_SnapsToTheHiddenEnd`, `OnBoundThrowsThenUnbindThrows_KeepsPrimaryAndAddsOneCleanupError`, `Tick_DoesNotAllocate`, `Tick_IsUnregisteredBeforeOnHiding`, `Ticks_OnlyWhileVisible`); files restored byte-identical, rerun 128/128.

## 2026-12-16 — Phase 1 step 3 (policy resolvers and explanations)
| Run | Tests | Passed | Failed | Compiler errors / warnings |
|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 83 | 83 | 0 | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy, EditMode) | 83 | 83 | 0 | 0 / 0 |
| `Tools/run-tests.sh PlayMode` (Unity 6000.3.10f1) | 0 | 0 | 0 | 0 / 0 (no PlayMode tests exist yet) |

New fixtures: `BackendPolicyTests` 17, `LayerPolicyTests` 7, `InputPolicyTests` 2, `PoolingAndTransitionPolicyTests` 14, `PresentationConfigurationTests` 7, `PresentationResolverTests` 4.

Probe: overrides made to fall back silently and the built-in pooling changed to CacheOne gave exactly 4 failures (`RequestOverride_NotCandidate_FailsWithoutFallback`, `DefinitionOverride_NotCandidate_Fails`, `Explain_ListsEveryFailureAtOnce`, `Pooling_HighestSetSourceWins(BuiltInDefault,Destroy)`); files restored, rerun 83/83.

## 2026-12-16 — Phase 1 step 2 (catalog, definitions, stable ids)
| Run | Tests | Passed | Failed | Compiler errors / warnings |
|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 32 | 32 | 0 | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy, EditMode) | 32 | 32 | 0 | 0 / 0 |
| `Tools/run-tests.sh PlayMode` (Unity 6000.3.10f1) | 0 | 0 | 0 | 0 / 0 (no PlayMode tests exist yet) |

Fixtures: `UIDefinitionIdTests` 12, `UICatalogTests` 10, `SameNameControllerTests` 3, `SourceRuleTests` 7. The Unity log has no warnings mentioning HybridUI types.

## 2026-12-16 — Phase 1 step 1 redone for the Assets-only layout (ADR-0008)
| Run | Tests | Passed | Failed | Compiler errors / warnings |
|---|---|---|---|---|
| `Tools/run-tests.sh EditMode` (Unity 6000.3.10f1) | 7 | 7 | 0 | 0 / 0 |
| `Tools/run-compat.sh` (Unity 2022.3.62f3 copy, EditMode) | 7 | 7 | 0 | 0 / 0 |
| `Tools/run-tests.sh PlayMode` (Unity 6000.3.10f1) | 0 | 0 | 0 | 0 / 0 (script exits 1 by design: no PlayMode tests exist yet) |

`SourceRuleTests` (7): no asmdefs/asmrefs; Core uses no uGUI, UI Toolkit, TMP, Input System or UnityEditor; UGUI uses no UI Toolkit or UnityEditor; Toolkit uses no uGUI, TMP or UnityEditor; runtime folders use no reflection or `Find*`; the patterns detect violations; comments are ignored.

Probe: a temporary `Core/RuleProbe.cs` with `using UnityEngine.UI;` and a `Toolkit/RuleProbe.asmdef` made exactly `Core_UsesNoBackendInputOrEditorCode` and `HybridUI_ContainsNoAssemblyDefinitions` fail (5/7). The forbidden `using` compiled without error, which is why the test is needed. Probe files removed; rerun 7/7.

## History (package layout, superseded by ADR-0008)

## 2026-12-16 — Phase 1 step 1 (package skeleton)
Commands: `Tools/run-matrix.sh` (6 configurations), then `Tools/run-tests.sh <host> EditMode|PlayMode` on both hosts.

| Run | Tests | Passed | Failed | Skipped |
|---|---|---|---|---|
| Matrix, each of 6 configurations, EditMode (`HybridUI.Core.Tests`) | 9 | 9 | 0 | 0 |
| Matrix, uGUI-only and Toolkit-only, PlayMode (one backend placeholder) | 1 | 1 | 0 | 0 |
| Matrix, both backends, PlayMode (UGUI, Toolkit, Hybrid placeholders) | 3 | 3 | 0 | 0 |
| `run-tests.sh HybridUITestHost` EditMode / PlayMode | 9 / 3 | 9 / 3 | 0 | 0 |
| `run-tests.sh HybridUITestHost6` EditMode / PlayMode | 9 / 3 | 9 / 3 | 0 | 0 |

`HybridUI.Core.Tests` (EditMode, 9): all planned assemblies present; Core references nothing; Core source uses no rendering, input or editor namespaces; runtime assemblies reference no editor assemblies; editor assemblies are editor-only; test assemblies require `UNITY_INCLUDE_TESTS`; every assembly using uGUI or Toolkit declares and requires that backend's define; backends do not reference each other.

Checker self-test: `hybridui_tests.py check` given the uGUI-only results with the "both" expectations exits 1, listing missing assemblies and the zero-test assemblies; `summary` exits 1 on missing results.
