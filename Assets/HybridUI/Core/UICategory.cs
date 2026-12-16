namespace HybridUI.Core
{
    // What kind of UI a definition describes. Phase 1 presents Screen and Dialog only.
    public enum UICategory
    {
        Screen = 0,
        Hud = 1,
        Dialog = 2,
        Popup = 3,
        Alert = 4,
        Notification = 5,
        WorldSpace = 6,
        Custom = 7,
    }
}
