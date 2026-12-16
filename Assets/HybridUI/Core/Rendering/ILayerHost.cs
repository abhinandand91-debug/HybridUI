namespace HybridUI.Core
{
    // One per backend: owns each layer's shared root and attaches view roots to it (ADR-0005).
    // Attach leaves the view's roots hidden and not interactable; Core turns them on.
    public interface ILayerHost
    {
        void Attach(IUIView view, LayerId layer, RenderOrder order);

        void Detach(IUIView view);
    }
}
