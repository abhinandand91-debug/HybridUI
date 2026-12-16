using System;

namespace HybridUI.Core
{
    // Names a layer declared in HybridUISettings, such as "screen" or "dialog". Its RenderOrder comes from the settings.
    public readonly struct LayerId : IEquatable<LayerId>
    {
        private readonly string m_Value;

        public LayerId(string value)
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
                return IdFormat.IsValid(Value);
            }
        }

        public bool Equals(LayerId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is LayerId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value;
        }

        public static bool operator ==(LayerId left, LayerId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(LayerId left, LayerId right)
        {
            return !left.Equals(right);
        }
    }
}
