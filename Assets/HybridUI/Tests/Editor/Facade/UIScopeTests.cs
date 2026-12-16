using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    public sealed class UIScopeTests : FacadeTestBase
    {
        [Test]
        public void ChildOpenedThroughContext_ClosesBeforeTheParentHides()
        {
            UIHandle<int> parent = OpenParent();
            RecordingController parentController = Last;
            UIHandle<int> child = parentController.CurrentContext.UI.Open<ChildDialog, string, int>("child");
            bool childDoneAtParentHiding = false;
            parentController.OnHook = hook =>
            {
                if (hook == "OnHiding")
                {
                    childDoneAtParentHiding = child.Result.IsCompleted;
                }
            };

            parentController.CompleteWith(1);

            Assert.That(childDoneAtParentHiding, Is.True);
            Assert.That(Finished(child).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(Finished(parent).Status, Is.EqualTo(UIResultStatus.Completed));
        }

        [Test]
        public void ChildOpenedIntoRootScope_OutlivesItsOpener()
        {
            OpenParent();
            RecordingController parentController = Last;
            UIHandle<int> child = parentController.CurrentContext.UI.Open<ChildDialog, string, int>("child", new ShowOptions { Scope = UIScopeId.Root });

            parentController.DismissNow();

            Assert.That(child.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void ChildRequestedWhileTheParentReleases_EndsClosedByOwnerWithoutAController()
        {
            OpenParent();
            RecordingController parentController = Last;
            UIHandle<int> lateChild = null;
            parentController.OnHook = hook =>
            {
                if (hook == "OnHiding")
                {
                    lateChild = parentController.CurrentContext.UI.Open<ChildDialog, string, int>("late");
                }
            };

            parentController.DismissNow();

            Assert.That(Finished(lateChild).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Created.Count, Is.EqualTo(1), "no child controller is created");
            Assert.That(m_Views.Leases, Is.EqualTo(1));
        }

        [Test]
        public void SceneUnload_ClosesThatScenesUIOnly()
        {
            UIHandle<int> rootUI = OpenParent();
            UIHandle<int> sceneUI = OpenParent(new ShowOptions { Scope = UIScopeId.ForSceneHandle(42) });
            UIHandle<int> otherSceneUI = OpenParent(new ShowOptions { Scope = UIScopeId.ForSceneHandle(43) });

            m_Service.CloseScene(42);

            Assert.That(Finished(sceneUI).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(rootUI.State, Is.EqualTo(UIState.Visible));
            Assert.That(otherSceneUI.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void SceneScope_CanBeUsedAgainAfterItsSceneUnloaded()
        {
            UIScopeId scene = UIScopeId.ForSceneHandle(42);
            OpenParent(new ShowOptions { Scope = scene });
            m_Service.CloseScene(42);

            UIHandle<int> again = OpenParent(new ShowOptions { Scope = scene });

            Assert.That(again.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void CloseScopeRoot_LeavesSceneScopesOpen()
        {
            UIHandle<int> rootUI = OpenParent();
            UIHandle<int> sceneUI = OpenParent(new ShowOptions { Scope = UIScopeId.ForSceneHandle(42) });

            m_UI.CloseScope(UIScopeId.Root);

            Assert.That(Finished(rootUI).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(sceneUI.State, Is.EqualTo(UIState.Visible));
        }

        [Test]
        public void CloseScope_ReleasesNewestFirst()
        {
            List<string> destroyed = new List<string>();
            OpenParent();
            Last.OnHook = hook => RecordDestroyed(hook, "older", destroyed);
            OpenParent();
            Last.OnHook = hook => RecordDestroyed(hook, "newer", destroyed);

            m_UI.CloseScope(UIScopeId.Root);

            Assert.That(destroyed, Is.EqualTo(new[] { "newer", "older" }));
        }

        [Test]
        public void InstanceScopeInOptions_Throws()
        {
            ShowOptions options = new ShowOptions { Scope = UIScopeId.ForInstance(new UIInstanceId(1)) };

            Assert.Throws<InvalidOperationException>(() => OpenParent(options));
        }

        [Test]
        public void ChildCleanupErrors_StayInTheChildsResult()
        {
            UIHandle<int> parent = OpenParent();
            RecordingController parentController = Last;
            UIHandle<int> child = parentController.CurrentContext.UI.Open<ChildDialog, string, int>("child");
            Last.ThrowIn = "OnHidden";
            LogAssert.Expect(LogType.Error, new Regex("cleanup step 'OnHidden' threw"));

            parentController.DismissNow();

            Assert.That(Finished(child).CleanupErrors.Count, Is.EqualTo(1));
            Assert.That(Finished(parent).CleanupErrors, Is.Null.Or.Empty);
        }

        [Test]
        public void ForSceneWithInvalidScene_Throws()
        {
            Assert.Throws<ArgumentException>(() => UIScopeId.ForScene(default));
        }

        private static void RecordDestroyed(string hook, string name, List<string> destroyed)
        {
            if (hook == "OnDestroyed")
            {
                destroyed.Add(name);
            }
        }
    }
}
