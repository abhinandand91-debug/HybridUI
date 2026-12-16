# UI Toolkit backend

UI Toolkit views, view factory and layer host (ADR-0002, ADR-0009). May use Core and `UnityEngine.UIElements`, never uGUI.

- `ToolkitView`: plain class; query elements in `OnCreated`, add callbacks in `OnBind`, remove them and reset values in `OnUnbind`.
- Register with `.WithToolkitView(() => new MyView())`; the definition's Toolkit asset is the view's UXML.
- Setup: add a `UI Toolkit` child with `ToolkitBackendRoot` under the `HybridUIRoot`, assign a `PanelSettings` template (with a theme), then GameObject > HybridUI > Bake Toolkit Layers. Pass `ToolkitBackendRoot.Backend` to `HybridUIRoot.Initialize`.
