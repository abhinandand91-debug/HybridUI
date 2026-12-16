using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HybridUI.Core;
using HybridUI.Tests.Fixtures;
using HybridUI.UGUI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    // uGUI backend in Play Mode (ADR-0008: EditMode tests that enter Play Mode). Entering Play Mode reloads the
    // domain, so each test body is a separate enumerator that starts after the reload, and waits are frame loops
    // (Test Framework 1.1 on 2022.3 lets EditMode tests yield only null).
    public sealed class UGUIPlayModeTests
    {
        private const float MaxSeconds = 5f;
        private const string Id = "ugui.counter";

        [UnityTest]
        public IEnumerator ShowCompleteAndReuse_ThroughTheFacade()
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
        public IEnumerator SceneUnload_ClosesThatScenesScopeOnly()
        {
            yield return new EnterPlayMode();
            yield return SceneUnload();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CloseDuringTheShowFade_SnapsToHidden()
        {
            yield return new EnterPlayMode();
            yield return CloseDuringFade();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator HybridUIRootUpdate_TicksVisibleControllers()
        {
            yield return new EnterPlayMode();
            yield return RootTicks();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator HiddenOrNonInteractableRoots_ReceiveNoRaycasts()
        {
            yield return new EnterPlayMode();
            yield return RaycastsFollowTheRoot();
            yield return new ExitPlayMode();
        }

        private static IEnumerator ShowCompleteAndReuse()
        {
            List<UGUICounterController> created = new List<UGUICounterController>();
            using (UGUITestRig rig = new UGUITestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                ShowOptions cacheOne = new ShowOptions { Pooling = PoolingPolicy.CacheOne };
                UIHandle<int> first = ui.Open<UGUICounterController, string, int>("first", cacheOne);
                yield return WaitFor(() => first.Presented.IsCompleted);
                TestUGUIView view = created[0].BoundView;
                CanvasGroup group = view.GetComponent<CanvasGroup>();
                Assert.That(view.transform.parent, Is.SameAs(rig.Layer("dialog").transform));
                Assert.That(view.GetComponent<Canvas>().overrideSorting, Is.True);
                Assert.That(view.GetComponent<Canvas>().sortingOrder, Is.EqualTo(100));
                Assert.That(view.GetComponent<Canvas>().enabled, Is.True);
                Assert.That(group.alpha, Is.EqualTo(1f));
                Assert.That(group.interactable, Is.True);
                Assert.That(view.Shown, Is.EqualTo("first"));

                view.Button.onClick.Invoke();
                yield return WaitFor(() => first.Result.IsCompleted);

                Assert.That(first.Result.Result.Status, Is.EqualTo(UIResultStatus.Completed));
                Assert.That(first.Result.Result.Value, Is.EqualTo(5));
                Assert.That(view.transform.parent, Is.SameAs(rig.Pool));
                Assert.That(view.gameObject.activeInHierarchy, Is.False);
                Assert.That(view.Shown, Is.Null);

                UIHandle<int> second = ui.Open<UGUICounterController, string, int>("second!", cacheOne);
                yield return WaitFor(() => second.Presented.IsCompleted);
                Assert.That(created[1].BoundView, Is.SameAs(view), "the pooled view is reused");
                Assert.That(view.Shown, Is.EqualTo("second!"));
                second.Dismiss();
                yield return WaitFor(() => second.Result.IsCompleted);
            }
        }

        private static IEnumerator NoListenersAfterUnbind()
        {
            List<UGUICounterController> created = new List<UGUICounterController>();
            using (UGUITestRig rig = new UGUITestRig())
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<UGUICounterController, string, int>("x", new ShowOptions { Pooling = PoolingPolicy.CacheOne });
                yield return WaitFor(() => handle.Presented.IsCompleted);
                TestUGUIView view = created[0].BoundView;
                Assert.That(view.HasClickedSubscribers, Is.True);

                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);
                view.Button.onClick.Invoke();

                Assert.That(view.ClicksHandled, Is.EqualTo(0), "the view removed its widget callback");
                Assert.That(view.HasClickedSubscribers, Is.False, "the controller unsubscribed from the view");
            }
        }

        private static IEnumerator FailureDuringBind()
        {
            List<UGUICounterController> created = new List<UGUICounterController>();
            using (UGUITestRig rig = new UGUITestRig())
            {
                IHybridUI ui = Initialize(rig, created, true);
                LogAssert.Expect(LogType.Error, new Regex("HybridUI '" + Id + "' #\\d+ failed"));

                UIHandle<int> handle = ui.Open<UGUICounterController, string, int>("x", new ShowOptions { Pooling = PoolingPolicy.CacheOne });
                yield return WaitFor(() => handle.Result.IsCompleted);
                TestUGUIView view = created[0].BoundView;
                yield return null;

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Failed));
                Assert.That(view == null, Is.True, "the view was destroyed");
                Assert.That(rig.Backend.UGUIViews.PooledCount, Is.EqualTo(0));
            }
        }

        private static IEnumerator SceneUnload()
        {
            List<UGUICounterController> created = new List<UGUICounterController>();
            using (UGUITestRig rig = new UGUITestRig())
            {
                IHybridUI ui = Initialize(rig, created);
                Scene level = SceneManager.CreateScene("HybridUILevel");
                UIHandle<int> sceneUI = ui.Open<UGUICounterController, string, int>("scene", new ShowOptions { Scope = UIScopeId.ForScene(level) });
                UIHandle<int> rootUI = ui.Open<UGUICounterController, string, int>("root");
                yield return WaitFor(() => sceneUI.Presented.IsCompleted && rootUI.Presented.IsCompleted);

                AsyncOperation unload = SceneManager.UnloadSceneAsync(level);
                yield return WaitFor(() => unload.isDone && sceneUI.Result.IsCompleted);

                Assert.That(sceneUI.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(rootUI.State, Is.EqualTo(UIState.Visible));
                rootUI.Dismiss();
                yield return WaitFor(() => rootUI.Result.IsCompleted);
            }
        }

        private static IEnumerator CloseDuringFade()
        {
            List<UGUICounterController> created = new List<UGUICounterController>();
            using (UGUITestRig rig = new UGUITestRig(true))
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<UGUICounterController, string, int>("x");
                yield return null;
                Assert.That(handle.State, Is.EqualTo(UIState.Showing));
                TestUGUIView view = created[0].BoundView;

                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);

                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Dismissed));
                Assert.That(view == null || view.GetComponent<CanvasGroup>().alpha == 0f, Is.True);
                Assert.That(rig.Backend.Fades.ActiveCount, Is.EqualTo(0));
            }
        }

        private static IEnumerator RootTicks()
        {
            UGUITickingController ticking = new UGUITickingController();
            using (UGUITestRig rig = new UGUITestRig())
            {
                UIDefinition definition = rig.Definition(Id, UICategory.Dialog, rig.Template("Counter"));
                IHybridUI ui = rig.Initialize(catalog => catalog.Dialog<UGUITickingController, string, int>(Id, () => ticking).WithUGUIView<TestUGUIView>(), definition);
                UIHandle<int> handle = ui.Open<UGUITickingController, string, int>("x");
                yield return WaitFor(() => handle.Presented.IsCompleted);
                int ticksAtVisible = ticking.Ticks;

                yield return null;
                yield return null;

                Assert.That(ticking.Ticks, Is.GreaterThan(ticksAtVisible));
                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);
                int ticksAtClose = ticking.Ticks;
                yield return null;
                Assert.That(ticking.Ticks, Is.EqualTo(ticksAtClose));
            }
        }

        private static IEnumerator RaycastsFollowTheRoot()
        {
            List<UGUICounterController> created = new List<UGUICounterController>();
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem));
            using (UGUITestRig rig = new UGUITestRig())
            {
                IHybridUI ui = Initialize(rig, created);
                UIHandle<int> handle = ui.Open<UGUICounterController, string, int>("x");
                yield return WaitFor(() => handle.Presented.IsCompleted);
                yield return null;
                TestUGUIView view = created[0].BoundView;
                IRenderRoot root = view.Roots[0];

                Assert.That(HitsButton(view), Is.True, "visible and interactable: hit");
                root.SetInteractable(false);
                Assert.That(HitsButton(view), Is.False, "BlockInput: no hit");
                root.SetInteractable(true);
                root.SetVisible(false);
                Assert.That(HitsButton(view), Is.False, "Hide: no hit");
                root.SetVisible(true);

                handle.Dismiss();
                yield return WaitFor(() => handle.Result.IsCompleted);
            }

            Object.Destroy(eventSystem);
        }

        private static bool HitsButton(TestUGUIView view)
        {
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            pointer.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            foreach (RaycastResult result in results)
            {
                if (result.gameObject == view.Button.gameObject)
                {
                    return true;
                }
            }

            return false;
        }

        private static IHybridUI Initialize(UGUITestRig rig, List<UGUICounterController> created, bool throwInBound = false)
        {
            UIDefinition definition = rig.Definition(Id, UICategory.Dialog, rig.Template("Counter"));
            return rig.Initialize(catalog => catalog.Dialog<UGUICounterController, string, int>(Id, () =>
            {
                UGUICounterController controller = new UGUICounterController { ThrowInBound = throwInBound };
                created.Add(controller);
                return controller;
            }).WithUGUIView<TestUGUIView>(), definition);
        }

        // Real time, not frames: batchmode frames can be much shorter than a fade.
        private static IEnumerator WaitFor(System.Func<bool> condition)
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
