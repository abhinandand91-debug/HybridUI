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
        }

        public UIDefinitionId Id { get; }

        public UICategory Category { get; }

        public Type ControllerType { get; }

        public Type DataType { get; }

        public Type ResultType { get; }

        // Null until the catalog has been validated successfully.
        public UIDefinition Definition { get; private set; }

        // Per backend: the view type declared by WithUGUIView/WithToolkitView and a check of the definition's
        // asset for it, returning a problem description or null. Called only by Validate.
        private readonly Type[] m_ViewTypes = new Type[2];
        private readonly Func<Object, string>[] m_ViewChecks = new Func<Object, string>[2];

        internal void AddViewCheck(UIBackendKind backend, Type viewType, Func<Object, string> check)
        {
            if (m_ViewTypes[(int)backend] != null)
            {
                throw new InvalidOperationException("Registration '" + Id + "' already declares a " + backend + " view (" + m_ViewTypes[(int)backend].Name + ").");
            }

            m_ViewTypes[(int)backend] = viewType;
            m_ViewChecks[(int)backend] = check;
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
