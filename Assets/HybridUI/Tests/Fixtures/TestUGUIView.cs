#if UNITY_EDITOR
using System;
using HybridUI.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace HybridUI.Tests.Fixtures
{
    // Test-only uGUI view, in Assembly-CSharp because components from editor assemblies cannot be added to
    // GameObjects. One button; the shown text is reset on unbind. Never ships in builds.
    public sealed class TestUGUIView : UGUIView
    {
        [SerializeField] private Button m_Button;

        public event Action Clicked;

        public string Shown { get; private set; }

        public int ClicksHandled { get; private set; }

        public Button Button
        {
            get
            {
                return m_Button;
            }
        }

        public bool HasClickedSubscribers
        {
            get
            {
                return Clicked != null;
            }
        }

        public void Show(string text)
        {
            Shown = text;
        }

        protected override void OnBind()
        {
            m_Button.onClick.AddListener(HandleClick);
        }

        protected override void OnUnbind()
        {
            m_Button.onClick.RemoveListener(HandleClick);
            Shown = null;
        }

        private void HandleClick()
        {
            ClicksHandled++;
            if (Clicked != null)
            {
                Clicked();
            }
        }
    }
}
#endif
