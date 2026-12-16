using System;
using System.Collections.Generic;
using System.Threading;
using HybridUI.Core;
using NUnit.Framework;

namespace HybridUI.Tests
{
    // Runs instances against the fake backend. The SynchronizationContext is cleared so that awaits resume inline
    // and each test runs synchronously (Test Framework 1.1 on Unity 2022.3 has no async tests).
    public abstract class LifecycleTestBase
    {
        private SynchronizationContext m_SavedContext;
        private int m_NextId;

        private protected List<string> m_Log;
        private protected FakeViewFactory m_Views;
        private protected FakeTransitionPlayer m_Transitions;
        private protected FakeLayerHost m_LayerHost;
        private protected FakeBackend m_Backend;
        private protected UITickDispatcher m_Ticks;
        private protected RenderGroupSet m_Groups;
        private protected UIScope m_RootScope;
        private protected UIDefinition m_Definition;
        private protected TestAssetScope m_TestAssets;

        [SetUp]
        public void CreateHarness()
        {
            m_SavedContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            m_TestAssets = new TestAssetScope();
            m_Definition = m_TestAssets.Definition("test.dialog", UICategory.Dialog, UIBackendKind.UGUI);
            m_Log = new List<string>();
            m_Views = new FakeViewFactory(m_Log);
            m_Transitions = new FakeTransitionPlayer(m_Log);
            m_LayerHost = new FakeLayerHost(m_Log);
            m_Backend = new FakeBackend(m_Views, m_Transitions, m_LayerHost);
            m_Ticks = new UITickDispatcher();
            m_Groups = new RenderGroupSet();
            m_RootScope = new UIScope(UIScopeId.Root, new UIInstanceDirectory());
            m_NextId = 1;
        }

        [TearDown]
        public void DestroyHarness()
        {
            m_TestAssets.Dispose();
            SynchronizationContext.SetSynchronizationContext(m_SavedContext);
        }

        private protected RecordingController NewController()
        {
            return new RecordingController(m_Log);
        }

        private protected UIInstance<string, int> Create(Func<IUIController<string, int>> factory, CancellationToken lifetime = default, PoolingPolicy pooling = PoolingPolicy.Destroy)
        {
            PresentationDecision decision = new PresentationDecision(
                new PolicyDecision<UIBackendKind>(UIBackendKind.UGUI, PolicySource.OnlyCandidate),
                new PolicyDecision<LayerId>(new LayerId("dialog"), PolicySource.BuiltInDefault),
                new RenderOrder(100),
                new PolicyDecision<InputPolicy>(new InputPolicy(InputOwnership.BlockBelow, new InputPriority(0)), PolicySource.BuiltInDefault),
                new PolicyDecision<PoolingPolicy>(pooling, PolicySource.BuiltInDefault),
                new PolicyDecision<TransitionId>(new TransitionId("fade"), PolicySource.BuiltInDefault));
            UIRuntime runtime = new UIRuntime(m_Ticks, m_Groups, null);
            UIInstanceId id = new UIInstanceId(m_NextId++);
            return new UIInstance<string, int>(id, m_Definition, default, decision, m_Backend, runtime, m_RootScope, factory, null, "data", lifetime);
        }

        private protected UIHandle<int> Show(RecordingController controller, CancellationToken lifetime = default, PoolingPolicy pooling = PoolingPolicy.Destroy)
        {
            return Create(() => controller, lifetime, pooling).Start();
        }

        private protected static UIResult<int> Finished(UIHandle<int> handle)
        {
            Assert.That(handle.Result.IsCompleted, Is.True, "Result has not completed; state " + handle.State);
            Assert.That(handle.State, Is.EqualTo(UIState.Destroyed));
            return handle.Result.Result;
        }

        private protected static void AssertLog(List<string> log, params string[] expected)
        {
            Assert.That(log, Is.EqualTo(expected), "Actual: " + string.Join(", ", log));
        }
    }
}
