using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // Exceptions that escape the per-step guards: Result must still complete, the latched outcome must stay, and
    // the instance must leave its scope with its lifetime token source disposed.
    public sealed class UIUnexpectedFailureTests : LifecycleTestBase
    {
        [Test]
        public void Open_ExceptionEscapingTheStepGuards_StillReleasesAndKeepsTheOutcome()
        {
            RecordingController controller = NewController();
            controller.ThrowIn = "OnCreated";
            UIInstance<string, int> instance = Create(() => controller);
            LogAssert.Expect(LogType.Error, new Regex("cleanup step 'open \\(unexpected\\)' threw"));

            UIResult<int> result;
            using (ThrowOnceLogHandler logHandler = new ThrowOnceLogHandler())
            {
                result = Finished(instance.Start());
                Assert.That(result.CleanupErrors, Has.Member(logHandler.Thrown));
            }

            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Failed));
            Assert.That(result.Exception.Message, Does.Contain("OnCreated"));
            AssertLog(m_Log, "OnCreated", "OnDestroyed");
            Assert.That(m_RootScope.Count, Is.EqualTo(0));
            Assert.That(instance.IsLifetimeDisposed, Is.True);
        }

        [Test]
        public void Release_ExceptionEscapingTheStepGuards_FinishesCleanupAndDestroysTheView()
        {
            RecordingController controller = NewController();
            UIInstance<string, int> instance = Create(() => controller, default, PoolingPolicy.CacheOne);
            UIHandle<int> handle = instance.Start();
            m_Views.LastCreated.ThrowOnUnbind = true;
            LogAssert.Expect(LogType.Error, new Regex("cleanup step 'release \\(unexpected\\)' threw"));

            UIResult<int> result;
            using (ThrowOnceLogHandler logHandler = new ThrowOnceLogHandler())
            {
                handle.Close(7);
                result = Finished(handle);
                Assert.That(result.CleanupErrors, Has.Member(logHandler.Thrown));
            }

            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Value, Is.EqualTo(7));
            Assert.That(result.CleanupErrors.Count, Is.EqualTo(2));
            Assert.That(m_Views.Kept, Is.EqualTo(0));
            Assert.That(m_Views.Destroyed, Is.EqualTo(1));
            Assert.That(m_Log, Has.Member("OnDestroyed"));
            Assert.That(m_RootScope.Count, Is.EqualTo(0));
            Assert.That(instance.IsLifetimeDisposed, Is.True);
        }

        // The fake ends the transition before throwing, so release finishes inside Cancel and the error arrives after
        // Result completed: it is logged, not added to the result.
        [Test]
        public void CloseDuringShow_SnapCallbackThrows_CloseDoesNotThrowAndResultCompletes()
        {
            m_Transitions.HoldShow = true;
            m_Transitions.ThrowOnSnap = true;
            UIHandle<int> handle = Show(NewController());
            Assert.That(handle.State, Is.EqualTo(UIState.Showing));
            LogAssert.Expect(LogType.Error, new Regex("cleanup step 'snap show transition' threw"));

            bool accepted = false;
            Assert.DoesNotThrow(() => accepted = handle.Dismiss());

            Assert.That(accepted, Is.True);
            UIResult<int> result = Finished(handle);
            Assert.That(result.Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(m_RootScope.Count, Is.EqualTo(0));
        }

        [Test]
        public void Release_DisposesTheLifetimeSource_TokenStaysCancelledAndUsable()
        {
            RecordingController controller = NewController();
            UIInstance<string, int> instance = Create(() => controller);
            UIHandle<int> handle = instance.Start();
            CancellationToken lifetime = controller.CurrentContext.Lifetime;
            Assert.That(instance.IsLifetimeDisposed, Is.False);

            handle.Close(1);

            Finished(handle);
            Assert.That(instance.IsLifetimeDisposed, Is.True);
            Assert.That(lifetime.IsCancellationRequested, Is.True);
            bool ranAtOnce = false;
            lifetime.Register(() => ranAtOnce = true);
            Assert.That(ranAtOnce, Is.True);
        }

        [Test]
        public void ScopeReleaseAll_AnInstanceCloseThrows_ReleasesTheOthersWithoutFaulting()
        {
            UIHandle<int> older = Show(NewController());
            m_RootScope.Add(new ThrowingInstance(new UIInstanceId(99)));
            List<Exception> errors = new List<Exception>();
            LogAssert.Expect(LogType.Error, new Regex("closing #99 threw"));

            Task release = m_RootScope.ReleaseAllAsync(errors);

            Assert.That(release.Status, Is.EqualTo(TaskStatus.RanToCompletion));
            Assert.That(errors.Count, Is.EqualTo(1));
            Assert.That(Finished(older).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
        }

        private sealed class ThrowingInstance : UIInstanceBase
        {
            private readonly UIInstanceId m_Id;

            public ThrowingInstance(UIInstanceId id)
            {
                m_Id = id;
            }

            public override UIInstanceId Id
            {
                get
                {
                    return m_Id;
                }
            }

            public override UIState State
            {
                get
                {
                    return UIState.Visible;
                }
            }

            public override Task Completion
            {
                get
                {
                    return Task.CompletedTask;
                }
            }

            public override bool TryDismiss()
            {
                return false;
            }

            public override UICategory Category
            {
                get
                {
                    return UICategory.Dialog;
                }
            }

            public override Task Presented
            {
                get
                {
                    return Task.CompletedTask;
                }
            }

            public override bool TryCloseByOwner()
            {
                throw new InvalidOperationException("boom close");
            }

            public override Task HideIntoHistoryAsync()
            {
                return Task.CompletedTask;
            }

            public override Task ShowFromHistoryAsync()
            {
                return Task.CompletedTask;
            }

            public override bool RequestBack()
            {
                return false;
            }
        }
    }
}
