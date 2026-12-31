using System.Globalization;
using System.Text;

namespace Medicines.Utils
{
    public static class EditDistance
    {
        /// <summary>
        /// Levenshtein distance: minimum number of insertions, deletions and substitutions that turn one text into the other.
        /// Case and accents are ignored.
        /// </summary>
        public static int Calculate(string a, string b)
        {
            a = Normalize(a);
            b = Normalize(b);

            // previous[j] is the distance between the prefix of a already processed and the first j characters of b
            var previous = Enumerable.Range(0, b.Length + 1).ToArray();
            var current = new int[b.Length + 1];

            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;

                for (int j = 1; j <= b.Length; j++)
                {
                    int substitution = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                    current[j] = Math.Min(substitution, Math.Min(previous[j], current[j - 1]) + 1);
                }

                (previous, current) = (current, previous);
            }

            return previous[b.Length];
        }

        private static string Normalize(string text)
        {
            // FormD splits an accented letter into the letter and its accent
            var letters = text.ToLowerInvariant()
                              .Normalize(NormalizationForm.FormD)
                              .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);

            return string.Concat(letters);
        }
    }
}
