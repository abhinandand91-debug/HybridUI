using System.Threading;
using System.Threading.Tasks;

namespace HybridUI.Core
{
    // IHybridUI bound to a default owner scope: the root scope for HybridUIRoot, an instance scope for UIContext.UI.
    internal sealed class ScopedHybridUI : IHybridUI
    {
        private readonly HybridUIService m_Service;
        private readonly UIScope m_DefaultScope;

        public ScopedHybridUI(HybridUIService service, UIScope defaultScope)
        {
            m_Service = service;
            m_DefaultScope = defaultScope;
        }

        public Task<UIResult<TResult>> ShowScreenAsync<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<TData, TResult>
        {
            return m_Service.Open<TScreen, TData, TResult>(data, options, lifetime, m_DefaultScope, UICategory.Screen).Result;
        }

        public Task<UIResult<UINone>> ShowScreenAsync<TScreen>(ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<UINone, UINone>
        {
            return m_Service.Open<TScreen, UINone, UINone>(UINone.Value, options, lifetime, m_DefaultScope, UICategory.Screen).Result;
        }

        public Task<UIResult<TResult>> ShowDialogAsync<TDialog, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TDialog : class, IUIController<TData, TResult>
        {
            return m_Service.Open<TDialog, TData, TResult>(data, options, lifetime, m_DefaultScope, UICategory.Dialog).Result;
        }

        public UIHandle<TResult> Open<TUI, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TUI : class, IUIController<TData, TResult>
        {
            return m_Service.Open<TUI, TData, TResult>(data, options, lifetime, m_DefaultScope, null);
        }

        public bool Close(UIInstanceId id)
        {
            return m_Service.Close(id);
        }

        public void CloseScope(UIScopeId scope)
        {
            m_Service.CloseScope(scope);
        }

        public void CloseAll()
        {
            m_Service.CloseAll();
        }

        public DecisionReport Explain<TUI>(ShowOptions options = default)
            where TUI : class
        {
            return m_Service.Explain<TUI>(options);
        }

        public UIHandle<TResult> Push<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<TData, TResult>
        {
            return m_Service.Push<TScreen, TData, TResult>(data, options, lifetime, false);
        }

        public UIHandle<TResult> Replace<TScreen, TData, TResult>(TData data, ShowOptions options = default, CancellationToken lifetime = default)
            where TScreen : class, IUIController<TData, TResult>
        {
            return m_Service.Push<TScreen, TData, TResult>(data, options, lifetime, true);
        }

        public bool Pop()
        {
            return m_Service.Navigation.Pop();
        }

        public void PopToRoot()
        {
            m_Service.Navigation.PopToRoot();
        }

        public bool HandleBack()
        {
            return m_Service.Navigation.HandleBack();
        }

        public int StackDepth
        {
            get
            {
                return m_Service.Navigation.Depth;
            }
        }
    }
}
