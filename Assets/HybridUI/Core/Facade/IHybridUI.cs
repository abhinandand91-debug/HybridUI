using System.Threading;
using System.Threading.Tasks;

namespace HybridUI.Core
{
    // The Phase 1 API (ADR-0003). Get it from HybridUIRoot.Initialize, or from UIContext.UI inside a controller,
    // where UI opened without ShowOptions.Scope becomes a child of that instance.
    // Caller errors (unregistered type, wrong category, an override that cannot be honoured) throw before any UI
    // exists; every UI outcome is a UIResult status.
    public interface IHybridUI
    {
        Task<UIResult<TResult>> ShowScreenAsync<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<TData, TResult>;

        Task<UIResult<UINone>> ShowScreenAsync<TScreen>(ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<UINone, UINone>;

        Task<UIResult<TResult>> ShowDialogAsync<TDialog, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TDialog : class, IUIController<TData, TResult>;

        // A screen or dialog, with a handle for more control.
        UIHandle<TResult> Open<TUI, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TUI : class, IUIController<TData, TResult>;

        // Dismisses one instance. False if it is unknown or its outcome is already latched.
        bool Close(UIInstanceId id);

        // Closes every instance in the scope (and their children) as ClosedByOwner, without transitions.
        void CloseScope(UIScopeId scope);

        // Closes every instance in every scope as ClosedByOwner, without transitions.
        void CloseAll();

        DecisionReport Explain<TUI>(ShowOptions options = default)
            where TUI : class;
    }
}
