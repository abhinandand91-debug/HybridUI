namespace HybridUI.Core
{
    // The input policy value: ownership plus its priority.
    public readonly struct InputPolicy
    {
        public InputPolicy(InputOwnership ownership, InputPriority priority)
        {
            Ownership = ownership;
            Priority = priority;
        }

        public InputOwnership Ownership { get; }

        public InputPriority Priority { get; }

        public override string ToString()
        {
            return Ownership + ", priority " + Priority;
        }
    }
}
