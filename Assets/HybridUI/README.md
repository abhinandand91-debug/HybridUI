# HybridUI

All HybridUI code. Plain scripts in Assembly-CSharp / Assembly-CSharp-Editor; no asmdefs (ADR-0008).

| Folder | Holds | May use |
|---|---|---|
| `Core/` | the brain: catalog, resolver, lifecycle, controllers, results, scopes, contracts | no uGUI, UI Toolkit, TMP, Input System or UnityEditor |
| `UGUI/` | uGUI backend: views, view factory, layer host | Core, `UnityEngine.UI` |
| `Toolkit/` | UI Toolkit backend: views, view factory, layer host | Core, `UnityEngine.UIElements` |
| `Editor/` | bakers and validators (editor-only because the folder is named Editor) | anything |
| `Tests/Editor/` | EditMode tests | anything |

The folder rules are enforced by `Tests/Editor/SourceRuleTests.cs`.
