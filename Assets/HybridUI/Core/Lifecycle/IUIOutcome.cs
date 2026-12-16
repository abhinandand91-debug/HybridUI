using System.Threading.Tasks;

namespace HybridUI.Core
{
    // What a controller base and a handle need from their instance: the typed outcome.
    internal interface IUIOutcome<TResult> : IUIInstance
    {
        Task Presented { get; }

        Task<UIResult<TResult>> Result { get; }

        bool TryComplete(TResult value);
    }
}
