namespace HybridUI.Core
{
    // Where a policy value came from (ADR-0006). OnlyCandidate and TieBreak are used by the backend policy only.
    public enum PolicySource
    {
        RequestOverride = 0,
        DefinitionOverride = 1,
        ProfilePreference = 2,
        CategoryDefault = 3,
        ProjectDefault = 4,
        BuiltInDefault = 5,
        OnlyCandidate = 6,
        TieBreak = 7,
    }
}
