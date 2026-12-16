using System.Threading;
using System.Threading.Tasks;

namespace HybridUI.Core
{
    // Plays show/hide transitions for one backend. When snap is cancelled (or already cancelled) the player must
    // jump to the transition's end state and finish at once; finishing as cancelled is accepted.
    public interface IUITransitionPlayer
    {
        Task PlayAsync(IUIView view, TransitionId transition, UITransitionDirection direction, CancellationToken snap);
    }
}
