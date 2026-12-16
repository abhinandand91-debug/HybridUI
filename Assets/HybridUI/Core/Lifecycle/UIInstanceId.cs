using System;

namespace HybridUI.Core
{
    // Identifies one logical UI instance for the lifetime of its HybridUIRoot. Never reused.
    public readonly struct UIInstanceId : IEquatable<UIInstanceId>
    {
        public UIInstanceId(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public bool Equals(UIInstanceId other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is UIInstanceId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value;
        }

        public override string ToString()
        {
            return "#" + Value;
        }

        public static bool operator ==(UIInstanceId left, UIInstanceId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(UIInstanceId left, UIInstanceId right)
        {
            return !left.Equals(right);
        }
    }
}
