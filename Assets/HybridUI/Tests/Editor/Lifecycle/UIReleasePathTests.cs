using System.Text.RegularExpressions;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // ADR-0007 release steps added in step 5: detach, root hiding, lost views, and guarded hide/return.
    public sealed class UIReleasePathTests : LifecycleTestBase
    {
        [Test]
        public void Close_RunsTheFullOrderWithDetachBetweenUnbindAndReturn()
        {
            RecordingController controller = NewController();
            Show(controller);
            m_Log.Clear();

            controller.DismissNow();

            AssertLog(m_Log, "OnHiding", "Hide:played", "OnHidden", "OnUnbinding", "Unbind", "Detach", "Return:destroyed", "OnDestroyed");
        }

        [Test]
        public void ViewLost_SkipsUnbindDetachAndReturn()
        {
            RecordingController controller = NewController();
            UIInstance<string, int> instance = Create(() => controller);
            UIHandle<int> handle = instance.Start();
            m_Log.Clear();
            LogAssert.Expect(LogType.Warning, new Regex("view was destroyed outside HybridUI"));

            instance.OnViewLost();

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            AssertLog(m_Log, "OnHiding", "OnHidden", "OnUnbinding", "OnDestroyed");
            Assert.That(m_Views.Destroyed + m_Views.Kept, Is.EqualTo(0));
        }

        [Test]
        public void ViewLostTwice_IsIgnored()
        {
            UIInstance<string, int> instance = Create(() => NewController());
            UIHandle<int> handle = instance.Start();
            LogAssert.Expect(LogType.Warning, new Regex("view was destroyed outside HybridUI"));

            instance.OnViewLost();
            instance.OnViewLost();

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
        }

        [Test]
        public void HideTransitionThrows_KeepsTheOutcomeAndHidesTheRoots()
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);
            FakeView view = controller.CurrentView;
            m_Transitions.ThrowOnHide = true;
            ExpectCleanupLog("hide transition");

            controller.CompleteWith(3);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(view.Root.Visible, Is.False);
        }

        [Test]
        public void HideRootsThrows_StillReleasesEverything()
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);
            controller.CurrentView.Root.ThrowOnHide = true;
            ExpectCleanupLog("hide roots");

            controller.DismissNow();

            Assert.That(Finished(handle).CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(m_Log, Does.Contain("Detach"));
            Assert.That(m_Log, Does.Contain("OnDestroyed"));
        }

        [Test]
        public void DetachThrows_ViewIsNotPooledAndLeavesItsGroups()
        {
            RenderGroup group = m_Groups.GetOrCreate("hud");
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller, default, PoolingPolicy.CacheOne);
            group.Add(controller.CurrentView.Root);
            FakeView view = controller.CurrentView;
            m_LayerHost.ThrowOnDetach = true;
            ExpectCleanupLog("detach");

            controller.DismissNow();

            Assert.That(Finished(handle).CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(m_Log, Does.Contain("Return:destroyed"));
            Assert.That(group.Contains(view.Root), Is.False);
        }

        [Test]
        public void ReturnThrows_StillRaisesOnDestroyed()
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);
            m_Views.ThrowOnReturn = true;
            ExpectCleanupLog("return view");

            controller.CompleteWith(2);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Value, Is.EqualTo(2));
            Assert.That(result.CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(m_Log, Does.Contain("OnDestroyed"));
        }

        [Test]
        public void ContextUI_WithoutARoot_Throws()
        {
            RecordingController controller = NewController();
            Show(controller);

            Assert.Throws<System.InvalidOperationException>(() =>
            {
                IHybridUI unused = controller.CurrentContext.UI;
            });
        }

        private static void ExpectCleanupLog(string step)
        {
            LogAssert.Expect(LogType.Error, new Regex("cleanup step '" + step + "' threw"));
        }
    }
}
