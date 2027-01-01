namespace Medicines.Utils
{
    public static class TextShortener
    {
        // Telegram refuses messages with more than 4096 characters
        private const int MaxTextLength = 50;

        /// <summary>
        /// Limits the length of a text typed by the user, so it can be quoted in a message.
        /// </summary>
        public static string Shorten(string text)
        {
            if (text.Length <= MaxTextLength)
                return text;

            // Don't cut an emoji in half
            int length = char.IsHighSurrogate(text[MaxTextLength - 1]) ? MaxTextLength - 1 : MaxTextLength;

            return text[..length] + "...";
        }
    }
}
