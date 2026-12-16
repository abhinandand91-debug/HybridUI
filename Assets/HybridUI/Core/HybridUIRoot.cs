using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HybridUI.Core
{
    // Composition root (ADR-0007): owns the catalog, resolver, backends, tick dispatcher, render groups and scopes.
    // Game code calls Initialize once with its registrations and installed backends and keeps the IHybridUI it returns.
    // Its Update is the only HybridUI frame driver: controller ticks, then backend frame work such as transitions.
    [DisallowMultipleComponent]
    public sealed class HybridUIRoot : MonoBehaviour
    {
        [SerializeField] private UIRegistry m_Registry;
        [SerializeField] private HybridUISettings m_Settings;
        [SerializeField] private UIProfile m_Profile;

        private readonly UITickDispatcher m_Ticks = new UITickDispatcher();
        private readonly RenderGroupSet m_Groups = new RenderGroupSet();
        private HybridUIService m_Service;
        private Task m_Shutdown;

        public bool IsInitialized
        {
            get
            {
                return m_Service != null;
            }
        }

        public IHybridUI UI
        {
            get
            {
                if (m_Service == null)
                {
                    throw new InvalidOperationException("HybridUIRoot.Initialize has not been called.");
                }

                return m_Service.UI;
            }
        }

        public RenderGroupSet Groups
        {
            get
            {
                return m_Groups;
            }
        }

        //--------- Unity Methods ------
        private void Update()
        {
            AdvanceFrame(new UITime(Time.deltaTime, Time.unscaledDeltaTime));
        }

        // Best-effort fallback: nothing can await here, so a failed shutdown is logged. Prefer awaiting ShutdownAsync.
        private void OnDestroy()
        {
            UITasks.Forget(ShutdownAsync(), "HybridUIRoot shutdown");
        }
        //--------- Unity Methods ------

        // Registers every UI, validates the catalog and configuration (throwing with every problem listed) and
        // starts HybridUI with the given backends.
        public IHybridUI Initialize(Action<UICatalog> register, IReadOnlyList<IUIBackend> backends)
        {
            if (m_Service != null)
            {
                throw new InvalidOperationException("HybridUIRoot is already initialized.");
            }


            if (register == null || backends == null)
            {
                throw new ArgumentNullException(register == null ? nameof(register) : nameof(backends));
            }

            UICatalog catalog = BuildCatalog(register);
            PresentationConfiguration configuration = new PresentationConfiguration(m_Settings, m_Profile, Describe(backends));
            m_Service = new HybridUIService(catalog, new PresentationResolver(configuration), backends, m_Ticks, m_Groups);
            m_Shutdown = null;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            return m_Service.UI;
        }

        private UICatalog BuildCatalog(Action<UICatalog> register)
        {
            if (m_Registry == null)
            {
                throw new InvalidOperationException("HybridUIRoot has no UIRegistry assigned.");
            }

            UICatalog catalog = new UICatalog(m_Registry);
            register(catalog);
            UICatalogValidation validation = catalog.Validate();
            if (!validation.IsValid)
            {
                throw new InvalidOperationException(validation.ToString());
            }

            return catalog;
        }

        private static List<InstalledBackend> Describe(IReadOnlyList<IUIBackend> backends)
        {
            List<InstalledBackend> installed = new List<InstalledBackend>(backends.Count);
            foreach (IUIBackend backend in backends)
            {
                installed.Add(new InstalledBackend(backend.Kind, backend.Capabilities));
            }

            return installed;
        }

        private void OnSceneUnloaded(Scene scene)
        {
            m_Service.CloseScene(scene.handle);
        }

        // Closes every UI without transitions and destroys pooled views. Completes when all cleanup has finished;
        // faults (after finishing every step) if any step threw. Repeated calls return the same task until the next
        // Initialize. Before Initialize it completes at once.
        public Task ShutdownAsync()
        {
            if (m_Shutdown != null)
            {
                return m_Shutdown;
            }

            if (m_Service == null)
            {
                return Task.CompletedTask;
            }

            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            m_Shutdown = m_Service.ShutdownAsync();
            m_Service = null;
            return m_Shutdown;
        }

        // One HybridUI frame: controller ticks first, then backend frame work. Update calls it; EditMode tests too.
        internal void AdvanceFrame(in UITime time)
        {
            if (m_Service == null)
            {
                return;
            }

            m_Ticks.Tick(time);
            m_Service.AdvanceBackends(time);
        }
    }
}
