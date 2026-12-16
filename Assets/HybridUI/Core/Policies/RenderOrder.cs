using System;

namespace HybridUI.Core
{
    // Draw order of a layer: higher draws above lower.
    // A distinct type so it is never compared with another priority-like value (ADR-0006).
    public readonly struct RenderOrder : IEquatable<RenderOrder>, IComparable<RenderOrder>
    {
        public RenderOrder(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public int CompareTo(RenderOrder other)
        {
            return Value.CompareTo(other.Value);
        }

        public bool Equals(RenderOrder other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return obj is RenderOrder other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value;
        }

        public override string ToString()
        {
            return Value.ToString();
        }

        public static bool operator ==(RenderOrder left, RenderOrder right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(RenderOrder left, RenderOrder right)
        {
            return !left.Equals(right);
        }
    }
}
