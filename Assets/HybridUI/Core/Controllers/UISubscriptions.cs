using System;
using System.Collections.Generic;

namespace HybridUI.Core
{
    // A bag of subscriptions disposed together, newest first. Anything added after the bag closed is disposed at once.
    public sealed class UISubscriptions
    {
        private List<IDisposable> m_Items;
        private bool m_IsClosed;

        public int Count
        {
            get
            {
                if (m_Items == null)
                {
                    return 0;
                }

                return m_Items.Count;
            }
        }

        public void Add(IDisposable subscription)
        {
            if (subscription == null)
            {
                throw new ArgumentNullException(nameof(subscription));
            }

            if (m_IsClosed)
            {
                subscription.Dispose();
                return;
            }

            if (m_Items == null)
            {
                m_Items = new List<IDisposable>();
            }

            m_Items.Add(subscription);
        }

        public void Add(Action unsubscribe)
        {
            if (unsubscribe == null)
            {
                throw new ArgumentNullException(nameof(unsubscribe));
            }

            Add(new ActionSubscription(unsubscribe));
        }

        // Disposes every item even if some throw; then throws them together.
        internal void DisposeAll()
        {
            m_IsClosed = true;
            if (m_Items == null)
            {
                return;
            }

            List<Exception> errors = null;
            for (int itemIndex = m_Items.Count - 1; itemIndex >= 0; itemIndex--)
            {
                try
                {
                    m_Items[itemIndex].Dispose();
                }
                catch (Exception error)
                {
                    if (errors == null)
                    {
                        errors = new List<Exception>();
                    }

                    errors.Add(error);
                }
            }

            m_Items.Clear();
            if (errors != null)
            {
                throw new AggregateException("Disposing UI subscriptions failed.", errors);
            }
        }

        private sealed class ActionSubscription : IDisposable
        {
            private Action m_Unsubscribe;

            public ActionSubscription(Action unsubscribe)
            {
                m_Unsubscribe = unsubscribe;
            }

            public void Dispose()
            {
                Action unsubscribe = m_Unsubscribe;
                m_Unsubscribe = null;
                if (unsubscribe != null)
                {
                    unsubscribe();
                }
            }
        }
    }
}
