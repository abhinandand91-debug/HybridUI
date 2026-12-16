namespace HybridUI.Core
{
    // Kinds of problems UICatalog.Validate reports (ADR-0002).
    public enum UICatalogProblemKind
    {
        MissingDefinitionEntry = 0,
        InvalidId = 1,
        DuplicateDefinitionId = 2,
        UnsupportedCategory = 3,
        MissingViews = 4,
        MissingViewAsset = 5,
        DuplicateViewBackend = 6,
        DuplicateControllerType = 7,
        DuplicateRegistrationId = 8,
        MissingDefinition = 9,
        UnregisteredDefinition = 10,
        CategoryMismatch = 11,
        RegisteredViewMissing = 12,
        InvalidViewAsset = 13,
        UndeclaredToolkitView = 14,
        ViewTypeMismatch = 15,
    }
}
