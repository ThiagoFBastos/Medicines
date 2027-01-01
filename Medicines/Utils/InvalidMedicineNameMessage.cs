using System.Globalization;
using System.Text.RegularExpressions;

namespace Medicines.Utils
{
    public static class InvalidMedicineNameMessage
    {
        private const int MaxInvalidCharacters = 5;

        /// <summary>
        /// Message that explains to the user why the medicine name is invalid. The name must be an invalid one.
        /// </summary>
        public static string Get(string medicine)
        {
            return $"""
                O nome do remédio "{TextShortener.Shorten(medicine)}" é inválido: {GetReason(medicine)}

                Use apenas letras e números, com cada palavra começando por uma letra. Exemplo: vitamina D3
                """;
        }

        private static string GetReason(string medicine)
        {
            var words = Regex.Split(medicine, @"\s+").Where(word => word.Length > 0).ToList();

            var invalidCharacters = words.SelectMany(GetCharacters)
                                         .Where(character => !character.All(char.IsLetterOrDigit))
                                         .Distinct()
                                         .Take(MaxInvalidCharacters)
                                         .Select(TextShortener.Shorten)
                                         .ToList();

            if (invalidCharacters.Count > 0)
                return $"contém caracteres não permitidos: {string.Join(" ", invalidCharacters)}";

            var invalidWord = words.First(word => !char.IsLetter(word[0]));

            return $"cada palavra deve começar com uma letra, e \"{TextShortener.Shorten(invalidWord)}\" não começa.";
        }

        /// <summary>
        /// Characters as the user sees them: an emoji is a single one, although it takes more than one char.
        /// </summary>
        private static IEnumerable<string> GetCharacters(string word)
        {
            var enumerator = StringInfo.GetTextElementEnumerator(word);

            while (enumerator.MoveNext())
                yield return enumerator.GetTextElement();
        }
    }
}
