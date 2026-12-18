using System;
using System.Collections;
using HybridUI.Core;
using HybridUI.Samples;
using HybridUI.Toolkit;
using HybridUI.UGUI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace HybridUI.Tests
{
    // ADR-0010 in Play Mode with real fades: a uGUI screen and a UI Toolkit screen in one stack, and a uGUI-only
    // stack with replace and pop to root. Same pattern as HybridPlayModeTests (ADR-0008).
    public sealed class NavigationPlayModeTests
    {
        private const float MaxSeconds = 5f;

        [UnityTest]
        public IEnumerator MixedStack_PushHidesIntoHistory_BackShowsItAgain()
        {
            yield return new EnterPlayMode();
            yield return MixedStack();
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator UGUIStack_ReplaceAndPopToRoot()
        {
            yield return new EnterPlayMode();
            yield return ReplaceAndPopToRoot();
            yield return new ExitPlayMode();
        }

        private static IEnumerator MixedStack()
        {
            int sameLayerWarnings = 0;
            Application.LogCallback count = (message, stackTrace, type) =>
            {
                if (type == LogType.Warning && message.Contains("has uGUI and UI Toolkit views shown at once"))
                {
                    sameLayerWarnings++;
                }
            };
            Application.logMessageReceived += count;
            using (HybridTestRig rig = new HybridTestRig(true, PoolingPolicy.CacheOne))
            {
                IHybridUI ui = rig.Initialize();
                UIHandle<bool> bottom = ui.Push<VerificationScreen, string, bool>("bottom", new ShowOptions { Backend = UIBackendKind.UGUI });
                yield return WaitFor(() => bottom.State == UIState.Visible);
                UIHandle<bool> top = ui.Push<VerificationScreen, string, bool>("top", new ShowOptions { Backend = UIBackendKind.Toolkit });
                yield return WaitFor(() => top.State == UIState.Visible && bottom.State == UIState.Hidden);

                ConfirmViewUGUI bottomView = (ConfirmViewUGUI)rig.Created[0].BoundView;
                ConfirmViewToolkit topView = (ConfirmViewToolkit)rig.Created[1].BoundView;
                Assert.That(UGUIRoot(bottomView).Canvas.enabled, Is.False, "history screen not drawn");
                Assert.That(UGUIRoot(bottomView).Group.blocksRaycasts, Is.False, "history screen takes no input");
                Assert.That(topView.RenderRoot.Tree.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(ui.StackDepth, Is.EqualTo(2));

                Assert.That(ui.HandleBack(), Is.True);
                yield return WaitFor(() => top.Result.IsCompleted && bottom.State == UIState.Visible);
                Assert.That(top.Result.Result.Status, Is.EqualTo(UIResultStatus.Dismissed));
                Assert.That(rig.Created[0].BoundView, Is.SameAs(bottomView), "same view, not rebound");
                Assert.That(UGUIRoot(bottomView).Canvas.enabled, Is.True);
                Assert.That(UGUIRoot(bottomView).Group.blocksRaycasts, Is.True);
                Assert.That(string.Join(",", rig.Created[0].Hooks), Is.EqualTo("Created,Bound,Showing,Visible,Hiding,Hidden,Showing,Visible"));

                // The controller kept its subscriptions in history.
                bottomView.ConfirmButton.onClick.Invoke();
                yield return WaitFor(() => bottom.Result.IsCompleted);
                Assert.That(bottom.Result.Result.Status, Is.EqualTo(UIResultStatus.Completed));
                Assert.That(bottom.Result.Result.Value, Is.True);
                Assert.That(ui.HandleBack(), Is.False);
            }

            Application.logMessageReceived -= count;
            // A screen in history and a fading-out screen are not counted: no same-layer warning (ADR-0010).
            Assert.That(sameLayerWarnings, Is.EqualTo(0));
        }

        private static IEnumerator ReplaceAndPopToRoot()
        {
            using (HybridTestRig rig = new HybridTestRig(true, PoolingPolicy.CacheOne))
            {
                IHybridUI ui = rig.Initialize(true, false);
                UIHandle<bool> root = ui.Push<VerificationScreen, string, bool>("root");
                yield return WaitFor(() => root.State == UIState.Visible);
                UIHandle<bool> second = ui.Push<VerificationScreen, string, bool>("second");
                yield return WaitFor(() => second.State == UIState.Visible && root.State == UIState.Hidden);

                UIHandle<bool> replaced = ui.Replace<VerificationScreen, string, bool>("replaced");
                yield return WaitFor(() => second.Result.IsCompleted && replaced.State == UIState.Visible);
                Assert.That(second.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(root.State, Is.EqualTo(UIState.Hidden));
                Assert.That(ui.StackDepth, Is.EqualTo(2));

                ui.PopToRoot();
                yield return WaitFor(() => replaced.Result.IsCompleted && root.State == UIState.Visible);
                Assert.That(replaced.Result.Result.Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
                Assert.That(ui.StackDepth, Is.EqualTo(1));
                Assert.That(UGUIRoot((ConfirmViewUGUI)rig.Created[0].BoundView).Canvas.enabled, Is.True);
            }
        }

        private static UGUIRenderRoot UGUIRoot(ConfirmViewUGUI view)
        {
            return (UGUIRenderRoot)view.Roots[0];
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
