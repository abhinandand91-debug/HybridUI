using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    // ADR-0005 verification: roots live with views, attachment with the layer host, groups only reference roots.
    public sealed class RenderOwnershipTests : LifecycleTestBase
    {
        [Test]
        public void Roots_AreShownBeforeOnShowingAndInteractableOnlyWhileVisible()
        {
            RecordingController controller = NewController();
            bool visibleAtShowing = false;
            bool interactableAtShowing = true;
            bool interactableAtVisible = false;
            controller.OnHook = hook =>
            {
                if (hook == "OnShowing")
                {
                    visibleAtShowing = controller.CurrentView.Root.Visible;
                    interactableAtShowing = controller.CurrentView.Root.Interactable;
                }

                if (hook == "OnVisible")
                {
                    interactableAtVisible = controller.CurrentView.Root.Interactable;
                }
            };

            Show(controller);
            FakeView view = controller.CurrentView;
            Assert.That(m_LayerHost.IsAttached(view), Is.True);
            controller.DismissNow();

            Assert.That(visibleAtShowing, Is.True);
            Assert.That(interactableAtShowing, Is.False);
            Assert.That(interactableAtVisible, Is.True);
            Assert.That(view.Root.Visible, Is.False);
            Assert.That(view.Root.Interactable, Is.False);
            Assert.That(m_LayerHost.IsAttached(view), Is.False);
        }

        [Test]
        public void ReleasingOneInstance_LeavesAnothersRootsAttachmentAndGroupsUnchanged()
        {
            RenderGroup group = m_Groups.GetOrCreate("hud");
            RecordingController first = NewController();
            RecordingController second = NewController();
            Show(first);
            Show(second);
            group.Add(first.CurrentView.Root);
            group.Add(second.CurrentView.Root);
            FakeView secondView = second.CurrentView;
            int secondChanges = secondView.Root.Changes;

            first.DismissNow();

            Assert.That(group.Count, Is.EqualTo(1));
            Assert.That(group.Contains(secondView.Root), Is.True);
            Assert.That(m_LayerHost.IsAttached(secondView), Is.True);
            Assert.That(secondView.Root.Changes, Is.EqualTo(secondChanges));
            Assert.That(secondView.Root.Visible, Is.True);
        }

        [Test]
        public void NoPath_TouchesTheSharedLayerRoot()
        {
            RecordingController controller = NewController();
            Show(controller, default, PoolingPolicy.CacheOne);
            controller.DismissNow();
            Show(NewController(), default, PoolingPolicy.Destroy).Dismiss();

            Assert.That(m_LayerHost.SharedRoot.Changes, Is.EqualTo(0));
        }

        [Test]
        public void PooledView_IsDetachedAndInNoGroup()
        {
            RenderGroup group = m_Groups.GetOrCreate("hud");
            RecordingController controller = NewController();
            controller.OnHook = hook =>
            {
                if (hook == "OnBound")
                {
                    group.Add(controller.CurrentView.Root);
                }
            };
            Show(controller, default, PoolingPolicy.CacheOne);
            FakeView view = controller.CurrentView;

            controller.DismissNow();

            Assert.That(m_Views.IsPooled(view), Is.True);
            Assert.That(m_LayerHost.IsAttached(view), Is.False);
            Assert.That(group.Contains(view.Root), Is.False);
        }

        [Test]
        public void HybridGroup_DropsOnlyTheReleasedBackendsRoots()
        {
            RenderGroup group = m_Groups.GetOrCreate("mixed");
            FakeRenderRoot uguiRoot = new FakeRenderRoot(RootOwnership.ViewOwned, UIBackendKind.UGUI);
            FakeRenderRoot toolkitRoot = new FakeRenderRoot(RootOwnership.ViewOwned, UIBackendKind.Toolkit);
            group.Add(uguiRoot);
            group.Add(toolkitRoot);

            m_Groups.RemoveRoots(new IRenderRoot[] { uguiRoot });

            Assert.That(group.Contains(uguiRoot), Is.False);
            Assert.That(group.Contains(toolkitRoot), Is.True);
            Assert.That(uguiRoot.Changes + toolkitRoot.Changes, Is.EqualTo(0), "groups never change a root");
        }

        [Test]
        public void RenderGroupSet_ReturnsTheSameGroupForAName()
        {
            Assert.That(m_Groups.GetOrCreate("hud"), Is.SameAs(m_Groups.GetOrCreate("hud")));
        }

        [Test]
        public void RenderGroup_IgnoresDuplicatesAndRejectsNull()
        {
            RenderGroup group = new RenderGroup("hud");
            FakeRenderRoot root = new FakeRenderRoot(RootOwnership.Shared);

            group.Add(root);
            group.Add(root);

            Assert.That(group.Count, Is.EqualTo(1));
            Assert.Throws<System.ArgumentNullException>(() => group.Add(null));
        }
    }
}
