using System;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using HybridUI.Editor;
using HybridUI.Toolkit;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Toolkit backend parts in Edit Mode: baker, view factory, registration check, render root, fades, capabilities.
    public sealed class ToolkitBackendTests
    {
        private const string TempFolder = "Assets/HybridUITestTemp";
        private ToolkitTestRig m_Rig;

        [SetUp]
        public void CreateRig()
        {
            m_Rig = new ToolkitTestRig();
        }

        [TearDown]
        public void DestroyRig()
        {
            m_Rig.Dispose();
            if (AssetDatabase.IsValidFolder(TempFolder))
            {
                AssetDatabase.DeleteAsset(TempFolder);
            }
        }

        [Test]
        public void Baker_CreatesOneDocumentPerLayerSortedByTheLayerOrder()
        {
            UIDocument screen = m_Rig.Layer("screen");
            UIDocument dialog = m_Rig.Layer("dialog");

            Assert.That(screen.panelSettings.sortingOrder, Is.EqualTo(0f));
            Assert.That(dialog.panelSettings.sortingOrder, Is.EqualTo(100f));
            Assert.That(screen.panelSettings, Is.Not.SameAs(dialog.panelSettings), "one PanelSettings (panel) per layer");
            Assert.That(new SerializedObject(m_Rig.BackendRoot).FindProperty("m_Layers").arraySize, Is.EqualTo(2));
        }

        [Test]
        public void Baker_BakingAgain_AddsNothing()
        {
            int children = m_Rig.BackendRoot.transform.childCount;

            ToolkitBackendRoot again = ToolkitBackendBaker.Bake(m_Rig.Root, layer => m_Rig.Layer(layer.Id.Value).panelSettings, false);

            Assert.That(again, Is.SameAs(m_Rig.BackendRoot));
            Assert.That(m_Rig.BackendRoot.transform.childCount, Is.EqualTo(children));
        }

        [Test]
        public void Baker_LayerAsset_IsCopiedFromTheTemplateOnceThenKept()
        {
            AssetDatabase.CreateFolder("Assets", "HybridUITestTemp");
            PanelSettings template = ScriptableObject.CreateInstance<PanelSettings>();
            template.themeStyleSheet = m_Rig.Theme;
            AssetDatabase.CreateAsset(template, TempFolder + "/Template.asset");
            LayerDefinition layer = new LayerDefinition("dialog", 100);

            PanelSettings first = ToolkitBackendBaker.GetOrCreateLayerAsset(template, layer);
            first.scale = 2f;
            PanelSettings second = ToolkitBackendBaker.GetOrCreateLayerAsset(template, layer);

            Assert.That(AssetDatabase.GetAssetPath(first), Is.EqualTo(TempFolder + "/Template Layers/dialog.asset"));
            Assert.That(first.themeStyleSheet, Is.SameAs(m_Rig.Theme));
            Assert.That(second, Is.SameAs(first));
            Assert.That(second.scale, Is.EqualTo(2f), "an existing layer asset keeps its own edits");
        }

        [Test]
        public void Factory_ClonesTheUxmlOncePerViewAndReusesThePooledView()
        {
            UIDefinition definition = m_Rig.Definition("toolkit.dialog", UICategory.Dialog);
            ToolkitViewFactory factory = m_Rig.Backend.ToolkitViews;

            TestToolkitView view = Lease(definition);
            factory.Return(definition, view, true);
            TestToolkitView again = Lease(definition);

            Assert.That(again, Is.SameAs(view));
            Assert.That(factory.InstantiatedCount, Is.EqualTo(1));
            Assert.That(view.CreatedCount, Is.EqualTo(1), "OnCreated once per view");
            Assert.That(view.Button, Is.Not.Null);
            Assert.That(factory.PooledCount, Is.EqualTo(0));
        }

        [Test]
        public void Factory_ReturnWithoutReuse_AndReleasePooled_DestroyTheViews()
        {
            UIDefinition definition = m_Rig.Definition("toolkit.dialog", UICategory.Dialog);
            ToolkitViewFactory factory = m_Rig.Backend.ToolkitViews;
            TestToolkitView kept = Lease(definition);
            TestToolkitView dropped = Lease(definition);

            factory.Return(definition, kept, true);
            factory.Return(definition, dropped, true);
            factory.ReleasePooled();

            Assert.That(factory.DestroyedCount, Is.EqualTo(2), "CacheOne already held one, then the pool was released");
            Assert.That(factory.PooledCount, Is.EqualTo(0));
        }

        [Test]
        public void Factory_WithoutAViewDelegate_ThrowsNamingWithToolkitView()
        {
            UIDefinition definition = m_Rig.Definition("toolkit.dialog", UICategory.Dialog);

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => m_Rig.Backend.Views.LeaseAsync(definition, null, CancellationToken.None));

            Assert.That(error.Message, Does.Contain("WithToolkitView"));
        }

        [Test]
        public void Factory_AnAssetThatIsNotUxml_Throws()
        {
            UIDefinition definition = m_Rig.Assets.Definition("toolkit.text", UICategory.Dialog, UIBackendKind.Toolkit);

            Assert.Throws<InvalidOperationException>(() => m_Rig.Backend.Views.LeaseAsync(definition, () => new TestToolkitView(), CancellationToken.None));
        }

        [Test]
        public void Catalog_WithToolkitView_ReportsAnAssetThatIsNotUxml()
        {
            UIDefinition definition = m_Rig.Assets.Definition("toolkit.text", UICategory.Dialog, UIBackendKind.Toolkit);
            UICatalog catalog = new UICatalog(m_Rig.Assets.Registry(definition));
            catalog.Dialog<ToolkitCounterController, string, int>("toolkit.text", () => new ToolkitCounterController()).WithToolkitView(() => new TestToolkitView());

            UICatalogValidation validation = catalog.Validate();

            Assert.That(validation.IsValid, Is.False);
            Assert.That(validation.Problems[0].Kind, Is.EqualTo(UICatalogProblemKind.InvalidViewAsset));
            Assert.That(validation.Problems[0].Message, Does.Contain("VisualTreeAsset"));
        }

        [Test]
        public void RenderRoot_HideAndBlock_UseDisplayAndATopBlocker()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitRenderRoot root = view.RenderRoot;

            root.SetVisible(false);
            root.SetInteractable(false);

            Assert.That(root.Tree.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(root.Blocker.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(root.Tree.IndexOf(root.Blocker), Is.EqualTo(root.Tree.childCount - 1), "blocker on top");
            Assert.That(root.Tree.pickingMode, Is.EqualTo(PickingMode.Ignore));

            root.SetVisible(true);
            root.SetInteractable(true);

            Assert.That(root.Tree.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(root.Blocker.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void Fade_AdvancesOpacityWithUnscaledTimeThenCompletes()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);

            Task play = fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Show, CancellationToken.None);
            fades.Advance(0.1f);

            Assert.That(play.IsCompleted, Is.False);
            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0.5f).Within(0.001f));
            fades.Advance(0.1f);
            Assert.That(play.IsCompleted, Is.True);
            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(1f));
            Assert.That(fades.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void Fade_SnappedMidway_JumpsToTheEnd()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);
            using (CancellationTokenSource snap = new CancellationTokenSource())
            {
                Task play = fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Hide, snap.Token);
                fades.Advance(0.05f);

                snap.Cancel();

                Assert.That(play.IsCompleted, Is.True);
                Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0f));
                Assert.That(fades.ActiveCount, Is.EqualTo(0));
            }
        }

        [Test]
        public void Opacity_FreshDetachedViewWithoutInlineValue_HideStartsOpaque()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);
            Assert.That(view.Tree.style.opacity.keyword, Is.Not.EqualTo(StyleKeyword.Undefined), "no inline value yet");

            Assert.That(ToolkitFadeTransitionPlayer.CurrentOpacity(view.Tree), Is.EqualTo(1f));
            fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Hide, CancellationToken.None);
            fades.Advance(0.1f);

            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void Opacity_PreviouslyShownView_HideStartsFromTheShownValue()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);
            fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Show, CancellationToken.None);
            fades.Advance(0.2f);

            fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Hide, CancellationToken.None);
            fades.Advance(0.05f);

            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0.75f).Within(0.001f));
        }

        [Test]
        public void Opacity_PreviouslyHiddenView_ShowStartsFromZero()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);
            fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Hide, CancellationToken.None);
            fades.Advance(0.2f);
            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0f));

            Task show = fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Show, CancellationToken.None);
            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0f));
            fades.Advance(0.05f);
            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0.25f).Within(0.001f));
            fades.Advance(0.15f);

            Assert.That(show.IsCompleted, Is.True);
            Assert.That(view.Tree.style.opacity.value, Is.EqualTo(1f));
        }

        [Test]
        public void Opacity_ShowSnappedHalfway_EndsOpaque()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);
            using (CancellationTokenSource snap = new CancellationTokenSource())
            {
                fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Show, snap.Token);
                fades.Advance(0.1f);
                snap.Cancel();
            }

            Assert.That(ToolkitFadeTransitionPlayer.CurrentOpacity(view.Tree), Is.EqualTo(1f), "a snapped show ends opaque");
        }

        [Test]
        public void BackendAdvance_DrivesFadesWithUnscaledTime()
        {
            TestToolkitView view = Lease(m_Rig.Definition("toolkit.dialog", UICategory.Dialog));
            Task play = m_Rig.Backend.Transitions.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Show, CancellationToken.None);

            m_Rig.Backend.Advance(new UITime(0f, 0.2f));

            Assert.That(play.IsCompleted, Is.True);
        }

        [Test]
        public void Capabilities_MatchTheSpikeEvidence()
        {
            RenderCapabilities capabilities = m_Rig.Backend.Capabilities;

            Assert.That(capabilities.Get(RenderCapability.Hide), Is.EqualTo(CapabilitySupport.Supported));
            Assert.That(capabilities.Get(RenderCapability.BlockInput), Is.EqualTo(CapabilitySupport.Supported));
            Assert.That(capabilities.Get(RenderCapability.PreserveLayoutWhenHidden), Is.EqualTo(CapabilitySupport.Unsupported));
            Assert.That(capabilities.Get(RenderCapability.SuspendRendering), Is.EqualTo(CapabilitySupport.Unmeasured));
            Assert.That(capabilities.Get(RenderCapability.PreserveStateWhenSuspended), Is.EqualTo(CapabilitySupport.Unmeasured));
        }

        private TestToolkitView Lease(UIDefinition definition)
        {
            return (TestToolkitView)m_Rig.Backend.Views.LeaseAsync(definition, () => new TestToolkitView(), CancellationToken.None).Result;
        }
    }
}
