# Compatibility

Only configurations listed here with a recorded run are claimed.

## Phase 1 step 8 (hybrid integration), 2026-12-17
Unity 6000.3.10f1: EditMode 293/293 (with Phase 2 step 1, screen stack and back). Unity 2022.3.62f3 copy: 293 passed, 0 failed, 7 skipped (explicit spike and baseline), including `NavigationTests` 22/22 and `NavigationPlayModeTests` 2/2; including `HybridPlayModeTests` 8/8. The verification scene was built on Unity 6 and loaded on 2022.3 in the scene test. uGUI only, Toolkit only and both installed were each tested at runtime. Manually checked on Unity 6000.3.10f1 in the Editor (macOS, Metal) only: real mouse input, keyboard navigation on UI Toolkit buttons, Escape as back, single-backend installs and Frame Debugger drawing order across backends. Not tested: any manual check on 2022.3, player builds and devices.

## Phase 1 step 7b (Toolkit backend), 2026-12-17
Unity 6000.3.10f1: EditMode 250/250, including `ToolkitBackendTests` 13/13 and `ToolkitPlayModeTests` 8/8. Unity 2022.3.62f3 copy: 250 passed, 0 failed, 6 skipped (explicit spike), with the same Toolkit suites passing. Toolkit only (no uGUI backend installed). Not tested: uGUI and Toolkit together (step 8), real pointer events (picking was checked with `IPanel.Pick`), drawing, performance, player builds.

