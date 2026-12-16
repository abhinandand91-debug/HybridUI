using System;
using Object = UnityEngine.Object;

namespace HybridUI.Core
{
    // One code registration: a controller type (runtime identity), its definition id (serialized identity),
    // its category and its factory. Definition is linked by UICatalog.Validate.
    public abstract class UIRegistration
    {
        protected UIRegistration(UIDefinitionId id, UICategory category, Type controllerType, Type dataType, Type resultType)
        {
            Id = id;
            Category = category;
            ControllerType = controllerType;
            DataType = dataType;
            ResultType = resultType;
            ControllerViewType = FindControllerViewType(controllerType);
        }

        public UIDefinitionId Id { get; }

        public UICategory Category { get; }

        public Type ControllerType { get; }

        public Type DataType { get; }

        public Type ResultType { get; }

        // The TView of a controller derived from UIController<TView, TData, TResult>, or null for other controllers.
        // Found once at registration from the type hierarchy (startup only), so validation can check declared views.
        internal Type ControllerViewType { get; private set; }

        // Null until the catalog has been validated successfully.
        public UIDefinition Definition { get; private set; }

        // Per backend: the view type declared by WithUGUIView/WithToolkitView, a check of the definition's asset
        // for it (a problem description or null, called only by Validate), and an optional view delegate for
        // backends whose views are plain classes (Toolkit, ADR-0002).
        private readonly Type[] m_ViewTypes = new Type[2];
        private readonly Func<Object, string>[] m_ViewChecks = new Func<Object, string>[2];
        private readonly Func<IUIView>[] m_ViewCreators = new Func<IUIView>[2];

        internal void AddViewCheck(UIBackendKind backend, Type viewType, Func<Object, string> check, Func<IUIView> createView = null)
        {
            if (m_ViewTypes[(int)backend] != null)
            {
                throw new InvalidOperationException("Registration '" + Id + "' already declares a " + backend + " view (" + m_ViewTypes[(int)backend].Name + ").");
            }

            m_ViewTypes[(int)backend] = viewType;
            m_ViewChecks[(int)backend] = check;
            m_ViewCreators[(int)backend] = createView;
        }

        // Null when the backend's views need no delegate (uGUI) or no view was declared.
        internal Func<IUIView> GetViewCreator(UIBackendKind backend)
        {
            return m_ViewCreators[(int)backend];
        }

        internal bool TryGetViewCheck(UIBackendKind backend, out Type viewType, out Func<Object, string> check)
        {
            viewType = m_ViewTypes[(int)backend];
            check = m_ViewChecks[(int)backend];
            return viewType != null;
        }

        internal void Link(UIDefinition definition)
        {
            Definition = definition;
        }

        private static Type FindControllerViewType(Type controllerType)
        {
            for (Type current = controllerType; current != null; current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(UIController<,,>))
                {
                    return current.GetGenericArguments()[0];
                }
            }

            return null;
        }
    }

    public sealed class UIRegistration<TController, TData, TResult> : UIRegistration
        where TController : class, IUIController<TData, TResult>
    {
        private readonly Func<TController> m_Factory;

        internal UIRegistration(UIDefinitionId id, UICategory category, Func<TController> factory)
            : base(id, category, typeof(TController), typeof(TData), typeof(TResult))
        {
            m_Factory = factory;
        }

        // Called by the framework when a UI is shown (Phase 1 step 5), never during registration.
        internal TController CreateController()
        {
            return m_Factory();
        }
    }
}
