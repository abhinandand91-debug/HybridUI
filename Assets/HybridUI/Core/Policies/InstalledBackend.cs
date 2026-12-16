using System;

namespace HybridUI.Core
{
    // A backend adapter the HybridUIRoot was built with, and what it declares it can do.
    public readonly struct InstalledBackend
    {
        public InstalledBackend(UIBackendKind kind, RenderCapabilities capabilities)
        {
            if (capabilities == null)
            {
                throw new ArgumentNullException(nameof(capabilities));
            }

            Kind = kind;
            Capabilities = capabilities;
        }

        public UIBackendKind Kind { get; }

        public RenderCapabilities Capabilities { get; }
    }
}