## Root destruction gate, 2026-12-17
Unity 6000.3.10f1: EditMode 229/229, including `HybridUIRootDestructionTests` 6/6. Unity 2022.3.62f3 copy: 229 passed, 0 failed, 6 skipped (explicit spike), destruction suite 6/6. In both versions Unity destroyed some child components (a view's CanvasGroup) before `HybridUIRoot.OnDestroy` ran, so the code must not assume an order. Not tested: application quit and exiting Play Mode while a release is still in progress.

## Pre-Toolkit review, 2026-12-16
Unity 6000.3.10f1: EditMode 223/223. Unity 2022.3.62f3 copy: 223 passed, 0 failed, 6 skipped (explicit spike). No behaviour differences found between versions in the new tests. `CancellationTokenSource` disposal while its own `Cancel` is running (release finishing inside a cancel callback) worked on both versions' Mono runtimes. That was observed in tests, not guaranteed by documentation.

## Phase 1 step 7a (Toolkit spike), 2026-12-16
Behaviour differences found between versions (details in `SPIKE_TOOLKIT_SUSPENSION.md`):
- `style.display = None` then Flex resets a `ScrollView` offset to 0 on 2022.3.62f3; 6000.3.10f1 keeps it.
- In 2022.3 batchmode no `generateVisualContent` calls were observed even while visible, so mesh generation there is unmeasured; 6000.3 repainted.
- Same on both: disabling a `UIDocument` re-clones its tree and nulls `rootVisualElement`; with `visible = false` geometry changes continued while hidden (cost unmeasured); Canvas/panel input order follows the two sort orders, ties go to the panel.
Not checked on either version: CPU time, draw calls, GPU time, drawing order (no rendering in batchmode), and work while detached or while the document is disabled.

## Phase 1 step 6, 2026-12-16
| Unity | How run | Compile errors / warnings | EditMode (includes 7 Play Mode tests) | PlayMode platform | Result |
|---|---|---|---|---|---|
| 6000.3.10f1 | `Tools/run-tests.sh` | 0 / 0 | 212/212 | 0 tests | PASS |
| 2022.3.62f3 (copy) | `Tools/run-compat.sh` | 0 / 0 | 212/212 | not run | PASS |

uGUI: `com.unity.ugui` 2.0.0 on Unity 6; the 2022.3 copy uses its own resolved uGUI package. Play Mode tests ran in batchmode with `-nographics` in the Editor; no player build, device, IL2CPP or rendering output was checked. uGUI `Hide` and `BlockInput` are marked Supported from the raycast test; suspension capabilities stay Unmeasured.

## Phase 1 step 5, 2026-12-16
| Unity | How run | Compile errors / warnings | EditMode | PlayMode | Result |
|---|---|---|---|---|---|
| 6000.3.10f1 | `Tools/run-tests.sh` | 0 / 0 | 184/184 | 0 tests (none yet) | PASS |
| 2022.3.62f3 (copy) | `Tools/run-compat.sh` | 0 / 0 | 184/184 | not run | PASS |

`HybridUIRoot.Update` (ticking) and `SceneManager.sceneUnloaded` (scene scopes) are not exercised by any test yet: EditMode tests call the service directly. They get PlayMode coverage with the backends (steps 6–7).

## Phase 1 step 4, 2026-12-16
| Unity | How run | Compile errors / warnings | EditMode | PlayMode | Result |
|---|---|---|---|---|---|
| 6000.3.10f1 | `Tools/run-tests.sh` | 0 / 0 | 128/128 | 0 tests (none yet) | PASS |
| 2022.3.62f3 (copy) | `Tools/run-compat.sh` | 0 / 0 | 128/128 | not run | PASS |

`InternalsVisibleTo("Assembly-CSharp-Editor")` from Assembly-CSharp works on both versions. Allocation-free tick checked in the Editor only (Mono); IL2CPP not checked.

## Phase 1 step 3, 2026-12-16
| Unity | How run | Compile errors / warnings | EditMode | PlayMode | Result |
|---|---|---|---|---|---|
| 6000.3.10f1 | `Tools/run-tests.sh` | 0 / 0 | 83/83 | 0 tests (none yet) | PASS |
| 2022.3.62f3 (copy) | `Tools/run-compat.sh` | 0 / 0 | 83/83 | not run | PASS |

Serialized generic struct fields (`UIOptional<T>`) were set through `SerializedObject` in tests on both versions.

## Phase 1 step 2, 2026-12-16
| Unity | How run | Compile errors / warnings | EditMode | PlayMode | Result |
|---|---|---|---|---|---|
| 6000.3.10f1 | `Tools/run-tests.sh` | 0 / 0 | 32/32 | 0 tests (none yet) | PASS |
| 2022.3.62f3 (copy) | `Tools/run-compat.sh` | 0 / 0 | 32/32 | not run | PASS |

## Phase 1 step 1, Assets-only layout (ADR-0008), 2026-12-16
| Unity | Project | How run | Compile errors / warnings | EditMode | PlayMode | Result |
|---|---|---|---|---|---|---|
| 6000.3.10f1 | main project (repo root): ugui 2.0.0, UIElements module, test-framework 1.6.0, Rider 3.0.39 | `Tools/run-tests.sh` | 0 / 0 | 7/7 | 0 tests (none exist yet) | PASS |
| 2022.3.62f3 | throwaway copy of `Assets/HybridUI` in `TestOutput/Compat2022`: ugui 1.0.0, UIElements module, test-framework 1.1.33 | `Tools/run-compat.sh` | 0 / 0 | 7/7 | not run | PASS |

Both backends are always compiled (ADR-0008); uGUI-only and Toolkit-only are runtime choices and have no backend code to test until steps 6 and 7.

Not verified: player builds, IL2CPP, devices, other Unity versions, Windows/Linux editors.

---

## History: package layout (ADR-0001, superseded and removed)
## Matrix — Phase 1 step 1 (package skeleton), 2026-12-16
| Unity | Configuration | Packages (from manifest and packages-lock) | HybridUI assemblies compiled | Compile errors / warnings | EditMode | PlayMode | Result |
|---|---|---|---|---|---|---|---|
| 2022.3.62f3 | uGUI only | ugui 1.0.0, test-framework 1.1.33, UIElements module **absent** | Core, UGUI, Editor, UGUI.Editor, Core.Tests, Core.Tests.Fixtures, UGUI.Tests | 0 / 0 | 9/9 | 1/1 | PASS |
| 2022.3.62f3 | Toolkit only | ugui **absent**, UIElements module, test-framework 1.1.33 | Core, Toolkit, Editor, Toolkit.Editor, Core.Tests, Core.Tests.Fixtures, Toolkit.Tests | 0 / 0 | 9/9 | 1/1 | PASS |
| 2022.3.62f3 | Both | ugui 1.0.0, UIElements module, test-framework 1.1.33 | all 11 | 0 / 0 | 9/9 | 3/3 | PASS |
| 6000.3.10f1 | uGUI only | ugui 2.0.0, test-framework 1.6.0, UIElements module **absent** | as 2022.3 uGUI only | 0 / 0 | 9/9 | 1/1 | PASS |
| 6000.3.10f1 | Toolkit only | ugui **absent**, UIElements module, test-framework 1.6.0 | as 2022.3 Toolkit only | 0 / 0 | 9/9 | 1/1 | PASS |
| 6000.3.10f1 | Both | ugui 2.0.0, UIElements module, test-framework 1.6.0 | all 11 | 0 / 0 | 9/9 | 3/3 | PASS |

Counts are passed/total. "Warnings" counts `warning CS` lines and any warning or error line mentioning HybridUI in the compile log.

## ADR-0001 items verified in step 1
| Item | Result | Evidence |
|---|---|---|
| A versionDefine on the built-in module `com.unity.modules.uielements` resolves | Yes, on both versions | `HybridUI.Toolkit*` compiled when the module is in the manifest and were absent when it was removed |
| An Editor project can disable the UIElements module | Yes at package level, on both versions: removed from `manifest.json`, absent from `packages-lock.json`, `HYBRIDUI_TOOLKIT` not defined | uGUI-only configurations above. Not verified: whether a player build then strips UI Toolkit runtime code (no player build was made) |
| An excluded assembly's references (`UnityEngine.UI` in `HybridUI.UGUI` without ugui) cause no error or warning | Yes, on both versions | Toolkit-only compile logs: 0 errors, 0 warnings; the UGUI asmdefs are imported and skipped |
| Each test assembly runs in every configuration that has its backends | Yes | per-assembly counts checked by `run-matrix.sh`; a configuration with zero tests from an expected assembly fails |

## Not verified
- Player builds on any platform, IL2CPP, device runs.
- Unity versions other than 2022.3.62f3 and 6000.3.10f1.
- Windows/Linux editors (scripts are written for macOS paths; `UNITY_EDITORS_ROOT` overrides the editor location).
