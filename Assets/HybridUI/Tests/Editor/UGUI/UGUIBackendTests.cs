using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using HybridUI.Editor;
using HybridUI.Tests.Fixtures;
using HybridUI.UGUI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // uGUI backend parts in Edit Mode: baker, layer host, view factory, fade player, registration checks.
    public sealed class UGUIBackendTests
    {
        private static readonly LayerId s_Dialog = new LayerId("dialog");
        private SynchronizationContext m_SavedContext;
        private UGUITestRig m_Rig;

        [SetUp]
        public void CreateRig()
        {
            m_SavedContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            m_Rig = new UGUITestRig();
        }

        [TearDown]
        public void DestroyRig()
        {
            m_Rig.Dispose();
            SynchronizationContext.SetSynchronizationContext(m_SavedContext);
        }

        [Test]
        public void Bake_CreatesOneOverlayCanvasPerLayerAndAnInactivePool()
        {
            Assert.That(m_Rig.Layer("screen").renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(m_Rig.Layer("screen").sortingOrder, Is.EqualTo(0));
            Assert.That(m_Rig.Layer("dialog").sortingOrder, Is.EqualTo(100));
            Assert.That(m_Rig.Pool.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void Bake_Again_ReusesWhatExists()
        {
            int children = m_Rig.BackendRoot.transform.childCount;

            UGUIBackendRoot again = UGUIBackendBaker.Bake(m_Rig.Root, false);

            Assert.That(again, Is.SameAs(m_Rig.BackendRoot));
            Assert.That(m_Rig.BackendRoot.transform.childCount, Is.EqualTo(children));
        }

        [Test]
        public void Lease_InstantiatesIntoThePoolWithOneViewOwnedRoot()
        {
            TestUGUIView view = Lease(Dialog());

            Assert.That(view.transform.parent, Is.SameAs(m_Rig.Pool));
            Assert.That(view.gameObject.activeInHierarchy, Is.False);
            Assert.That(view.Roots.Count, Is.EqualTo(1));
            Assert.That(view.Roots[0].Ownership, Is.EqualTo(RootOwnership.ViewOwned));
        }

        [Test]
        public void Attach_ParentsStretchesSortsAndLeavesTheRootHidden()
        {
            UIDefinition definition = Dialog();
            TestUGUIView first = Lease(definition);
            TestUGUIView second = Lease(definition);

            m_Rig.Backend.LayerHost.Attach(first, s_Dialog, new RenderOrder(100));
            m_Rig.Backend.LayerHost.Attach(second, s_Dialog, new RenderOrder(100));

            Canvas canvas = first.GetComponent<Canvas>();
            RectTransform rect = (RectTransform)first.transform;
            Assert.That(first.transform.parent, Is.SameAs(m_Rig.Layer("dialog").transform));
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(canvas.overrideSorting, Is.True);
            Assert.That(canvas.sortingOrder, Is.EqualTo(100));
            Assert.That(second.GetComponent<Canvas>().sortingOrder, Is.EqualTo(101));
            Assert.That(canvas.enabled, Is.False);
            Assert.That(first.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        }

        [Test]
        public void Detach_MovesTheViewIntoTheInactivePool()
        {
            TestUGUIView view = Lease(Dialog());
            m_Rig.Backend.LayerHost.Attach(view, s_Dialog, new RenderOrder(100));

            m_Rig.Backend.LayerHost.Detach(view);

            Assert.That(view.transform.parent, Is.SameAs(m_Rig.Pool));
            Assert.That(view.gameObject.activeInHierarchy, Is.False);
        }

        [Test]
        public void Attach_ToAnUnbakedLayer_Throws()
        {
            TestUGUIView view = Lease(Dialog());

            Assert.Throws<InvalidOperationException>(() => m_Rig.Backend.LayerHost.Attach(view, new LayerId("hud"), new RenderOrder(0)));
        }

        [Test]
        public void Return_CacheOne_KeepsOneViewAndReusesIt()
        {
            UIDefinition definition = Dialog();
            TestUGUIView first = Lease(definition);
            TestUGUIView second = Lease(definition);

            m_Rig.Backend.Views.Return(definition, first, true);
            m_Rig.Backend.Views.Return(definition, second, true);

            Assert.That(m_Rig.Pool.childCount, Is.EqualTo(1));
            Assert.That(m_Rig.Backend.UGUIViews.IsPooled(first), Is.True);
            Assert.That(Lease(definition), Is.SameAs(first));
        }

        [Test]
        public void Return_WithoutReuse_DestroysTheView()
        {
            UIDefinition definition = Dialog();
            TestUGUIView view = Lease(definition);

            m_Rig.Backend.Views.Return(definition, view, false);

            Assert.That(view == null, Is.True);
        }

        [Test]
        public void Lease_PrefabWithoutAView_ThrowsAndLeavesNothing()
        {
            GameObject plain = new GameObject("Plain", typeof(RectTransform));
            plain.transform.SetParent(m_Rig.Templates, false);
            UIDefinition definition = m_Rig.Definition("ugui.plain", UICategory.Dialog, plain);

            Assert.Throws<InvalidOperationException>(() => m_Rig.Backend.Views.LeaseAsync(definition, null, CancellationToken.None));

            Assert.That(m_Rig.Pool.childCount, Is.EqualTo(0));
        }

        [Test]
        public void ReleasePooled_DestroysPooledViews()
        {
            UIDefinition definition = Dialog();
            TestUGUIView view = Lease(definition);
            m_Rig.Backend.Views.Return(definition, view, true);

            m_Rig.Backend.Views.ReleasePooled();

            Assert.That(view == null, Is.True);
            Assert.That(m_Rig.Backend.UGUIViews.PooledCount, Is.EqualTo(0));
        }

        [Test]
        public void Fade_None_SetsTheEndAlphaAtOnce()
        {
            TestUGUIView view = Lease(Dialog());

            Task play = m_Rig.Backend.Transitions.PlayAsync(view, TransitionId.None, UITransitionDirection.Hide, CancellationToken.None);

            Assert.That(play.IsCompleted, Is.True);
            Assert.That(view.GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f));
        }

        [Test]
        public void Fade_AdvancesWithUnscaledTimeThenCompletes()
        {
            TestUGUIView view = Lease(Dialog());
            CanvasGroup group = view.GetComponent<CanvasGroup>();
            UGUIFadeTransitionPlayer fades = new UGUIFadeTransitionPlayer(0.2f);

            Task play = fades.PlayAsync(view, UGUIFadeTransitionPlayer.Fade, UITransitionDirection.Show, CancellationToken.None);
            fades.Advance(0.1f);

            Assert.That(group.alpha, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(play.IsCompleted, Is.False);
            fades.Advance(0.1f);
            Assert.That(play.IsCompleted, Is.True);
            Assert.That(group.alpha, Is.EqualTo(1f));
            Assert.That(fades.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void BackendAdvance_DrivesFadesWithUnscaledTime()
        {
            TestUGUIView view = Lease(Dialog());
            Task play = m_Rig.Backend.Transitions.PlayAsync(view, UGUIFadeTransitionPlayer.Fade, UITransitionDirection.Show, CancellationToken.None);

            m_Rig.Backend.Advance(new UITime(0f, 0.2f));

            Assert.That(play.IsCompleted, Is.True);
            Assert.That(view.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
        }

        [Test]
        public void Fade_SnappedMidway_JumpsToTheEnd()
        {
            TestUGUIView view = Lease(Dialog());
            UGUIFadeTransitionPlayer fades = new UGUIFadeTransitionPlayer(0.2f);
            CancellationTokenSource snap = new CancellationTokenSource();
            Task play = fades.PlayAsync(view, UGUIFadeTransitionPlayer.Fade, UITransitionDirection.Show, snap.Token);
            fades.Advance(0.05f);

            snap.Cancel();

            Assert.That(play.IsCompleted, Is.True);
            Assert.That(view.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            Assert.That(fades.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void Fade_HideStartsFromTheCurrentAlpha()
        {
            TestUGUIView view = Lease(Dialog());
            CanvasGroup group = view.GetComponent<CanvasGroup>();
            group.alpha = 0.5f;
            UGUIFadeTransitionPlayer fades = new UGUIFadeTransitionPlayer(0.2f);

            fades.PlayAsync(view, UGUIFadeTransitionPlayer.Fade, UITransitionDirection.Hide, CancellationToken.None);
            fades.Advance(0.1f);

            Assert.That(group.alpha, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void Fade_UnknownTransition_Throws()
        {
            TestUGUIView view = Lease(Dialog());

            Assert.Throws<NotSupportedException>(() => m_Rig.Backend.Transitions.PlayAsync(view, new TransitionId("slide"), UITransitionDirection.Show, CancellationToken.None));
        }

        [Test]
        public void WithUGUIView_MatchingPrefab_Validates()
        {
            UICatalog catalog = Catalog(Dialog());
            catalog.Dialog<UGUICounterController, string, int>("ugui.counter", () => new UGUICounterController()).WithUGUIView<TestUGUIView>();

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.True, validation.ToString());
        }

        [Test]
        public void WithUGUIView_PrefabWithAnotherView_IsReported()
        {
            UICatalog catalog = Catalog(Dialog());
            catalog.Dialog<UGUICounterController, string, int>("ugui.counter", () => new UGUICounterController()).WithUGUIView<OtherUGUIView>();

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.InvalidViewAsset), Is.True, validation.ToString());
            Assert.That(validation.ToString(), Does.Contain(nameof(OtherUGUIView)));
        }

        [Test]
        public void WithUGUIView_DefinitionWithoutAUGUIView_IsReported()
        {
            UIDefinition toolkitOnly = m_Rig.Assets.Definition("ugui.counter", UICategory.Dialog, UIBackendKind.Toolkit);
            UICatalog catalog = Catalog(toolkitOnly);
            catalog.Dialog<UGUICounterController, string, int>("ugui.counter", () => new UGUICounterController()).WithUGUIView<TestUGUIView>();

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.Has(UICatalogProblemKind.RegisteredViewMissing), Is.True, validation.ToString());
        }

        [Test]
        public void WithUGUIView_Twice_Throws()
        {
            UICatalog catalog = Catalog(Dialog());
            UIRegistration registration = catalog.Dialog<UGUICounterController, string, int>("ugui.counter", () => new UGUICounterController()).WithUGUIView<TestUGUIView>();

            Assert.Throws<InvalidOperationException>(() => registration.WithUGUIView<OtherUGUIView>());
        }

        [Test]
        public void ViewDestroyedOutsideHybridUI_IsDetectedAtCloseAndSkipsUnbindDetachReturn()
        {
            UIDefinition definition = Dialog();
            UGUICounterController controller = new UGUICounterController();
            IHybridUI ui = m_Rig.Initialize(catalog => catalog.Dialog<UGUICounterController, string, int>("ugui.counter", () => controller).WithUGUIView<TestUGUIView>(), definition);
            UIHandle<int> handle = ui.Open<UGUICounterController, string, int>("x");
            Object.DestroyImmediate(controller.BoundView.gameObject);
            LogAssert.Expect(LogType.Warning, new Regex("view was destroyed outside HybridUI"));

            Assert.That(handle.Dismiss(), Is.True);

            Assert.That(handle.Result.IsCompleted, Is.True);
            Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(handle.Result.Result.CleanupErrors, Is.Null.Or.Empty);
        }

        private UIDefinition Dialog()
        {
            return m_Rig.Definition("ugui.counter", UICategory.Dialog, m_Rig.Template("Counter"));
        }

        private UICatalog Catalog(params UIDefinition[] definitions)
        {
            return new UICatalog(m_Rig.Assets.Registry(definitions));
        }

        private TestUGUIView Lease(UIDefinition definition)
        {
            return (TestUGUIView)m_Rig.Backend.Views.LeaseAsync(definition, null, CancellationToken.None).Result;
        }
    }
}
