# ADR-0008: One Unity 6 project, all code in Assets, no assembly definitions

- Status: accepted
- Date: 2026-12-16
- Deciders: Abhinandan
- Supersedes: ADR-0001

## Context
The maintainer wants HybridUI kept as plain scripts inside one Unity project: no UPM package, no framework packaging, no `.asmdef` files. Everything else approved in ADR-0002 to ADR-0007 stays.

## Decision
- The repository root is a single Unity project on **6000.3.10f1**. All code lives in `Assets/HybridUI/`:
  `Core/`, `UGUI/`, `Toolkit/`, `Editor/`, `Tests/Editor/`.
- No `.asmdef` or `.asmref` files. Runtime code compiles into `Assembly-CSharp`; code under any folder named `Editor` compiles into `Assembly-CSharp-Editor` (Unity's special-folder rule).
- Both backends are always compiled. The uGUI-only / Toolkit-only choice is made at runtime (which backends `HybridUIRoot` installs, ADR-0006), not by compilation. TMP helpers are not built (Phase 1 does not need them).
- Folder boundaries the compiler used to enforce are enforced by `Tests/Editor/SourceRuleTests.cs`:
  no asmdefs; Core uses no uGUI, UI Toolkit, TMP, Input System or UnityEditor; UGUI uses no UI Toolkit; Toolkit uses no uGUI; runtime folders use no `UnityEditor`, runtime reflection (`Type.GetType`, `Activator`, `Assembly.Load`) or `Find*`.
- Unity 2022.3 stays the compatibility baseline. `Tools/run-compat.sh` copies `Assets/HybridUI` into a throwaway 2022.3.62f3 project (`TestOutput/`, git-ignored) and runs its EditMode tests there, so the main project is never opened by an older editor.
- PlayMode behaviour is tested from EditMode tests that enter Play Mode (`yield return new EnterPlayMode()`), because test assemblies without asmdefs are editor assemblies.
- Test types that must live in a second assembly (ADR-0002 same-name controllers) go in `Assets/HybridUI/Tests/Fixtures/`, compiled into `Assembly-CSharp` and wrapped in `#if UNITY_EDITOR` so they never ship.

## Options considered
1. Keep ADR-0001 (package + asmdefs): compiler-enforced boundaries and compile-time backend selection; rejected by the maintainer.
2. Assets-only with project scripting define symbols to drop a backend at compile time: adds `#if` blocks to every backend file for a configuration the maintainer does not need.
3. Assets-only, both backends always compiled, boundaries enforced by tests (chosen).


## Implementation notes (Phase 1 step 6)
- Play Mode tests are `[UnityTest]` EditMode tests: `yield return new EnterPlayMode()`, then a nested enumerator with the body, then `ExitPlayMode`. The domain reload restores the outer enumerator, so nothing it created before the reload (including lambda closures) survives; the body creates everything after the reload.
- Test Framework 1.1.33 (2022.3) lets EditMode tests yield only `null`; waits are loops (real-time bounded).
- Test MonoBehaviours live in `Tests/Fixtures/` (Assembly-CSharp, `#if UNITY_EDITOR`): components from editor assemblies cannot be added to GameObjects.

## Consequences
- Simpler project: one place to open, no package manifests, no asmdef maintenance.
- Boundaries are checked by tests, not the compiler; a violation compiles but fails `SourceRuleTests`.
- `internal` no longer hides anything between Core and backends (one assembly).
- A game that uses only one backend still compiles both; any build-size impact is unmeasured.
- Reuse in another project means copying `Assets/HybridUI` (no package install).
- Any change compiles all of Assembly-CSharp; compile-time impact is unmeasured.

## Verification
`Tools/run-tests.sh EditMode` on the Unity 6 project and `Tools/run-compat.sh` on 2022.3.62f3, both with zero compile errors and all tests passing; results in `Documentation/Technical/COMPATIBILITY.md` and `TEST_RESULTS.md`.
