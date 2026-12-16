namespace HybridUI.Core
{
    // One resolved policy: its value and where it came from. Reasons are recorded in a DecisionReport, only when asked.
    public readonly struct PolicyDecision<T>
    {
        public PolicyDecision(T value, PolicySource source)
        {
            Value = value;
            Source = source;
        }

        public T Value { get; }

        public PolicySource Source { get; }

        public override string ToString()
        {
            return Value + " (" + Source + ")";
        }
    }
}
