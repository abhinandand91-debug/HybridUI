# Test results

Newest first. Every entry is a run made and read in the stated session; nothing is copied from expectations.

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
