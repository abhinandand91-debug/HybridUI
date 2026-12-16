using System;
using HybridUI.Core;

namespace HybridUI.Samples
{
    // Backend-neutral view of the confirm screen and dialog (ADR-0002, multi-backend screen): the controller sees
    // only this, so the same controller drives ConfirmViewUGUI and ConfirmViewToolkit.
    public interface IConfirmView : IUIView
    {
        event Action Confirmed;

        event Action Cancelled;

        void SetMessage(string message);
    }
}
