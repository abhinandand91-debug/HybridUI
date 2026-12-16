using System;

namespace HybridUI.Core
{
    // Serialized identity of a UI definition (ADR-0002): an explicit, stable string such as "shop" or
    // "common.confirm". Never derived from a type name, so renaming or moving a controller keeps it.
    public readonly struct UIDefinitionId : IEquatable<UIDefinitionId>
    {
        private readonly string m_Value;

        public UIDefinitionId(string value)
        {
            m_Value = value ?? string.Empty;
        }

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
                return IsValidFormat(Value);
            }
        }

        // Non-empty; lower-case letters, digits, '.', '-' and '_' only.
        public static bool IsValidFormat(string value)
        {
            return IdFormat.IsValid(value);
        }

        public bool Equals(UIDefinitionId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is UIDefinitionId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value;
        }

        public static bool operator ==(UIDefinitionId left, UIDefinitionId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(UIDefinitionId left, UIDefinitionId right)
        {
            return !left.Equals(right);
        }
    }
}
