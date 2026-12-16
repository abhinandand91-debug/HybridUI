namespace HybridUI.Core
{
    // What a UIContext needs from its instance.
    internal interface IUIInstance
    {
        UIInstanceId Id { get; }

        UIState State { get; }

        IHybridUI UI { get; }

        bool TryDismiss();

        DecisionReport Explain();
    }
}
