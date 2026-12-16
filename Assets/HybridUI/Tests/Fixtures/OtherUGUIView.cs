#if UNITY_EDITOR
using HybridUI.UGUI;

namespace HybridUI.Tests.Fixtures
{
    // Test-only second view type, for catalog checks of a prefab that carries the wrong view. Never ships in builds.
    public sealed class OtherUGUIView : UGUIView
    {
        protected override void OnBind()
        {
        }

        protected override void OnUnbind()
        {
        }
    }
}
#endif
