using System;
using System.Text.RegularExpressions;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // Initialisation failures (ADR-0003 row "Initialisation failure") and the two latch examples.
    public sealed class UIFailureTests : LifecycleTestBase
    {
        [Test]
        public void ControllerFactoryThrows_FailsWithoutHooksOrView()
        {
            ExpectFailureLog();

            UIHandle<int> handle = Create(() => throw new InvalidOperationException("factory boom")).Start();

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Failed));
            Assert.That(result.Exception.Message, Is.EqualTo("factory boom"));
            Assert.That(m_Views.Leases, Is.EqualTo(0));
            Assert.That(m_Log, Is.Empty);
        }

        [Test]
        public void ControllerNotDerivedFromUIController_Fails()
        {
            ExpectFailureLog();

            UIHandle<int> handle = Create(() => new PlainController()).Start();

            Assert.That(Finished(handle).Exception.Message, Does.Contain("must derive from UIController"));
        }

        [Test]
        public void SameControllerPresentedTwice_SecondFails()
        {
            RecordingController controller = NewController();
            Show(controller).Close(1);
            ExpectFailureLog();

            UIHandle<int> second = Show(controller);

            Assert.That(Finished(second).Exception.Message, Does.Contain("presented twice"));
        }

        [Test]
        public void OnCreatedThrows_RunsOnDestroyedOnly()
        {
            RecordingController controller = NewController();
            controller.ThrowIn = "OnCreated";
            ExpectFailureLog();

            UIHandle<int> handle = Show(controller);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Failed));
            AssertLog(m_Log, "OnCreated", "OnDestroyed");
        }

        [Test]
        public void ViewLeaseThrows_Fails()
        {
            m_Views.CreateOverride = () => throw new InvalidOperationException("lease boom");
            ExpectFailureLog();

            UIHandle<int> handle = Show(NewController());

            Assert.That(Finished(handle).Exception.Message, Is.EqualTo("lease boom"));
            AssertLog(m_Log, "OnCreated", "Lease", "OnDestroyed");
        }

        [Test]
        public void WrongViewType_FailsAndDestroysView()
        {
            m_Views.CreateOverride = () => new OtherView();
            ExpectFailureLog();

            UIHandle<int> handle = Show(NewController(), default, PoolingPolicy.CacheOne);

            Assert.That(Finished(handle).Exception.Message, Does.Contain("does not match"));
            Assert.That(m_Views.Destroyed, Is.EqualTo(1));
        }

        [Test]
        public void BindThrows_FailsAndDestroysViewEvenWithCacheOne()
        {
            m_Views.CreateOverride = () => new FakeView(m_Log, 1) { ThrowOnBind = true };
            ExpectFailureLog();

            UIHandle<int> handle = Show(NewController(), default, PoolingPolicy.CacheOne);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Failed));
            Assert.That(m_Views.Destroyed, Is.EqualTo(1));
            Assert.That(m_Views.Kept, Is.EqualTo(0));
            AssertLog(m_Log, "OnCreated", "Lease", "Attach", "Bind", "Unbind", "Detach", "Return:destroyed", "OnDestroyed");
        }

        [Test]
        public void OnBoundThrowsThenUnbindThrows_KeepsPrimaryAndAddsOneCleanupError()
        {
            RecordingController controller = NewController();
            controller.ThrowIn = "OnBound";
            m_Views.CreateOverride = () => new FakeView(m_Log, 1) { ThrowOnUnbind = true };
            ExpectFailureLog();
            ExpectCleanupLog("view Unbind");

            UIHandle<int> handle = Show(controller, default, PoolingPolicy.CacheOne);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Failed));
            Assert.That(result.Exception.Message, Is.EqualTo("boom OnBound"));
            Assert.That(result.CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(result.CleanupErrors[0].Message, Is.EqualTo("boom Unbind"));
            Assert.That(m_Views.Destroyed, Is.EqualTo(1));
            Assert.That(m_Log, Does.Contain("OnUnbinding"));
        }

        [Test]
        public void OnBoundThrows_ViewIsDestroyedNotPooled()
        {
            RecordingController controller = NewController();
            controller.ThrowIn = "OnBound";
            ExpectFailureLog();

            UIHandle<int> handle = Show(controller, default, PoolingPolicy.CacheOne);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Failed));
            Assert.That(m_Views.Kept, Is.EqualTo(0));
            Assert.That(m_Log, Does.Contain("Return:destroyed"));
        }

        [Test]
        public void OnShowingThrows_RunsFullPathSnapped()
        {
            RecordingController controller = NewController();
            controller.ThrowIn = "OnShowing";
            ExpectFailureLog();

            UIHandle<int> handle = Show(controller);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Failed));
            AssertLog(m_Log,
                "OnCreated", "Lease", "Attach", "Bind", "OnBound", "OnShowing",
                "OnHiding", "Hide:snapped", "OnUnbinding", "Unbind", "Detach", "Return:destroyed", "OnDestroyed");
        }

        [Test]
        public void ShowTransitionThrows_Fails()
        {
            m_Transitions.ThrowOnShow = true;
            ExpectFailureLog();

            UIHandle<int> handle = Show(NewController());

            Assert.That(Finished(handle).Exception.Message, Is.EqualTo("boom Show transition"));
        }

        [Test]
        public void OnVisibleThrows_FailsAndStopsTicking()
        {
            TickingController controller = new TickingController(m_Log);
            controller.ThrowIn = "OnVisible";
            ExpectFailureLog();

            UIHandle<int> handle = Show(controller);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Failed));
            Assert.That(m_Ticks.Count, Is.EqualTo(0));
            Assert.That(m_Log, Does.Contain("OnHidden"));
        }

        [Test]
        public void CompletedThenOnHiddenThrows_StaysCompletedWithOneCleanupError()
        {
            RecordingController controller = NewController();
            controller.ThrowIn = "OnHidden";
            UIHandle<int> handle = Show(controller);
            ExpectCleanupLog("OnHidden");

            controller.CompleteWith(1);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Value, Is.EqualTo(1));
            Assert.That(result.CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(m_Log, Does.Contain("OnDestroyed"));
        }

        private static void ExpectFailureLog()
        {
            LogAssert.Expect(LogType.Error, new Regex("HybridUI 'test.dialog' #\\d+ failed"));
        }

        private static void ExpectCleanupLog(string step)
        {
            LogAssert.Expect(LogType.Error, new Regex("cleanup step '" + step + "' threw"));
        }
    }
}
