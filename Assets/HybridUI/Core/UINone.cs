using System;

namespace HybridUI.Core
{
    // Stands in for "no data" or "no result" in UIController<TView, TData, TResult>.
    public readonly struct UINone : IEquatable<UINone>
    {
        public static readonly UINone Value = default;

        public bool Equals(UINone other)
        {
            return true;
        }

        public override bool Equals(object obj)
        {
            return obj is UINone;
        }

        public override int GetHashCode()
        {
            return 0;
        }

        public override string ToString()
        {
            return "UINone";
        }
    }
}
