namespace HybridUI.Core
{
    // Ties a controller type to its input data and result types, so registration and Show calls are type-checked.
    // Implemented by UIController<TView, TData, TResult>; a controller must derive from that base to be presented.
    public interface IUIController<TData, TResult>
    {
    }
}
