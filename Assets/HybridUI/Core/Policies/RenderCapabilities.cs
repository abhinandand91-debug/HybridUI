namespace HybridUI.Core
{
    // Immutable support table, one entry per RenderCapability. Starts with everything Unmeasured.
    public sealed class RenderCapabilities
    {
        public const int CapabilityCount = 5;

        public static readonly RenderCapabilities AllUnmeasured = new RenderCapabilities(new CapabilitySupport[CapabilityCount]);

        private readonly CapabilitySupport[] m_Support;

        private RenderCapabilities(CapabilitySupport[] support)
        {
            m_Support = support;
        }

        public CapabilitySupport Get(RenderCapability capability)
        {
            return m_Support[(int)capability];
        }

        public RenderCapabilities With(RenderCapability capability, CapabilitySupport support)
        {
            CapabilitySupport[] copy = (CapabilitySupport[])m_Support.Clone();
            copy[(int)capability] = support;
            return new RenderCapabilities(copy);
        }
    }
}
