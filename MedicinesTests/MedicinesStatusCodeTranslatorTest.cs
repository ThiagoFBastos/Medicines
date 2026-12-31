using Medicines.Enums;
using Medicines.Utils;

namespace MedicinesTests
{
    public class MedicinesStatusCodeTranslatorTest
    {
        [Theory]
        [InlineData(EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED, "Só é possível informar até 1000 comprimidos por vez.")]
        [InlineData(EMedicinesStatusCode.PILLS_BELOW_ZERO, "A operação não foi realizada: o total de comprimidos do remédio dipirona ficaria menor que zero.")]
        [InlineData(EMedicinesStatusCode.PILLS_LIMIT_EXCEEDED, "A operação não foi realizada: o total de comprimidos do remédio dipirona ultrapassaria o limite máximo de 2147483647.")]
        [InlineData(EMedicinesStatusCode.PILLS_NEGATIVE, "A quantidade de comprimidos deve ser um número não-negativo (zero ou maior).")]
        public void PillsLimitMessagesTest(EMedicinesStatusCode statusCode, string expectedMessage)
        {
            Assert.Equal(expectedMessage, MedicinesStatusCodeTranslator.TranslateStatusCode(statusCode, "dipirona"));
        }
    }
}
