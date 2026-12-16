using System.Threading.Tasks;

namespace HybridUI.Core
{
    // The non-generic face of an instance, used by scopes and the facade.
    internal abstract class UIInstanceBase
    {
        public abstract UIInstanceId Id { get; }

        public abstract UIState State { get; }

        // Completes after cleanup; never faults.
        public abstract Task Completion { get; }

        public abstract bool TryDismiss();

        public abstract bool TryCloseByOwner();
    }
}
