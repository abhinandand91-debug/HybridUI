namespace HybridUI.Core
{
    // Format shared by every HybridUI id: non-empty; lower-case letters, digits, '.', '-' and '_' only.
    internal static class IdFormat
    {
        public static bool IsValid(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            foreach (char character in value)
            {
                if (!IsAllowed(character))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsAllowed(char character)
        {
            bool isLetter = character >= 'a' && character <= 'z';
            bool isDigit = character >= '0' && character <= '9';
            bool isSeparator = character == '.' || character == '-' || character == '_';
            return isLetter || isDigit || isSeparator;
        }
    }
}
