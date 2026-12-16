namespace HybridUI.Core
{
    // Why a backend is not a candidate. Capability and Support are meaningful for MissingCapability only.
    public readonly struct BackendExclusion
    {
        public BackendExclusion(UIBackendKind backend, BackendExclusionReason reason, RenderCapability capability, CapabilitySupport support)
        {
            Backend = backend;
            Reason = reason;
            Capability = capability;
            Support = support;
        }

        public UIBackendKind Backend { get; }

        public BackendExclusionReason Reason { get; }

        public RenderCapability Capability { get; }

        public CapabilitySupport Support { get; }

        public override string ToString()
        {
            switch (Reason)
            {
                case BackendExclusionReason.NotRegistered:
                    return Backend + ": the definition has no " + Backend + " view";
                case BackendExclusionReason.NotInstalled:
                    return Backend + ": the backend is not installed in HybridUIRoot";
                default:
                    return Backend + ": required capability " + Capability + " is " + Support + DescribeSupport();
            }
        }

        private string DescribeSupport()
        {
            if (Support == CapabilitySupport.Unmeasured)
            {
                return " (treated as unavailable until measured)";
            }

            return string.Empty;
        }
    }
}
