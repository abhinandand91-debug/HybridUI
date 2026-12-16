using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HybridUI.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HybridUI.Tests
{
    public sealed class HybridUIFacadeTests : FacadeTestBase
    {
        [Test]
        public void ShowDialogAsync_ReturnsTheControllersResult()
        {
            Task<UIResult<int>> result = m_UI.ShowDialogAsync<ParentDialog, string, int>("hello");
            Assert.That(Last.CurrentData, Is.EqualTo("hello"));
            Assert.That(Last.CurrentContext.State, Is.EqualTo(UIState.Visible));

            Last.CompleteWith(7);

            Assert.That(result.IsCompleted, Is.True);
            Assert.That(result.Result.Status, Is.EqualTo(UIResultStatus.Completed));
            Assert.That(result.Result.Value, Is.EqualTo(7));
        }

        [Test]
        public void ShowScreenAsync_WithADialogType_ThrowsBeforeAnyUIExists()
        {
            Assert.Throws<InvalidOperationException>(() => m_UI.ShowScreenAsync<ParentDialog, string, int>("x"));

            Assert.That(m_Created, Is.Empty);
            Assert.That(m_Views.Leases, Is.EqualTo(0));
        }

        [Test]
        public void ShowDialogAsync_WithAScreenType_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => m_UI.ShowDialogAsync<HomeScreen, string, int>("x"));

            Assert.That(m_Created, Is.Empty);
        }

        [Test]
        public void ShowScreenAsync_WithTheScreenType_Opens()
        {
            m_UI.ShowScreenAsync<HomeScreen, string, int>("x");

            Assert.That(Last, Is.InstanceOf<HomeScreen>());
            Assert.That(m_LayerHost.LastLayer, Is.EqualTo(new LayerId("screen")));
        }

        [Test]
        public void Open_UnregisteredType_ThrowsNamingTheType()
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => m_UI.Open<UnregisteredDialog, string, int>("x"));

            Assert.That(error.Message, Does.Contain(nameof(UnregisteredDialog)));
            Assert.That(m_Created, Is.Empty);
        }

        [Test]
        public void Open_BackendOverrideThatCannotBeHonoured_ThrowsWithTheReport()
        {
            ShowOptions options = new ShowOptions { Backend = UIBackendKind.Toolkit };

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => OpenParent(options));

            Assert.That(error.Message, Does.Contain("test.parent"));
            Assert.That(m_Created, Is.Empty);
            Assert.That(m_Views.Leases, Is.EqualTo(0));
        }

        [Test]
        public void Close_ById_DismissesOnceThenReturnsFalse()
        {
            UIHandle<int> handle = OpenParent();
            UIInstanceId id = Last.CurrentContext.InstanceId;

            Assert.That(m_UI.Close(id), Is.True);
            Assert.That(m_UI.Close(id), Is.False);

            Assert.That(Finished(handle).Status, Is.EqualTo(UIResultStatus.Dismissed));
            Assert.That(m_Service.Directory.Count, Is.EqualTo(0));
        }

        [Test]
        public void Close_UnknownId_ReturnsFalse()
        {
            Assert.That(m_UI.Close(new UIInstanceId(999)), Is.False);
        }

        [Test]
        public void InstanceIds_AreNeverReused()
        {
            OpenParent().Dismiss();
            UIInstanceId first = Last.CurrentContext.InstanceId;

            OpenParent();

            Assert.That(Last.CurrentContext.InstanceId, Is.Not.EqualTo(first));
        }

        [Test]
        public void CloseAll_ClosesEveryScopeAsClosedByOwnerWithoutTransitions()
        {
            UIHandle<int> rootHandle = OpenParent();
            UIHandle<int> sceneHandle = OpenParent(new ShowOptions { Scope = UIScopeId.ForSceneHandle(42) });
            m_Log.Clear();

            m_UI.CloseAll();

            Assert.That(Finished(rootHandle).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(Finished(sceneHandle).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Log, Has.No.Member("Hide:played"));
            Assert.That(m_Log.FindAll(entry => entry == "Hide:snapped").Count, Is.EqualTo(2));
        }

        [Test]
        public void Explain_ReportsTheRegisteredDefinition()
        {
            DecisionReport report = m_UI.Explain<ParentDialog>();

            Assert.That(report.Succeeded, Is.True, report.ToString());
            Assert.That(report.DefinitionId, Is.EqualTo(new UIDefinitionId("test.parent")));
        }

        [Test]
        public void ContextExplain_ReportsTheInstancesOwnOptions()
        {
            OpenParent(new ShowOptions { Pooling = PoolingPolicy.CacheOne });

            DecisionReport report = Last.CurrentContext.Explain();

            Assert.That(report.Succeeded, Is.True, report.ToString());
            Assert.That(report.ToString(), Does.Contain("CacheOne"));
        }

        [Test]
        public void Shutdown_ClosesOpenUIReleasesPooledViewsAndRejectsNewRequests()
        {
            OpenParent(new ShowOptions { Pooling = PoolingPolicy.CacheOne }).Dismiss();
            UIHandle<int> open = m_UI.Open<HomeScreen, string, int>("home");

            Task shutdown = m_Service.ShutdownAsync();

            Assert.That(shutdown.IsCompleted, Is.True);
            Assert.That(Finished(open).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Views.ReleasedPooled, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => OpenParent());
        }

        [Test]
        public void Shutdown_AStepThrows_FinishesEveryStepThenFaultsWithTheError()
        {
            UIHandle<int> parent = OpenParent();
            UIHandle<int> home = m_UI.Open<HomeScreen, string, int>("home");
            m_Views.ThrowOnReleasePooled = true;
            LogAssert.Expect(LogType.Error, new Regex("releasing pooled views threw"));

            Task shutdown = m_Service.ShutdownAsync();

            Assert.That(shutdown.IsFaulted, Is.True);
            AggregateException errors = shutdown.Exception.Flatten();
            Assert.That(errors.InnerExceptions.Count, Is.EqualTo(1));
            Assert.That(errors.InnerExceptions[0].Message, Is.EqualTo("boom release pooled"));
            Assert.That(Finished(parent).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(Finished(home).Status, Is.EqualTo(UIResultStatus.ClosedByOwner));
            Assert.That(m_Service.ShutdownAsync(), Is.SameAs(shutdown));
        }

        [Test]
        public void AdvanceBackends_BackendThrows_LoggedOnceAndStillAdvanced()
        {
            m_Backend.OnAdvance = () => throw new InvalidOperationException("boom advance");
            LogAssert.Expect(LogType.Error, new Regex("threw while advancing \\(logged once\\)"));

            m_Service.AdvanceBackends(new UITime(0.1f, 0.2f));
            m_Service.AdvanceBackends(new UITime(0.1f, 0.2f));

            Assert.That(m_Backend.AdvanceCount, Is.EqualTo(2));
            Assert.That(m_Backend.LastUnscaledDeltaTime, Is.EqualTo(0.2f));
        }
    }
}
