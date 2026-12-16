#if UNITY_EDITOR
using HybridUI.Core;

namespace HybridUI.Tests.Fixtures
{
    // Test-only type compiled into Assembly-CSharp (not Assembly-CSharp-Editor), so the catalog tests can
    // register two controllers with the same Type.Name from different assemblies. Never ships in builds.
    public sealed class SettingsScreen : IUIController<UINone, UINone>
    {
    }
}
#endif
