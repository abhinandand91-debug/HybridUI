using System.Collections.Generic;
using System.Threading.Tasks;
using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    // Normal paths, paired hooks, the outcome latch and "result completes once, after cleanup".
    public sealed class UIInstanceTests : LifecycleTestBase
    {
        [Test]
        public void Complete_RunsHooksInPairedOrder_AndCompletesWithValue()
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);

            Assert.That(handle.State, Is.EqualTo(UIState.Visible));
            Assert.That(handle.Presented.IsCompleted, Is.True);
            Assert.That(controller.CurrentData, Is.EqualTo("data"));
            Assert.That(controller.CompleteWith(5), Is.True);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Value, Is.EqualTo(5));
            Assert.That(result.CleanupErrors, Is.Null);
            AssertLog(m_Log,
                "OnCreated", "Lease", "Attach", "Bind", "OnBound", "OnShowing", "Show:played", "OnVisible",
                "OnHiding", "Hide:played", "OnHidden", "OnUnbinding", "Unbind", "Detach", "Return:destroyed", "OnDestroyed");
        }

        [Test]
        public void ContextDismiss_DismissesWithDefaultValue()
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);

            Assert.That(controller.CurrentContext.Dismiss(), Is.True);

            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(result.Value, Is.EqualTo(0));
        }

        [Test]
        public void HandleClose_CompletesWithValue()
        {
            UIHandle<int> handle = Show(NewController());

            Assert.That(handle.Close(9), Is.True);

            Assert.That(Finished(handle).Value, Is.EqualTo(9));
        }

        [Test]
        public void CloseAgainWhileClosingOrClosed_IsIgnored_FirstWins()
        {
            m_Transitions.HoldHide = true;
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);

            Assert.That(handle.Close(1), Is.True);
            Assert.That(handle.State, Is.EqualTo(UIState.Hiding));
            Assert.That(handle.Close(2), Is.False);
            Assert.That(handle.Dismiss(), Is.False);
            Assert.That(controller.CompleteWith(3), Is.False);
            m_Transitions.Finish();

            Assert.That(handle.Dismiss(), Is.False);
            Assert.That(controller.CurrentContext.Dismiss(), Is.False);
            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Value, Is.EqualTo(1));
        }

        [Test]
        public void Result_CompletesOnce_AfterCleanup()
        {
            m_Transitions.HoldHide = true;
            UIHandle<int> handle = Show(NewController());
            List<string> logWhenResultCompleted = null;
            int completions = 0;
            handle.Result.ContinueWith(task =>
            {
                completions++;
                logWhenResultCompleted = new List<string>(m_Log);
            }, TaskContinuationOptions.ExecuteSynchronously);

            handle.Close(1);
            Assert.That(handle.Result.IsCompleted, Is.False, "result must wait for the hide transition and cleanup");
            m_Transitions.Finish();

            Finished(handle);
            Assert.That(completions, Is.EqualTo(1));
            Assert.That(logWhenResultCompleted[logWhenResultCompleted.Count - 1], Is.EqualTo("OnDestroyed"));
            Assert.That(logWhenResultCompleted, Does.Contain("Return:destroyed"));
        }

        [Test]
        public void Closing_CancelsContextLifetimeBeforeHooksRun()
        {
            RecordingController controller = NewController();
            bool cancelledAtOnHiding = false;
            controller.OnHook = hook =>
            {
                if (hook == "OnHiding")
                {
                    cancelledAtOnHiding = controller.CurrentContext.Lifetime.IsCancellationRequested;
                }
            };
            UIHandle<int> handle = Show(controller);

            handle.Close(1);

            Assert.That(cancelledAtOnHiding, Is.True);
        }

        [Test]
        public void ClosedByOwner_SnapsTransitions()
        {
            UIInstance<string, int> instance = Create(() => NewController());
            UIHandle<int> handle = instance.Start();

            Assert.That(instance.TryCloseByOwner(), Is.True);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Log, Does.Contain("Hide:snapped"));
        }

        [Test]
        public void CompleteFromOnVisible_ClosesAfterOpening()
        {
            RecordingController controller = NewController();
            controller.OnHook = hook =>
            {
                if (hook == "OnVisible")
                {
                    controller.CompleteWith(4);
                }
            };

            UIHandle<int> handle = Show(controller);

            Assert.That(Finished(handle).Value, Is.EqualTo(4));
            Assert.That(handle.Presented.IsCompleted, Is.True);
        }

        [Test]
        public void Subscriptions_VisibleDisposedAtUnbinding_LifetimeAtDestroyed()
        {
            RecordingController controller = NewController();
            UIHandle<int> handle = Show(controller);
            controller.CurrentContext.VisibleSubscriptions.Add(() => m_Log.Add("visible disposed"));
            controller.CurrentContext.LifetimeSubscriptions.Add(() => m_Log.Add("lifetime disposed"));

            handle.Close(1);

            Finished(handle);
            int unbinding = m_Log.IndexOf("OnUnbinding");
            Assert.That(m_Log.IndexOf("visible disposed"), Is.EqualTo(unbinding + 1));
            Assert.That(m_Log.IndexOf("lifetime disposed"), Is.EqualTo(m_Log.IndexOf("OnDestroyed") + 1));
            Assert.That(controller.CurrentView, Is.Null);
        }
    }
}
