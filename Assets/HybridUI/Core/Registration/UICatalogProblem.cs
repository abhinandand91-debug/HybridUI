namespace HybridUI.Core
{
    // One problem found by UICatalog.Validate. The message names the id and, where relevant, the
    // controller's assembly-qualified type name.
    public readonly struct UICatalogProblem
    {
        public UICatalogProblem(UICatalogProblemKind kind, string message)
        {
            Kind = kind;
            Message = message;
        }

        public UICatalogProblemKind Kind { get; }

        public string Message { get; }

        public override string ToString()
        {
            return Kind + ": " + Message;
        }
    }
}
