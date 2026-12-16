using System;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    // One test per cancellation row of ADR-0003.
    public sealed class UICancellationTests : LifecycleTestBase
    {
        [Test]
        public void CancelledBeforePresentation_NeverCreated()
        {
            CancellationTokenSource lifetime = new CancellationTokenSource();
            lifetime.Cancel();
            int factoryCalls = 0;

            UIHandle<int> handle = Create(() =>
            {
                factoryCalls++;
                return NewController();
            }, lifetime.Token).Start();

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Cancelled));
            Assert.That(factoryCalls, Is.EqualTo(0));
            Assert.That(m_Views.Leases, Is.EqualTo(0));
            Assert.That(handle.Presented.IsCompleted, Is.True);
        }

        [Test]
        public void CancelledDuringLoading_StopsAndReleasesWhatExists()
        {
            m_Views.HoldLeases = true;
            CancellationTokenSource lifetime = new CancellationTokenSource();
            UIHandle<int> handle = Show(NewController(), lifetime.Token);
            Assert.That(handle.State, Is.EqualTo(UIState.Loading));

            lifetime.Cancel();

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Cancelled));
            Assert.That(m_Views.Created, Is.EqualTo(0));
            AssertLog(m_Log, "OnCreated", "Lease", "OnDestroyed");
        }

        [Test]
        public void CancelledDuringLoading_LateViewIsDestroyedNotPooled()
        {
            m_Views.HoldLeases = true;
            m_Views.IgnoreCancellation = true;
            CancellationTokenSource lifetime = new CancellationTokenSource();
            UIHandle<int> handle = Show(NewController(), lifetime.Token, PoolingPolicy.CacheOne);

            lifetime.Cancel();
            Assert.That(handle.Result.IsCompleted, Is.False);
            m_Views.FinishLease();

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Cancelled));
            Assert.That(m_Views.Destroyed, Is.EqualTo(1));
            Assert.That(m_Views.Kept, Is.EqualTo(0));
            Assert.That(m_Views.LastCreated.BindCount, Is.EqualTo(0));
        }

        [Test]
        public void CancelledWhileShowing_SnapsThenReleases()
        {
            m_Transitions.HoldShow = true;
            CancellationTokenSource lifetime = new CancellationTokenSource();
            UIHandle<int> handle = Show(NewController(), lifetime.Token);
            Assert.That(handle.State, Is.EqualTo(UIState.Showing));

            lifetime.Cancel();

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Cancelled));
            AssertLog(m_Log,
                "OnCreated", "Lease", "Attach", "Bind", "OnBound", "OnShowing", "Show:snapped",
                "OnHiding", "Hide:snapped", "OnUnbinding", "Unbind", "Detach", "Return:destroyed", "OnDestroyed");
        }

        [Test]
        public void CancelledWhileVisible_ClosesWithTransition()
        {
            m_Transitions.HoldHide = true;
            CancellationTokenSource lifetime = new CancellationTokenSource();
            UIHandle<int> handle = Show(NewController(), lifetime.Token);

            lifetime.Cancel();
            Assert.That(handle.State, Is.EqualTo(UIState.Hiding));
            Assert.That(handle.Result.IsCompleted, Is.False);
            m_Transitions.Finish();

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Cancelled));
            Assert.That(m_Log, Does.Contain("Hide:played"));
        }

        [Test]
        public void CloseDuringShowing_SnapsToTheHiddenEnd()
        {
            m_Transitions.HoldShow = true;
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);

            Assert.That(handle.Close(3), Is.True);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Value, Is.EqualTo(3));
            Assert.That(m_Log, Does.Contain("Show:snapped"));
            Assert.That(m_Log, Does.Contain("Hide:snapped"));
            Assert.That(m_Log, Does.Not.Contain("OnVisible"));
            Assert.That(m_Log, Does.Not.Contain("OnHidden"));
        }

        [Test]
        public void WaitTokenCancelled_StopsOnlyTheWait()
        {
            UIHandle<int> handle = Show(NewController());
            CancellationTokenSource wait = new CancellationTokenSource();
            Task<UIResult<int>> waiting = handle.WaitAsync(wait.Token);

            wait.Cancel();

            Assert.That(waiting.IsCanceled, Is.True);
            Assert.That(handle.State, Is.EqualTo(UIState.Visible));
            handle.Close(2);
            Assert.That(Finished(handle).Value, Is.EqualTo(2));
        }

        [Test]
        public void WaitAsync_ReturnsTheResultWhenNotCancelled()
        {
            UIHandle<int> handle = Show(NewController());
            Task<UIResult<int>> waiting = handle.WaitAsync(new CancellationTokenSource().Token);

            handle.Close(6);

            Assert.That(waiting.IsCompleted, Is.True);
            Assert.That(waiting.Result.Value, Is.EqualTo(6));
        }
    }
}
