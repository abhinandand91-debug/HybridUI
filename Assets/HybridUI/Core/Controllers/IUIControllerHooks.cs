namespace HybridUI.Core
{
    // How the lifecycle drives a controller. Implemented explicitly by UIController, so game code never calls it.
    internal interface IUIControllerHooks<TData, TResult>
    {
        void Initialize(TData data, UIContext context, IUIOutcome<TResult> outcome);

        // False if the view is not the controller's TView.
        bool TrySetView(IUIView view);

        void ClearView();

        void RaiseCreated();

        void RaiseBound();

        void RaiseShowing();

        void RaiseVisible();

        void RaiseHiding();

        void RaiseHidden();

        void RaiseUnbinding();

        void RaiseDestroyed();

        // True to accept a back request (the instance is then dismissed), false to refuse it.
        bool RaiseBackRequested();
    }
}
