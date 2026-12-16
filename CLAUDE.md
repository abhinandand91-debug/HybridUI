# HybridUI

UI lifecycle manager for UI Toolkit and uGUI, kept as plain scripts in `Assets/HybridUI/` of one Unity 6000.3.10f1 project (repository root). No packages, no asmdefs (ADR-0008).

Everything needed to develop this repository is inside it. Read first:
1. `Documentation/DEVELOPMENT_STANDARDS.md`: the complete development rules (workflow, C# style, architecture rules, async, performance, testing, Git, definition of done).
2. `Documentation/Architecture/ARCHITECTURE.md` and the current phase plan in `Documentation/Plans/`.
3. The ADRs in `Documentation/Decisions/` for the area being changed.

`.editorconfig` encodes formatting and naming (Allman braces, `m_`/`s_` field prefixes). Personal or machine-wide Claude instructions are optional: they may add preferences but do not override the repository rules.

Key rules (details in the standards file and ADRs):
- No `.asmdef` files and no package/framework packaging. `Core/` uses no uGUI, UI Toolkit, TMP, Input System or `UnityEditor`; `UGUI/` and `Toolkit/` never use each other. `SourceRuleTests` enforces this.
- Presentation decisions are deterministic rules with recorded reasons. No randomness, no hidden heuristics.
- No mutable statics, no singletons, no `Find*`. Runtime code does not build hierarchies; editor bakers and wizards do.
- Do not claim Unity-version compatibility or performance gains without test runs or profiler captures from this repo.
- Controllers never reference rendering types (`VisualElement`, `Canvas`, `RectTransform`, `Button`, TMP). No runtime reflection: catalog keys are exact `System.Type`, serialized definitions use explicit stable ids, factories are registered delegates.
- Distinct types for render order, input, presentation and queue priority; never one shared integer.
- An explicit override that cannot be honoured fails with an explanation; never fall back silently.
- Instances destroy only what they own; shared roots belong to the layer/root. All cleanup goes through the single release path.
- No public API before its phase implements it; no placeholder behaviour.
- Views hold no per-instance state after `Unbind` and never use `Update`; controllers tick only through the central dispatcher.
- Cleanup errors are logged and collected, never allowed to replace the latched outcome.
- Record architecture decisions as ADRs in `Documentation/Decisions/`.
- Commit, push or tag only when the maintainer asks; no AI attribution in commits or pull requests.
