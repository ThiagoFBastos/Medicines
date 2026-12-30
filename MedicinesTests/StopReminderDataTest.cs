using Medicines.Utils;
using System.Text;

namespace MedicinesTests
{
    public class StopReminderDataTest
    {
        private const string Id = "0f8fad5bd9cb469fa16570867728950e";

        private static readonly DateTimeOffset Dose = new(2026, 5, 10, 8, 0, 0, TimeSpan.FromHours(-3));

        [Fact]
        public void RoundTripTest()
        {
            var data = new StopReminderData(Guid.NewGuid(), Dose);

            Assert.True(StopReminderData.TryParse(data.ToCallbackData(), out var parsed));
            Assert.Equal(data, parsed);
        }

        [Fact]
        public void FitsTelegramLimitTest()
        {
            var text = new StopReminderData(Guid.NewGuid(), Dose).ToCallbackData();

            Assert.InRange(Encoding.UTF8.GetByteCount(text), 1, 64);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("stop")]
        [InlineData("stop:" + Id)]
        [InlineData("other:" + Id + ":1778410800")]
        [InlineData("stop:invalid:1778410800")]
        [InlineData("stop:" + Id + ":")]
        [InlineData("stop:" + Id + ":abc")]
        [InlineData("stop:" + Id + ":-1")]
        [InlineData("stop:" + Id + ":99999999999999999999")]
        [InlineData("stop:" + Id + ":1778410800:1")]
        public void InvalidTextTest(string? text)
        {
            Assert.False(StopReminderData.TryParse(text, out var data));
            Assert.Null(data);
        }
    }
}
