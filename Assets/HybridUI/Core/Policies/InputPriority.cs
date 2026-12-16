using System;

namespace HybridUI.Core
{
    // Which input owner wins when several want input (used fully in Phase 2).
    // A distinct type so it is never compared with another priority-like value (ADR-0006).
    public readonly struct InputPriority : IEquatable<InputPriority>, IComparable<InputPriority>
    {
        public InputPriority(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public int CompareTo(InputPriority other)
        {
            return Value.CompareTo(other.Value);
        }

        public bool Equals(InputPriority other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is InputPriority other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value;
        }

        public override string ToString()
        {
            return Value.ToString();
        }

        public static bool operator ==(InputPriority left, InputPriority right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(InputPriority left, InputPriority right)
        {
            return !left.Equals(right);
        }
    }
}
