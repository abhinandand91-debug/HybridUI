namespace HybridUI.Core
{
    // Why one policy could not be resolved.
    public readonly struct DecisionFailure
    {
        public DecisionFailure(DecisionFailureKind kind, PolicyKind policy, string message)
        {
            Kind = kind;
            Policy = policy;
            Message = message;
        }

        public DecisionFailureKind Kind { get; }

        public PolicyKind Policy { get; }

        public string Message { get; }

        public override string ToString()
        {
            return Policy + " failed (" + Kind + "): " + Message;
        }
    }
}
