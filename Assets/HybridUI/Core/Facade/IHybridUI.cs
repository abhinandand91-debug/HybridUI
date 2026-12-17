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

        // ADR-0010 screen stack. The screen below hides into history (view and controller kept) and shows again when
        // the screen above closes. Stacked screens belong to the root scope, or to ShowOptions.Scope.
        UIHandle<TResult> Push<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<TData, TResult>;

        // The current top screen closes as ClosedByOwner, without a transition.
        UIHandle<TResult> Replace<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<TData, TResult>;

        // Dismisses the top screen. False if it is the bottom screen, is not Visible, or a navigation is running.
        bool Pop();

        // Closes every screen above the bottom one as ClosedByOwner and shows the bottom one again.
        void PopToRoot();

        // Back goes to the newest open dialog, then to the top screen (OnBackRequested can refuse). True if something
        // took the request, including a refusal or a request ignored during a running show or hide; false if there
        // is nothing to go back to (no dialog and at most one screen).
        bool HandleBack();

        // Screens in the stack, including the top one.
        int StackDepth { get; }
    }
}
