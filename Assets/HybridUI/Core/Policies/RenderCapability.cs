namespace HybridUI.Core
{
    // Rendering capabilities a backend declares (ADR-0005).
    public enum RenderCapability
    {
        Hide = 0,
        BlockInput = 1,
        SuspendRendering = 2,
        PreserveStateWhenSuspended = 3,
        PreserveLayoutWhenHidden = 4,
    }
}
