# UGUI backend

uGUI views, view factory, layer host and fade transition (Phase 1 step 6). May use Core and `UnityEngine.UI`, never UI Toolkit.

| Type | Role |
|---|---|
| `UGUIView` | base class for view prefabs; root needs Canvas, CanvasGroup, GraphicRaycaster; `OnBind`/`OnUnbind` |
| `UGUIBackendRoot` | baked under `HybridUIRoot` (GameObject > HybridUI > Bake uGUI Layers); pass `Backend` to `HybridUIRoot.Initialize` |
| `UGUILayer` | one baked layer: settings id and its Canvas |
| `UGUILayerHost` | attach (reparent, stretch, sort) and detach (into the inactive pool) |
| `UGUIViewFactory` | instantiates prefabs, CacheOne pooling |
| `UGUIFadeTransitionPlayer` | `none` and `fade` (CanvasGroup alpha, unscaled time) |
| `UGUIRenderRoot` | view-owned root: `Canvas.enabled`, CanvasGroup input |
| `UGUIRegistrationExtensions` | `WithUGUIView<TView>()` and its prefab check |

```csharp
UIRegistration registration = catalog.Dialog<ConfirmDialog, string, bool>("common.confirm", () => new ConfirmDialog());
registration.WithUGUIView<ConfirmView>();
IHybridUI ui = m_Root.Initialize(Register, new[] { m_UGUIBackendRoot.Backend });
```
