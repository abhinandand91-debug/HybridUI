namespace HybridUI.Core
{
    // Frame timing passed to ticking controllers.
    public readonly struct UITime
    {
        public UITime(float deltaTime, float unscaledDeltaTime)
        {
            DeltaTime = deltaTime;
            UnscaledDeltaTime = unscaledDeltaTime;
        }

        public float DeltaTime { get; }

        public float UnscaledDeltaTime { get; }
    }
}
