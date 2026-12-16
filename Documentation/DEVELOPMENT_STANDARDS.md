# HybridUI development standards

This file is the complete set of development rules for this repository. Everything needed to work on HybridUI is in the repository: this file, `.editorconfig`, `CLAUDE.md`, `Documentation/Architecture/ARCHITECTURE.md`, the current plan in `Documentation/Plans/` and the ADRs in `Documentation/Decisions/`. Personal or machine-wide rules (for example a global `CLAUDE.md`) are optional; they may add preferences but never override this file.

## 1. Working method
- Read the architecture, the current phase plan and the relevant ADRs before changing code. Follow existing conventions.
- Plan multi-file work first. Keep changes small, incremental and testable; each step compiles and passes its tests before the next.
- Do not add a pattern, layer, package or dependency without a concrete need. Record architecturally important decisions as ADRs (template: section 9).
- Never change existing behaviour silently; state behaviour changes before making them.
- Do not invent APIs, packages or Unity features. The project is Unity 6000.3.10f1; code must also compile on the 2022.3 baseline (`Tools/run-compat.sh`). Check any API against both versions before using it.

## 2. C# style
`.editorconfig` encodes the formatting and naming rules; it is authoritative where it applies.
- Allman braces. Every `if`, `else` and loop has braces, even for one statement. 4 spaces, no tabs, LF line endings, lines under ~120 characters.
- One statement per line.
- Naming: types, methods, properties, events, constants `PascalCase`; locals and parameters `camelCase`; interfaces `IName`; private instance fields `m_PascalCase`; static fields `s_PascalCase`. Test classes end in `Tests`.
- Meaningful names only. No single-letter names anywhere, including loop counters and lambda parameters (`viewIndex`, `registration =>`). No abbreviations except well-known ones (`Id`, `UI`).
- `[SerializeField] private` for serialized fields, never public fields. `private` by default; expose the smallest API. `readonly` where possible.
- Unity methods (`Awake`, `OnEnable`, `Start`, `Update`, `OnDisable`, `OnDestroy`, …) always have a block body, never `=>`, and sit together before the class's other methods between these markers:
  ```csharp
  //--------- Unity Methods ------
  private void Awake()
  {
  }
  //--------- Unity Methods ------
  ```
- Small functions with clear returns; no dense ternary chains; guard clauses over deep nesting.
- Do not use `?.` or `??` on `UnityEngine.Object` references; compare with `== null`.
- One main type per file, file named after it. One MonoBehaviour or ScriptableObject per file (Unity requires the file name to match). Namespaces follow folders (`HybridUI.Core`, `HybridUI.UGUI`, `HybridUI.Toolkit`, `HybridUI.Editor`, `HybridUI.Tests`).
- Comments explain why, in one or two lines. XML doc comments on public API. No commented-out code.
- No empty `catch`. Catch specific exceptions, log with context (instance id, definition id, step).

## 3. Architecture rules for this package
- All code is plain scripts in `Assets/HybridUI/`; no `.asmdef`/`.asmref` files and no packages (ADR-0008). Editor-only code goes in folders named `Editor`.
- `Core/` uses no uGUI, UI Toolkit, TMP, Input System or `UnityEditor`; `UGUI/` never uses UI Toolkit; `Toolkit/` never uses uGUI. `SourceRuleTests` enforces this because there are no asmdefs to do it.
- No mutable statics, no singletons, no `Find*`. Dependencies are passed explicitly (constructor, Inspector reference, or factory delegate).
- Runtime code never builds GameObject hierarchies or adds components; editor bakers and validators create them. Instantiating prefabs and cloning UXML assets is allowed.
- Controllers never reference rendering types; views hold no per-instance state after `Unbind` and never use `Update` (ADR-0002).
- No reflection at runtime: catalog keys are exact `System.Type`; serialized data uses explicit stable ids; no `Type.GetType`, `Activator` or assembly scanning (ADR-0002).
- Presentation decisions are deterministic rules with recorded reasons; explicit overrides fail clearly instead of falling back (ADR-0006).
- Instances destroy only what they own; all cleanup goes through the single release path; cleanup errors never replace the latched outcome (ADR-0005, ADR-0007).
- No public API before its phase implements it; no placeholder behaviour.
- ScriptableObjects hold configuration only, never runtime state or save data.

## 4. Async, events and lifetime
- One async style: `Task`/`Task<T>` with `CancellationToken` on every async entry point (ADR-0003). No `async void` except Unity event handlers. No fire-and-forget without exception handling. Cancellation is not an error.
- Never touch Unity objects from background threads.
- Every subscription has a matching unsubscription in a paired hook or a subscription bag.

## 5. Performance
- No allocations in per-frame paths (ticks, `Update`, layout callbacks): no LINQ, closures, boxing, string building or new collections there.
- Cache component and element lookups at view creation or bind time, never per frame.
- No performance claims without a profiler capture or measurement recorded in `Documentation/Technical/`. Budgets are per target device; no universal numbers.

## 6. Testing
- Zero compile errors and zero unexplained failing tests on Unity 6 and on the 2022.3 compatibility copy.
- EditMode for Core logic (fake backend); PlayMode for backend wiring. Rules logic test-first where practical.
- Run tests in batchmode (close the project in the Editor first):
  - `Tools/run-tests.sh EditMode` (or `PlayMode`): the Unity 6 project; prints compiler errors/warnings and real counts; exit 0 only if tests ran, none failed and there were no compiler errors.
  - `Tools/run-compat.sh`: copies `Assets/HybridUI` into a throwaway Unity 2022.3.62f3 project and runs its EditMode tests.
  - Output goes to `TestOutput/` (git-ignored). Record results in `Documentation/Technical/COMPATIBILITY.md` and `TEST_RESULTS.md`.
- PlayMode behaviour is tested from EditMode tests that enter Play Mode (`yield return new EnterPlayMode()`); after the domain reload, put the remaining test logic in a nested enumerator created after entering Play Mode.
- Required tools: Unity 2022.3.62f3 and 6000.3.10f1 (default macOS Hub location, or set `UNITY_EDITORS_ROOT`), Python 3.9+, Git.
- Never report tests as passing unless they were run and their output was read. State what was not verified (Unity version, configuration, device, performance).

## 7. Git
- Unity projects use Force Text serialization and Visible Meta Files; commit `.meta` files. `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/` are ignored (see `.gitignore`).
- Conventional Commits (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`), one logical change per commit; `main` stays buildable.
- Commit, push, tag or rewrite history only when the maintainer asks. No AI attribution trailers or lines in commits or pull requests.
- No secrets in the repository.

## 8. Documentation and definition of done
A change is done when:
1. it compiles with zero errors in the affected configurations;
2. the relevant tests were run and their results read;
3. `ARCHITECTURE.md`, the affected ADRs, `CHANGELOG.md` (repository root) and the compatibility/test result files are updated where the change affects them;
4. the change summary lists what changed and why, changed files, test results (what ran, counts, failures), and known limitations or unverified items.

## 9. ADR template
```
# ADR-NNNN: Title
- Status: proposed | accepted | superseded by ADR-XXXX
- Date: YYYY-MM-DD
- Deciders:
## Context
## Options considered
## Decision
## Consequences
## Verification
```
