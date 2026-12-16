# ADR-0001: One package with optional backend assemblies

- Status: superseded by ADR-0008 (2026-12-16). Kept for history; its step-1 verification results remain valid for the package layout that was removed.
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
HybridUI must work with UI Toolkit only, uGUI only, or both, on Unity 2022.3 and Unity 6. Core must not depend on any rendering system. TMP and the Input System are optional. Package facts checked in the installed editors:

| | 2022.3.62f3 | 6000.3.10f1 |
|---|---|---|
| uGUI | `com.unity.ugui` 1.0.0, assembly `UnityEngine.UI` | `com.unity.ugui` 2.0.0, assembly `UnityEngine.UI` |
| TMP | `com.unity.textmeshpro` 3.0.7, assembly `Unity.TextMeshPro` | inside `com.unity.ugui` 2.0.0, assembly `Unity.TextMeshPro`; `com.unity.textmeshpro` 5.0.0 ships no assemblies |
| UI Toolkit runtime | module `com.unity.modules.uielements` | same |
| Input System (bundled) | 1.14.0 | 1.18.0 |

## Options considered
1. **One UPM package, one asmdef per backend, each compiled only when its dependency exists** (`versionDefines` + `defineConstraints`).
2. **Several UPM packages** (core, ugui, toolkit, input). Strict, but several versions to install and keep in step.
3. **One assembly with `#if`.** The compiler cannot enforce that Core is backend-free.

## Decision
Option 1. Canonical identifier **`com.abhinandan.hybridui`** (no conflict found: lowercase reverse-domain form as Unity requires; not used by any installed or known package). `"unity": "2022.3"` in package.json.

| Assembly | References | Compiles when | Platforms |
|---|---|---|---|
| `HybridUI.Core` | none | always | all |
| `HybridUI.UGUI` | Core, `UnityEngine.UI` | define `HYBRIDUI_UGUI` (versionDefine on `com.unity.ugui` ≥ 1.0.0) | all |
| `HybridUI.UGUI.TMP` (optional helpers) | UGUI, `Unity.TextMeshPro` | `HYBRIDUI_TMP`: versionDefine on `com.unity.textmeshpro` [3.0.0, 4.0.0) **or** `com.unity.ugui` ≥ 2.0.0 | all |
| `HybridUI.Toolkit` | Core | `HYBRIDUI_TOOLKIT` (versionDefine on `com.unity.modules.uielements`) | all |
| `HybridUI.InputSystem` (Phase 2) | Core, `Unity.InputSystem` | `HYBRIDUI_INPUTSYSTEM` (versionDefine on `com.unity.inputsystem` ≥ 1.7.0) | all |
| `HybridUI.Editor` | Core | always | Editor only |
| `HybridUI.UGUI.Editor` (layer baker, prefab validator) | Core, UGUI, `UnityEngine.UI` | `HYBRIDUI_UGUI` | Editor only |
| `HybridUI.Toolkit.Editor` (layer baker, UXML validator) | Core, Toolkit | `HYBRIDUI_TOOLKIT` | Editor only |
| `HybridUI.Core.Tests` | Core, Core.Tests.Fixtures (fake backend in the test assembly) | `UNITY_INCLUDE_TESTS` | Editor (EditMode) |
| `HybridUI.Core.Tests.Fixtures` | Core | `UNITY_INCLUDE_TESTS` | Editor (test types that must live in a second assembly, e.g. same-name controllers) |
| `HybridUI.UGUI.Tests` | Core, UGUI, `UnityEngine.UI` | `UNITY_INCLUDE_TESTS`, `HYBRIDUI_UGUI` | all (PlayMode) |
| `HybridUI.Toolkit.Tests` | Core, Toolkit | `UNITY_INCLUDE_TESTS`, `HYBRIDUI_TOOLKIT` | all (PlayMode) |
| `HybridUI.Hybrid.Tests` | Core, UGUI, Toolkit, `UnityEngine.UI` | `UNITY_INCLUDE_TESTS`, `HYBRIDUI_UGUI`, `HYBRIDUI_TOOLKIT` | all (PlayMode) |

All project assemblies use `autoReferenced: false` except Core and the backends (a game references them directly). No runtime assembly references `UnityEditor`.

### Optional references
- `versionDefines` set symbols **only inside the assembly that declares them**. Every assembly that needs `HYBRIDUI_UGUI` or `HYBRIDUI_TOOLKIT` (backend, backend editor, backend tests, hybrid tests) declares the same versionDefine itself, and lists the symbol in its own `defineConstraints`.
- An assembly is referenced only by assemblies with the same or stricter constraints, so no compiled assembly ever references one that is excluded. Editor code that needs a backend lives in that backend's editor assembly; `HybridUI.Editor` references Core only.
- No `#if HYBRIDUI_*` blocks in Core or in `HybridUI.Editor`.
- To verify in step 1 (not assumed): that a reference listed by an excluded assembly (for example `UnityEngine.UI` in `HybridUI.UGUI` when ugui is removed) produces no error or warning, and that a versionDefine on the built-in module `com.unity.modules.uielements` resolves.

## Validation matrix (step 1 of Phase 1)
Two host projects, one per Unity version, each run in three manifest configurations switched by `Tools/run-matrix.sh`:
| Configuration | Manifest | Assemblies compiled | Tests run |
|---|---|---|---|
| uGUI only | `com.unity.ugui` present, `com.unity.modules.uielements` disabled | Core, UGUI, UGUI.Editor, Core.Tests + Fixtures, UGUI.Tests | Core.Tests (EditMode), UGUI.Tests (PlayMode) |
| Toolkit only | `com.unity.ugui` removed | Core, Toolkit, Toolkit.Editor, Core.Tests + Fixtures, Toolkit.Tests | Core.Tests, Toolkit.Tests |
| Both | both present | all | Core.Tests, UGUI.Tests, Toolkit.Tests, Hybrid.Tests |

`run-matrix.sh` checks per configuration that the expected assemblies exist in `Library/ScriptAssemblies` and the others do not, and that the expected test assemblies report results (a configuration with zero tests run fails).

Whether a project can disable `com.unity.modules.uielements` (the Editor itself uses UI Toolkit) is **unverified**. If it cannot, the Toolkit assemblies also compile in the "uGUI only" configuration; that configuration then proves a uGUI-only *runtime composition* (`HybridUIRoot` built with only the uGUI backend, UGUI.Tests passing) rather than compilation without the module, and COMPATIBILITY.md says so.

## Consequences
- The compiler enforces "Core references no backend".
- Version differences (TMP location, Input System versions) are absorbed by versionDefines, not by `#if UNITY_...` in Core.
- Six configurations to run per change; `run-matrix.sh` makes it one command.

## Verification
EditMode test parses the package asmdefs and fails if Core references `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem` or `UnityEditor`, or if a runtime assembly references an Editor assembly. Matrix results recorded in `Documentation/Technical/COMPATIBILITY.md` with Unity version, configuration, date and pass/fail.
