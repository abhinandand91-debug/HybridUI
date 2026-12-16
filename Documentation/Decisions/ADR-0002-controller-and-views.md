# ADR-0002: Controllers, views, factories, UIContext and ticking

- Status: accepted 2026-12-17 (revision 2.3: file layout per ADR-0008). The controller/view/factory split is implemented in steps 4–6 and followed by the uGUI backend.
- Date: 2026-12-16
- Deciders: Abhinandan

## Context
`ShowScreenAsync<InventoryScreen>()` names a screen. Backend selection is only real if a screen can exist on more than one backend. uGUI views are prefabs with serialized references; Toolkit views are UXML trees queried by name. Screen logic must not depend on rendering types. Runtime creation must not use reflection. Views are pooled and reused by later instances (ADR-0004), so logic and per-instance state cannot live on the view.

## Responsibilities
| Piece | Owns | Never |
|---|---|---|
| **Controller** (`UIController<TView, TData, TResult>`, plain C#, Core) | screen logic, per-instance state, input data, the result, subscriptions to game services and to view events, child UI via its context | creates, destroys or reparents views; keeps references to a view after `OnUnbinding`; a multi-backend controller references any rendering type (`VisualElement`, `Canvas`, `RectTransform`, `Button`, TMP) |
| **View interface** (developer, backend-neutral, multi-backend screens only) | what the controller can set and listen to: values, lists, events | exposes backend types |
| **`IUIView`** (Core) | what Core needs from every view: its render roots, `Bind()`, `Unbind()` | holds game logic or a controller reference |
| **Backend view** (`UGUIView` MonoBehaviour / `ToolkitView` plain class) | widgets, layout, visual effects; widget callbacks added in `Bind`, removed in `Unbind`; display state reset in `Unbind` | keeps per-instance data across `Unbind`; subscribes to game services; uses `Update` |
| **View factory** (one per backend) | creating views from the definition's asset, pooling them, destroying them, owning their render roots | decides policy (the resolver does) |
| **Controller factory** (a registered delegate) | constructing a controller with its dependencies | reflection |
| **`UIContext`** (Core, one per instance) | instance id, `State`, lifetime `CancellationToken`, `Dismiss()` (typed `Complete(TResult)` is on the controller base), `UI` (an `IHybridUI` whose default scope is this instance), `VisibleSubscriptions`, `LifetimeSubscriptions`, `Explain()` | gives access to unrelated services (no service locator); survives its instance |

A view never knows its controller. The controller pushes values into the view and subscribes to the view's events.

## Public inheritance model
| Type | Declaration | Notes |
|---|---|---|
| Controller base (the only one) | `abstract class UIController<TView, TData, TResult> : IUIController<TData, TResult> where TView : class, IUIView` | `View`, `Data`, `Context`, `Complete(TResult)`, `Dismiss()`, paired hooks (ADR-0004) |
| "No data" / "no result" | `readonly struct UINone` | used as `TData` or `TResult`; no extra base classes |
| uGUI view base | `abstract class UGUIView : MonoBehaviour, IUIView` | `OnBind()`/`OnUnbind()` overrides |
| Toolkit view base | `abstract class ToolkitView : IUIView` | `OnCreated(VisualElement root)` once per view for `Q<T>` lookups; `OnBind()`/`OnUnbind()` |
| Tick opt-in | `interface IUITickable { void Tick(in UITime time); }` | implemented by a controller |

- **Single-backend screen**: `TView` is the concrete backend view class. No view interface. The controller may call the view's methods directly; it is tied to that backend by design.
- **Multi-backend screen**: `TView` is a backend-neutral interface deriving from `IUIView`; one view class per backend implements it. The controller sees only the interface.
- **Dialogs** use the same base class. Category comes from registration (`catalog.Screen<…>` or `catalog.Dialog<…>`) and the definition, not from the type. `ShowScreenAsync` with a dialog (or the reverse) is a caller error thrown before any UI exists.
- Removed from revision 2: `UIController<TData, TResult>`, `UIController<TResult>`, `UIController`, `UGUIScreen<…>`, `ToolkitScreen<…>`.

### Example: single-backend screen (uGUI)
```csharp
public sealed class ShopView : UGUIView
{
    [SerializeField] private Text m_PriceText;
    [SerializeField] private Button m_BuyButton;

    public event Action BuyClicked;

    public void SetPrice(int price)
    {
        m_PriceText.text = price.ToString();
    }

    protected override void OnBind()
    {
        m_BuyButton.onClick.AddListener(HandleBuyClicked);
    }

    protected override void OnUnbind()
    {
        m_BuyButton.onClick.RemoveListener(HandleBuyClicked);
        m_PriceText.text = string.Empty;
    }

    private void HandleBuyClicked()
    {
        BuyClicked?.Invoke();
    }
}

public sealed class ShopScreen : UIController<ShopView, ShopData, UINone>
{
    private readonly IWallet m_Wallet;

    public ShopScreen(IWallet wallet)
    {
        m_Wallet = wallet;
    }

    protected override void OnBound()
    {
        View.SetPrice(Data.Price);
        View.BuyClicked += HandleBuy;
    }

    protected override void OnUnbinding()
    {
        View.BuyClicked -= HandleBuy;
    }

    private void HandleBuy()
    {
        m_Wallet.Spend(Data.Price);
        Complete(UINone.Value);
    }
}

// Installer
catalog.Screen<ShopScreen, ShopData, UINone>("shop", () => new ShopScreen(m_Wallet))
       .WithUGUIView<ShopView>();
```

### Example: multi-backend dialog
```csharp
public interface IConfirmView : IUIView
{
    event Action Confirmed;
    event Action Cancelled;
    void SetMessage(string message);
}

public sealed class ConfirmDialog : UIController<IConfirmView, ConfirmData, bool>
{
    protected override void OnBound()
    {
        View.SetMessage(Data.Message);
        View.Confirmed += HandleConfirmed;
        View.Cancelled += HandleCancelled;
    }

    protected override void OnUnbinding()
    {
        View.Confirmed -= HandleConfirmed;
        View.Cancelled -= HandleCancelled;
    }

    private void HandleConfirmed()
    {
        Complete(true);
    }

    private void HandleCancelled()
    {
        Complete(false);
    }
}

// ConfirmViewUGUI : UGUIView, IConfirmView       (prefab, serialized widgets)
// ConfirmViewToolkit : ToolkitView, IConfirmView (Q<Label>/Q<Button> once in OnCreated)

catalog.Dialog<ConfirmDialog, ConfirmData, bool>("common.confirm", () => new ConfirmDialog())
       .WithUGUIView<ConfirmViewUGUI>()
       .WithToolkitView(() => new ConfirmViewToolkit());

// Game code
UIResult<bool> answer = await m_UI.ShowDialogAsync<ConfirmDialog, ConfirmData, bool>(new ConfirmData("Quit?"), default, lifetime);
```
`WithUGUIView` and `WithToolkitView` are extension methods defined in the `UGUI/` and `Toolkit/` folders, so Core's catalog has no backend reference (checked by `SourceRuleTests`, ADR-0008).

## Registration identity and factories (no runtime reflection)
Two identities, never mixed:
| | Serialized identity | Runtime identity |
|---|---|---|
| What | `UIDefinitionId`: an explicit, stable string written by the developer (for example `"shop"`, `"common.confirm"`) | the controller's exact `System.Type` object, taken from the generic argument (`typeof(TController)`) |
| Stored in | `UIDefinition` asset (`m_Id`) and the registration call | runtime dictionaries only; never serialized, never written as text |
| Survives | renaming, moving or re-namespacing the controller class, moving it to another assembly | — (a new process gets new `Type` objects; nothing is persisted) |
| Used for | linking assets to code, save-independent references from data (later phases), editor display, explanations | every runtime lookup in `Show*`, `Open`, `Explain` |

- `UIDefinition` stores **no type name**. A definition id is required, unique within the registry, and limited to lower-case letters, digits, `.`, `-` and `_`; the registry validator reports empty, malformed and duplicate ids.
- Registration states both identities explicitly: `catalog.Screen<TController, TData, TResult>(id, factory)`. The catalog builds, once at startup, `Dictionary<Type, Registration>` (key = exact `Type`, default reference equality) and `Dictionary<UIDefinitionId, Registration>`.
- **Startup validation** maps each registration's id to exactly one definition and stores the definition reference in the registration. It fails, listing every problem at once, when: an id has no definition; a definition has no registration; two registrations use the same id; the same controller `Type` is registered twice; a registration's category or view backends do not match its definition. Messages name the id and the type's assembly-qualified name; that string is built only when reporting an error.
- **Show path**: `typeof(TController)` → `Dictionary<Type, Registration>` → registration (with its definition, factories and view registrations). No string comparison, `Type.GetType`, `Activator`, `Assembly` scanning or attribute lookup during `Show*`, `Open` or `Explain`.
- Two controller classes with the same `Type.Name` (in different namespaces or assemblies) are different keys and need different definition ids; nothing in the catalog ever compares `Type.Name` or `Type.FullName`.
- uGUI views need no delegate: the factory instantiates the definition's prefab and takes `GetComponent<TView>()` once per created view (not per show, not per frame). Toolkit views use the registered delegate plus `VisualTreeAsset.Instantiate()` once per created view.
- Startup validation reports definitions without registrations, registrations without definitions, and prefabs whose root lacks the registered view component.
- Constructor injection through the factory delegate is the DI mechanism; the framework's DI container may supply the delegates but is not required.

## Binding, subscriptions and reuse
- Show: controller constructed → `OnCreated` → view leased from the factory (pooled or new) → attached by the layer host → `view.Bind()` → `OnBound` → `OnShowing` → transition → `OnVisible`.
- Close: the single order in ADR-0007 (`OnHiding` … `OnUnbinding` → `view.Unbind()` → detach → return to factory → `OnDestroyed`).
- The controller subscribes to view events in `OnBound` and unsubscribes in `OnUnbinding` (always paired). Subscriptions to game services go into `Context.VisibleSubscriptions` (disposed at Hidden) or `Context.LifetimeSubscriptions` (disposed at Destroyed).
- A view must leave nothing from its instance after `Unbind`: callbacks removed, displayed values reset. The next controller sets everything it shows in `OnBound`.

## Ticking
- **Opt-in**: only controllers implementing `IUITickable` tick. Views never tick and never use `Update`.
- **One central dispatcher** (`UITickDispatcher`), owned by `HybridUIRoot` and driven from its single `Update`. No per-instance `Update` or coroutine.
- **Registration is done by the lifecycle manager**, not by the controller: on entering Visible; unregistration is the first action on leaving Visible (close, hide, failure, and in Phase 3 covering or suspension unless the visibility policy keeps a Covered instance ticking).
- **States that tick**: Visible (Phase 1). Covered by policy (Phase 3). Never Created, Loading, Showing, Suspending, Suspended, Resuming, Hiding, Hidden or Destroyed.
- **Mechanics**: an array-backed list; each registration stores its slot index for O(1) removal. Removal during a tick clears the slot and the list is compacted after the loop; additions during a tick start next frame. `UITime` (delta and unscaled delta) is passed by `in`. No per-frame allocation.
- **Exceptions**: a throwing `Tick` is logged once with the instance id and that instance stops ticking; the UI stays open and other controllers keep ticking.

## Consequences
- Screen logic is EditMode-testable with a fake view.
- Two-backend screens cost one interface; single-backend screens cost nothing extra.
- Registration is explicit code: one place per feature shows what UI exists.
- Reused views are safe because no instance state lives on them.

## Verification
EditMode: controllers with fake views; catalog validation (every failure listed above, all reported in one pass); **same-name controllers**: two classes named `SettingsScreen` in namespaces `HybridUI.Tests.Alpha` and `HybridUI.Tests.Beta`, and a third `SettingsScreen` in `Assets/HybridUI/Tests/Fixtures/` (compiled into `Assembly-CSharp`, editor-only via `#if UNITY_EDITOR`), so it lives in a different assembly from the tests (`Assembly-CSharp-Editor`), registered under distinct ids, each resolving to its own definition and factory, and the same id reused across two of them failing validation with both type names; a source scan of the runtime folders (`Core/`, `UGUI/`, `Toolkit/`) for `Type.GetType(`, `Activator.` and `Assembly.Load`; asmdef test that Core has no rendering types; tick dispatcher add/remove during iteration, Visible-only registration, exception isolation, zero allocations per tick (GC.GetAllocatedBytesForCurrentThread around ticks). PlayMode: one controller on uGUI and on Toolkit with the same data and result; bind/unbind leaves no listeners; a pooled view reused by a second instance shows only the second instance's data.
