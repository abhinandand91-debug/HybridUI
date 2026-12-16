using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using HybridUI.Core;
using HybridUI.Tests.Fixtures;
using HybridUI.UGUI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Destroying the HybridUIRoot GameObject in Play Mode: OnDestroy's best-effort shutdown must close every UI
    // as ClosedByOwner (unless an outcome was already latched), complete every handle, destroy pooled views and
    // log no errors. ShutdownAsync is never called before the destruction. Same Play Mode pattern as
    // UGUIPlayModeTests (ADR-0008).
    public sealed class HybridUIRootDestructionTests
    {
        [UnityTest]
        public IEnumerator VisibleScreen_ClosesAsClosedByOwner()
        {
            yield return new EnterPlayMode();
            yield return VisibleScreen();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OpeningScreen_ReachesATerminalOutcome()
        {
            yield return new EnterPlayMode();
            yield return OpeningScreen();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ClosingScreen_KeepsTheFirstOutcomeAndCleansUpOnce()
        {
            yield return new EnterPlayMode();
            yield return ClosingScreen();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ChildDialog_ParentAndChildBothClose()
        {
            yield return new EnterPlayMode();
            yield return ChildDialog();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PooledViews_AreDestroyed()
        {
            yield return new EnterPlayMode();
            yield return PooledViews();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ActiveTransitions_StopWithoutErrors()
        {
            yield return new EnterPlayMode();
            yield return ActiveTransitions();
            yield return new ExitPlayMode();
        }

        private static IEnumerator VisibleScreen()
        {
            using (DestructionRig rig = new DestructionRig(false))
            {
                UIHandle<int> handle = rig.OpenScreen("screen");
                yield return DestructionRig.WaitFor(() => handle.Presented.IsCompleted);
                UGUICounterController controller = rig.Created[0];
                TestUGUIView view = controller.BoundView;
                UIContext context = controller.CurrentContext;

                rig.DestroyRoot();
                yield return DestructionRig.WaitFor(() => handle.Result.IsCompleted);
                yield return DestructionRig.Frames(3);

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(handle.State, Is.EqualTo(UIState.Destroyed));
                Assert.That(context.Lifetime.IsCancellationRequested, Is.True);
                Assert.That(controller.VisibleSubscriptionDisposed, Is.True);
                Assert.That(controller.LifetimeSubscriptionDisposed, Is.True);
                Assert.That(controller.DestroyedCount, Is.EqualTo(1));
                Assert.That(view == null, Is.True, "view GameObject destroyed");
                rig.AssertShutdownFinishedAndIdempotent(handle);
                rig.AssertNoErrors();
            }
        }

        private static IEnumerator OpeningScreen()
        {
            using (DestructionRig rig = new DestructionRig(true))
            {
                UIHandle<int> handle = rig.OpenScreen("screen");
                Assert.That(handle.State, Is.EqualTo(UIState.Showing), "opening: show fade running");
                UGUICounterController controller = rig.Created[0];
                TestUGUIView view = controller.BoundView;
                UIInstanceId id = controller.CurrentContext.InstanceId;

                rig.DestroyRoot();
                yield return DestructionRig.WaitFor(() => handle.Result.IsCompleted);
                yield return DestructionRig.Frames(3);

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(handle.Presented.IsCompleted, Is.True);
                Assert.That(handle.State, Is.EqualTo(UIState.Destroyed));
                Assert.That(rig.UI.Close(id), Is.False, "no instance left in the directory");
                Assert.That(controller.DestroyedCount, Is.EqualTo(1));
                Assert.That(view == null, Is.True, "view GameObject destroyed");
                rig.AssertShutdownFinishedAndIdempotent(handle);
                rig.AssertNoErrors();
            }
        }

        private static IEnumerator ClosingScreen()
        {
            using (DestructionRig rig = new DestructionRig(true))
            {
                UIHandle<int> handle = rig.OpenScreen("screen");
                yield return DestructionRig.WaitFor(() => handle.Presented.IsCompleted);
                UGUICounterController controller = rig.Created[0];
                Assert.That(handle.Close(42), Is.True);
                Assert.That(handle.State, Is.EqualTo(UIState.Hiding), "closing: hide fade running");

                rig.DestroyRoot();
                yield return DestructionRig.WaitFor(() => handle.Result.IsCompleted);
                yield return DestructionRig.Frames(3);

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Completed));
                Assert.That(handle.Result.Result.Value, Is.EqualTo(42));
                Assert.That(controller.UnbindingCount, Is.EqualTo(1));
                Assert.That(controller.DestroyedCount, Is.EqualTo(1));
                rig.AssertShutdownFinishedAndIdempotent(handle);
                rig.AssertNoErrors();
            }
        }

        private static IEnumerator ChildDialog()
        {
            using (DestructionRig rig = new DestructionRig(false))
            {
                UIHandle<int> parent = rig.OpenScreen("parent", true);
                yield return DestructionRig.WaitFor(() => parent.Presented.IsCompleted);
                UIHandle<int> child = rig.Created[0].Child;
                Assert.That(child, Is.Not.Null);
                yield return DestructionRig.WaitFor(() => child.Presented.IsCompleted);

                rig.DestroyRoot();
                yield return DestructionRig.WaitFor(() => parent.Result.IsCompleted && child.Result.IsCompleted);
                yield return DestructionRig.Frames(3);

                Assert.That(parent.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(child.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(rig.Log.IndexOf("parent.child:OnDestroyed"), Is.LessThan(rig.Log.IndexOf("parent:OnDestroyed")), "child released before parent");
                Assert.That(rig.Created[1].DestroyedCount, Is.EqualTo(1));
                Assert.That(rig.Created[0].DestroyedCount, Is.EqualTo(1));
                rig.AssertShutdownFinishedAndIdempotent(parent);
                rig.AssertNoErrors();
            }
        }

        private static IEnumerator PooledViews()
        {
            using (DestructionRig rig = new DestructionRig(false))
            {
                UIHandle<int> pooled = rig.OpenDialog("pooled", PoolingPolicy.CacheOne);
                yield return DestructionRig.WaitFor(() => pooled.Presented.IsCompleted);
                TestUGUIView view = rig.Created[0].BoundView;
                pooled.Dismiss();
                yield return DestructionRig.WaitFor(() => pooled.Result.IsCompleted);
                UGUIBackend backend = rig.Backend;
                Transform pool = rig.Pool;
                Assert.That(backend.UGUIViews.PooledCount, Is.EqualTo(1));
                Assert.That(view.transform.parent, Is.SameAs(pool));
                UIHandle<int> visible = rig.OpenScreen("visible");
                yield return DestructionRig.WaitFor(() => visible.Presented.IsCompleted);

                rig.DestroyRoot();
                yield return DestructionRig.WaitFor(() => visible.Result.IsCompleted);
                yield return DestructionRig.Frames(3);

                Assert.That(backend.UGUIViews.PooledCount, Is.EqualTo(0), "pool entries cleared");
                Assert.That(view == null, Is.True, "pooled view GameObject destroyed");
                Assert.That(pool == null, Is.True, "pool container destroyed");
                Assert.That(visible.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                rig.AssertShutdownFinishedAndIdempotent(visible);
                rig.AssertNoErrors();
            }
        }

        private static IEnumerator ActiveTransitions()
        {
            using (DestructionRig rig = new DestructionRig(true))
            {
                UIHandle<int> hiding = rig.OpenScreen("hiding");
                yield return DestructionRig.WaitFor(() => hiding.Presented.IsCompleted);
                hiding.Dismiss();
                UIHandle<int> showing = rig.OpenDialog("showing", PoolingPolicy.Destroy);
                UGUIBackend backend = rig.Backend;
                Assert.That(backend.Fades.ActiveCount, Is.EqualTo(2), "one hide and one show fade running");

                rig.DestroyRoot();
                yield return DestructionRig.WaitFor(() => hiding.Result.IsCompleted && showing.Result.IsCompleted);
                yield return DestructionRig.Frames(5);

                Assert.That(backend.Fades.ActiveCount, Is.EqualTo(0), "transition processing stopped");
                Assert.That(hiding.Result.Result.Status, Is.EqualTo(UIResultStatus.Dismissed));
                Assert.That(showing.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                rig.AssertShutdownFinishedAndIdempotent(showing);
                rig.AssertNoErrors();
            }
        }

        // A uGUI rig with a screen ("destroy.screen") and a dialog ("destroy.dialog"), every created controller
        // recorded, and Error/Exception/Assert logs captured.
        private sealed class DestructionRig : IDisposable
        {
            private const float MaxSeconds = 5f;
            private readonly UGUITestRig m_Rig;
            private readonly List<string> m_Errors = new List<string>();
            private HybridUIRoot m_DestroyedRoot;

            public DestructionRig(bool fade)
            {
                Application.logMessageReceived += Capture;
                m_Rig = new UGUITestRig(fade);
                UIDefinition screen = m_Rig.Definition("destroy.screen", UICategory.Screen, m_Rig.Template("Screen"));
                UIDefinition dialog = m_Rig.Definition("destroy.dialog", UICategory.Dialog, m_Rig.Template("Dialog"));
                UI = m_Rig.Initialize(catalog =>
                {
                    catalog.Screen<UGUIScreenController, string, int>("destroy.screen", () => Track(new UGUIScreenController())).WithUGUIView<TestUGUIView>();
                    catalog.Dialog<UGUICounterController, string, int>("destroy.dialog", () => Track(new UGUICounterController())).WithUGUIView<TestUGUIView>();
                }, screen, dialog);
            }

            public IHybridUI UI { get; }

            public List<UGUICounterController> Created { get; } = new List<UGUICounterController>();

            public List<string> Log { get; } = new List<string>();

            public UGUIBackend Backend
            {
                get
                {
                    return m_Rig.Backend;
                }
            }

            public Transform Pool
            {
                get
                {
                    return m_Rig.Pool;
                }
            }

            public bool OpenChildOnNextScreen { get; set; }

            public UIHandle<int> OpenScreen(string data, bool openChild = false)
            {
                OpenChildOnNextScreen = openChild;
                return UI.Open<UGUIScreenController, string, int>(data);
            }

            public UIHandle<int> OpenDialog(string data, PoolingPolicy pooling)
            {
                return UI.Open<UGUICounterController, string, int>(data, new ShowOptions { Pooling = pooling });
            }

            // The real thing: Object.Destroy, deferred to the end of the frame; ShutdownAsync is not called first.
            public void DestroyRoot()
            {
                m_DestroyedRoot = m_Rig.Root;
                Object.Destroy(m_Rig.Root.gameObject);
            }

            // Proves OnDestroy ran the shutdown: the handle completed before anyone called ShutdownAsync. Calling it
            // afterwards must return the finished task and start nothing new.
            public void AssertShutdownFinishedAndIdempotent(UIHandle<int> handle)
            {
                Assert.That(m_DestroyedRoot == null, Is.True, "root GameObject destroyed");
                Assert.That(handle.Result.IsCompleted, Is.True);
                Assert.That(handle.Dismiss(), Is.False, "closing a finished UI is ignored");
                Task shutdown = m_DestroyedRoot.ShutdownAsync();
                Assert.That(shutdown.Status, Is.EqualTo(TaskStatus.RanToCompletion), shutdown.Exception == null ? "" : shutdown.Exception.ToString());
                Assert.That(m_DestroyedRoot.ShutdownAsync(), Is.SameAs(shutdown));
                Assert.That(m_DestroyedRoot.IsInitialized, Is.False);
            }

            public void AssertNoErrors()
            {
                Assert.That(m_Errors, Is.Empty, "errors or exceptions logged: " + string.Join("\n", m_Errors));
                LogAssert.NoUnexpectedReceived();
            }

            public void Dispose()
            {
                Application.logMessageReceived -= Capture;
                m_Rig.Dispose();
            }

            public static IEnumerator Frames(int count)
            {
                for (int frame = 0; frame < count; frame++)
                {
                    yield return null;
                }
            }

            // Real time, not frames: batchmode frames can be much shorter than a fade.
            public static IEnumerator WaitFor(Func<bool> condition)
            {
                float deadline = Time.realtimeSinceStartup + MaxSeconds;
                while (!condition() && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Assert.That(condition(), Is.True, "condition not met within " + MaxSeconds + " s");
            }

            private TController Track<TController>(TController controller)
                where TController : UGUICounterController
            {
                controller.Log = Log;
                if (controller is UGUIScreenController)
                {
                    controller.OpenChildWhenVisible = OpenChildOnNextScreen;
                }

                Created.Add(controller);
                return controller;
            }

            private void Capture(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    m_Errors.Add(type + ": " + message);
                }
            }
        }
    }
}
