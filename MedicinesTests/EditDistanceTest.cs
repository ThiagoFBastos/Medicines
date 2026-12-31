using Medicines.Utils;

namespace MedicinesTests
{
    public class EditDistanceTest
    {
        [Theory]
        [InlineData("dipirona", "dipirona", 0)]
        [InlineData("", "", 0)]
        [InlineData("", "dipirona", 8)]
        [InlineData("dipirna", "dipirona", 1)]
        [InlineData("dipironna", "dipirona", 1)]
        [InlineData("dipirina", "dipirona", 1)]
        [InlineData("dipirona", "dipirona sódica", 7)]
        [InlineData("kitten", "sitting", 3)]
        public void CalculateTest(string a, string b, int expected)
        {
            Assert.Equal(expected, EditDistance.Calculate(a, b));
            Assert.Equal(expected, EditDistance.Calculate(b, a));
        }

        [Theory]
        [InlineData("DIPIRONA", "dipirona")]
        [InlineData("acido folico", "Ácido Fólico")]
        [InlineData("solucao", "solução")]
        public void CalculateIgnoresCaseAndAccentsTest(string a, string b)
        {
            Assert.Equal(0, EditDistance.Calculate(a, b));
        }
    }
}
