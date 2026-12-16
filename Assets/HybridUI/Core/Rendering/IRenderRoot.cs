namespace HybridUI.Core
{
    // One render root: a uGUI nested Canvas or a UI Toolkit root element (ADR-0005). Core only shows, hides and
    // blocks input through this contract; it never creates, destroys or reparents render objects.
    public interface IRenderRoot
    {
        UIBackendKind Backend { get; }

        RootOwnership Ownership { get; }

        void SetVisible(bool visible);

        void SetInteractable(bool interactable);
    }
}
