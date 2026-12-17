using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using HybridUI.Toolkit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // UI Toolkit backend in Play Mode, with only the Toolkit backend installed (no uGUI). Same pattern as
    // UGUIPlayModeTests (ADR-0008): a nested body enumerator after the domain reload, real-time waits.
    public sealed class ToolkitPlayModeTests
    {
        private const float MaxSeconds = 5f;
        private const string Id = "toolkit.counter";

        [UnityTest]
        public IEnumerator ShowCompleteAndReuse_TypedDataAndResult()
        {
            yield return new EnterPlayMode();
            yield return ShowCompleteAndReuse();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator Unbind_LeavesNoListeners()
        {
            yield return new EnterPlayMode();
            yield return NoListenersAfterUnbind();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator FailureDuringBind_DestroysTheViewInsteadOfPoolingIt()
        {
            yield return new EnterPlayMode();
            yield return FailureDuringBind();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CloseDuringTheShowFade_SnapsAndDetaches()
        {
            yield return new EnterPlayMode();
            yield return CloseDuringFade();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator HiddenOrNonInteractableRoots_AreNotPicked()
        {
            yield return new EnterPlayMode();
            yield return PickingFollowsTheRoot();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ShowHideAndReuse_DoNotReinstantiate()
        {
            yield return new EnterPlayMode();
            yield return NoReinstantiation();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CancellingTheLifetime_CleansUpAndPools()
        {
            yield return new EnterPlayMode();
            yield return Cancellation();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator FreshViewStyledByUss_HideStartsFromTheResolvedOpacity()
        {
            yield return new EnterPlayMode();
            yield return UssOpacity();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ReusedPooledView_FadesFromZeroEachShowAndFromOneEachHide()
        {
            yield return new EnterPlayMode();
            yield return PooledOpacity();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator DestroyingTheRoot_ClosesAndReleasesToolkitViews()
        {
            yield return new EnterPlayMode();
            yield return RootDestruction();
            yield return new ExitPlayMode();
        }

        private static IEnumerator ShowCompleteAndReuse()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                Assert.That(rig.Root.GetComponentInChildren<HybridUI.UGUI.UGUIBackendRoot>(), Is.Null, "Toolkit only");
                ShowOptions cacheOne = new ShowOptions { Pooling = PoolingPolicy.CacheOne };
                Assert.That(ui.Explain<ToolkitCounterController>(cacheOne).ToString(), Does.Contain("Toolkit"));

                UIHandle<int> first = ui.Open<ToolkitCounterController, string, int>("first", cacheOne);
                yield return WaitFor(() => first.Presented.IsCompleted);
                TestToolkitView view = created[0].BoundView;
                Assert.That(view.Tree.parent, Is.SameAs(rig.Layer("dialog").rootVisualElement));
                Assert.That(view.Tree.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(view.Tree.style.opacity.value, Is.EqualTo(1f));
                Assert.That(view.RenderRoot.Blocker.style.display.value, Is.EqualTo(DisplayStyle.None), "interactable");
                Assert.That(view.Shown, Is.EqualTo("first"));

                view.SubmitButton();
                yield return WaitFor(() => first.Result.IsCompleted);

                Assert.That(first.Result.Result.Status, Is.EqualTo(UIResultStatus.Completed));
                Assert.That(first.Result.Result.Value, Is.EqualTo(5), "typed result: length of the typed data");
                Assert.That(view.Tree.parent, Is.Null, "detached");
                Assert.That(rig.Backend.ToolkitViews.IsPooled(view), Is.True);
                Assert.That(view.Shown, Is.Null, "display state reset on unbind");

                UIHandle<int> second = ui.Open<ToolkitCounterController, string, int>("second!", cacheOne);
                yield return WaitFor(() => second.Presented.IsCompleted);
                Assert.That(created[1].BoundView, Is.SameAs(view), "the pooled view is reused");
                Assert.That(view.Shown, Is.EqualTo("second!"), "the second instance's data only");
                second.Dismiss();
                yield return WaitFor(() => second.Result.IsCompleted);
                Assert.That(second.Result.Result.Status, Is.EqualTo(UIResultStatus.Dismissed));
            }
        }

        private static IEnumerator NoListenersAfterUnbind()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig())
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("x", new ShowOptions { Pooling = PoolingPolicy.CacheOne });
                yield return WaitFor(() => handle.Presented.IsCompleted);
                TestToolkitView view = created[0].BoundView;
                Assert.That(view.HasClickedSubscribers, Is.True);
                Assert.That(view.ButtonCallbackAttached, Is.True);

                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);

                Assert.That(view.ButtonCallbackAttached, Is.False, "the view removed its widget callback");
                Assert.That(view.HasClickedSubscribers, Is.False, "the controller unsubscribed from the view");
            }
        }

        private static IEnumerator FailureDuringBind()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig())
            {
                IHybridUI ui = Initialize(rig, created, true);
                LogAssert.Expect(LogType.Error, new Regex("HybridUI '" + Id + "' #\\d+ failed"));

                UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("x", new ShowOptions { Pooling = PoolingPolicy.CacheOne });
                yield return WaitFor(() => handle.Result.IsCompleted);
                TestToolkitView view = created[0].BoundView;

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Failed));
                Assert.That(rig.Backend.ToolkitViews.DestroyedCount, Is.EqualTo(1), "the view was destroyed");
                Assert.That(rig.Backend.ToolkitViews.PooledCount, Is.EqualTo(0));
                Assert.That(view.Tree.parent, Is.Null);
            }
        }

        private static IEnumerator CloseDuringFade()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("x");
                Assert.That(handle.State, Is.EqualTo(UIState.Showing));
                Assert.That(rig.Backend.Fades.ActiveCount, Is.EqualTo(1));
                TestToolkitView view = created[0].BoundView;

                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Dismissed));
                Assert.That(rig.Backend.Fades.ActiveCount, Is.EqualTo(0));
                Assert.That(view.Tree.parent, Is.Null);
                Assert.That(view.Tree.style.display.value, Is.EqualTo(DisplayStyle.None));
            }
        }

        private static IEnumerator PickingFollowsTheRoot()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig())
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("x");
                yield return WaitFor(() => handle.Presented.IsCompleted);
                yield return Frames(3);
                TestToolkitView view = created[0].BoundView;
                IPanel panel = rig.Layer("dialog").rootVisualElement.panel;
                Vector2 point = view.Button.worldBound.center;
                IRenderRoot root = view.Roots[0];

                Assert.That(panel.Pick(point), Is.SameAs(view.Button), "visible and interactable: the button is picked");

                root.SetInteractable(false);
                yield return Frames(3);
                Assert.That(panel.Pick(point), Is.SameAs(view.RenderRoot.Blocker), "BlockInput: the blocker is picked, not the button");

                root.SetInteractable(true);
                root.SetVisible(false);
                yield return Frames(3);
                VisualElement hiddenPick = panel.Pick(point);
                Assert.That(hiddenPick, Is.Not.SameAs(view.Button), "Hide: the button is not picked");
                Assert.That(hiddenPick, Is.Not.SameAs(view.RenderRoot.Blocker));

                root.SetVisible(true);
                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);
            }
        }

        private static IEnumerator NoReinstantiation()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                ShowOptions cacheOne = new ShowOptions { Pooling = PoolingPolicy.CacheOne };
                VisualElement firstTree = null;
                for (int round = 0; round < 3; round++)
                {
                    UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("round" + round, cacheOne);
                    yield return WaitFor(() => handle.Presented.IsCompleted);
                    TestToolkitView view = created[round].BoundView;
                    view.Roots[0].SetVisible(false);
                    view.Roots[0].SetVisible(true);
                    if (firstTree == null)
                    {
                        firstTree = view.Tree;
                    }

                    Assert.That(view.Tree, Is.SameAs(firstTree));
                    handle.Dismiss();
                    yield return WaitFor(() => handle.Result.IsCompleted);
                }

                Assert.That(rig.Backend.ToolkitViews.InstantiatedCount, Is.EqualTo(1), "one UXML clone for three presentations");
                Assert.That(created[0].BoundView.CreatedCount, Is.EqualTo(1));
            }
        }

        private static IEnumerator Cancellation()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig(true))
            using (CancellationTokenSource lifetime = new CancellationTokenSource())
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("x", new ShowOptions { Pooling = PoolingPolicy.CacheOne }, lifetime.Token);
                yield return WaitFor(() => handle.Presented.IsCompleted);
                TestToolkitView view = created[0].BoundView;

                lifetime.Cancel();
                yield return WaitFor(() => handle.Result.IsCompleted);

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Cancelled));
                Assert.That(created[0].DestroyedCount, Is.EqualTo(1));
                Assert.That(view.Tree.parent, Is.Null, "detached");
                Assert.That(rig.Backend.ToolkitViews.IsPooled(view), Is.True, "a clean cancellation pools the view");
                Assert.That(view.HasClickedSubscribers, Is.False);
            }
        }

        private static IEnumerator RootDestruction()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            List<string> errors = new List<string>();
            Application.LogCallback capture = (message, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    errors.Add(type + ": " + message);
                }
            };
            Application.logMessageReceived += capture;
            using (ToolkitTestRig rig = new ToolkitTestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                ShowOptions cacheOne = new ShowOptions { Pooling = PoolingPolicy.CacheOne };
                UIHandle<int> pooled = ui.Open<ToolkitCounterController, string, int>("pooled", cacheOne);
                yield return WaitFor(() => pooled.Presented.IsCompleted);
                pooled.Dismiss();
                UIHandle<int> visible = ui.Open<ToolkitCounterController, string, int>("visible");
                yield return WaitFor(() => pooled.Result.IsCompleted && visible.Presented.IsCompleted);
                ToolkitBackend backend = rig.Backend;
                HybridUIRoot root = rig.Root;
                TestToolkitView visibleView = created[1].BoundView;
                Assert.That(backend.ToolkitViews.PooledCount, Is.EqualTo(1));

                Object.Destroy(root.gameObject);
                yield return WaitFor(() => visible.Result.IsCompleted);
                yield return Frames(3);

                Assert.That(root == null, Is.True);
                Assert.That(visible.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(created[1].DestroyedCount, Is.EqualTo(1));
                Assert.That(visibleView.Tree.parent, Is.Null, "detached");
                Assert.That(backend.ToolkitViews.PooledCount, Is.EqualTo(0), "pool cleared");
                Task shutdown = root.ShutdownAsync();
                Assert.That(shutdown.Status, Is.EqualTo(TaskStatus.RanToCompletion));
            }

            Application.logMessageReceived -= capture;
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        // A view root whose opacity comes from USS only (no inline value): the hide fade must start there.
        private static IEnumerator UssOpacity()
        {
            using (ToolkitTestRig rig = new ToolkitTestRig())
            {
                UIDefinition definition = rig.Definition(Id, UICategory.Dialog);
                TestToolkitView view = (TestToolkitView)rig.Backend.Views.LeaseAsync(definition, () => new TestToolkitView(), CancellationToken.None).Result;
                StyleSheet sheet = UnityEditor.AssetDatabase.LoadAssetAtPath<StyleSheet>(ToolkitTestRig.Folder + "TestOpacity.uss");
                view.Tree.styleSheets.Add(sheet);
                view.Tree.AddToClassList("hybridui-test-half");
                rig.Layer("dialog").rootVisualElement.Add(view.Tree);
                yield return WaitFor(() => Mathf.Approximately(view.Tree.resolvedStyle.opacity, 0.5f));
                Assert.That(view.Tree.style.opacity.keyword, Is.Not.EqualTo(StyleKeyword.Undefined), "no inline value");

                Assert.That(ToolkitFadeTransitionPlayer.CurrentOpacity(view.Tree), Is.EqualTo(0.5f).Within(0.001f));
                ToolkitFadeTransitionPlayer fades = new ToolkitFadeTransitionPlayer(0.2f);
                fades.PlayAsync(view, ToolkitFadeTransitionPlayer.Fade, UITransitionDirection.Hide, CancellationToken.None);
                Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0.5f).Within(0.001f), "no jump to 1");
                fades.Advance(0.1f);
                Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0.25f).Within(0.001f));
                rig.Backend.Views.Return(definition, view, false);
            }
        }

        private static IEnumerator PooledOpacity()
        {
            List<ToolkitCounterController> created = new List<ToolkitCounterController>();
            using (ToolkitTestRig rig = new ToolkitTestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                ShowOptions cacheOne = new ShowOptions { Pooling = PoolingPolicy.CacheOne };
                for (int round = 0; round < 3; round++)
                {
                    UIHandle<int> handle = ui.Open<ToolkitCounterController, string, int>("round" + round, cacheOne);
                    TestToolkitView view = created[round].BoundView;
                    Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0f), "show starts at 0, round " + round);
                    yield return WaitFor(() => handle.Presented.IsCompleted);
                    Assert.That(view.Tree.style.opacity.value, Is.EqualTo(1f));

                    handle.Close(1);
                    Assert.That(handle.State, Is.EqualTo(UIState.Hiding));
                    Assert.That(view.Tree.style.opacity.value, Is.EqualTo(1f), "hide starts at the shown value");
                    yield return WaitFor(() => handle.Result.IsCompleted);
                    Assert.That(view.Tree.style.opacity.value, Is.EqualTo(0f));
                }

                Assert.That(rig.Backend.ToolkitViews.InstantiatedCount, Is.EqualTo(1));
            }
        }

        private static IHybridUI Initialize(ToolkitTestRig rig, List<ToolkitCounterController> created, bool throwInBound = false)
        {
            UIDefinition definition = rig.Definition(Id, UICategory.Dialog);
            return rig.Initialize(catalog => catalog.Dialog<ToolkitCounterController, string, int>(Id, () =>
            {
                ToolkitCounterController controller = new ToolkitCounterController { ThrowInBound = throwInBound };
                created.Add(controller);
                return controller;
            }).WithToolkitView(() => new TestToolkitView()), definition);
        }

        private static IEnumerator Frames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

        // Real time, not frames: batchmode frames can be much shorter than a fade.
        private static IEnumerator WaitFor(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + MaxSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, "condition not met within " + MaxSeconds + " s");
        }
    }
}
