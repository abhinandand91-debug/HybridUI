using System;
using HybridUI.Toolkit;
using UnityEngine.UIElements;

namespace HybridUI.Tests
{
    // Test-only Toolkit view over TestToolkitView.uxml: one label showing the data and one button. A plain class, so
    // it can live in the editor test assembly (unlike uGUI views).
    internal sealed class TestToolkitView : ToolkitView
    {
        private Label m_Label;

        public event Action Clicked;

        public Button Button { get; private set; }

        public VisualElement Tree { get; private set; }

        public int CreatedCount { get; private set; }

        public string Shown { get; private set; }

        public int ClicksHandled { get; private set; }

        public bool ButtonCallbackAttached { get; private set; }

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
            m_Label.text = text;
        }

        // A submit event on the button, which Button turns into its clicked callback (dispatched by the panel).
        public void SubmitButton()
        {
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = Button;
                Button.SendEvent(submit);
            }
        }

        protected override void OnCreated(VisualElement root)
        {
            CreatedCount++;
            Tree = root;
            m_Label = root.Q<Label>("label");
            Button = root.Q<Button>("button");
        }

        protected override void OnBind()
        {
            Button.clicked += HandleClick;
            ButtonCallbackAttached = true;
        }

        protected override void OnUnbind()
        {
            Button.clicked -= HandleClick;
            ButtonCallbackAttached = false;
            Shown = null;
            m_Label.text = string.Empty;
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
