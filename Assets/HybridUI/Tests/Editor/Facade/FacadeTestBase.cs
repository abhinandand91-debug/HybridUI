using System.Collections.Generic;
using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    // A HybridUIService over the fake uGUI backend with three registered UIs: test.home (screen),
    // test.parent and test.child (dialogs). Every controller the factories create is kept in m_Created.
    public abstract class FacadeTestBase : LifecycleTestBase
    {
        private protected HybridUIService m_Service;
        private protected IHybridUI m_UI;
        private protected List<RecordingController> m_Created;

        [SetUp]
        public void CreateService()
        {
            m_Created = new List<RecordingController>();
            UICatalog catalog = new UICatalog(m_TestAssets.Registry(
                m_TestAssets.Definition("test.home", UICategory.Screen, UIBackendKind.UGUI),
                m_TestAssets.Definition("test.parent", UICategory.Dialog, UIBackendKind.UGUI),
                m_TestAssets.Definition("test.child", UICategory.Dialog, UIBackendKind.UGUI)));
            catalog.Screen<HomeScreen, string, int>("test.home", CreateHome);
            catalog.Dialog<ParentDialog, string, int>("test.parent", CreateParent);
            catalog.Dialog<ChildDialog, string, int>("test.child", CreateChild);
            UICatalogValidation validation = catalog.Validate();
            Assert.That(validation.IsValid, Is.True, validation.ToString());

            InstalledBackend[] installed = { new InstalledBackend(UIBackendKind.UGUI, m_Backend.Capabilities) };
            PresentationConfiguration configuration = new PresentationConfiguration(m_TestAssets.Settings(), m_TestAssets.Profile(), installed);
            IUIBackend[] backends = { m_Backend };
            m_Service = new HybridUIService(catalog, new PresentationResolver(configuration), backends, m_Ticks, m_Groups);
            m_UI = m_Service.UI;
        }

        private protected RecordingController Last
        {
            get
            {
                return m_Created[m_Created.Count - 1];
            }
        }

        private protected UIHandle<int> OpenParent(ShowOptions options = default)
        {
            return m_UI.Open<ParentDialog, string, int>("parent", options);
        }

        private HomeScreen CreateHome()
        {
            return Track(new HomeScreen(m_Log));
        }

        private ParentDialog CreateParent()
        {
            return Track(new ParentDialog(m_Log));
        }

        private ChildDialog CreateChild()
        {
            return Track(new ChildDialog(m_Log));
        }

        private TController Track<TController>(TController controller)
            where TController : RecordingController
        {
            m_Created.Add(controller);
            return controller;
        }
    }
}
