using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace HybridUI.Core
{
    // Implements the facade for one HybridUIRoot: catalog lookup by exact Type, policy resolution, scope choice,
    // instance creation, and teardown. Built by HybridUIRoot; not a singleton.
    internal sealed class HybridUIService
    {
        private readonly UICatalog m_Catalog;
        private readonly PresentationResolver m_Resolver;
        private readonly IUIBackend[] m_Backends = new IUIBackend[PresentationConfiguration.BackendCount];
        private readonly UIRuntime m_Runtime;
        private readonly UIInstanceDirectory m_Directory = new UIInstanceDirectory();
        private readonly UIScope m_RootScope;
        private readonly Dictionary<UIScopeId, UIScope> m_SceneScopes = new Dictionary<UIScopeId, UIScope>();
        private readonly bool[] m_BackendAdvanceFailed = new bool[PresentationConfiguration.BackendCount];
        private readonly UINavigationStack m_Navigation;
        private int m_LastInstanceId;
        private Task m_Shutdown;

        public HybridUIService(UICatalog catalog, PresentationResolver resolver, IReadOnlyList<IUIBackend> backends, UITickDispatcher ticks, RenderGroupSet groups)
        {
            if (!catalog.IsValidated)
            {
                throw new ArgumentException("The catalog must be validated before HybridUI starts.", nameof(catalog));
            }

            m_Catalog = catalog;
            m_Resolver = resolver;
            foreach (IUIBackend backend in backends)
            {
                m_Backends[(int)backend.Kind] = backend;
            }

            m_Runtime = new UIRuntime(ticks, groups, this);
            m_Navigation = new UINavigationStack(IsShutdownRequested);
            m_RootScope = new UIScope(UIScopeId.Root, m_Directory);
            UI = ForScope(m_RootScope);
        }

        // Default scope: root.
        public IHybridUI UI { get; }

        public UIInstanceDirectory Directory
        {
            get
            {
                return m_Directory;
            }
        }

        public bool IsShuttingDown
        {
            get
            {
                return m_Shutdown != null;
            }
        }

        public UINavigationStack Navigation
        {
            get
            {
                return m_Navigation;
            }
        }

        public IHybridUI ForScope(UIScope scope)
        {
            return new ScopedHybridUI(this, scope);
        }

        public UIHandle<TResult> Open<TUI, TData, TResult>(TData data, ShowOptions options, CancellationToken lifetime, UIScope defaultScope, UICategory? requiredCategory)
            where TUI : class, IUIController<TData, TResult>
        {
            UIInstance<TData, TResult> instance = Create<TUI, TData, TResult>(data, options, lifetime, defaultScope, requiredCategory);
            if (instance.Category == UICategory.Dialog)
            {
                m_Navigation.TrackDialog(instance);
            }

            return instance.Start();
        }

        // ADR-0010: a stacked screen is owned by the root scope, or by ShowOptions.Scope; never by the caller's
        // instance, so replacing the screen below does not close it.
        public UIHandle<TResult> Push<TScreen, TData, TResult>(TData data, ShowOptions options, CancellationToken lifetime, bool replace)
            where TScreen : class, IUIController<TData, TResult>
        {
            UIInstance<TData, TResult> instance = Create<TScreen, TData, TResult>(data, options, lifetime, m_RootScope, UICategory.Screen);
            if (replace)
            {
                m_Navigation.Replace(instance);
            }
            else
            {
                m_Navigation.Push(instance);
            }

            UIHandle<TResult> handle = instance.Start();
            if (handle.Result.IsCompleted)
            {
                // Closed during Start (for example its scope was closed): show the screen below again.
                m_Navigation.Reconcile();
            }

            return handle;
        }

        private UIInstance<TData, TResult> Create<TUI, TData, TResult>(TData data, ShowOptions options, CancellationToken lifetime, UIScope defaultScope, UICategory? requiredCategory)
            where TUI : class, IUIController<TData, TResult>
        {
            ThrowIfShutDown();
            UIRegistration<TUI, TData, TResult> registration = FindRegistration<TUI, TData, TResult>();
            CheckCategory(registration, requiredCategory);
            UIDefinition definition = registration.Definition;
            if (!m_Resolver.TryResolve(definition, options, out PresentationDecision decision))
            {
                throw new InvalidOperationException(m_Resolver.Explain(definition, options).ToString());
            }

            UIScope owner = ChooseScope(options, defaultScope);
            UIInstanceId id = new UIInstanceId(++m_LastInstanceId);
            IUIBackend backend = m_Backends[(int)decision.Backend.Value];
            return new UIInstance<TData, TResult>(
                id, definition, options, decision, backend, m_Runtime, owner, registration.CreateController, registration.GetViewCreator(backend.Kind), data, lifetime);
        }

        public bool Close(UIInstanceId id)
        {
            return m_Directory.TryGet(id, out UIInstanceBase instance) && instance.TryDismiss();
        }

        public void CloseScope(UIScopeId scopeId)
        {
            if (scopeId == UIScopeId.Root)
            {
                UITasks.Forget(ReleaseThenReconcileAsync(m_RootScope), "close of the root scope");
                return;
            }

            if (m_SceneScopes.TryGetValue(scopeId, out UIScope scope))
            {
                UITasks.Forget(ReleaseThenReconcileAsync(scope), "close of scope " + scopeId);
            }
        }

        public void CloseAll()
        {
            foreach (UIScope scope in new List<UIScope>(m_SceneScopes.Values))
            {
                UITasks.Forget(scope.ReleaseAllAsync(), "close of scope " + scope.Id);
            }

            UITasks.Forget(m_RootScope.ReleaseAllAsync(), "close of the root scope");
        }

        // Scene unload: its scope releases its instances (snapped) and is dropped.
        public void CloseScene(int sceneHandle)
        {
            UIScopeId scopeId = UIScopeId.ForSceneHandle(sceneHandle);
            if (m_SceneScopes.TryGetValue(scopeId, out UIScope scope))
            {
                scope.Close();
                m_SceneScopes.Remove(scopeId);
                UITasks.Forget(ReleaseThenReconcileAsync(scope), "close of scope " + scopeId);
            }
        }

        // Root teardown: every scope released without transitions, then every pooled view destroyed. Every step runs
        // even if an earlier one throws; the returned task then faults with all of those errors. Calling it again
        // returns the same task.
        public Task ShutdownAsync()
        {
            if (m_Shutdown == null)
            {
                m_Shutdown = RunShutdownAsync();
            }

            return m_Shutdown;
        }

        // Advances every backend's frame work (transitions) after controller ticks. A throwing backend is logged once
        // and keeps being advanced, so its running transitions can still finish.
        public void AdvanceBackends(in UITime time)
        {
            for (int backendIndex = 0; backendIndex < m_Backends.Length; backendIndex++)
            {
                IUIBackend backend = m_Backends[backendIndex];
                if (backend == null)
                {
                    continue;
                }

                try
                {
                    backend.Advance(time);
                }
                catch (Exception error)
                {
                    if (!m_BackendAdvanceFailed[backendIndex])
                    {
                        m_BackendAdvanceFailed[backendIndex] = true;
                        Debug.LogError("HybridUI backend " + backend.Kind + " threw while advancing (logged once): " + error);
                    }
                }
            }
        }

        // Screens of another scope may be left at the top of the stack in history; show the new top again.
        private async Task ReleaseThenReconcileAsync(UIScope scope)
        {
            await scope.ReleaseAllAsync();
            m_Navigation.Reconcile();
        }

        private bool IsShutdownRequested()
        {
            return m_Shutdown != null;
        }

        private async Task RunShutdownAsync()
        {
            List<Exception> errors = new List<Exception>();
            List<UIScope> scopes = new List<UIScope>(m_SceneScopes.Values);
            scopes.Add(m_RootScope);
            foreach (UIScope scope in scopes)
            {
                scope.Close();
                await scope.ReleaseAllAsync(errors);
            }

            m_SceneScopes.Clear();
            foreach (IUIBackend backend in m_Backends)
            {
                if (backend != null)
                {
                    ReleasePooledViews(backend, errors);
                }
            }

            if (errors.Count > 0)
            {
                throw new AggregateException("HybridUI shutdown finished with " + errors.Count + " error(s).", errors);
            }
        }

        private static void ReleasePooledViews(IUIBackend backend, List<Exception> errors)
        {
            try
            {
                backend.Views.ReleasePooled();
            }
            catch (Exception error)
            {
                Debug.LogError("HybridUI backend " + backend.Kind + ": releasing pooled views threw: " + error);
                errors.Add(error);
            }
        }

        public DecisionReport Explain<TUI>(ShowOptions options)
            where TUI : class
        {
            if (!m_Catalog.TryGetRegistration(typeof(TUI), out UIRegistration registration))
            {
                throw new InvalidOperationException(typeof(TUI).FullName + " is not registered in the HybridUI catalog.");
            }

            return m_Resolver.Explain(registration.Definition, options);
        }

        public DecisionReport Explain(UIDefinition definition, ShowOptions options)
        {
            return m_Resolver.Explain(definition, options);
        }

        private UIRegistration<TUI, TData, TResult> FindRegistration<TUI, TData, TResult>()
            where TUI : class, IUIController<TData, TResult>
        {
            if (!m_Catalog.TryGetRegistration(typeof(TUI), out UIRegistration registration))
            {
                throw new InvalidOperationException(typeof(TUI).FullName + " is not registered in the HybridUI catalog.");
            }

            UIRegistration<TUI, TData, TResult> typed = registration as UIRegistration<TUI, TData, TResult>;
            if (typed == null)
            {
                throw new InvalidOperationException(typeof(TUI).FullName + " is registered with data " + registration.DataType.Name + " and result " + registration.ResultType.Name + ", not " + typeof(TData).Name + " and " + typeof(TResult).Name + ".");
            }

            return typed;
        }

        private static void CheckCategory(UIRegistration registration, UICategory? requiredCategory)
        {
            UICategory category = registration.Category;
            if (category != UICategory.Screen && category != UICategory.Dialog)
            {
                throw new InvalidOperationException("Category " + category + " is supported from Phase 2.");
            }

            if (requiredCategory.HasValue && requiredCategory.Value != category)
            {
                throw new InvalidOperationException(registration.ControllerType.FullName + " is registered as a " + category + ", not a " + requiredCategory.Value + ".");
            }
        }

        private UIScope ChooseScope(ShowOptions options, UIScope defaultScope)
        {
            if (!options.Scope.HasValue)
            {
                return defaultScope;
            }

            UIScopeId scopeId = options.Scope.Value;
            switch (scopeId.Kind)
            {
                case UIScopeKind.Root:
                    return m_RootScope;
                case UIScopeKind.Scene:
                    return GetOrCreateSceneScope(scopeId);
                default:
                    throw new InvalidOperationException("ShowOptions.Scope must be the root or a scene scope; use UIContext.UI to open child UI.");
            }
        }

        private UIScope GetOrCreateSceneScope(UIScopeId scopeId)
        {
            if (!m_SceneScopes.TryGetValue(scopeId, out UIScope scope))
            {
                scope = new UIScope(scopeId, m_Directory);
                m_SceneScopes.Add(scopeId, scope);
            }

            return scope;
        }

        private void ThrowIfShutDown()
        {
            if (m_Shutdown != null)
            {
                throw new InvalidOperationException("HybridUI has been shut down.");
            }
        }
    }
}
