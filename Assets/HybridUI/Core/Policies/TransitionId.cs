using System;

namespace HybridUI.Core
{
    // Names a show/hide transition. "none" is built in; any other id must be declared in HybridUISettings.
    public readonly struct TransitionId : IEquatable<TransitionId>
    {
        private readonly string m_Value;

        public TransitionId(string value)
        {
            m_Value = value ?? string.Empty;
        }

        public static readonly TransitionId None = new TransitionId("none");

        public string Value
        {
            get
            {
                return m_Value ?? string.Empty;
            }
        }

        public bool IsValid
        {
            get
            {
                return IdFormat.IsValid(Value);
            }
        }

        public bool Equals(TransitionId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is TransitionId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value;
        }

        public static bool operator ==(TransitionId left, TransitionId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TransitionId left, TransitionId right)
        {
            return !left.Equals(right);
        }
    }
}
