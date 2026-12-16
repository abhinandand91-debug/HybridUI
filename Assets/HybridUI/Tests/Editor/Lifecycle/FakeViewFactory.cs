using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;

namespace HybridUI.Tests
{
    // CacheOne pool per definition, controllable leases, counts of everything it did.
    internal sealed class FakeViewFactory : IUIViewFactory
    {
        private readonly List<string> m_Log;
        private readonly Dictionary<UIDefinition, IUIView> m_Pool = new Dictionary<UIDefinition, IUIView>();
        private TaskCompletionSource<IUIView> m_PendingLease;

        public FakeViewFactory(List<string> log)
        {
            m_Log = log;
        }

        public bool HoldLeases { get; set; }

        public bool IgnoreCancellation { get; set; }

        public Func<IUIView> CreateOverride { get; set; }

        public int Leases { get; private set; }

        public int Created { get; private set; }

        public int Kept { get; private set; }

        public int Destroyed { get; private set; }

        public FakeView LastCreated { get; private set; }

        public Task<IUIView> LeaseAsync(UIDefinition definition, Func<IUIView> createView, CancellationToken cancellation)
        {
            Leases++;
            m_Log.Add("Lease");
            if (m_Pool.TryGetValue(definition, out IUIView pooled))
            {
                m_Pool.Remove(definition);
                return Task.FromResult(pooled);
            }

            if (!HoldLeases)
            {
                return Task.FromResult(Create());
            }

            m_PendingLease = new TaskCompletionSource<IUIView>();
            if (!IgnoreCancellation)
            {
                TaskCompletionSource<IUIView> pending = m_PendingLease;
                cancellation.Register(() => pending.TrySetCanceled());
            }

            return m_PendingLease.Task;
        }

        public void FinishLease()
        {
            m_PendingLease.TrySetResult(Create());
        }

        public bool ThrowOnReturn { get; set; }

        public int ReleasedPooled { get; private set; }

        public bool ThrowOnReleasePooled { get; set; }

        public void ReleasePooled()
        {
            if (ThrowOnReleasePooled)
            {
                throw new InvalidOperationException("boom release pooled");
            }

            ReleasedPooled += m_Pool.Count;
            Destroyed += m_Pool.Count;
            m_Pool.Clear();
        }

        public void Return(UIDefinition definition, IUIView view, bool keepForReuse)
        {
            if (ThrowOnReturn)
            {
                throw new InvalidOperationException("boom return view");
            }

            if (keepForReuse && !m_Pool.ContainsKey(definition))
            {
                m_Pool.Add(definition, view);
                Kept++;
                m_Log.Add("Return:kept");
                return;
            }

            Destroyed++;
            m_Log.Add("Return:destroyed");
        }

        public bool IsPooled(IUIView view)
        {
            return m_Pool.ContainsValue(view);
        }

        private IUIView Create()
        {
            Created++;
            if (CreateOverride != null)
            {
                return CreateOverride();
            }

            LastCreated = new FakeView(m_Log, Created);
            return LastCreated;
        }
    }
}
