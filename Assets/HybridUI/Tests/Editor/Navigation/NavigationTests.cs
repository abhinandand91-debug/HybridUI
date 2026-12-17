using System;
using System.Text.RegularExpressions;
using System.Threading;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // ADR-0010 screen stack and back routing against the fake backend. Transitions complete at once unless held,
    // so every navigation finishes inside the call that starts it.
    public sealed class NavigationTests : FacadeTestBase
    {
        [Test]
        public void Push_HidesTheScreenBelowIntoHistory()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            RecordingController firstController = Last;
            FakeView firstView = firstController.CurrentView;

            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");

            Assert.That(m_UI.StackDepth, Is.EqualTo(2));
            Assert.That(first.State, Is.EqualTo(UIState.Hidden));
            Assert.That(first.Result.IsCompleted, Is.False, "a screen in history has no outcome");
            Assert.That(second.State, Is.EqualTo(UIState.Visible));
            Assert.That(firstController.CurrentView, Is.SameAs(firstView), "the view stays leased");
            Assert.That(firstView.IsBound, Is.True);
            Assert.That(firstView.Root.Visible, Is.False);
            Assert.That(firstView.Root.Interactable, Is.False);
            AssertHooks(firstController, "OnCreated", "OnBound", "OnShowing", "OnVisible", "OnHiding", "OnHidden");
        }

        [Test]
        public void Pop_DismissesTheTopAndShowsTheSameScreenBelowAgain()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            RecordingController firstController = Last;
            FakeView firstView = firstController.CurrentView;
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");

            Assert.That(m_UI.Pop(), Is.True);

            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(first.State, Is.EqualTo(UIState.Visible));
            Assert.That(m_UI.StackDepth, Is.EqualTo(1));
            Assert.That(firstController.CurrentView, Is.SameAs(firstView));
            Assert.That(firstView.BindCount, Is.EqualTo(1), "shown again without rebinding");
            Assert.That(firstView.Root.Visible, Is.True);
            Assert.That(firstView.Root.Interactable, Is.True);
            AssertHooks(firstController, "OnCreated", "OnBound", "OnShowing", "OnVisible", "OnHiding", "OnHidden", "OnShowing", "OnVisible");
        }

        [Test]
        public void Pop_OnTheBottomScreenOrAnEmptyStack_ReturnsFalse()
        {
            Assert.That(m_UI.Pop(), Is.False);
            UIHandle<int> only = m_UI.Push<HomeScreen, string, int>("a");

            Assert.That(m_UI.Pop(), Is.False);
            Assert.That(only.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void Replace_ClosesTheTopAsClosedByOwner_AndKeepsHistory()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");

            UIHandle<int> third = m_UI.Replace<HomeScreen, string, int>("c");

            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(third.State, Is.EqualTo(UIState.Visible));
            Assert.That(first.State, Is.EqualTo(UIState.Hidden));
            Assert.That(m_UI.StackDepth, Is.EqualTo(2));

            Assert.That(m_UI.Pop(), Is.True);
            Assert.That(first.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void Replace_OnAnEmptyStack_Pushes()
        {
            UIHandle<int> only = m_UI.Replace<HomeScreen, string, int>("a");

            Assert.That(only.State, Is.EqualTo(UIState.Visible));
            Assert.That(m_UI.StackDepth, Is.EqualTo(1));
        }

        [Test]
        public void PopToRoot_ClosesEverythingAboveAndShowsTheBottomAgain()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");
            UIHandle<int> third = m_UI.Push<HomeScreen, string, int>("c");

            m_UI.PopToRoot();

            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(Finished(third).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(first.State, Is.EqualTo(UIState.Visible));
            Assert.That(m_UI.StackDepth, Is.EqualTo(1));
        }

        [Test]
        public void TopCompletingItself_ShowsTheScreenBelow()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");

            Last.CompleteWith(5);

            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(Finished(second).Value, Is.EqualTo(5));
            Assert.That(first.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void CancellingTheTopsLifetime_ShowsTheScreenBelow()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            using (CancellationTokenSource lifetime = new CancellationTokenSource())
            {
                UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b", default, lifetime.Token);

                lifetime.Cancel();

                Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.Cancelled));
            }

            Assert.That(first.State, Is.EqualTo(UIState.Visible));
        }

        // Pushed from the first screen's context, the second still belongs to the root scope: closing the first
        // releases it from history and leaves the second open.
        [Test]
        public void ClosingAScreenInHistory_ReleasesItWithoutHidingTwice()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            RecordingController firstController = Last;
            UIHandle<int> second = firstController.CurrentContext.UI.Push<HomeScreen, string, int>("b");

            Assert.That(first.Dismiss(), Is.True);

            Assert.That(Finished(first).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(second.State, Is.EqualTo(UIState.Visible));
            Assert.That(m_UI.StackDepth, Is.EqualTo(1));
            AssertHooks(firstController, "OnCreated", "OnBound", "OnShowing", "OnVisible", "OnHiding", "OnHidden", "OnUnbinding", "OnDestroyed");
        }

        [Test]
        public void CloseAll_ClosesTheStackWithoutShowingHistoryAgain()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            RecordingController firstController = Last;
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");

            m_UI.CloseAll();

            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(Finished(first).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_UI.StackDepth, Is.EqualTo(0));
            AssertHooks(firstController, "OnCreated", "OnBound", "OnShowing", "OnVisible", "OnHiding", "OnHidden", "OnUnbinding", "OnDestroyed");
        }

        [Test]
        public void Push_WithADialogType_ThrowsBeforeAnyUIExists()
        {
            Assert.Throws<InvalidOperationException>(() => m_UI.Push<ParentDialog, string, int>("x"));

            Assert.That(m_Created, Is.Empty);
            Assert.That(m_UI.StackDepth, Is.EqualTo(0));
        }

        [Test]
        public void HandleBack_GoesToTheNewestDialogFirst_ThenTheTopScreen()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");
            UIHandle<int> olderDialog = OpenParent();
            UIHandle<int> newerDialog = OpenParent();

            Assert.That(m_UI.HandleBack(), Is.True);
            Assert.That(Finished(newerDialog).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(olderDialog.State, Is.EqualTo(UIState.Visible));

            Assert.That(m_UI.HandleBack(), Is.True);
            Assert.That(Finished(olderDialog).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(second.State, Is.EqualTo(UIState.Visible));

            Assert.That(m_UI.HandleBack(), Is.True);
            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(first.State, Is.EqualTo(UIState.Visible));

            Assert.That(m_UI.HandleBack(), Is.False, "nothing to go back to from the bottom screen");
            Assert.That(first.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void HandleBack_RefusedByTheController_IsConsumedAndChangesNothing()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");
            Last.RefuseBack = true;

            Assert.That(m_UI.HandleBack(), Is.True);

            Assert.That(second.State, Is.EqualTo(UIState.Visible));
            Assert.That(first.State, Is.EqualTo(UIState.Hidden));
            Assert.That(Last.Hooks, Does.Contain("OnBackRequested"));
        }

        [Test]
        public void HandleBack_WhenOnBackRequestedThrows_LogsAndRefuses()
        {
            m_UI.Push<HomeScreen, string, int>("a");
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");
            Last.ThrowIn = "OnBackRequested";
            LogAssert.Expect(LogType.Error, new Regex("OnBackRequested threw"));

            Assert.That(m_UI.HandleBack(), Is.True);

            Assert.That(second.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void HandleBack_DuringTheTopsShowTransition_IsConsumedAndIgnored()
        {
            m_UI.Push<HomeScreen, string, int>("a");
            m_Transitions.HoldShow = true;
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");
            Assert.That(second.State, Is.EqualTo(UIState.Showing));

            Assert.That(m_UI.HandleBack(), Is.True);
            Assert.That(m_UI.Pop(), Is.False, "Pop needs a Visible top");

            m_Transitions.Finish();
            Assert.That(second.State, Is.EqualTo(UIState.Visible));
            Assert.That(Last.Hooks, Does.Not.Contain("OnBackRequested"));
        }

        [Test]
        public void HandleBack_WithNothingOpen_ReturnsFalse()
        {
            Assert.That(m_UI.HandleBack(), Is.False);
        }

        // While the lower screen fades into history, the stack is navigating: Pop waits for it to finish.
        [Test]
        public void PushWhileTheScreenBelowFadesOut_ThenPop_ShowsItAgain()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            m_Transitions.HoldHide = true;
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");
            Assert.That(first.State, Is.EqualTo(UIState.Hiding));
            Assert.That(m_UI.Pop(), Is.False, "a navigation is running");

            m_Transitions.Finish();
            m_Transitions.HoldHide = false;
            Assert.That(first.State, Is.EqualTo(UIState.Hidden));

            Assert.That(m_UI.Pop(), Is.True);
            Assert.That(Finished(second).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(first.State, Is.EqualTo(UIState.Visible));
        }

        // A screen dismissed while it fades into history keeps its outcome and is released once the fade ends.
        [Test]
        public void DismissDuringTheHistoryFade_ReleasesAfterIt()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            RecordingController firstController = Last;
            m_Transitions.HoldHide = true;
            UIHandle<int> second = m_UI.Push<HomeScreen, string, int>("b");

            Assert.That(first.Dismiss(), Is.True);
            Assert.That(first.Result.IsCompleted, Is.False, "released after the fade");

            m_Transitions.Finish();

            Assert.That(Finished(first).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(second.State, Is.EqualTo(UIState.Visible));
            AssertHooks(firstController, "OnCreated", "OnBound", "OnShowing", "OnVisible", "OnHiding", "OnHidden", "OnUnbinding", "OnDestroyed");
        }

        // An owner close snaps the running history fade.
        [Test]
        public void CloseAllDuringTheHistoryFade_SnapsIt()
        {
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            m_Transitions.HoldHide = true;
            m_UI.Push<HomeScreen, string, int>("b");

            m_UI.CloseAll();

            Assert.That(Finished(first).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Log, Does.Contain("Hide:snapped"));
        }

        // A screen that pushes the next one from OnVisible (a splash, for example) is still opening at that moment;
        // it hides into history once its open has ended.
        [Test]
        public void PushFromOnVisible_HidesTheOpeningScreenAfterItsOpen()
        {
            UIHandle<int> second = null;
            m_Transitions.HoldShow = true;
            UIHandle<int> first = m_UI.Push<HomeScreen, string, int>("a");
            Last.OnHook = hook =>
            {
                if (hook == "OnVisible" && second == null)
                {
                    second = m_UI.Push<HomeScreen, string, int>("b");
                }
            };
            m_Transitions.HoldShow = false;

            m_Transitions.Finish();

            Assert.That(second, Is.Not.Null);
            Assert.That(second.State, Is.EqualTo(UIState.Visible));
            Assert.That(first.State, Is.EqualTo(UIState.Hidden));
            Assert.That(m_UI.StackDepth, Is.EqualTo(2));
        }

        // Driven on the instance directly: the facade fixture registers no ticking screen.
        [Test]
        public void TickingStopsInHistoryAndResumesWhenShownAgain()
        {
            TickingController controller = new TickingController(m_Log);
            UIInstance<string, int> instance = Create(() => controller);
            instance.Start();
            UITime frame = new UITime(0.016f, 0.016f);
            m_Ticks.Tick(frame);
            Assert.That(controller.Ticks, Is.EqualTo(1));

            instance.HideIntoHistoryAsync();
            m_Ticks.Tick(frame);
            Assert.That(instance.State, Is.EqualTo(UIState.Hidden));
            Assert.That(controller.Ticks, Is.EqualTo(1), "no ticks in history");

            instance.ShowFromHistoryAsync();
            m_Ticks.Tick(frame);
            Assert.That(instance.State, Is.EqualTo(UIState.Visible));
            Assert.That(controller.Ticks, Is.EqualTo(2));
        }

        [Test]
        public void HistoryCalls_InTheWrongState_DoNothing()
        {
            UIInstance<string, int> instance = Create(NewController);
            instance.Start();

            instance.ShowFromHistoryAsync();
            Assert.That(instance.State, Is.EqualTo(UIState.Visible));

            instance.HideIntoHistoryAsync();
            instance.HideIntoHistoryAsync();
            Assert.That(instance.State, Is.EqualTo(UIState.Hidden));
            Assert.That(instance.RequestBack(), Is.False, "back only while Visible");
        }

        private static void AssertHooks(RecordingController controller, params string[] expected)
        {
            AssertLog(controller.Hooks, expected);
        }
    }
}
