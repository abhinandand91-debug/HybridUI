using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;
using HybridUI.Samples;
using HybridUI.Samples.Editor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HybridUI.Tests
{
    // Phase 1 step 8: one logical screen (the sample confirm screen and dialog, one controller each, IConfirmView) on
    // uGUI alone, UI Toolkit alone and both installed. Same pattern as UGUIPlayModeTests (ADR-0008).
    public sealed class HybridPlayModeTests
    {
        private const float MaxSeconds = 5f;

        [UnityTest]
        public IEnumerator SameScreen_EachBackendAlone_SameDataResultAndLifecycle()
        {
            yield return new EnterPlayMode();
            yield return EachBackendAlone();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothInstalled_ChoosesByCategoryAndHonoursOverrides()
        {
            yield return new EnterPlayMode();
            yield return Choice();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothInstalled_SameResultContractOnEachBackend()
        {
            yield return new EnterPlayMode();
            yield return ResultContract();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothInstalled_HigherLayerReceivesInputAcrossBackends()
        {
            yield return new EnterPlayMode();
            yield return InputAcrossBackends();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothBackendsInOneLayer_WarnOnce()
        {
            yield return new EnterPlayMode();
            yield return SameLayerWarning();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothInstalled_DestroyingTheRoot_ClosesAndReleasesBoth()
        {
            yield return new EnterPlayMode();
            yield return RootDestruction();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator VerificationScene_OpensAndCompletesOnEachBackend()
        {
            yield return new EnterPlayMode();
            yield return VerificationScene();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BothInstalled_ShutdownAsync_ClosesBoth()
        {
            yield return new EnterPlayMode();
            yield return Shutdown();
            yield return new ExitPlayMode();
        }

        private static IEnumerator EachBackendAlone()
        {
            List<string> hooksByBackend = new List<string>();
            for (int backendIndex = 0; backendIndex < 2; backendIndex++)
            {
                bool useUGUI = backendIndex == 0;
                using (HybridTestRig rig = new HybridTestRig(true, PoolingPolicy.CacheOne))
                {
                    IHybridUI ui = rig.Initialize(useUGUI, !useUGUI);
                    UIHandle<bool> first = ui.Open<VerificationScreen, string, bool>("hello");
                    yield return WaitFor(() => first.Presented.IsCompleted);
                    IConfirmView view = rig.Created[0].BoundView;
                    Assert.That(useUGUI ? view is ConfirmViewUGUI : view is ConfirmViewToolkit, Is.True, "view of the installed backend");
                    Assert.That(Message(view), Is.EqualTo("hello"));

                    PressConfirm(view);
                    yield return WaitFor(() => first.Result.IsCompleted);
                    Assert.That(first.Result.Result.Status, Is.EqualTo(UIResultStatus.Completed));
                    Assert.That(first.Result.Result.Value, Is.True);
                    Assert.That(HasSubscribers(view), Is.False, "the controller unsubscribed");
                    Assert.That(Message(view), Is.Empty, "display state reset");

                    UIHandle<bool> second = ui.Open<VerificationScreen, string, bool>("again");
                    yield return WaitFor(() => second.Presented.IsCompleted);
                    Assert.That(rig.Created[1].BoundView, Is.SameAs(view), "CacheOne reuses the view");
                    Assert.That(Message(view), Is.EqualTo("again"));
                    second.Dismiss();
                    yield return WaitFor(() => second.Result.IsCompleted);
                    hooksByBackend.Add(string.Join(",", rig.Created[0].Hooks));
                }
            }

            Assert.That(hooksByBackend[0], Is.EqualTo("Created,Bound,Showing,Visible,Hiding,Hidden,Unbinding,Destroyed"));
            Assert.That(hooksByBackend[1], Is.EqualTo(hooksByBackend[0]), "same lifecycle on both backends");
        }

        private static IEnumerator Choice()
        {
            using (HybridTestRig rig = new HybridTestRig())
            {
                IHybridUI ui = rig.Initialize();
                LogAssert.Expect(LogType.Warning, new Regex("layer 'screen' has uGUI and UI Toolkit views"));
                UIHandle<bool> screen = ui.Open<VerificationScreen, string, bool>("screen");
                UIHandle<bool> dialog = ui.Open<VerificationDialog, string, bool>("dialog");
                UIHandle<bool> overridden = ui.Open<VerificationScreen, string, bool>("override", new ShowOptions { Backend = UIBackendKind.Toolkit });
                yield return WaitFor(() => screen.Presented.IsCompleted && dialog.Presented.IsCompleted && overridden.Presented.IsCompleted);

                Assert.That(rig.Created[0].BoundView, Is.InstanceOf<ConfirmViewUGUI>(), "screen: project default uGUI");
                Assert.That(rig.Created[1].BoundView, Is.InstanceOf<ConfirmViewToolkit>(), "dialog: category default UI Toolkit");
                Assert.That(rig.Created[2].BoundView, Is.InstanceOf<ConfirmViewToolkit>(), "request override");
                Assert.That(ui.Explain<VerificationScreen>().ToString(), Does.Contain("ProjectDefault"));
                Assert.That(ui.Explain<VerificationDialog>().ToString(), Does.Contain("CategoryDefault"));
                ui.CloseAll();
                yield return WaitFor(() => screen.Result.IsCompleted && dialog.Result.IsCompleted && overridden.Result.IsCompleted);

                TestAssetScope.Edit(rig.ScreenDefinition, serialized =>
                {
                    TestAssetScope.SetOptional(serialized.FindProperty("m_ForcedBackend"), (int)UIBackendKind.Toolkit);
                });
                UIHandle<bool> forced = ui.Open<VerificationScreen, string, bool>("forced");
                yield return WaitFor(() => forced.Presented.IsCompleted);
                Assert.That(rig.Created[3].BoundView, Is.InstanceOf<ConfirmViewToolkit>(), "definition override");
                forced.Dismiss();
                yield return WaitFor(() => forced.Result.IsCompleted);
            }
        }

        private static IEnumerator ResultContract()
        {
            UIBackendKind[] backends = { UIBackendKind.UGUI, UIBackendKind.Toolkit };
            List<string> outcomes = new List<string>();
            using (HybridTestRig rig = new HybridTestRig(true))
            {
                IHybridUI ui = rig.Initialize();
                foreach (UIBackendKind backend in backends)
                {
                    ShowOptions options = new ShowOptions { Backend = backend };
                    UIHandle<bool> completed = ui.Open<VerificationDialog, string, bool>("complete", options);
                    yield return WaitFor(() => completed.Presented.IsCompleted);
                    PressCancel(rig.Created[rig.Created.Count - 1].BoundView);
                    yield return WaitFor(() => completed.Result.IsCompleted);

                    UIHandle<bool> dismissed = ui.Open<VerificationDialog, string, bool>("dismiss", options);
                    yield return WaitFor(() => dismissed.Presented.IsCompleted);
                    dismissed.Dismiss();
                    yield return WaitFor(() => dismissed.Result.IsCompleted);

                    using (CancellationTokenSource lifetime = new CancellationTokenSource())
                    {
                        UIHandle<bool> cancelled = ui.Open<VerificationDialog, string, bool>("cancel", options, lifetime.Token);
                        yield return WaitFor(() => cancelled.Presented.IsCompleted);
                        lifetime.Cancel();
                        yield return WaitFor(() => cancelled.Result.IsCompleted);
                        outcomes.Add(Describe(completed) + "|" + Describe(dismissed) + "|" + Describe(cancelled));
                    }
                }
            }

            Assert.That(outcomes[0], Is.EqualTo("Completed:False|Dismissed:False|Cancelled:False"));
            Assert.That(outcomes[1], Is.EqualTo(outcomes[0]), "same result contract on both backends");
        }

        private static IEnumerator InputAcrossBackends()
        {
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            using (HybridTestRig rig = new HybridTestRig())
            {
                IHybridUI ui = rig.Initialize();
                UIHandle<bool> uguiScreen = ui.Open<VerificationScreen, string, bool>("ugui screen");
                UIHandle<bool> toolkitDialog = ui.Open<VerificationDialog, string, bool>("toolkit dialog");
                yield return WaitFor(() => uguiScreen.Presented.IsCompleted && toolkitDialog.Presented.IsCompleted);
                yield return Frames(3);
                RaycastResult top = FirstHit();
                Assert.That(top.module, Is.InstanceOf<PanelRaycaster>(), "Toolkit dialog (order 100) above the uGUI screen (order 0): " + DescribeHits());

                toolkitDialog.Dismiss();
                uguiScreen.Dismiss();
                yield return WaitFor(() => uguiScreen.Result.IsCompleted && toolkitDialog.Result.IsCompleted);

                UIHandle<bool> toolkitScreen = ui.Open<VerificationScreen, string, bool>("toolkit screen", new ShowOptions { Backend = UIBackendKind.Toolkit });
                UIHandle<bool> uguiDialog = ui.Open<VerificationDialog, string, bool>("ugui dialog", new ShowOptions { Backend = UIBackendKind.UGUI });
                yield return WaitFor(() => toolkitScreen.Presented.IsCompleted && uguiDialog.Presented.IsCompleted);
                yield return Frames(3);
                ConfirmViewUGUI dialogView = (ConfirmViewUGUI)rig.Created[3].BoundView;
                top = FirstHit();
                Assert.That(top.module, Is.InstanceOf<GraphicRaycaster>(), "uGUI dialog above the Toolkit screen: " + DescribeHits());
                Assert.That(top.gameObject.transform.IsChildOf(dialogView.transform), Is.True);

                toolkitScreen.Dismiss();
                uguiDialog.Dismiss();
                yield return WaitFor(() => toolkitScreen.Result.IsCompleted && uguiDialog.Result.IsCompleted);
            }

            Object.Destroy(eventSystem);
        }

        private static IEnumerator SameLayerWarning()
        {
            int warnings = 0;
            Application.LogCallback count = (message, stackTrace, type) =>
            {
                if (type == LogType.Warning && message.Contains("has uGUI and UI Toolkit views attached at once"))
                {
                    warnings++;
                }
            };
            Application.logMessageReceived += count;
            using (HybridTestRig rig = new HybridTestRig())
            {
                IHybridUI ui = rig.Initialize();
                LogAssert.Expect(LogType.Warning, new Regex("layer 'screen' has uGUI and UI Toolkit views attached at once"));
                UIHandle<bool> ugui = ui.Open<VerificationScreen, string, bool>("a", new ShowOptions { Backend = UIBackendKind.UGUI });
                UIHandle<bool> toolkit = ui.Open<VerificationScreen, string, bool>("b", new ShowOptions { Backend = UIBackendKind.Toolkit });
                UIHandle<bool> again = ui.Open<VerificationScreen, string, bool>("c", new ShowOptions { Backend = UIBackendKind.UGUI });
                yield return WaitFor(() => ugui.Presented.IsCompleted && toolkit.Presented.IsCompleted && again.Presented.IsCompleted);
                ui.CloseAll();
                yield return WaitFor(() => ugui.Result.IsCompleted && toolkit.Result.IsCompleted && again.Result.IsCompleted);
                UIHandle<bool> dialogAlone = ui.Open<VerificationDialog, string, bool>("dialog layer, one backend");
                yield return WaitFor(() => dialogAlone.Presented.IsCompleted);
                dialogAlone.Dismiss();
                yield return WaitFor(() => dialogAlone.Result.IsCompleted);
            }

            Application.logMessageReceived -= count;
            Assert.That(warnings, Is.EqualTo(1), "once per layer, only for a layer with both backends");
        }

        private static IEnumerator RootDestruction()
        {
            List<string> errors = new List<string>();
            Application.LogCallback capture = (message, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    errors.Add(type + ": " + message);
                }
            };
            Application.logMessageReceived += capture;
            using (HybridTestRig rig = new HybridTestRig(true, PoolingPolicy.CacheOne))
            {
                IHybridUI ui = rig.Initialize();
                UIHandle<bool> pooledScreen = ui.Open<VerificationScreen, string, bool>("pooled screen");
                UIHandle<bool> pooledDialog = ui.Open<VerificationDialog, string, bool>("pooled dialog");
                yield return WaitFor(() => pooledScreen.Presented.IsCompleted && pooledDialog.Presented.IsCompleted);
                pooledScreen.Dismiss();
                pooledDialog.Dismiss();
                yield return WaitFor(() => pooledScreen.Result.IsCompleted && pooledDialog.Result.IsCompleted);
                UIHandle<bool> screen = ui.Open<VerificationScreen, string, bool>("screen");
                UIHandle<bool> dialog = ui.Open<VerificationDialog, string, bool>("dialog");
                yield return WaitFor(() => screen.Presented.IsCompleted && dialog.Presented.IsCompleted);
                UIHandle<bool> screenPooledAgain = ui.Open<VerificationScreen, string, bool>("second screen");
                yield return WaitFor(() => screenPooledAgain.Presented.IsCompleted);
                HybridUIRoot root = rig.Root;
                ConfirmViewUGUI screenView = (ConfirmViewUGUI)rig.Created[2].BoundView;
                ConfirmViewToolkit dialogView = (ConfirmViewToolkit)rig.Created[3].BoundView;
                Assert.That(rig.UGUI.UGUIViews.PooledCount + rig.Toolkit.ToolkitViews.PooledCount, Is.EqualTo(0), "pooled views are in use");
                screenPooledAgain.Dismiss();
                yield return WaitFor(() => screenPooledAgain.Result.IsCompleted);
                Assert.That(rig.UGUI.UGUIViews.PooledCount, Is.EqualTo(1));

                Object.Destroy(root.gameObject);
                yield return WaitFor(() => screen.Result.IsCompleted && dialog.Result.IsCompleted);
                yield return Frames(3);

                Assert.That(root == null, Is.True);
                Assert.That(screen.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(dialog.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(screenView == null, Is.True, "uGUI view destroyed");
                Assert.That(dialogView.RenderRoot.Tree.parent, Is.Null, "Toolkit view detached");
                Assert.That(rig.UGUI.UGUIViews.PooledCount, Is.EqualTo(0));
                Assert.That(rig.Toolkit.ToolkitViews.PooledCount, Is.EqualTo(0));
                Assert.That(root.ShutdownAsync().Status, Is.EqualTo(TaskStatus.RanToCompletion));
            }

            Application.logMessageReceived -= capture;
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        // The scene built by HybridVerificationBaker, loaded additively: its panel installs both backends in Start.
        private static IEnumerator VerificationScene()
        {
            AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(HybridVerificationBaker.ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return WaitFor(() => load.isDone);
            Scene scene = SceneManager.GetSceneByPath(HybridVerificationBaker.ScenePath);
            HybridVerificationPanel panel = null;
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (panel == null)
                {
                    panel = rootObject.GetComponent<HybridVerificationPanel>();
                }
            }

            Assert.That(panel, Is.Not.Null);
            yield return WaitFor(() => panel.UI != null);
            UIBackendKind[] backends = { UIBackendKind.UGUI, UIBackendKind.Toolkit };
            foreach (UIBackendKind backend in backends)
            {
                UIHandle<bool> handle = panel.UI.Open<VerificationScreen, string, bool>("scene " + backend, new ShowOptions { Backend = backend });
                yield return WaitFor(() => handle.Presented.IsCompleted);
                IConfirmView view = panel.LastController.BoundView;
                Assert.That(backend == UIBackendKind.UGUI ? view is ConfirmViewUGUI : view is ConfirmViewToolkit, Is.True, backend.ToString());
                PressConfirm(view);
                yield return WaitFor(() => handle.Result.IsCompleted);
                Assert.That(handle.Result.Result.Status, Is.EqualTo(UIResultStatus.Completed), backend.ToString());
                Assert.That(handle.Result.Result.Value, Is.True);
            }

            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
            yield return WaitFor(() => unload.isDone);
        }

        private static IEnumerator Shutdown()
        {
            using (HybridTestRig rig = new HybridTestRig(true))
            {
                IHybridUI ui = rig.Initialize();
                UIHandle<bool> screen = ui.Open<VerificationScreen, string, bool>("screen");
                UIHandle<bool> dialog = ui.Open<VerificationDialog, string, bool>("dialog");
                yield return WaitFor(() => screen.Presented.IsCompleted && dialog.Presented.IsCompleted);

                Task shutdown = rig.Root.ShutdownAsync();
                yield return WaitFor(() => shutdown.IsCompleted);

                Assert.That(shutdown.Status, Is.EqualTo(TaskStatus.RanToCompletion));
                Assert.That(screen.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(dialog.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(rig.Created[0].Hooks, Has.Member("Destroyed"));
                Assert.That(rig.Created[1].Hooks, Has.Member("Destroyed"));
            }
        }

        private static string Describe(UIHandle<bool> handle)
        {
            UIResult<bool> result = handle.Result.Result;
            return result.Status + ":" + result.Value;
        }

        private static string Message(IConfirmView view)
        {
            ConfirmViewUGUI ugui = view as ConfirmViewUGUI;
            if (ugui != null)
            {
                return ugui.Message;
            }

            return ((ConfirmViewToolkit)view).Message;
        }

        private static bool HasSubscribers(IConfirmView view)
        {
            ConfirmViewUGUI ugui = view as ConfirmViewUGUI;
            if (ugui != null)
            {
                return ugui.HasSubscribers;
            }

            return ((ConfirmViewToolkit)view).HasSubscribers;
        }

        // Through the widgets, as a click would: Button.onClick for uGUI, a submit event for UI Toolkit.
        private static void PressConfirm(IConfirmView view)
        {
            ConfirmViewUGUI ugui = view as ConfirmViewUGUI;
            if (ugui != null)
            {
                ugui.ConfirmButton.onClick.Invoke();
                return;
            }

            Submit(((ConfirmViewToolkit)view).ConfirmButton);
        }

        private static void PressCancel(IConfirmView view)
        {
            ConfirmViewUGUI ugui = view as ConfirmViewUGUI;
            if (ugui != null)
            {
                ugui.CancelButton.onClick.Invoke();
                return;
            }

            Submit(((ConfirmViewToolkit)view).CancelButton);
        }

        private static void Submit(UnityEngine.UIElements.Button button)
        {
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static RaycastResult FirstHit()
        {
            List<RaycastResult> results = Raycast();
            Assert.That(results, Is.Not.Empty, "no raycast hits");
            return results[0];
        }

        private static string DescribeHits()
        {
            List<string> names = new List<string>();
            foreach (RaycastResult result in Raycast())
            {
                names.Add((result.module == null ? "?" : result.module.GetType().Name) + ":" + (result.gameObject == null ? "null" : result.gameObject.name));
            }

            return string.Join(" > ", names);
        }

        private static List<RaycastResult> Raycast()
        {
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            pointer.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            return results;
        }

        private static IEnumerator Frames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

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
