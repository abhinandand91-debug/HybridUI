using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace HybridUI.Tests
{
    public sealed class UITickingAndPoolingTests : LifecycleTestBase
    {
        private static readonly UITime s_Frame = new UITime(0.016f, 0.016f);

        [Test]
        public void Ticks_OnlyWhileVisible()
        {
            m_Transitions.HoldShow = true;
            TickingController controller = new TickingController(m_Log);
            UIHandle<int> handle = Show(controller);
            m_Ticks.Tick(s_Frame);
            Assert.That(m_Ticks.Count, Is.EqualTo(0));

            m_Transitions.HoldShow = false;
            m_Transitions.Finish();
            m_Ticks.Tick(s_Frame);
            Assert.That(m_Ticks.Count, Is.EqualTo(1));
            Assert.That(controller.Ticks, Is.EqualTo(1));

            m_Transitions.HoldHide = true;
            handle.Close(1);
            m_Ticks.Tick(s_Frame);
            Assert.That(handle.State, Is.EqualTo(UIState.Hiding));
            Assert.That(controller.Ticks, Is.EqualTo(1));
            Assert.That(m_Ticks.Count, Is.EqualTo(0));
        }

        [Test]
        public void Tick_IsUnregisteredBeforeOnHiding()
        {
            TickingController controller = new TickingController(m_Log);
            int countAtOnHiding = -1;
            controller.OnHook = hook =>
            {
                if (hook == "OnHiding")
                {
                    countAtOnHiding = m_Ticks.Count;
                }
            };
            UIHandle<int> handle = Show(controller);

            handle.Close(1);

            Assert.That(countAtOnHiding, Is.EqualTo(0));
        }

        [Test]
        public void Tick_DoesNotAllocate()
        {
            Show(new TickingController(m_Log));
            Show(new TickingController(m_Log));
            m_Ticks.Tick(s_Frame);

            Assert.That(() => m_Ticks.Tick(s_Frame), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ClosingDuringTick_IsSafe_AndOthersStillTick()
        {
            TickingController closing = new TickingController(m_Log);
            TickingController other = new TickingController(m_Log);
            UIHandle<int> closingHandle = Show(closing);
            Show(other);
            closing.OnTick = () => closing.CompleteWith(1);

            m_Ticks.Tick(s_Frame);
            m_Ticks.Tick(s_Frame);

            Assert.That(Finished(closingHandle).Value, Is.EqualTo(1));
            Assert.That(closing.Ticks, Is.EqualTo(1));
            Assert.That(other.Ticks, Is.EqualTo(2));
            Assert.That(m_Ticks.Count, Is.EqualTo(1));
        }

        [Test]
        public void ThrowingTick_IsLogged_AndOthersStillTick()
        {
            TickingController throwing = new TickingController(m_Log);
            TickingController other = new TickingController(m_Log);
            Show(throwing);
            Show(other);
            throwing.OnTick = () => throw new InvalidOperationException("tick boom");
            LogAssert.Expect(LogType.Exception, new Regex("tick boom"));

            m_Ticks.Tick(s_Frame);
            m_Ticks.Tick(s_Frame);

            Assert.That(other.Ticks, Is.EqualTo(2));
            Assert.That(throwing.Ticks, Is.EqualTo(1), "a throwing tickable stops ticking");
            Assert.That(m_Ticks.Count, Is.EqualTo(1));
        }

        [Test]
        public void PooledView_IsReusedWithFreshControllerContextAndSubscriptions()
        {
            RecordingController first = NewController();
            UIHandle<int> firstHandle = Show(first, default, PoolingPolicy.CacheOne);
            FakeView view = first.CurrentView;
            UIContext firstContext = first.CurrentContext;
            int firstDisposals = 0;
            firstContext.VisibleSubscriptions.Add(() => firstDisposals++);
            firstHandle.Close(1);
            Assert.That(m_Views.IsPooled(view), Is.True);
            Assert.That(view.IsBound, Is.False);

            RecordingController second = NewController();
            UIHandle<int> secondHandle = Show(second, default, PoolingPolicy.CacheOne);

            Assert.That(m_Views.Created, Is.EqualTo(1));
            Assert.That(second.CurrentView, Is.SameAs(view));
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.CurrentContext, Is.Not.SameAs(firstContext));
            Assert.That(second.CurrentContext.InstanceId, Is.Not.EqualTo(firstContext.InstanceId));
            Assert.That(second.CurrentContext.VisibleSubscriptions.Count, Is.EqualTo(0));
            Assert.That(firstContext.State, Is.EqualTo(UIState.Destroyed));
            Assert.That(firstContext.Lifetime.IsCancellationRequested, Is.True);
            Assert.That(firstDisposals, Is.EqualTo(1));
            Assert.That(first.CurrentView, Is.Null);
            Assert.That(view.BindCount, Is.EqualTo(2));
            Assert.That(view.UnbindCount, Is.EqualTo(1));
            Assert.That(secondHandle.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void DestroyPolicy_DestroysView()
        {
            UIHandle<int> handle = Show(NewController());

            handle.Close(1);

            Assert.That(m_Views.Destroyed, Is.EqualTo(1));
            Assert.That(m_Views.Kept, Is.EqualTo(0));
        }

        [Test]
        public void Subscriptions_DisposeNewestFirst_ContinueAfterErrors_AndDisposeLateAdds()
        {
            UISubscriptions subscriptions = new UISubscriptions();
            List<string> order = new List<string>();
            subscriptions.Add(() => order.Add("first"));
            subscriptions.Add(() => throw new InvalidOperationException("dispose boom"));
            subscriptions.Add(() => order.Add("third"));

            Assert.Throws<AggregateException>(() => subscriptions.DisposeAll());
            subscriptions.Add(() => order.Add("late"));

            Assert.That(order, Is.EqualTo(new[] { "third", "first", "late" }));
        }
    }
}
