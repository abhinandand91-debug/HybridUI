using System;
using System.Collections.Generic;
using HybridUI.Core;

namespace HybridUI.Tests
{
    // Logs every hook; can throw in a named hook; exposes the protected API for tests.
    internal class RecordingController : UIController<FakeView, string, int>
    {
        private readonly List<string> m_Log;

        public RecordingController(List<string> log)
        {
            m_Log = log;
        }

        public string ThrowIn { get; set; }

        // This controller's hooks only (m_Log is shared by every controller of a test).
        public List<string> Hooks { get; } = new List<string>();

        public bool RefuseBack { get; set; }

        public Action<string> OnHook { get; set; }

        public FakeView CurrentView
        {
            get
            {
                return View;
            }
        }

        public string CurrentData
        {
            get
            {
                return Data;
            }
        }

        public UIContext CurrentContext
        {
            get
            {
                return Context;
            }
        }

        public bool CompleteWith(int value)
        {
            return Complete(value);
        }

        public bool DismissNow()
        {
            return Dismiss();
        }

        protected override void OnCreated()
        {
            Record("OnCreated");
        }

        protected override void OnBound()
        {
            Record("OnBound");
        }

        protected override void OnShowing()
        {
            Record("OnShowing");
        }

        protected override void OnVisible()
        {
            Record("OnVisible");
        }

        protected override void OnHiding()
        {
            Record("OnHiding");
        }

        protected override void OnHidden()
        {
            Record("OnHidden");
        }

        protected override void OnUnbinding()
        {
            Record("OnUnbinding");
        }

        protected override void OnDestroyed()
        {
            Record("OnDestroyed");
        }

        protected override bool OnBackRequested()
        {
            Record("OnBackRequested");
            return !RefuseBack;
        }

        private void Record(string hook)
        {
            m_Log.Add(hook);
            Hooks.Add(hook);
            if (OnHook != null)
            {
                OnHook(hook);
            }

            if (ThrowIn == hook)
            {
                throw new InvalidOperationException("boom " + hook);
            }
        }
    }

    internal sealed class TickingController : RecordingController, IUITickable
    {
        public TickingController(List<string> log)
            : base(log)
        {
        }

        public int Ticks { get; private set; }

        public Action OnTick { get; set; }

        public void Tick(in UITime time)
        {
            Ticks++;
            if (OnTick != null)
            {
                OnTick();
            }
        }
    }

    // Implements the marker interface only, so the lifecycle must reject it.
    internal sealed class PlainController : IUIController<string, int>
    {
    }
}
