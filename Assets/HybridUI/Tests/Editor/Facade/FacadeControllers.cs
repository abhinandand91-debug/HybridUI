using System.Collections.Generic;

namespace HybridUI.Tests
{
    internal sealed class HomeScreen : RecordingController
    {
        public HomeScreen(List<string> log) : base(log)
        {
        }
    }

    internal sealed class ParentDialog : RecordingController
    {
        public ParentDialog(List<string> log) : base(log)
        {
        }
    }

    internal sealed class ChildDialog : RecordingController
    {
        public ChildDialog(List<string> log) : base(log)
        {
        }
    }

    // Never registered.
    internal sealed class UnregisteredDialog : RecordingController
    {
        public UnregisteredDialog(List<string> log) : base(log)
        {
        }
    }
}
