namespace Medicines.Utils
{
    public static class InvalidPillsQuantityMessage
    {
        /// <summary>
        /// Message that explains to the user why the pills quantity is invalid. The quantity must be one that isn't an integer.
        /// </summary>
        public static string Get(string quantity)
        {
            return $"""
                A quantidade "{TextShortener.Shorten(quantity)}" é inválida: deve ser um número inteiro.

                Use apenas os algarismos de 0 a 9, sem letras, vírgulas, pontos ou espaços. Exemplo: 10
                """;
        }
    }
}
