using System;
using System.Threading.Tasks;

namespace HybridUI.Core
{
    // The non-generic face of an instance, used by scopes, the facade and the navigation stack.
    internal abstract class UIInstanceBase
    {
        public abstract UIInstanceId Id { get; }

        public abstract UIState State { get; }

        public abstract UICategory Category { get; }

        // Completes when the instance reaches Visible, or when it ends without ever doing so. Never faults.
        public abstract Task Presented { get; }

        // Completes after cleanup; never faults.
        public abstract Task Completion { get; }

        // Set by the navigation stack before Start; called once, when an outcome is latched.
        public Action<UIInstanceBase, UIResultStatus> OutcomeLatched { get; set; }

        public abstract bool TryDismiss();

        public abstract bool TryCloseByOwner();

        // Visible → Hiding → Hidden without an outcome; the view stays leased and bound (ADR-0010). No-op otherwise.
        public abstract Task HideIntoHistoryAsync();

        // Hidden → Showing → Visible with the same view and controller (ADR-0010). No-op otherwise.
        public abstract Task ShowFromHistoryAsync();

        // Asks the controller; true if it accepted and the instance was dismissed. Only while Visible.
        public abstract bool RequestBack();
    }
}
