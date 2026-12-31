using Medicines.Utils;

namespace MedicinesTests
{
    public class InvalidMedicineNameMessageTest
    {
        [Theory]
        [InlineData("dipi$rona", "$")]
        [InlineData("di-pi$rona", "- $")]
        [InlineData("$dipi$rona$", "$")]
        [InlineData("dipirona 💊", "💊")]
        [InlineData("a<b", "<")]
        [InlineData("a!b@c#d$e%f&", "! @ # $ %")] // at most 5
        [InlineData("1dipi$rona", "$")] // comes before the reason of the first letter
        public void InvalidCharactersTest(string medicine, string expectedCharacters)
        {
            var firstLine = InvalidMedicineNameMessage.Get(medicine).Split('\n')[0].TrimEnd('\r');

            Assert.Equal($"O nome do remédio \"{medicine}\" é inválido: contém caracteres não permitidos: {expectedCharacters}", firstLine);
        }

        [Theory]
        [InlineData("1dipirona", "1dipirona")]
        [InlineData("vitamina 12", "12")]
        [InlineData("vitamina  2b 3c", "2b")]
        public void WordNotStartingWithLetterTest(string medicine, string expectedWord)
        {
            var firstLine = InvalidMedicineNameMessage.Get(medicine).Split('\n')[0].TrimEnd('\r');

            Assert.Equal($"O nome do remédio \"{medicine}\" é inválido: cada palavra deve começar com uma letra, e \"{expectedWord}\" não começa.", firstLine);
        }

        [Fact]
        public void MessageExplainsTheRuleTest()
        {
            Assert.EndsWith("Use apenas letras e números, com cada palavra começando por uma letra. Exemplo: vitamina D3", InvalidMedicineNameMessage.Get("dipi$rona"));
        }

        [Theory]
        [InlineData("$")]
        [InlineData("1")]
        public void LongNameIsShortenedTest(string firstCharacter)
        {
            var message = InvalidMedicineNameMessage.Get(firstCharacter + new string('a', 4000));

            Assert.Contains($"\"{firstCharacter}{new string('a', 49)}...\"", message);
            Assert.True(message.Length < 500);
        }

        [Fact]
        public void ShorteningDoesNotCutEmojiTest()
        {
            var message = InvalidMedicineNameMessage.Get(new string('a', 49) + "💊" + new string('a', 10));

            Assert.Contains($"\"{new string('a', 49)}...\"", message);
        }
    }
}
