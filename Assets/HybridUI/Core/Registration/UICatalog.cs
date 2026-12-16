using System;
using System.Collections.Generic;

namespace HybridUI.Core
{
    // Code registration of every UI the game can show (ADR-0002).
    // Runtime identity: the exact controller System.Type (dictionary key, reference equality).
    // Serialized identity: the UIDefinitionId stored in the UIDefinition asset and passed to Screen/Dialog.
    // Validate links the two once at startup; lookups never compare type names or use reflection.
    public sealed class UICatalog
    {
        private readonly UIRegistry m_Registry;
        private readonly List<UIRegistration> m_Registrations = new List<UIRegistration>();
        private readonly Dictionary<Type, UIRegistration> m_ByType = new Dictionary<Type, UIRegistration>();
        private readonly Dictionary<UIDefinitionId, UIRegistration> m_ById = new Dictionary<UIDefinitionId, UIRegistration>();
        private bool m_IsValidated;

        public UICatalog(UIRegistry registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            m_Registry = registry;
        }

        public bool IsValidated
        {
            get
            {
                return m_IsValidated;
            }
        }

        public UIRegistration<TController, TData, TResult> Screen<TController, TData, TResult>(string id, Func<TController> factory)
            where TController : class, IUIController<TData, TResult>
        {
            return Add<TController, TData, TResult>(id, UICategory.Screen, factory);
        }

        public UIRegistration<TController, TData, TResult> Dialog<TController, TData, TResult>(string id, Func<TController> factory)
            where TController : class, IUIController<TData, TResult>
        {
            return Add<TController, TData, TResult>(id, UICategory.Dialog, factory);
        }

        // Checks the registry and all registrations, reporting every problem at once. On success the
        // lookups are built and the catalog accepts no more registrations; on failure nothing is built.
        public UICatalogValidation Validate()
        {
            if (m_IsValidated)
            {
                throw new InvalidOperationException("The HybridUI catalog has already been validated.");
            }

            List<UICatalogProblem> problems = new List<UICatalogProblem>();
            Dictionary<UIDefinitionId, UIDefinition> definitions = CollectDefinitions(problems);
            HashSet<UIDefinitionId> registeredIds = CheckRegistrations(definitions, problems);
            ReportUnregisteredDefinitions(definitions, registeredIds, problems);

            if (problems.Count == 0)
            {
                BuildLookups(definitions);
            }

            return new UICatalogValidation(problems);
        }

        public bool TryGetRegistration(Type controllerType, out UIRegistration registration)
        {
            EnsureValidated();
            return m_ByType.TryGetValue(controllerType, out registration);
        }

        public bool TryGetRegistration(UIDefinitionId id, out UIRegistration registration)
        {
            EnsureValidated();
            return m_ById.TryGetValue(id, out registration);
        }

