using System;
using HybridUI.Toolkit;
using UnityEngine.UIElements;

namespace HybridUI.Samples
{
    // UI Toolkit view of IConfirmView over ConfirmView.uxml.
    public sealed class ConfirmViewToolkit : ToolkitView, IConfirmView
    {
        private Label m_Message;
        private Button m_Confirm;
        private Button m_Cancel;

        public event Action Confirmed;

        public event Action Cancelled;

        public string Message
        {
            get
            {
                return m_Message.text;
            }
        }

        public Button ConfirmButton
        {
            get
            {
                return m_Confirm;
            }
        }

        public Button CancelButton
        {
            get
            {
                return m_Cancel;
            }
        }

        public bool HasSubscribers
        {
            get
            {
                return Confirmed != null || Cancelled != null;
            }
        }

        public void SetMessage(string message)
        {
            m_Message.text = message;
        }

        protected override void OnCreated(VisualElement root)
        {
            m_Message = root.Q<Label>("message");
            m_Confirm = root.Q<Button>("confirm");
            m_Cancel = root.Q<Button>("cancel");
        }

        protected override void OnBind()
        {
            m_Confirm.clicked += HandleConfirm;
            m_Cancel.clicked += HandleCancel;
        }

        protected override void OnUnbind()
        {
            m_Confirm.clicked -= HandleConfirm;
            m_Cancel.clicked -= HandleCancel;
            m_Message.text = string.Empty;
        }

        private void HandleConfirm()
        {
            if (Confirmed != null)
            {
                Confirmed();
            }
        }

        private void HandleCancel()
        {
            if (Cancelled != null)
            {
                Cancelled();
            }
        }
    }
}
