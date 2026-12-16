using System;
using System.Threading.Tasks;
using HybridUI.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HybridUI.Tests
{
    public sealed class HybridUIRootTests
    {
        private TestAssetScope m_Assets;
        private GameObject m_GameObject;
        private HybridUIRoot m_Root;

        [SetUp]
        public void CreateRoot()
        {
            m_Assets = new TestAssetScope();
            m_GameObject = new GameObject("HybridUIRoot test");
            m_Root = m_GameObject.AddComponent<HybridUIRoot>();
        }

        [TearDown]
        public void DestroyRoot()
        {
            // OnDestroy does not run in Edit Mode, so shut down explicitly.
            m_Root.ShutdownAsync();
            UnityEngine.Object.DestroyImmediate(m_GameObject);
            m_Assets.Dispose();
        }

        [Test]
        public void UI_BeforeInitialize_Throws()
        {
            Assert.That(m_Root.IsInitialized, Is.False);
            Assert.Throws<InvalidOperationException>(() =>
            {
                IHybridUI unused = m_Root.UI;
            });
        }

        [Test]
        public void Initialize_WithoutARegistry_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => m_Root.Initialize(Register, Backends()));
        }

        [Test]
        public void Initialize_WithAnInvalidCatalog_ThrowsListingTheProblem()
        {
            AssignAssets(m_Assets.Definition("test.parent", UICategory.Dialog, UIBackendKind.UGUI),
                m_Assets.Definition("test.orphan", UICategory.Dialog, UIBackendKind.UGUI));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => m_Root.Initialize(Register, Backends()));

            Assert.That(error.Message, Does.Contain("test.orphan"));
            Assert.That(m_Root.IsInitialized, Is.False);
        }

        [Test]
        public void Initialize_WithValidAssets_ReturnsTheUIOnce()
        {
            AssignAssets(m_Assets.Definition("test.parent", UICategory.Dialog, UIBackendKind.UGUI));

            IHybridUI ui = m_Root.Initialize(Register, Backends());

            Assert.That(ui, Is.Not.Null);
            Assert.That(m_Root.UI, Is.SameAs(ui));
            Assert.Throws<InvalidOperationException>(() => m_Root.Initialize(Register, Backends()));
        }

        [Test]
        public void Shutdown_ClosesOpenUI()
        {
            AssignAssets(m_Assets.Definition("test.parent", UICategory.Dialog, UIBackendKind.UGUI));
            IHybridUI ui = m_Root.Initialize(Register, Backends());
            UIHandle<int> handle = ui.Open<ParentDialog, string, int>("x");

            Task shutdown = m_Root.ShutdownAsync();

            Assert.That(shutdown.Status, Is.EqualTo(TaskStatus.RanToCompletion));
            Assert.That(m_Root.ShutdownAsync(), Is.SameAs(shutdown));
            Assert.That(handle.Result.IsCompleted, Is.True);
            Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Root.IsInitialized, Is.False);
        }

        [Test]
        public void AdvanceFrame_TicksControllersThenAdvancesBackends()
        {
            AssignAssets(m_Assets.Definition("test.parent", UICategory.Dialog, UIBackendKind.UGUI));
            System.Collections.Generic.List<string> order = new System.Collections.Generic.List<string>();
            TickingController controller = new TickingController(new System.Collections.Generic.List<string>());
            controller.OnTick = () => order.Add("tick");
            FakeBackend backend = NewFakeBackend();
            backend.OnAdvance = () => order.Add("advance");
            IHybridUI ui = m_Root.Initialize(catalog => catalog.Dialog<TickingController, string, int>("test.parent", () => controller), new IUIBackend[] { backend });
            ui.Open<TickingController, string, int>("x");

            m_Root.AdvanceFrame(new UITime(0f, 0.25f));

            Assert.That(order, Is.EqualTo(new[] { "tick", "advance" }));
            Assert.That(backend.LastUnscaledDeltaTime, Is.EqualTo(0.25f));
        }

        [Test]
        public void AdvanceFrame_BeforeInitializeAndAfterShutdown_DoesNothing()
        {
            AssignAssets(m_Assets.Definition("test.parent", UICategory.Dialog, UIBackendKind.UGUI));
            FakeBackend backend = NewFakeBackend();
            m_Root.AdvanceFrame(new UITime(0.1f, 0.1f));
            m_Root.Initialize(Register, new IUIBackend[] { backend });
            m_Root.AdvanceFrame(new UITime(0.1f, 0.1f));

            m_Root.ShutdownAsync();
            m_Root.AdvanceFrame(new UITime(0.1f, 0.1f));

            Assert.That(backend.AdvanceCount, Is.EqualTo(1));
        }

        [Test]
        public void ShutdownAsync_BeforeInitialize_CompletesAtOnce()
        {
            Assert.That(m_Root.ShutdownAsync().Status, Is.EqualTo(TaskStatus.RanToCompletion));
        }

        private static FakeBackend NewFakeBackend()
        {
            System.Collections.Generic.List<string> log = new System.Collections.Generic.List<string>();
            return new FakeBackend(new FakeViewFactory(log), new FakeTransitionPlayer(log), new FakeLayerHost(log));
        }

        private static void Register(UICatalog catalog)
        {
            catalog.Dialog<ParentDialog, string, int>("test.parent", () => new ParentDialog(new System.Collections.Generic.List<string>()));
        }

        private static IUIBackend[] Backends()
        {
            System.Collections.Generic.List<string> log = new System.Collections.Generic.List<string>();
            return new IUIBackend[] { new FakeBackend(new FakeViewFactory(log), new FakeTransitionPlayer(log), new FakeLayerHost(log)) };
        }

        private void AssignAssets(params UIDefinition[] definitions)
        {
            UIRegistry registry = m_Assets.Registry(definitions);
            HybridUISettings settings = m_Assets.Settings();
            UIProfile profile = m_Assets.Profile();
            TestAssetScope.Edit(m_Root, serialized =>
            {
                serialized.FindProperty("m_Registry").objectReferenceValue = registry;
                serialized.FindProperty("m_Settings").objectReferenceValue = settings;
                serialized.FindProperty("m_Profile").objectReferenceValue = profile;
            });
        }
    }
}
