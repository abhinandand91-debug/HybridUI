using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HybridUI.Core
{
    // ADR-0010: the screen stack of one HybridUIRoot and back routing. Operations change the list at once; a single
    // reconcile loop then makes the states match it: the top screen shown, every screen below hidden into history.
    // Open dialogs are tracked only so back reaches the newest one first.
    internal sealed class UINavigationStack
    {
        private readonly List<UIInstanceBase> m_Screens = new List<UIInstanceBase>();
        private readonly List<UIInstanceBase> m_Dialogs = new List<UIInstanceBase>();
        private readonly Func<bool> m_IsShuttingDown;
        private bool m_Reconciling;
        private bool m_Dirty;

        public UINavigationStack(Func<bool> isShuttingDown)
        {
            m_IsShuttingDown = isShuttingDown;
        }

        public int Depth
        {
            get
            {
                return m_Screens.Count;
            }
        }

        // True while screens are being hidden into or shown from history.
        public bool IsNavigating
        {
            get
            {
                return m_Reconciling;
            }
        }

        // Call before the screen's Start.
        public void Push(UIInstanceBase screen)
        {
            m_Screens.Add(screen);
            screen.OutcomeLatched = OnScreenLatched;
            RequestReconcile();
        }

        // The current top closes as ClosedByOwner (no transition), then the new screen is pushed.
        public void Replace(UIInstanceBase screen)
        {
            UIInstanceBase top = Top();
            if (top != null)
            {
                top.TryCloseByOwner();
            }

            Push(screen);
        }

        // Dismisses the top screen. False if it is the bottom screen, is not Visible, or a navigation is running.
        public bool Pop()
        {
            if (m_Screens.Count <= 1 || m_Reconciling)
            {
                return false;
            }

            UIInstanceBase top = Top();
            return top.State == UIState.Visible && top.TryDismiss();
        }

        // Closes every screen above the bottom one as ClosedByOwner, then shows the bottom one again.
        public void PopToRoot()
        {
            List<UIInstanceBase> above = new List<UIInstanceBase>(m_Screens);
            for (int screenIndex = above.Count - 1; screenIndex >= 1; screenIndex--)
            {
                above[screenIndex].TryCloseByOwner();
            }

            RequestReconcile();
        }

        // Call before the dialog's Start.
        public void TrackDialog(UIInstanceBase dialog)
        {
            m_Dialogs.Add(dialog);
            dialog.OutcomeLatched = OnDialogLatched;
        }

        // Newest open dialog first, then the top screen. False only when nothing can go back: no dialog, and at most
        // one screen. A request during a show or hide is consumed and ignored.
        public bool HandleBack()
        {
            if (m_Dialogs.Count > 0)
            {
                m_Dialogs[m_Dialogs.Count - 1].RequestBack();
                return true;
            }

            if (m_Screens.Count <= 1)
            {
                return false;
            }

            if (!m_Reconciling)
            {
                Top().RequestBack();
            }

            return true;
        }

        // After a scope or scene close removed screens without a transition.
        public void Reconcile()
        {
            RequestReconcile();
        }

        private UIInstanceBase Top()
        {
            if (m_Screens.Count == 0)
            {
                return null;
            }

            return m_Screens[m_Screens.Count - 1];
        }

        // An owner close (replace, pop to root, scope, scene, root teardown) does not reveal the screen below by
        // itself; the operation that closed it reconciles when it is done.
        private void OnScreenLatched(UIInstanceBase screen, UIResultStatus status)
        {
            m_Screens.Remove(screen);
            if (status != UIResultStatus.ClosedByOwner)
            {
                RequestReconcile();
            }
        }

        private void OnDialogLatched(UIInstanceBase dialog, UIResultStatus status)
        {
            m_Dialogs.Remove(dialog);
        }

        private void RequestReconcile()
        {
            if (m_IsShuttingDown())
            {
                return;
            }

            if (m_Reconciling)
            {
                m_Dirty = true;
                return;
            }

            UITasks.Forget(ReconcileAsync(), "navigation");
        }

        private async Task ReconcileAsync()
        {
            m_Reconciling = true;
            try
            {
                List<Task> work = CollectWork();
                while (work.Count > 0 || m_Dirty)
                {
                    m_Dirty = false;
                    await Task.WhenAll(work);
                    work = CollectWork();
                }
            }
            catch (Exception error)
            {
                Debug.LogError("HybridUI navigation failed: " + error);
            }
            finally
            {
                m_Reconciling = false;
            }
        }

        // Screens below the top: a Visible one hides into history, an opening one is waited for. The top: shown
        // again if it is Hidden. Empty when the states already match the list.
        private List<Task> CollectWork()
        {
            List<Task> work = new List<Task>();
            if (m_IsShuttingDown())
            {
                return work;
            }

            int topIndex = m_Screens.Count - 1;
            for (int screenIndex = 0; screenIndex < topIndex; screenIndex++)
            {
                UIInstanceBase screen = m_Screens[screenIndex];
                if (screen.State == UIState.Visible)
                {
                    work.Add(screen.HideIntoHistoryAsync());
                }
                else if (IsOpening(screen.State))
                {
                    work.Add(screen.Presented);
                }
            }

            if (topIndex >= 0 && m_Screens[topIndex].State == UIState.Hidden)
            {
                work.Add(m_Screens[topIndex].ShowFromHistoryAsync());
            }

            return work;
        }

        private static bool IsOpening(UIState state)
        {
            return state == UIState.Created || state == UIState.Loading || state == UIState.Showing;
        }
    }
}