        private UIRegistration<TController, TData, TResult> Add<TController, TData, TResult>(string id, UICategory category, Func<TController> factory)
            where TController : class, IUIController<TData, TResult>
        {
            if (m_IsValidated)
            {
                throw new InvalidOperationException("Cannot register " + typeof(TController).FullName + " after the catalog was validated.");
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            UIRegistration<TController, TData, TResult> registration =
                new UIRegistration<TController, TData, TResult>(new UIDefinitionId(id), category, factory);
            m_Registrations.Add(registration);
            return registration;
        }

        private Dictionary<UIDefinitionId, UIDefinition> CollectDefinitions(List<UICatalogProblem> problems)
        {
            Dictionary<UIDefinitionId, UIDefinition> definitions = new Dictionary<UIDefinitionId, UIDefinition>();
            IReadOnlyList<UIDefinition> entries = m_Registry.Definitions;
            for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
            {
                UIDefinition definition = entries[entryIndex];
                if (definition == null)
                {
                    Report(problems, UICatalogProblemKind.MissingDefinitionEntry, "Registry '" + m_Registry.name + "' has an empty entry at index " + entryIndex + ".");
                    continue;
                }

                CheckDefinition(definition, problems);
                if (!definition.Id.IsValid)
                {
                    continue;
                }

                if (definitions.ContainsKey(definition.Id))
                {
                    Report(problems, UICatalogProblemKind.DuplicateDefinitionId, "Definitions '" + definitions[definition.Id].name + "' and '" + definition.name + "' both use id '" + definition.Id + "'.");
                    continue;
                }

                definitions.Add(definition.Id, definition);
            }

            return definitions;
        }

        private static void CheckDefinition(UIDefinition definition, List<UICatalogProblem> problems)
        {
            if (!definition.Id.IsValid)
            {
                Report(problems, UICatalogProblemKind.InvalidId, "Definition '" + definition.name + "' has invalid id '" + definition.Id + "' (use lower-case letters, digits, '.', '-', '_').");
            }

            if (!IsSupported(definition.Category))
            {
                Report(problems, UICatalogProblemKind.UnsupportedCategory, "Definition '" + definition.Id + "' uses category " + definition.Category + ", " + SupportNote(definition.Category) + ".");
            }

            CheckViews(definition, problems);
        }

        private static void CheckViews(UIDefinition definition, List<UICatalogProblem> problems)
        {
            if (definition.Views.Count == 0)
            {
                Report(problems, UICatalogProblemKind.MissingViews, "Definition '" + definition.Id + "' has no view for any backend.");
                return;
            }

            HashSet<UIBackendKind> backends = new HashSet<UIBackendKind>();
            foreach (UIViewAsset view in definition.Views)
            {
                if (view.Asset == null)
                {
                    Report(problems, UICatalogProblemKind.MissingViewAsset, "Definition '" + definition.Id + "' has no asset for its " + view.Backend + " view.");
                }

                if (!backends.Add(view.Backend))
                {
                    Report(problems, UICatalogProblemKind.DuplicateViewBackend, "Definition '" + definition.Id + "' lists more than one " + view.Backend + " view.");
                }
            }
        }

        private HashSet<UIDefinitionId> CheckRegistrations(Dictionary<UIDefinitionId, UIDefinition> definitions, List<UICatalogProblem> problems)
        {
            Dictionary<Type, UIRegistration> seenTypes = new Dictionary<Type, UIRegistration>();
            Dictionary<UIDefinitionId, UIRegistration> seenIds = new Dictionary<UIDefinitionId, UIRegistration>();
            foreach (UIRegistration registration in m_Registrations)
            {
                if (seenTypes.TryGetValue(registration.ControllerType, out UIRegistration firstForType))
                {
                    Report(problems, UICatalogProblemKind.DuplicateControllerType, "Controller " + Describe(registration) + " is registered twice (ids '" + firstForType.Id + "' and '" + registration.Id + "').");
                    continue;
                }

                seenTypes.Add(registration.ControllerType, registration);
                if (!registration.Id.IsValid)
                {
                    Report(problems, UICatalogProblemKind.InvalidId, "Controller " + Describe(registration) + " is registered with invalid id '" + registration.Id + "'.");
                    continue;
                }

                if (seenIds.TryGetValue(registration.Id, out UIRegistration firstForId))
                {
                    Report(problems, UICatalogProblemKind.DuplicateRegistrationId, "Id '" + registration.Id + "' is registered for both " + Describe(firstForId) + " and " + Describe(registration) + ".");
                    continue;
                }

                seenIds.Add(registration.Id, registration);
                CheckAgainstDefinition(registration, definitions, problems);
            }

            return new HashSet<UIDefinitionId>(seenIds.Keys);
        }

        private static void CheckAgainstDefinition(UIRegistration registration, Dictionary<UIDefinitionId, UIDefinition> definitions, List<UICatalogProblem> problems)
        {
            if (!definitions.TryGetValue(registration.Id, out UIDefinition definition))
            {
                Report(problems, UICatalogProblemKind.MissingDefinition, "Controller " + Describe(registration) + " is registered with id '" + registration.Id + "', but the registry has no definition with that id.");
                return;
            }

            if (definition.Category != registration.Category)
            {
                Report(problems, UICatalogProblemKind.CategoryMismatch, "Controller " + Describe(registration) + " is registered as " + registration.Category + ", but definition '" + registration.Id + "' is a " + definition.Category + ".");
            }

            CheckRegisteredView(registration, definition, UIBackendKind.UGUI, problems);
            CheckRegisteredView(registration, definition, UIBackendKind.Toolkit, problems);
            CheckToolkitViewDeclared(registration, definition, problems);
        }

        // Toolkit views are made by the delegate given to WithToolkitView, so a Toolkit asset without one could be
        // chosen by the resolver and then fail on every show.
        private static void CheckToolkitViewDeclared(UIRegistration registration, UIDefinition definition, List<UICatalogProblem> problems)
        {
            if (definition.TryGetView(UIBackendKind.Toolkit, out _) && !registration.TryGetViewCheck(UIBackendKind.Toolkit, out _, out _))
            {
                Report(problems, UICatalogProblemKind.UndeclaredToolkitView, "Definition '" + definition.Id + "' has a Toolkit view asset, but controller " + Describe(registration) + " declares no Toolkit view; add .WithToolkitView(() => new MyView()) or remove the asset.");
            }
        }

        // A declared view needs an asset for that backend in the definition, and the backend's check must accept it.
        private static void CheckRegisteredView(UIRegistration registration, UIDefinition definition, UIBackendKind backend, List<UICatalogProblem> problems)
        {
            if (!registration.TryGetViewCheck(backend, out Type viewType, out Func<UnityEngine.Object, string> check))
            {
                return;
            }

            Type expected = registration.ControllerViewType;
            if (expected != null && !expected.IsAssignableFrom(viewType))
            {
                Report(problems, UICatalogProblemKind.ViewTypeMismatch, "Controller " + Describe(registration) + " expects a view of type " + expected.Name + ", but its " + backend + " view " + viewType.Name + " does not implement it.");
            }

            if (!definition.TryGetView(backend, out UnityEngine.Object asset))
            {
                Report(problems, UICatalogProblemKind.RegisteredViewMissing, "Controller " + Describe(registration) + " declares a " + backend + " view (" + viewType.Name + "), but definition '" + definition.Id + "' has no " + backend + " view asset.");
                return;
            }

            string problem = check(asset);
            if (problem != null)
            {
                Report(problems, UICatalogProblemKind.InvalidViewAsset, "Definition '" + definition.Id + "' " + backend + " view asset '" + asset.name + "' " + problem + ".");
            }
        }

        private static void ReportUnregisteredDefinitions(Dictionary<UIDefinitionId, UIDefinition> definitions, HashSet<UIDefinitionId> registeredIds, List<UICatalogProblem> problems)
        {
            foreach (KeyValuePair<UIDefinitionId, UIDefinition> entry in definitions)
            {
                if (!registeredIds.Contains(entry.Key))
                {
                    Report(problems, UICatalogProblemKind.UnregisteredDefinition, "Definition '" + entry.Key + "' has no code registration.");
                }
            }
        }

        private void BuildLookups(Dictionary<UIDefinitionId, UIDefinition> definitions)
        {
            foreach (UIRegistration registration in m_Registrations)
            {
                registration.Link(definitions[registration.Id]);
                m_ByType.Add(registration.ControllerType, registration);
                m_ById.Add(registration.Id, registration);
            }

            m_IsValidated = true;
        }

        private void EnsureValidated()
        {
            if (!m_IsValidated)
            {
                throw new InvalidOperationException("The HybridUI catalog must be validated successfully before lookups.");
            }
        }

        private static bool IsSupported(UICategory category)
        {
            return category == UICategory.Screen || category == UICategory.Dialog;
        }

        private static string SupportNote(UICategory category)
        {
            switch (category)
            {
                case UICategory.Hud:
                case UICategory.Popup:
                case UICategory.Alert:
                case UICategory.Notification:
                    return "which is supported from Phase 2";
                default:
                    return "which is not supported yet (Phase 1 supports Screen and Dialog)";
            }
        }

        // Built only when reporting a problem.
        private static string Describe(UIRegistration registration)
        {
            return registration.ControllerType.AssemblyQualifiedName;
        }

        private static void Report(List<UICatalogProblem> problems, UICatalogProblemKind kind, string message)
        {
            problems.Add(new UICatalogProblem(kind, message));
        }
    }
}
