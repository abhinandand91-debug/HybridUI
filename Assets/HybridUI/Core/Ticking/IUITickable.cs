namespace HybridUI.Core
{
    // Opt-in per-frame work for a controller. Ticked only while its instance is Visible (ADR-0004).
    public interface IUITickable
    {
        void Tick(in UITime time);
    }
}
