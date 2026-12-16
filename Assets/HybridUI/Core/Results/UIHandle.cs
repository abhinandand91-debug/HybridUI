using System;
using System.Threading;
using System.Threading.Tasks;

namespace HybridUI.Core
{
    // Caller-side control of one open UI (ADR-0003). The instance, not this handle, owns the UI's lifetime.
    public sealed class UIHandle<TResult>
    {
        private readonly IUIOutcome<TResult> m_Instance;

        internal UIHandle(IUIOutcome<TResult> instance)
        {
            m_Instance = instance;
        }

        // Completes when the UI reaches Visible, or when it ends without ever doing so.
        public Task Presented
        {
            get
            {
                return m_Instance.Presented;
            }
        }

        // Completes exactly once, after cleanup.
        public Task<UIResult<TResult>> Result
        {
            get
            {
                return m_Instance.Result;
            }
        }

        public UIState State
        {
            get
            {
                return m_Instance.State;
            }
        }

        // False if an outcome is already latched.
        public bool Close(TResult value)
        {
            return m_Instance.TryComplete(value);
        }

        // False if an outcome is already latched.
        public bool Dismiss()
        {
            return m_Instance.TryDismiss();
        }

        // Cancelling waitToken stops only this wait (throws OperationCanceledException); the UI stays open.
        public async Task<UIResult<TResult>> WaitAsync(CancellationToken waitToken)
        {
            Task<UIResult<TResult>> result = m_Instance.Result;
            if (!waitToken.CanBeCanceled || result.IsCompleted)
            {
                return await result;
            }

            TaskCompletionSource<bool> waitCancelled = new TaskCompletionSource<bool>();
            using (waitToken.Register(() => waitCancelled.TrySetResult(true)))
            {
                Task finished = await Task.WhenAny(result, waitCancelled.Task);
                if (finished != result)
                {
                    throw new OperationCanceledException(waitToken);
                }
            }

            return await result;
        }
    }
}
