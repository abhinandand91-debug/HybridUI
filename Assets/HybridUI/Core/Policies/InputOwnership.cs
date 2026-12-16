namespace HybridUI.Core
{
    // What a UI does to input meant for UI below it. Phase 1: screens None, dialogs BlockBelow by default.
    public enum InputOwnership
    {
        None = 0,
        BlockBelow = 1,
        Exclusive = 2,
    }
}
