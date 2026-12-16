using System;
using System.Text.RegularExpressions;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // ADR-0007: a throw at any release step is logged and collected; the rest of the path still runs, the outcome
    // is unchanged, and the view is pooled only if steps 6–8 succeeded. Steps 3, 11 and 12 have no throwing
    // callee of their own (a child's errors stay in the child's result: UIScopeTests).
    public sealed class UIReleaseStepFailureTests : LifecycleTestBase
    {
        [TestCase("cancel lifetime token", true)]
        [TestCase("stop ticking and input", true)]
        [TestCase("OnHiding", true)]
        [TestCase("hide transition", true)]
        [TestCase("hide roots", true)]
        [TestCase("OnHidden", true)]
        [TestCase("OnUnbinding", false)]
        [TestCase("visible subscriptions", false)]
        [TestCase("view Unbind", false)]
        [TestCase("detach", false)]
        [TestCase("return view", false)]
        [TestCase("OnDestroyed", true)]
        [TestCase("lifetime subscriptions", true)]
        public void ThrowAtStep_CleanupContinuesAndOutcomeIsKept(string step, bool expectPooled)
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller, default, PoolingPolicy.CacheOne);
            FakeView view = controller.CurrentView;
            ArmFailure(step, controller);
            LogAssert.Expect(LogType.Error, new Regex("cleanup step '" + step + "' threw"));

            controller.CompleteWith(1);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Value, Is.EqualTo(1));
            Assert.That(result.Exception, Is.Null);
            Assert.That(result.CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(m_Log, Does.Contain("OnDestroyed"));
            Assert.That(m_LayerHost.IsAttached(view), Is.False);
            Assert.That(m_Views.IsPooled(view), Is.EqualTo(expectPooled));
        }

        private void ArmFailure(string step, RecordingController controller)
        {
            if (step == "cancel lifetime token")
            {
                controller.CurrentContext.Lifetime.Register(Boom);
            }
            else if (step == "stop ticking and input")
            {
                controller.CurrentView.Root.ThrowOnInputOff = true;
            }
            else if (step == "hide transition")
            {
                m_Transitions.ThrowOnHide = true;
            }
            else if (step == "hide roots")
            {
                controller.CurrentView.Root.ThrowOnHide = true;
            }
            else if (step == "visible subscriptions")
            {
                controller.CurrentContext.VisibleSubscriptions.Add(Boom);
            }
            else if (step == "view Unbind")
            {
                controller.CurrentView.ThrowOnUnbind = true;
            }
            else if (step == "detach")
            {
                m_LayerHost.ThrowOnDetach = true;
            }
            else if (step == "return view")
            {
                m_Views.ThrowOnReturn = true;
            }
            else if (step == "lifetime subscriptions")
            {
                controller.CurrentContext.LifetimeSubscriptions.Add(Boom);
            }
            else
            {
                controller.ThrowIn = step;
            }
        }

        private static void Boom()
        {
            throw new InvalidOperationException("boom");
        }
    }
}
