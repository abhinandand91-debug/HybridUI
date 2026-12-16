namespace HybridUI.Core
{
    public enum DecisionFailureKind
    {
        RequestBackendUnavailable = 0,
        DefinitionBackendUnavailable = 1,
        NoBackendCandidates = 2,
        NoLayer = 3,
        UnknownLayer = 4,
        UnknownTransition = 5,
    }
}
