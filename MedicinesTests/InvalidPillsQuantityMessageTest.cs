using Medicines.Utils;

namespace MedicinesTests
{
    public class InvalidPillsQuantityMessageTest
    {
        [Theory]
        [InlineData("abc")]
        [InlineData("10,5")]
        [InlineData("- 10")]
        public void MessageExplainsTheReasonTest(string quantity)
        {
            var message = InvalidPillsQuantityMessage.Get(quantity);

            Assert.StartsWith($"A quantidade \"{quantity}\" é inválida: deve ser um número inteiro.", message);
            Assert.EndsWith("Use apenas os algarismos de 0 a 9, sem letras, vírgulas, pontos ou espaços. Exemplo: 10", message);
        }

        [Fact]
        public void LongQuantityIsShortenedTest()
        {
            var message = InvalidPillsQuantityMessage.Get(new string('a', 4000));

            Assert.Contains($"\"{new string('a', 50)}...\"", message);
            Assert.True(message.Length < 500);
        }

        [Fact]
        public void ShorteningDoesNotCutEmojiTest()
        {
            var message = InvalidPillsQuantityMessage.Get(new string('a', 49) + "💊" + new string('a', 10));

            Assert.Contains($"\"{new string('a', 49)}...\"", message);
        }
    }
}
