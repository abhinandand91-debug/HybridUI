# Core

Backend-independent logic. Never references uGUI, UI Toolkit, TMP, the Input System or UnityEditor (checked by `SourceRuleTests`).

| Folder / file | Holds | Since |
|---|---|---|
| `UICategory`, `UIBackendKind`, `UINone` | basic types | step 2 |
| `Lifecycle/UIState` | the 11 instance states (7 enabled in Phase 1) | step 2 |
| `Controllers/IUIController` | ties a controller to its data and result types | step 2 |
| `Configuration/` | `HybridUISettings`, `UIProfile` and their serializable parts | step 3 |
| `Policies/` | policy value types, `ShowOptions`, `PresentationDecision` | step 3 |
| `Resolution/` | `PresentationConfiguration`, one resolver per policy, `PresentationResolver`, `DecisionReport` | step 3 |
| `Controllers/` | `UIController` base, `UIContext`, `UISubscriptions` | step 4 |
| `Lifecycle/` | `UIState`, `UITransitionTable`, `UIInstance` | step 4 |
| `Results/` | `UIResult<T>`, `UIHandle<TResult>` | step 4 |
| `Views/` | `IUIView`, `IUIViewFactory`, `IUITransitionPlayer`, `IUIBackend` | step 4 |
| `Ticking/` | `IUITickable`, `UITickDispatcher` | step 4 |
| `Rendering/` | `IRenderRoot`, `ILayerHost`, `RenderGroup`, `RenderGroupSet` | step 5 |
| `Scopes/` | `UIScopeId`, scopes and the instance directory | step 5 |
| `Facade/` | `IHybridUI` and its implementation | step 5 |
| `HybridUIRoot` | composition root MonoBehaviour | step 5 |
| `Registration/` | `UIDefinitionId`, `UIDefinition`, `UIViewAsset`, `UIRegistry`, `UICatalog`, `UIRegistration`, validation types | step 2 |

Registration in short: a `UIDefinition` asset carries a stable id (`"shop"`); game code registers `catalog.Screen<ShopScreen, ShopData, UINone>("shop", factory)`; `catalog.Validate()` links the two once and reports every problem; after that, lookups use the controller's exact `System.Type`.

Decisions in short: `new PresentationResolver(new PresentationConfiguration(settings, profile, installedBackends))`; `TryResolve(definition, options, out decision)` on the show path (no strings built); `Explain(definition, options)` for the full `DecisionReport` with sources, reasons, exclusions and failures.
