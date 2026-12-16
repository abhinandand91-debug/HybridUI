using System;
using HybridUI.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace HybridUI.Samples
{
    // uGUI view of IConfirmView. Widgets are wired in the prefab built by HybridVerificationBaker.
    public sealed class ConfirmViewUGUI : UGUIView, IConfirmView
    {
        [SerializeField] private Text m_Message;
        [SerializeField] private Button m_Confirm;
        [SerializeField] private Button m_Cancel;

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

        protected override void OnBind()
        {
            m_Confirm.onClick.AddListener(HandleConfirm);
            m_Cancel.onClick.AddListener(HandleCancel);
        }

        protected override void OnUnbind()
        {
            m_Confirm.onClick.RemoveListener(HandleConfirm);
            m_Cancel.onClick.RemoveListener(HandleCancel);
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
