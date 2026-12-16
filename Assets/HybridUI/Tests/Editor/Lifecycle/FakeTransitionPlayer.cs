using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HybridUI.Core;

namespace HybridUI.Tests
{
    // Logs "Show:played", "Show:snapped", "Hide:played" or "Hide:snapped" when a transition ends.
    // Held transitions wait for Finish() or for their snap token.
    internal sealed class FakeTransitionPlayer : IUITransitionPlayer
    {
        private readonly List<string> m_Log;
        private TaskCompletionSource<bool> m_Pending;
        private string m_PendingName;

        public FakeTransitionPlayer(List<string> log)
        {
            m_Log = log;
        }

        public bool HoldShow { get; set; }

        public bool HoldHide { get; set; }

        public bool ThrowOnShow { get; set; }

        public bool ThrowOnHide { get; set; }

        // The snap callback throws after ending the transition, as a faulty player might.
        public bool ThrowOnSnap { get; set; }

        public bool IsHolding
        {
            get
            {
                return m_Pending != null && !m_Pending.Task.IsCompleted;
            }
        }

        public Task PlayAsync(IUIView view, TransitionId transition, UITransitionDirection direction, CancellationToken snap)
        {
            string name = direction.ToString();
            if (snap.IsCancellationRequested)
            {
                m_Log.Add(name + ":snapped");
                return Task.CompletedTask;
            }

            if (direction == UITransitionDirection.Show && ThrowOnShow)
            {
                throw new InvalidOperationException("boom Show transition");
            }

            if (direction == UITransitionDirection.Hide && ThrowOnHide)
            {
                throw new InvalidOperationException("boom hide transition");
            }

            bool hold = direction == UITransitionDirection.Show ? HoldShow : HoldHide;
            if (!hold)
            {
                m_Log.Add(name + ":played");
                return Task.CompletedTask;
            }

            TaskCompletionSource<bool> pending = new TaskCompletionSource<bool>();
            m_Pending = pending;
            m_PendingName = name;
            snap.Register(() => Snap(pending, name));
            return pending.Task;
        }

        public void Finish()
        {
            TaskCompletionSource<bool> pending = m_Pending;
            m_Log.Add(m_PendingName + ":played");
            pending.TrySetResult(true);
        }

        private void Snap(TaskCompletionSource<bool> pending, string name)
        {
            if (pending.Task.IsCompleted)
            {
                return;
            }

            m_Log.Add(name + ":snapped");
            pending.TrySetCanceled();
            if (ThrowOnSnap)
            {
                throw new InvalidOperationException("boom snap");
            }
        }
    }
}
